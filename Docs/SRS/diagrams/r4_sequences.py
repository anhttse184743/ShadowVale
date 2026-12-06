"""Nguồn sequence diagram mục 3 của Report 4.

Chạy:  python Docs/SRS/diagrams/r4_sequences.py
Kết quả: r4_sd_submit.png, r4_sd_publish.png, r4_sd_acquire.png, r4_sd_coordinate.png, r4_sd_save.png,
         r4_sd_telemetry.png, r4_sd_login.png, r4_sd_ai_compare.png.
Thông điệp, điều kiện và mã HTTP theo mã nguồn ngày 06/12/2026 (ContentVersionService, ContentVersionRepository,
BundleFetcher, SquadCoordinator, RemoteSolverClient, Map01SaveSystem, ForestSaveSlots, TelemetryPipeline,
TelemetryUploader, GameSessionService, AuthService, AnalyticsService).
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from design_kit import Sequence  # noqa: E402


def submit():
    s = Sequence(1500, "Submit a content version for review",
                 [("u", "Designer", "actor"), ("w", "Web platform (React)"), ("c", "ContentVersions Controller"),
                  ("s", "ContentVersion Service"), ("r", "ContentVersion Repository"), ("db", "PostgreSQL", "db")])
    s.activate("u")
    s.msg("u", "w", "Submit for review", activate=True)
    s.msg("w", "c", "POST /api/content-versions/{id}/submit {revision}", activate=True)
    s.msg("c", "s", "SubmitAsync(id, request)", activate=True)
    s.msg("s", "r", "GetByIdAsync(id)", activate=True)
    s.msg("r", "db", "SELECT content_versions")
    s.deactivate("r")
    s.ret("r", "s", "version")
    s.frag_start("alt", "status is not Draft or revision differs", "c", "s")
    s.ret("s", "c", "Conflict (CONTENT_VERSION_NOT_DRAFT or changed)")
    s.ret("c", "w", "409 problem+json")
    s.frag_else("Draft and revision matches")
    s.self_msg("s", "CheckReviewBundleAsync: load snapshot, compare canonical SHA-256 with bundle_checksum and the "
                    "rebuilt bundle, run validator and reference checks")
    s.frag_start("alt", "bundle invalid or stale", "c", "s")
    s.ret("s", "c", "Validation (CONTENT_BUNDLE_INVALID)")
    s.ret("c", "w", "400 with field errors")
    s.frag_else("bundle valid")
    s.self_msg("s", "Status = InReview, SubmittedAt = now, clear review fields, Revision++")
    s.msg("s", "r", "SaveChangesAsync()", activate=True)
    s.msg("r", "db", "UPDATE (revision is the concurrency token)")
    s.deactivate("r")
    s.ret("s", "c", "ContentVersionDto")
    s.ret("c", "w", "200 OK")
    s.frag_end()
    s.frag_end()
    s.deactivate("s")
    s.deactivate("c")
    s.ret("w", "u", "Status shows In Review")
    s.deactivate("w")
    s.save("r4_sd_submit.png")


def publish():
    s = Sequence(1500, "Publish an approved version",
                 [("u", "Admin", "actor"), ("w", "Web platform (React)"), ("c", "ContentVersions Controller"),
                  ("s", "ContentVersion Service"), ("r", "ContentVersion Repository"), ("db", "PostgreSQL", "db")])
    s.activate("u")
    s.msg("u", "w", "Publish with reason", activate=True)
    s.msg("w", "c", "POST /api/content-versions/{id}/publish {revision, reason}", activate=True)
    s.msg("c", "s", "PublishAsync(id, request, actorId)", activate=True)
    s.self_msg("s", "reason 1-500 characters; FindInStatusAsync(id, revision, Approved)")
    s.self_msg("s", "CheckReviewBundleAsync(version); require ReviewedById and ReviewedAt")
    s.frag_start("alt", "any check fails", "c", "s")
    s.ret("s", "c", "Validation or Conflict error")
    s.ret("c", "w", "400 / 404 / 409 problem+json")
    s.frag_else("all checks pass")
    s.msg("s", "r", "PublishAsync(version, actorId, reason, now)", activate=True)
    s.self_msg("r", "GoLiveAsync(version, Publish, …)")
    s.msg("r", "db", "BEGIN; SELECT pg_advisory_xact_lock(734021986)")
    s.msg("r", "db", "previous Published: status = Archived, archived_at, revision + 1; SAVE")
    s.msg("r", "db", "this version: status = Published, published_by_id, published_at, revision + 1")
    s.msg("r", "db", "INSERT content_publication_history (action Publish, previous_version_id)")
    s.msg("r", "db", "COMMIT")
    s.deactivate("r")
    s.frag_start("alt", "DbUpdateConcurrencyException", "c", "s")
    s.ret("s", "c", "Changed")
    s.ret("c", "w", "409 problem+json")
    s.frag_else("committed")
    s.ret("s", "c", "ContentVersionDto")
    s.ret("c", "w", "200 OK")
    s.frag_end()
    s.frag_end()
    s.deactivate("s")
    s.deactivate("c")
    s.ret("w", "u", "Version is live; history row shown")
    s.deactivate("w")
    s.note("c", "Rollback uses the same path: POST /rollback, RollbackAsync requires an Archived version that "
                "was published before, then GoLiveAsync(version, Rollback, …).", w=420)
    s.save("r4_sd_publish.png")


def acquire():
    s = Sequence(1500, "Acquire published content in the game",
                 [("g", "GameBootstrap"), ("cs", "ContentService"), ("f", "BundleFetcher"),
                  ("api", "Web API /api/game", "ext"), ("bc", "BundleCache"), ("fb", "FallbackBundle Provider")])
    s.activate("g")
    s.note("g", "Start-up", w=110)
    s.msg("g", "cs", "Load([BundleCache, FallbackBundleProvider], out log)", activate=True)
    s.msg("cs", "bc", "TryLoad(out bundle, out error)")
    s.frag_start("opt", "no valid cached bundle", "cs", "fb")
    s.msg("cs", "fb", "TryLoad(out bundle, out error)")
    s.frag_end()
    s.deactivate("cs")
    s.ret("cs", "g", "bundle applied (source logged)")
    s.note("g", "Main menu: CheckMenuContent()", w=230)
    s.msg("g", "f", "new BundleFetcher(client, Content.Bundle.Checksum); FetchAsync()", activate=True)
    s.msg("f", "api", "GET /api/game/content/manifest  (X-Game-Key)")
    s.ret("api", "f", "manifest {versionId, checksum}")
    s.frag_start("alt", "manifest.checksum = cached checksum", "g", "api")
    s.ret("f", "g", "UpToDate")
    s.frag_else("new version")
    s.msg("f", "api", "GET /api/game/content/bundle")
    s.ret("api", "f", "bundle bytes, ETag")
    s.self_msg("f", "SHA-256(bytes) must equal manifest checksum and ETag")
    s.ret("f", "g", "Downloaded (or RefreshFailed)")
    s.frag_end()
    s.deactivate("f")
    s.frag_start("opt", "Downloaded", "g", "fb")
    s.msg("g", "f", "Accept(result, cache, out bundle, out error)", activate=True)
    s.msg("f", "fb", "TryParse(json, out bundle, out error, versionId, checksum)")
    s.msg("f", "bc", "Save(meta, bytes)")
    s.deactivate("f")
    s.msg("g", "cs", "Stage(bundle, \"backend\")")
    s.frag_end()
    s.note("g", "Next scene load: ContentService.ApplyStaged()", w=320)
    s.deactivate("g")
    s.save("r4_sd_acquire.png")


def coordinate():
    s = Sequence(1500, "Coordinate an enemy squad with fallback",
                 [("e", "EnemyBrain (squad member)"), ("sc", "SquadCoordinator"), ("ci", "CoordinationInstance"),
                  ("rc", "RemoteSolverClient"), ("py", "Solver sidecar 127.0.0.1:8001", "ext"),
                  ("gr", "GreedySolver"), ("rec", "Coordination Recorder")])
    s.activate("e")
    s.msg("e", "sc", "PlayerContactEvent (via EventBus)", kind="async", activate=True)
    s.self_msg("sc", "Update: BuildGroups, NeedsReplan(group)")
    s.self_msg("sc", "Begin(group, state, graph, trigger, now)")
    s.msg("sc", "ci", "Build(graph, lastKnown, positions, task, weights, …)", activate=True)
    s.deactivate("ci")
    s.ret("ci", "sc", "instance (QUBO request)")
    s.msg("sc", "rc", "SolveAsync(request, ct)", activate=True)
    s.frag_start("alt", "sidecar reachable", "rc", "py")
    s.msg("rc", "py", "POST /solve (timeout = budget + 40 ms)")
    s.ret("py", "rc", "CoordinationPlan")
    s.frag_else("timeout, HTTP error, empty plan or offline")
    s.msg("rc", "gr", "Solve(request)")
    s.ret("gr", "rc", "plan with FallbackReason")
    s.self_msg("rc", "offline: MarkOffline(seconds) starts the back-off")
    s.frag_end()
    s.deactivate("rc")
    s.ret("rc", "sc", "plan")
    s.self_msg("sc", "Finish(key, state, graph, now)")
    s.frag_start("opt", "plan missing or not feasible", "sc", "gr")
    s.msg("sc", "gr", "new GreedySolver(budget).Solve(request)")
    s.ret("gr", "sc", "plan, FallbackReason = infeasible plan")
    s.frag_end()
    s.frag_start("alt", "a member fell or the player moved more than StaleDistance", "e", "rec")
    s.self_msg("sc", "Discard: PlanDiscardedEvent, ForceReplan = true")
    s.frag_else("plan still valid")
    s.frag_start("loop", "each member i", "e", "ci")
    s.msg("sc", "e", "ShareContact(player, seenAt, now)")
    s.msg("sc", "e", "Assign(position, node, role)")
    s.frag_end()
    s.self_msg("sc", "PlanAppliedEvent (latency, score, fallback reason)")
    s.msg("sc", "rec", "Record(scene, group, trigger, inst, plan, time)")
    s.frag_end()
    s.deactivate("sc")
    s.deactivate("e")
    s.save("r4_sd_coordinate.png")


def save():
    s = Sequence(1300, "Save to a slot (Map 1)",
                 [("p", "Player", "actor"), ("ui", "Save menu"), ("ss", "Map01SaveSystem"),
                  ("fs", "ForestSaveSlots"), ("fsys", "File system", "db")])
    s.activate("p")
    s.msg("p", "ui", "Choose slot 2, Save", activate=True)
    s.msg("ui", "ss", "SaveSlot(2, out error)", activate=True)
    s.frag_start("alt", "cinematic, failed mission, busy action or ManualSaveBlockReason() != null", "ui", "ss")
    s.ret("ss", "ui", "false, error text")
    s.ret("ui", "p", "message with the reason (MSG17); no file written")
    s.frag_else("save allowed")
    s.self_msg("ss", "Capture(): CheckpointData; CaptureThumbnail()")
    s.msg("ss", "fs", "Write(2, Entry{sceneName, savedAt UTC, playSeconds, location, checkpoint})", activate=True)
    s.msg("fs", "fsys", "write temporary file")
    s.msg("fs", "fsys", "File.Replace(temp, slot) or File.Move(temp, slot)")
    s.deactivate("fs")
    s.frag_start("alt", "writing fails (exception)", "ui", "fsys")
    s.ret("ss", "ui", "false (MSG18); earlier slot file unchanged")
    s.frag_else("written")
    s.ret("ss", "ui", "true")
    s.ret("ui", "p", "slot shows scene, location, time, duration (MSG14)")
    s.frag_end()
    s.frag_end()
    s.deactivate("ss")
    s.deactivate("ui")
    s.save("r4_sd_save.png")


def telemetry():
    s = Sequence(1500, "Register, store and upload a play session",
                 [("ts", "TelemetryService"), ("tp", "TelemetryPipeline"), ("dq", "DiskQueue"),
                  ("tu", "TelemetryUploader"), ("gc", "GameController"), ("gs", "GameSession Service"),
                  ("db", "PostgreSQL", "db")])
    s.activate("ts")
    s.note("ts", "Map loaded: session registered (POST /api/game/sessions, solver assigned by SolverAssignment.ForHuman)",
           w=560)
    s.self_msg("ts", "map ends: End(upload = true); SessionUploadMapper.ToUpload(…)")
    s.msg("ts", "tp", "Store(session, config, uploadJson)", activate=True)
    s.msg("tp", "dq", "Enqueue(sessionId, json)")
    s.deactivate("tp")
    s.msg("ts", "tp", "TryFlush(config)", activate=True)
    s.frag_start("loop", "each pending file", "tp", "db")
    s.msg("tp", "tu", "FlushAsync(queue) / SendAsync(sessionId, json)", activate=True)
    s.msg("tu", "gc", "PUT /api/game/sessions/{id}  (X-Game-Key, at most 2 MiB)", activate=True)
    s.msg("gc", "gs", "UploadAsync(sessionId, upload)", activate=True)
    s.self_msg("gs", "GameSessionValidator.ValidateUpload")
    s.msg("gs", "db", "BEGIN; UpsertPlayerAsync; InsertIfMissingAsync; LockAsync(session)")
    s.msg("gs", "db", "INSERT events whose client_event_id is new; INSERT new coordination results; COMMIT")
    s.deactivate("gs")
    s.ret("gs", "gc", "accepted / rejected counts")
    s.deactivate("gc")
    s.ret("gc", "tu", "HTTP status")
    s.self_msg("tu", "Classify(status): Sent, Rejected or RetryLater")
    s.deactivate("tu")
    s.frag_start("alt", "Sent", "tp", "tu")
    s.msg("tp", "dq", "Complete(path)")
    s.frag_else("Rejected")
    s.msg("tp", "dq", "Reject(path)")
    s.frag_else("RetryLater")
    s.self_msg("tp", "stop; next attempt after RetryPolicy.DelaySeconds(failures) = min(300, 5·2^(n-1)) s")
    s.frag_end()
    s.frag_end()
    s.deactivate("tp")
    s.deactivate("ts")
    s.save("r4_sd_telemetry.png")


def login():
    s = Sequence(1500, "Sign in and refresh a web session",
                 [("u", "Web user", "actor"), ("w", "Web platform (axiosClient)"), ("c", "AuthController"),
                  ("a", "AuthService"), ("t", "TokenService"), ("r", "Repositories (users, refresh_tokens)", "db")])
    s.activate("u")
    s.msg("u", "w", "username or e-mail, password", activate=True)
    s.msg("w", "c", "POST /api/auth/login", activate=True)
    s.msg("c", "a", "LoginAsync(request)", activate=True)
    s.msg("a", "r", "GetByUsernameOrEmailAsync(identifier)")
    s.frag_start("alt", "unknown user or wrong password", "c", "r")
    s.ret("a", "c", "InvalidCredentials (same message for both)")
    s.frag_else("account deactivated")
    s.ret("a", "c", "AccountDeactivated")
    s.frag_else("valid")
    s.self_msg("a", "IssueTokensAsync(user)")
    s.msg("a", "t", "CreateRefreshToken(); CreateAccessToken(user, sessionId)")
    s.msg("a", "r", "AddAsync(refresh token hash); SaveChangesAsync (also LastLoginAt)")
    s.ret("a", "c", "access token, refresh token, user")
    s.frag_end()
    s.deactivate("a")
    s.ret("c", "w", "200 or 401 / 403")
    s.deactivate("c")
    s.ret("w", "u", "role home page")
    s.space(10)
    s.note("w", "Refresh contract of the backend. The current web platform does not call it yet: on 401 "
                "axiosClient clears the stored session and the user signs in again.", w=520)
    s.msg("w", "c", "POST /api/auth/refresh {refreshToken}", activate=True)
    s.msg("c", "a", "RefreshAsync(token)", activate=True)
    s.msg("a", "r", "GetByHashWithUserAsync(HashRefreshToken(token))")
    s.frag_start("alt", "token already revoked (replayed)", "c", "r")
    s.msg("a", "r", "RevokeAllForUserAsync(userId)")
    s.ret("a", "c", "Unauthorized")
    s.frag_else("expired or user inactive")
    s.ret("a", "c", "Unauthorized")
    s.frag_else("valid")
    s.self_msg("a", "RevokedAt = now (rotation); IssueTokensAsync(user)")
    s.ret("a", "c", "new token pair")
    s.frag_end()
    s.deactivate("a")
    s.ret("c", "w", "200 new pair or 401")
    s.deactivate("c")
    s.deactivate("w")
    s.save("r4_sd_login.png")


def ai_compare():
    s = Sequence(1300, "Compare AI methods",
                 [("u", "Analyst", "actor"), ("w", "AnalyticsPage"), ("c", "AnalyticsController"),
                  ("a", "AnalyticsService"), ("r", "AnalyticsRepository"), ("db", "PostgreSQL", "db")])
    s.activate("u")
    s.msg("u", "w", "choose content version, source, date range, group by", activate=True)
    s.msg("w", "c", "GET /api/analytics/ai/comparison?…", activate=True)
    s.msg("c", "a", "GetAiComparisonAsync(query)", activate=True)
    s.self_msg("a", "ToFilter(query, sourceRequired: true); parse GroupBy")
    s.msg("a", "r", "GetEncounterMetricsAsync(filter, groupBy)", activate=True)
    s.msg("r", "db", "aggregate game_sessions, telemetry_events")
    s.deactivate("r")
    s.ret("r", "a", "encounters, captures, escapes per group")
    s.msg("a", "r", "GetReplanMetricsAsync(filter, groupBy)", activate=True)
    s.msg("r", "db", "aggregate coordination_results")
    s.deactivate("r")
    s.ret("r", "a", "re-plans, coordination score, latency p50/p95")
    s.self_msg("a", "full outer merge on (content version, group)")
    s.deactivate("a")
    s.ret("a", "c", "AiComparisonRowDto list")
    s.deactivate("c")
    s.ret("c", "w", "200 OK")
    s.ret("w", "u", "comparison table and charts")
    s.deactivate("w")
    s.save("r4_sd_ai_compare.png")


if __name__ == "__main__":
    for f in (submit, publish, acquire, coordinate, save, telemetry, login, ai_compare):
        f()
    print("ok")
