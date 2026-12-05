using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ShadowVale.Networking;

namespace ShadowVale.Telemetry
{
    public enum UploadOutcome
    {
        /// <summary>Stored by the backend (or it already had this session).</summary>
        Sent,
        /// <summary>Backend unreachable, busy or not deployed yet: keep it queued, try later.</summary>
        RetryLater,
        /// <summary>The backend says the batch itself is wrong: retrying cannot help.</summary>
        Rejected,
    }

    /// <summary>
    /// Sends queued sessions to the web backend: <c>PUT /api/game/sessions/{id}</c> with the game key, the
    /// body being the session's <c>SessionUpload</c> (<see cref="SessionUploadMapper"/>). Off the main thread,
    /// never throws, never blocks gameplay. The backend stores events and plan rows by their ids, so a retry
    /// after a lost response stores nothing twice. 400/409/413/422 and partial acceptance set a batch aside.
    /// Every answered upload is logged with its session id and accepted / duplicate / rejected counts.
    /// Temporary failures (offline, no key, 401, 404, 429, 5xx) leave it queued. A file in the pre-backend format (snake_case,
    /// no installId) can never be accepted and is set aside without being sent.
    /// </summary>
    public sealed class TelemetryUploader
    {
        private readonly BackendClient _client;
        private readonly TimeSpan _timeout;

        public TelemetryUploader(string apiBaseUrl, TimeSpan? timeout = null, string gameKey = null)
        {
            _client = new BackendClient(apiBaseUrl, gameKey);
            _timeout = timeout ?? TimeSpan.FromSeconds(10);
        }

        public async Task<UploadOutcome> SendAsync(string sessionId, string json, CancellationToken ct = default) =>
            (await SendWithAcknowledgementAsync(sessionId, json, ct).ConfigureAwait(false)).Outcome;

        /// <summary>The outcome plus, when the backend answered with counts, a one-line summary for the log.</summary>
        private async Task<(UploadOutcome Outcome, string Summary)> SendWithAcknowledgementAsync(string sessionId, string json, CancellationToken ct)
        {
            if (!json.Contains("\"installId\"")) return (UploadOutcome.Rejected, null);
            var response = await _client.SendJsonAsync(HttpMethod.Put, Endpoints.Session(_client.ApiBaseUrl, sessionId), json, _timeout, ct)
                .ConfigureAwait(false);
            var outcome = Classify(response.Status);
            if (outcome != UploadOutcome.Sent || string.IsNullOrWhiteSpace(response.Text)) return (outcome, null);

            try
            {
                var acknowledgement = JObject.Parse(response.Text);
                int eventsRejected = (int?)acknowledgement["events"]?["rejected"] ?? 0;
                int resultsRejected = (int?)acknowledgement["coordinationResults"]?["rejected"] ?? 0;
                return (eventsRejected > 0 || resultsRejected > 0 ? UploadOutcome.Rejected : UploadOutcome.Sent,
                    Describe(sessionId, acknowledgement));
            }
            catch (JsonException) { return (UploadOutcome.RetryLater, null); }
        }

        /// <summary>
        /// "[Telemetry] session {id}: events 120 accepted, 0 duplicate, 0 rejected; re-plans 14 accepted, …" — the
        /// session id and the backend's counts, so an upload can be traced to the web dashboard and its CSV export.
        /// </summary>
        public static string Describe(string sessionId, string acknowledgementJson)
        {
            try { return Describe(sessionId, JObject.Parse(acknowledgementJson)); }
            catch (JsonException) { return null; }
        }

        private static string Describe(string sessionId, JObject acknowledgement)
        {
            string Counts(string key)
            {
                var c = acknowledgement[key];
                return $"{(int?)c?["accepted"] ?? 0} accepted, {(int?)c?["duplicate"] ?? 0} duplicate, {(int?)c?["rejected"] ?? 0} rejected";
            }
            return $"[Telemetry] session {sessionId}: events {Counts("events")}; re-plans {Counts("coordinationResults")}";
        }

        public static UploadOutcome Classify(int status) => BackendClient.Classify(status) switch
        {
            BackendOutcome.Ok => UploadOutcome.Sent,
            BackendOutcome.Rejected => UploadOutcome.Rejected,
            _ => UploadOutcome.RetryLater,
        };

        /// <summary>
        /// Sends every queued session, oldest first, and stops at the first one that has to wait (the
        /// backend is down: no point hammering it with the rest).
        /// </summary>
        public async Task<FlushResult> FlushAsync(DiskQueue queue, CancellationToken ct = default)
        {
            var result = new FlushResult();
            foreach (string path in queue.Pending())
            {
                if (ct.IsCancellationRequested) break;
                string json;
                try { json = System.IO.File.ReadAllText(path); }
                catch (System.IO.IOException) { continue; } // Being written this very moment; next flush.
                string sessionId = DiskQueue.SessionIdOf(path);
                var (outcome, summary) = await SendWithAcknowledgementAsync(sessionId, json, ct).ConfigureAwait(false);
                if (summary != null)
                {
                    result.Acknowledgements.Add(summary);
                    UnityEngine.Debug.Log(summary);
                }
                try
                {
                    if (outcome == UploadOutcome.Sent) { queue.Complete(path); result.Sent++; }
                    else if (outcome == UploadOutcome.Rejected) { queue.Reject(path); result.Rejected++; }
                    else { result.Waiting = queue.Pending().Count; return result; }
                }
                catch (System.IO.IOException) { }
            }
            result.Waiting = queue.Pending().Count;
            return result;
        }

        public sealed class FlushResult
        {
            public int Sent, Rejected, Waiting;
            /// <summary>One <see cref="Describe(string, string)"/> line per session the backend answered with counts.</summary>
            public readonly System.Collections.Generic.List<string> Acknowledgements = new System.Collections.Generic.List<string>();
            public bool Drained => Waiting == 0;
        }
    }

    /// <summary>
    /// When to try again after a failed flush: 5 s, 10 s, 20 s … capped at 5 minutes. No jitter —
    /// one client per machine, and deterministic timing keeps tests simple.
    /// </summary>
    public static class RetryPolicy
    {
        public const double BaseSeconds = 5, MaxSeconds = 300;

        public static double DelaySeconds(int failures) =>
            failures <= 0 ? 0 : Math.Min(MaxSeconds, BaseSeconds * Math.Pow(2, Math.Min(failures - 1, 16)));
    }
}
