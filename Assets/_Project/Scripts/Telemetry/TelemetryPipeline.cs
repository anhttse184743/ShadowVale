using System;
using System.Threading;
using System.Threading.Tasks;
using ShadowVale.Content;
using ShadowVale.Data.Telemetry;
using UnityEngine;

namespace ShadowVale.Telemetry
{
    /// <summary>
    /// Where a finished session goes: the research export (always), the upload queue (always), and
    /// the backend (in the background, when it answers). One per process, shared by every map's
    /// sessions, so a backend outage backs off once for all of them.
    /// </summary>
    public static class TelemetryPipeline
    {
        private static int _flushing;
        private static int _failures;
        private static long _nextAttemptTicks;
        private static int _retryScheduled;
        private static int _generation;

        /// <summary>
        /// Per upload. Render's free tier takes ~25 s to wake up; a shorter wait failed every session that ended while
        /// the backend slept, the same reason the session start waits 60 s.
        /// </summary>
        public static readonly TimeSpan UploadTimeout = TimeSpan.FromSeconds(60);

        /// <summary>
        /// Background retries after a failed flush (5 s, 10 s … 300 s, about 15 minutes in all). They keep going after the
        /// map that queued the session is gone, so a session ending while the backend is down still arrives without
        /// waiting for the next map or launch.
        /// </summary>
        public const int MaxBackgroundRetries = 8;

        /// <summary>Sessions sent this process (debug display, tests).</summary>
        public static int SentCount;

        /// <summary>
        /// Writes the batch to disk: the research export (the game's own detailed format) and the upload queue
        /// (<paramref name="uploadJson"/>, the backend's SessionUpload). Returns the research JSON.
        /// </summary>
        public static string Store(TelemetrySessionDto session, TelemetryConfig config, string uploadJson = null)
        {
            string json = ContentJson.Serialize(session);
            try
            {
                if (!string.IsNullOrEmpty(config.RootDirectory))
                    new DiskQueue(config.RootDirectory).Enqueue(session.SessionId, uploadJson ?? json);
            }
            catch (Exception e) { Debug.LogWarning("[Telemetry] could not queue session: " + e.Message); }
            try
            {
                if (!string.IsNullOrEmpty(config.ResearchDirectory)) new ResearchExporter(config.ResearchDirectory).Append(json);
            }
            catch (Exception e) { Debug.LogWarning("[Telemetry] could not write research export: " + e.Message); }
            return json;
        }

        /// <summary>
        /// Starts a background upload of the queue unless one is running, uploads are off, or the
        /// last failure's back-off has not passed. <paramref name="force"/> ignores the back-off.
        /// </summary>
        public static Task<TelemetryUploader.FlushResult> TryFlush(TelemetryConfig config, bool force = false)
        {
            if (config == null || !config.UploadEnabled || string.IsNullOrEmpty(config.RootDirectory)) return null;
            if (!force && DateTime.UtcNow.Ticks < Interlocked.Read(ref _nextAttemptTicks)) return null;
            if (Interlocked.CompareExchange(ref _flushing, 1, 0) != 0) return null;
            var queue = new DiskQueue(config.RootDirectory);
            var uploader = new TelemetryUploader(config.ApiBaseUrl, UploadTimeout, config.GameKey);
            return Task.Run(async () =>
            {
                try
                {
                    var r = await uploader.FlushAsync(queue).ConfigureAwait(false);
                    Interlocked.Add(ref SentCount, r.Sent);
                    if (r.Sent > 0 || r.Rejected > 0)
                        Debug.Log($"[Telemetry] uploaded {r.Sent} session(s), rejected {r.Rejected}, {r.Waiting} waiting");
                    if (r.Drained) _failures = 0;
                    else
                    {
                        if (r.Sent == 0 && _failures == 0)
                            Debug.Log($"[Telemetry] backend not reachable at {config.ApiBaseUrl}; {r.Waiting} session(s) stay queued");
                        // Some went through: the backend is back, only briefly busy — retry soon.
                        _failures = r.Sent > 0 ? 1 : _failures + 1;
                    }
                    Interlocked.Exchange(ref _nextAttemptTicks, DateTime.UtcNow.AddSeconds(RetryPolicy.DelaySeconds(_failures)).Ticks);
                    if (!r.Drained && _failures <= MaxBackgroundRetries && !string.IsNullOrEmpty(config.GameKey))
                        ScheduleRetry(config, RetryPolicy.DelaySeconds(_failures));
                    return r;
                }
                finally { Interlocked.Exchange(ref _flushing, 0); }
            });
        }

        /// <summary>One pending timer at a time; <see cref="Reset"/> cancels it.</summary>
        private static void ScheduleRetry(TelemetryConfig config, double seconds)
        {
            if (Interlocked.CompareExchange(ref _retryScheduled, 1, 0) != 0) return;
            int generation = Volatile.Read(ref _generation);
            Task.Delay(TimeSpan.FromSeconds(seconds)).ContinueWith(_ =>
            {
                if (Volatile.Read(ref _generation) != generation) return;
                Interlocked.Exchange(ref _retryScheduled, 0);
                // The timer is the back-off; a flush already running schedules its own retry if it fails
                TryFlush(config, force: true);
            }, TaskScheduler.Default);
        }

        /// <summary>
        /// Sends what earlier runs left queued as soon as the game starts, not only when a map starts: a session
        /// closed with the game (or the editor's Stop) goes on the next launch even if the player stays in the menu.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void FlushOnLaunch()
        {
            var config = TelemetryConfig.FromEnvironment();
            if (config.Enabled) TryFlush(config);
        }

        /// <summary>Forget back-off state and pending retries (tests; a new backend URL).</summary>
        public static void Reset()
        {
            Interlocked.Increment(ref _generation);
            Interlocked.Exchange(ref _retryScheduled, 0);
            _failures = 0;
            Interlocked.Exchange(ref _nextAttemptTicks, 0);
            Interlocked.Exchange(ref SentCount, 0);
        }
    }
}
