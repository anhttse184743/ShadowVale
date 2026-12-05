using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using ShadowVale.Telemetry;

namespace ShadowVale.Tests.EditMode.Telemetry
{
    /// <summary>
    /// M7: a finished session is never lost and never blocks the game. It waits on disk while the
    /// backend is down or not built yet, goes when the backend answers, and is set aside (not retried
    /// forever) when the backend calls it malformed. The backend is a local HttpListener.
    /// </summary>
    public class TelemetryUploadTests
    {
        private const string Key = "test-game-key-test-game-key-0123456789";
        private static string Upload(string id) => "{\"installId\":\"" + id + "\"}";
        private string _root;

        [SetUp]
        public void CreateRoot()
        {
            _root = Path.Combine(Path.GetTempPath(), "svl-telemetry-test-" + Guid.NewGuid().ToString("N"));
            TelemetryPipeline.Reset();
        }

        [TearDown]
        public void DeleteRoot()
        {
            try { if (Directory.Exists(_root)) Directory.Delete(_root, true); } catch (IOException) { }
            TelemetryPipeline.Reset();
        }

        // ---- Disk queue ------------------------------------------------------------------------

        [Test]
        public void TheQueueKeepsOneFilePerSessionWithoutDroppingOlderOfflineSessions()
        {
            var q = new DiskQueue(_root);
            for (int i = 0; i < 52; i++)
            {
                string path = q.Enqueue("s" + i, "{\"i\":" + i + "}");
                File.SetLastWriteTimeUtc(path, new DateTime(2026, 1, 1).AddMinutes(i));
            }
            q.Enqueue("s51", "{\"i\":33}"); // Same session again: replaced, not duplicated.
            var pending = q.Pending();
            CollectionAssert.AreEqual(Enumerable.Range(0, 52).Select(i => "s" + i), pending.Select(DiskQueue.SessionIdOf));
            Assert.AreEqual("{\"i\":33}", File.ReadAllText(pending[51]));
            Assert.IsEmpty(Directory.GetFiles(q.PendingDirectory, "*.tmp"), "No half-written temp file left behind.");

            q.Reject(pending[0]);
            q.Complete(pending[1]);
            CollectionAssert.AreEqual(Enumerable.Range(2, 50).Select(i => "s" + i), q.Pending().Select(DiskQueue.SessionIdOf));
            Assert.IsTrue(File.Exists(Path.Combine(q.RejectedDirectory, "s0.json")));
        }

        [Test]
        public void SessionIdsCannotEscapeTheQueueDirectory()
        {
            var q = new DiskQueue(_root);
            string path = q.Enqueue("../../evil", "{}");
            Assert.AreEqual(Path.GetFullPath(q.PendingDirectory), Path.GetDirectoryName(Path.GetFullPath(path)));
        }

        // ---- Uploader --------------------------------------------------------------------------

        [TestCase(200, UploadOutcome.Sent)]
        [TestCase(201, UploadOutcome.Sent)]
        [TestCase(409, UploadOutcome.Rejected)]
        [TestCase(400, UploadOutcome.Rejected)]
        [TestCase(422, UploadOutcome.Rejected)]
        [TestCase(404, UploadOutcome.RetryLater)]
        [TestCase(401, UploadOutcome.RetryLater)]
        [TestCase(500, UploadOutcome.RetryLater)]
        [TestCase(503, UploadOutcome.RetryLater)]
        public void StatusCodesDecideWhatHappensToABatch(int status, UploadOutcome expected)
            => Assert.AreEqual(expected, TelemetryUploader.Classify(status));

        [Test]
        public void NoBackendLeavesEverythingQueuedWithoutWaiting()
        {
            var q = new DiskQueue(_root);
            q.Enqueue("a", Upload("a"));
            var clock = Stopwatch.StartNew();
            var r = new TelemetryUploader("http://127.0.0.1:9", TimeSpan.FromSeconds(3), Key).FlushAsync(q).Result;
            Assert.AreEqual(0, r.Sent);
            Assert.AreEqual(1, r.Waiting);
            Assert.Less(clock.ElapsedMilliseconds, 3500, "Bounded by the upload timeout, off the main thread in the game.");
        }

        [Test]
        public void AFailingBackendKeepsTheBatchAndARecoveredOneTakesIt()
        {
            var statuses = new ConcurrentQueue<int>(new[] { 500, 201, 201 });
            var seen = new ConcurrentQueue<(string key, string body, string path)>();
            using var server = new FakeBackend(statuses, seen);
            var q = new DiskQueue(_root);
            q.Enqueue("first", Upload("first"));
            q.Enqueue("second", Upload("second"));
            File.SetLastWriteTimeUtc(Path.Combine(q.PendingDirectory, "first.json"), DateTime.UtcNow.AddMinutes(-1));
            var uploader = new TelemetryUploader(server.Url, gameKey: Key);

            var r1 = uploader.FlushAsync(q).Result;
            Assert.AreEqual(0, r1.Sent);
            Assert.AreEqual(2, r1.Waiting, "A 500 stops the flush: the rest are not hammered at a failing backend.");

            var r2 = uploader.FlushAsync(q).Result;
            Assert.AreEqual(2, r2.Sent);
            Assert.IsTrue(r2.Drained);
            Assert.IsEmpty(q.Pending());

            var requests = seen.ToArray();
            Assert.AreEqual(3, requests.Length);
            Assert.AreEqual("PUT " + Key, requests[0].key, "PUT with the game key.");
            Assert.AreEqual("/api/game/sessions/first", requests[0].path, "The session id is in the path.");
            Assert.AreEqual("/api/game/sessions/first", requests[1].path, "The failed one is retried first.");
            Assert.AreEqual("/api/game/sessions/second", requests[2].path);
            StringAssert.Contains("\"installId\":\"first\"", requests[1].body);
        }

        [Test]
        public void AMalformedBatchIsSetAsideAndTheRestStillGo()
        {
            var statuses = new ConcurrentQueue<int>(new[] { 422, 201 });
            using var server = new FakeBackend(statuses, new ConcurrentQueue<(string, string, string)>());
            var q = new DiskQueue(_root);
            q.Enqueue("bad", Upload("bad"));
            File.SetLastWriteTimeUtc(Path.Combine(q.PendingDirectory, "bad.json"), DateTime.UtcNow.AddMinutes(-1));
            q.Enqueue("good", Upload("good"));
            var r = new TelemetryUploader(server.Url, gameKey: Key).FlushAsync(q).Result;
            Assert.AreEqual(1, r.Rejected);
            Assert.AreEqual(1, r.Sent);
            Assert.IsEmpty(q.Pending());
            Assert.IsTrue(File.Exists(Path.Combine(q.RejectedDirectory, "bad.json")));
        }

        [Test]
        public void APartiallyAcceptedBatchIsRetainedForInspection()
        {
            const string acknowledgement = "{\"events\":{\"accepted\":2,\"rejected\":1},\"coordinationResults\":{\"rejected\":0}}";
            using var server = new FakeBackend(new ConcurrentQueue<int>(new[] { 200 }), new ConcurrentQueue<(string, string, string)>(), acknowledgement);
            var queue = new DiskQueue(_root);
            queue.Enqueue("partial", Upload("partial"));

            var result = new TelemetryUploader(server.Url, gameKey: Key).FlushAsync(queue).Result;

            Assert.AreEqual(0, result.Sent);
            Assert.AreEqual(1, result.Rejected);
            Assert.IsEmpty(queue.Pending());
            Assert.AreEqual(Upload("partial"), File.ReadAllText(Path.Combine(queue.RejectedDirectory, "partial.json")));
            CollectionAssert.AreEqual(
                new[] { "[Telemetry] session partial: events 2 accepted, 0 duplicate, 1 rejected; re-plans 0 accepted, 0 duplicate, 0 rejected" },
                result.Acknowledgements, "The log names the session and what the backend kept.");
        }

        [Test]
        public void TheUploadLogLineTracesTheSessionToTheDashboard()
        {
            const string ack = "{\"events\":{\"accepted\":120,\"duplicate\":3,\"rejected\":0},\"coordinationResults\":{\"accepted\":14,\"duplicate\":0,\"rejected\":0}}";
            Assert.AreEqual("[Telemetry] session 6f1c: events 120 accepted, 3 duplicate, 0 rejected; re-plans 14 accepted, 0 duplicate, 0 rejected",
                TelemetryUploader.Describe("6f1c", ack));
            Assert.IsNull(TelemetryUploader.Describe("6f1c", "not json"));
        }

        [Test]
        public void TheUploadWaitsLongEnoughForASleepingRenderBackend()
            => Assert.GreaterOrEqual(TelemetryPipeline.UploadTimeout.TotalSeconds, 45, "Render's free tier needs ~25 s to wake up.");

        [Test]
        public void AFailedFlushIsRetriedInTheBackgroundAfterTheSessionHasGone()
        {
            var statuses = new ConcurrentQueue<int>(new[] { 503, 201 });
            using var server = new FakeBackend(statuses, new ConcurrentQueue<(string, string, string)>());
            var config = new TelemetryConfig { ApiBaseUrl = server.Url, GameKey = Key, RootDirectory = Path.Combine(_root, "telemetry") };
            TelemetryPipeline.Store(new ShadowVale.Data.Telemetry.TelemetrySessionDto { SessionId = "late" }, config, Upload("late"));

            var first = TelemetryPipeline.TryFlush(config, force: true);
            Assert.IsTrue(first.Wait(5000));
            Assert.AreEqual(1, first.Result.Waiting, "The backend was still waking up.");

            // Nobody calls TryFlush again (the map is gone): the pipeline's own timer does, after the 5 s back-off
            var clock = Stopwatch.StartNew();
            while ((new DiskQueue(config.RootDirectory).Pending().Count > 0 || TelemetryPipeline.SentCount == 0) && clock.Elapsed < TimeSpan.FromSeconds(15))
                Thread.Sleep(100);
            Assert.IsEmpty(new DiskQueue(config.RootDirectory).Pending());
            Assert.AreEqual(1, TelemetryPipeline.SentCount);
        }

        [Test]
        public void ASessionQueuedBeforeTheBackendContractIsSetAsideUnsentAndWithoutAKeyNothingGoes()
        {
            var seen = new ConcurrentQueue<(string, string, string)>();
            using var server = new FakeBackend(new ConcurrentQueue<int>(), seen);
            var q = new DiskQueue(_root);
            q.Enqueue("old", "{\"session_id\":\"old\",\"schema_version\":1}");
            var noKey = new TelemetryUploader(server.Url).FlushAsync(q).Result;
            Assert.AreEqual(1, noKey.Rejected, "The old format can never be accepted.");
            q.Enqueue("new", Upload("new"));
            var waiting = new TelemetryUploader(server.Url).FlushAsync(q).Result;
            Assert.AreEqual(1, waiting.Waiting, "No game key: the session waits for a configured build.");
            Assert.IsEmpty(seen, "Neither was sent.");
        }

        [Test]
        public void ThePipelineStoresForResearchAndQueueAndUploadsInTheBackground()
        {
            var statuses = new ConcurrentQueue<int>(new[] { 201 });
            using var server = new FakeBackend(statuses, new ConcurrentQueue<(string, string, string)>());
            var config = new TelemetryConfig
            {
                ApiBaseUrl = server.Url, GameKey = Key, RootDirectory = Path.Combine(_root, "telemetry"), ResearchDirectory = Path.Combine(_root, "research"),
            };
            var dto = new ShadowVale.Data.Telemetry.TelemetrySessionDto { SessionId = "abc", MapId = "map01" };
            TelemetryPipeline.Store(dto, config, Upload("abc"));
            string research = Path.Combine(config.ResearchDirectory, ResearchExporter.FileName);
            Assert.AreEqual(1, File.ReadAllLines(research).Length);
            StringAssert.Contains("\"session_id\":\"abc\"", File.ReadAllText(research));
            Assert.AreEqual(1, new DiskQueue(config.RootDirectory).Pending().Count);
            StringAssert.Contains("installId", File.ReadAllText(new DiskQueue(config.RootDirectory).Pending()[0]), "The queue holds the backend's upload.");

            var flush = TelemetryPipeline.TryFlush(config, force: true);
            Assert.IsNotNull(flush);
            Assert.IsTrue(flush.Wait(5000));
            Assert.AreEqual(1, flush.Result.Sent);
            Assert.IsEmpty(new DiskQueue(config.RootDirectory).Pending());
            Assert.IsTrue(File.Exists(research), "The research copy stays after the upload.");
        }

        [Test]
        public void AfterAFailureThePipelineBacksOff()
        {
            var config = new TelemetryConfig
            {
                ApiBaseUrl = "http://127.0.0.1:9", GameKey = Key, RootDirectory = Path.Combine(_root, "telemetry"), ResearchDirectory = null,
            };
            TelemetryPipeline.Store(new ShadowVale.Data.Telemetry.TelemetrySessionDto { SessionId = "x" }, config, Upload("x"));
            var first = TelemetryPipeline.TryFlush(config, force: true);
            Assert.IsTrue(first.Wait(15000));
            Assert.AreEqual(1, first.Result.Waiting);
            Assert.IsNull(TelemetryPipeline.TryFlush(config), "Within the back-off nothing is attempted.");
            Assert.IsNull(TelemetryPipeline.TryFlush(new TelemetryConfig { UploadEnabled = false, RootDirectory = config.RootDirectory }, force: true),
                "Uploads off: never attempted.");
        }

        /// <summary>Answers each request with the next status from the queue (201 when it runs out).</summary>
        private sealed class FakeBackend : IDisposable
        {
            private readonly HttpListener _listener = new HttpListener();
            private readonly Task _loop;
            public string Url { get; }

            public FakeBackend(ConcurrentQueue<int> statuses, ConcurrentQueue<(string, string, string)> seen, string responseBody = null)
            {
                int port = 19000 + (Environment.TickCount & 0x7fffffff) % 1000;
                Url = $"http://127.0.0.1:{port}";
                _listener.Prefixes.Add(Url + "/");
                _listener.Start();
                _loop = Task.Run(() =>
                {
                    while (_listener.IsListening)
                    {
                        try
                        {
                            var ctx = _listener.GetContext();
                            string body;
                            using (var reader = new StreamReader(ctx.Request.InputStream)) body = reader.ReadToEnd();
                            seen.Enqueue((ctx.Request.HttpMethod + " " + ctx.Request.Headers["X-Game-Key"], body, ctx.Request.Url.AbsolutePath));
                            ctx.Response.StatusCode = statuses.TryDequeue(out int s) ? s : 201;
                            if (responseBody != null)
                            {
                                byte[] response = System.Text.Encoding.UTF8.GetBytes(responseBody);
                                ctx.Response.ContentLength64 = response.Length;
                                ctx.Response.OutputStream.Write(response, 0, response.Length);
                            }
                            ctx.Response.Close();
                        }
                        catch (Exception) { return; } // Listener stopped.
                    }
                });
            }

            public void Dispose()
            {
                try { _listener.Stop(); _listener.Close(); } catch (Exception) { }
                _loop.Wait(2000);
            }
        }
    }
}
