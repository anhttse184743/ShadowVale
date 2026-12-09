"""Nguồn class diagram mục 3 của Report 4.

Chạy:  python Docs/SRS/diagrams/r4_classes.py
Kết quả: r4_cls_publication.png, r4_cls_accounts.png, r4_cls_game_api.png, r4_cls_analytics.png,
         r4_cls_coordination.png, r4_cls_content_telemetry.png, r4_cls_save.png.
Tên lớp, interface, thuộc tính phụ thuộc và phương thức lấy từ mã nguồn ngày 06/12/2026; tham số dài viết gọn
thành (…). Chỉ vẽ lớp tham gia luồng chính, không vẽ DTO.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from design_kit import Diagram, conn, FILL_EXT, F_NAME  # noqa: E402

E = "(…)"


def ops(*names, ret=None):
    return [f"+{n}{E}" + (f": {ret}" if ret else "") for n in names]


def publication():
    d = Diagram(1560, 860, "class", "Content publication (web backend)")
    ctrl = d.class_box(40, 60, "ContentVersionsController", ["-service: IContentVersionService"],
                       ops("Search", "GetById", "Create", "Update", "Compare", "Validate", "Submit", "Delete",
                           "Approve", "Reject", "Publish", "Rollback", "GetBundle", "Publications"))
    isvc = d.class_box(390, 60, "IContentVersionService", [],
                       ops("CreateAsync", "UpdateAsync", "ValidateAsync", "SubmitAsync", "ApproveAsync",
                           "RejectAsync", "PublishAsync", "RollbackAsync", "CompareAsync", "GetBundleAsync",
                           "SearchPublicationsAsync", "DeleteAsync"), stereo="interface")
    svc = d.class_box(390, 430, "ContentVersionService",
                      ["-versions: IContentVersionRepository", "-validator: IContentBundleValidator",
                       "-time: TimeProvider"],
                      ops("SubmitAsync", "ApproveAsync", "PublishAsync", "RollbackAsync") +
                      ["-FindEditableAsync(…)", "-FindInStatusAsync(…)", "-CheckReviewBundleAsync(…)",
                       "-SaveAsync(…)"])
    ival = d.class_box(800, 60, "IContentBundleValidator", [], ["+Validate(bundle: JsonObject)"], stereo="interface")
    val = d.class_box(800, 220, "ContentBundleValidator", [], ["+Validate(bundle: JsonObject)"])
    bld = d.class_box(800, 470, "ContentBundleBuilder", [],
                      ["+ContentRows(v: ContentVersion)", "+Build(v: ContentVersion): JsonObject"], stereo="static")
    irepo = d.class_box(1130, 60, "IContentVersionRepository", [],
                        ops("SearchAsync", "GetSnapshotAsync", "PublishAsync", "RollbackAsync",
                            "SearchPublicationsAsync"), stereo="interface")
    repo = d.class_box(1130, 300, "ContentVersionRepository", ["-context: ShadowValeDbContext"],
                       ops("GetSnapshotAsync", "PublishAsync", "RollbackAsync") + ["-GoLiveAsync(…)"])
    cv = d.class_box(800, 670, "ContentVersion",
                     ["+VersionNo: int", "+Status: ContentStatus", "+Revision: int (concurrency)",
                      "+Bundle: string?", "+BundleChecksum: string?", "+ParentVersionId: Guid?"], [])
    hist = d.class_box(1180, 670, "ContentPublicationHistory",
                       ["+Action: PublishAction", "+PreviousVersionId: Guid?", "+ActorId: Guid?", "+Reason: string"],
                       [])
    st = d.class_box(40, 670, "ContentStatus", ["Draft", "InReview", "Rejected", "Approved", "Published",
                                                 "Archived"], [], stereo="enumeration")
    conn(d, ctrl, isvc, "dep", fa=0.2)
    conn(d, svc, isvc, "real")
    d.link([(svc.x + svc.w, svc.y + 20), (760, svc.y + 20), (760, ival.cy), (ival.x, ival.cy)], dash=(8, 5), end="open")
    conn(d, val, ival, "real")
    conn(d, svc, bld, "dep", fa=0.5)
    d.link([(svc.x + svc.w, svc.y + svc.h - 30), (1090, svc.y + svc.h - 30), (1090, irepo.cy), (irepo.x, irepo.cy)],
           dash=(8, 5), end="open")
    conn(d, repo, irepo, "real")
    d.link([(repo.x + 25, repo.y + repo.h), (repo.x + 25, 645), (cv.cx, 645), (cv.cx, cv.y)], dash=(8, 5), end="open")
    conn(d, repo, hist, "dep", fa=0.7)
    conn(d, cv, hist, "assoc", fa=0.4, start_label="1", end_label="0..*")
    conn(d, cv, st, "assoc", fa=0.3)
    d.save("r4_cls_publication.png")


def accounts():
    d = Diagram(1500, 640, "class", "Web accounts and sessions")
    ac = d.class_box(40, 60, "AuthController", ["-auth: IAuthService"],
                     ops("Login", "Refresh", "Logout", "Me", "ChangePassword"))
    uc = d.class_box(40, 330, "UsersController", ["-users: IUserService"],
                     ops("GetUsers", "GetById", "Create", "Update", "ResetPassword"))
    ias = d.class_box(360, 60, "IAuthService", [],
                      ops("LoginAsync", "RefreshAsync", "LogoutAsync", "GetCurrentUserAsync", "ChangePasswordAsync",
                          "IsSessionActiveAsync"), stereo="interface")
    asv = d.class_box(720, 60, "AuthService",
                      ["-users: IUserRepository", "-refreshTokens: IRefreshTokenRepository",
                       "-passwordHasher: IPasswordHasher<User>", "-tokenService: ITokenService"],
                      ops("LoginAsync", "RefreshAsync", "LogoutAsync") + ["-IssueTokensAsync(user, ct)"])
    its = d.class_box(1130, 60, "ITokenService", [],
                      ["+CreateAccessToken(user, sessionId)", "+CreateRefreshToken()", "+HashRefreshToken(token)"],
                      stereo="interface")
    ius = d.class_box(360, 330, "IUserService", [],
                      ops("GetUsersAsync", "GetByIdAsync", "CreateAsync", "UpdateAsync", "ResetPasswordAsync",
                          "IsAccessAllowedAsync"), stereo="interface")
    iur = d.class_box(720, 400, "IUserRepository", [],
                      ops("GetByUsernameOrEmailAsync", "UsernameExistsAsync", "EmailExistsAsync", "SearchAsync"),
                      stereo="interface")
    irt = d.class_box(1130, 300, "IRefreshTokenRepository", [],
                      ops("GetByHashWithUserAsync", "IsSessionActiveAsync") + ["+RevokeAllForUserAsync(…)"],
                      stereo="interface")
    usr = d.class_box(1130, 470, "User", ["+Username, Email: string", "+PasswordHash: string", "+Role",
                                          "+IsActive: bool"], [])
    conn(d, ac, ias, "dep", fa=0.3)
    conn(d, uc, ius, "dep", fa=0.3)
    conn(d, asv, ias, "real", fa=0.3)
    conn(d, asv, its, "dep", fa=0.3)
    conn(d, asv, irt, "dep", via="h", fa=0.85, fb=0.3)
    conn(d, asv, iur, "dep", fa=0.5)
    conn(d, ius, iur, "dep", fa=0.5)
    conn(d, irt, usr, "dep", fa=0.5)
    d.note(360, 560, 700, "UserService (not drawn) realizes IUserService and uses IUserRepository and "
                          "IPasswordHasher<User>. TokenService (not drawn) realizes ITokenService.")
    d.save("r4_cls_accounts.png")


def game_api():
    d = Diagram(1500, 700, "class", "Game integration API (web backend)")
    gc = d.class_box(40, 60, "GameController", ["-gameContent: IGameContentService",
                                                "-gameSessions: IGameSessionService"],
                     ops("GetManifest", "GetBundle", "GetVersionBundle", "StartSession", "UploadSession"))
    igc = d.class_box(470, 60, "IGameContentService", [],
                      ops("GetManifestAsync", "GetPublishedBundleAsync", "GetVersionBundleAsync"), stereo="interface")
    igs = d.class_box(470, 280, "IGameSessionService", [], ops("StartAsync", "UploadAsync"), stereo="interface")
    gss = d.class_box(470, 420, "GameSessionService",
                      ["-sessions: IGameSessionRepository", "-solverConfigurations: ISolverConfigurationRepository",
                       "-content: IGameContentRepository"], ops("StartAsync", "UploadAsync"))
    val = d.class_box(40, 330, "GameSessionValidator", [], ops("ValidateStart", "ValidateUpload"), stereo="static")
    asg = d.class_box(40, 470, "SolverAssignment", [], ops("ForHuman", "ForReplay", "ForResult"), stereo="static")
    igr = d.class_box(1000, 60, "IGameContentRepository", [],
                      ops("GetPublishedManifestAsync", "GetPublishedBundleAsync", "GetEverPublishedBundleAsync",
                          "VersionExistsAsync"), stereo="interface")
    isr = d.class_box(1000, 380, "IGameSessionRepository", [],
                      ops("UpsertPlayerAsync", "LockAsync", "GetEventIdsAsync", "GetExistingResultIdsAsync") +
                      ["+InsertIfMissingAsync(…)", "+InTransactionAsync(…)"], stereo="interface")
    icr = d.class_box(1000, 570, "ISolverConfigurationRepository", [],
                      ops("GetActiveAsync", "GetByCodeAsync", "SearchAsync"), stereo="interface")
    conn(d, gc, igc, "dep", fa=0.3)
    conn(d, gc, igs, "dep", via="h", fa=0.85, fb=0.2)
    conn(d, gss, igs, "real")
    d.link(
        [(gss.x, gss.y + 40), (val.x + val.w + 30, gss.y + 40), (val.x + val.w + 30, val.cy), (val.x + val.w, val.cy)],
        dash=(8, 5), end="open")
    d.link([(gss.x, gss.y + gss.h - 20), (asg.x + asg.w, gss.y + gss.h - 20)] if abs(
        (gss.y + gss.h - 20) - asg.cy) < asg.h / 2 else [(gss.x, gss.y + gss.h - 20), (asg.x + asg.w + 15,
                                                         gss.y + gss.h - 20), (asg.x + asg.w + 15, asg.cy),
                                                        (asg.x + asg.w, asg.cy)], dash=(8, 5), end="open")
    conn(d, gss, isr, "dep", fa=0.5)
    d.link([(gss.x + gss.w * 0.8, gss.y + gss.h), (gss.x + gss.w * 0.8, icr.cy), (icr.x, icr.cy)], dash=(8, 5),
           end="open")
    d.link([(igc.x + igc.w, igc.y + 40), (igr.x, igc.y + 40)], dash=(8, 5), end="open",
           label="GameContentService", at=((igc.x + igc.w + igr.x) / 2, igc.y + 26))
    d.save("r4_cls_game_api.png")


def analytics():
    d = Diagram(1500, 560, "class", "Analytics and solver configuration (web backend)")
    anc = d.class_box(40, 60, "AnalyticsController", ["-analytics: IAnalyticsService"],
                      ops("Overview", "Heatmap", "Funnel", "Weapons", "Playstyle", "CompareVersions", "AiComparison",
                          "Scalability", "Export"))
    ian = d.class_box(390, 60, "IAnalyticsService", [],
                      ops("GetOverviewAsync", "GetHeatmapAsync", "GetFunnelAsync", "GetWeaponsAsync",
                          "GetPlaystyleAsync", "CompareVersionsAsync", "GetAiComparisonAsync", "GetScalabilityAsync",
                          "PrepareExportAsync"), stereo="interface")
    iar = d.class_box(790, 60, "IAnalyticsRepository", [],
                      ops("GetOverviewAsync", "GetHeatmapAsync", "GetEncounterMetricsAsync", "GetReplanMetricsAsync",
                          "GetScalabilityAsync", "GetWeaponsAsync", "GetPlaystyleAsync"), stereo="interface")
    csv = d.class_box(1180, 60, "CsvWriter", [], ["+(writes export rows)"])
    scc = d.class_box(40, 380, "SolverConfigurationsController", ["-service: ISolverConfigurationService"],
                      ops("GetAll", "GetById", "Create", "Update", "Clone", "SetActive", "Delete"))
    isc = d.class_box(470, 380, "ISolverConfigurationService", [],
                      ops("GetAllAsync", "CreateAsync", "UpdateAsync", "CloneAsync", "SetActiveAsync", "DeleteAsync"),
                      stereo="interface")
    spv = d.class_box(880, 380, "SolverParamsValidator", [], ["+(checks params per algorithm)"], stereo="static")
    icr = d.class_box(1180, 380, "ISolverConfigurationRepository", [],
                      ops("SearchAsync", "GetUsageAsync", "CodeExistsAsync"), stereo="interface")
    conn(d, anc, ian, "dep", fa=0.3)
    conn(d, ian, iar, "dep", fa=0.3, label="AnalyticsService")
    d.link([(ian.x + ian.w, ian.y + ian.h - 30), (csv.cx, ian.y + ian.h - 30), (csv.cx, csv.y + csv.h)],
           dash=(8, 5), end="open")
    conn(d, scc, isc, "dep", fa=0.3)
    conn(d, isc, spv, "dep", fa=0.3, label="SolverConfigurationService")
    d.link([(isc.x + isc.w, isc.y + isc.h - 25), (icr.cx, isc.y + isc.h - 25), (icr.cx, icr.y + icr.h)] if
           isc.y + isc.h - 25 > icr.y + icr.h else [(isc.x + isc.w, isc.y + isc.h - 25), (icr.x, isc.y + isc.h - 25)],
           dash=(8, 5), end="open")
    d.note(390, 300, 700, "A label on an arrow names the class that realizes the interface on the left and owns that "
                          "dependency.")
    d.save("r4_cls_analytics.png")


def coordination():
    d = Diagram(1560, 820, "class", "Squad coordination (game client)")
    sc = d.class_box(40, 60, "SquadCoordinator", ["-_solver: ISquadSolver", "-_recorder: CoordinationRecorder",
                                                  "«MonoBehaviour»"],
                     ["+Attach(owner, settings): SquadCoordinator", "+SetVariant(variantId)",
                      "+UseSolver(solver: ISquadSolver)", "+RequestReplan(squadId)", "-OnContact(e: PlayerContactEvent)",
                      "-Begin(group, state, graph, trigger, now)", "-Finish(key, state, graph, now)"])
    ci = d.class_box(40, 420, "CoordinationInstance", [],
                     ["+Build(graph, playerPosition, agentPositions, …)", "+RoleOf(local): string",
                      "+CoordinationScore(targets): double", "+FlankAngle(local, targets): float"])
    qb = d.class_box(40, 640, "QuboBuilder", [],
                     ["+Lambda(f, w): double", "+Build(f, w, out offset, out lambda): double[]"], stereo="static")
    iss = d.class_box(620, 60, "ISquadSolver", ["+VariantId: string", "+LatencyBudgetMs: int"],
                      ["+SolveAsync(request: QuboRequest, ct): Task<CoordinationPlan>"], stereo="interface")
    gr = d.class_box(500, 300, "GreedySolver", [],
                     ["+GreedySolver(latencyBudgetMs = 120)", "+SolveAsync(request, ct)", "+Solve(req): CoordinationPlan"])
    rc = d.class_box(900, 300, "RemoteSolverClient", ["NetworkMarginMs = 40"],
                     ["+RemoteSolverClient(variantId, latencyBudgetMs, baseUrl)", "+SolveAsync(request, ct)",
                      "+WarmUpAsync(baseUrl, ct)", "+MarkOffline(seconds)", "+ResetBackoff()"])
    sf = d.class_box(1130, 90, "SolverFactory", [],
                     ["+Create(variantId, budgetMs, out fallbackReason)"], stereo="static")
    eb = d.class_box(500, 560, "EnemyBrain", [],
                     ["+Tick(sense, now, deltaTime)", "+ShareContact(playerPosition, seenAt, now)",
                      "+Assign(position, node, role)"])
    rec = d.class_box(900, 560, "CoordinationRecorder", [],
                      ["+CoordinationRecorder(session)", "+Record(scene, group, trigger, inst, plan, time)"])
    py = d.rect(1280, 300, 250, 90, fill=FILL_EXT)
    d.c.text_block(py.cx, py.cy, ["«external» Solver sidecar", "POST /solve 127.0.0.1:8001"],
                   F_NAME)
    conn(d, sc, iss, "assoc", fa=0.2, label="solver 1")
    conn(d, gr, iss, "real", fa=0.5)
    conn(d, rc, iss, "real", fa=0.5)
    conn(d, sc, ci, "dep", fa=0.5)
    conn(d, ci, qb, "dep", fa=0.5)
    conn(d, sf, iss, "dep", fa=0.5)
    d.link([(sc.x + sc.w, sc.y + sc.h - 30), (455, sc.y + sc.h - 30), (455, eb.cy), (eb.x, eb.cy)], dash=(8, 5),
           end="open", label="assigns members", at=(455, eb.cy - 60), maxw=80)
    d.link([(sc.x + sc.w, sc.y + sc.h - 12), (472, sc.y + sc.h - 12), (472, 720), (rec.cx, 720),
            (rec.cx, rec.y + rec.h)], end="open", label="recorder 1", at=(800, 720))
    conn(d, rc, py, "dep", fa=0.5, label="HTTP")
    d.link([(rc.x, gr.cy + 10), (gr.x + gr.w, gr.cy + 10)], dash=(8, 5), end="open",
           label="fallback", at=((rc.x + gr.x + gr.w) / 2, gr.cy - 4))
    d.save("r4_cls_coordination.png")


def content_telemetry():
    d = Diagram(1560, 860, "class", "Content acquisition and telemetry (game client)")
    gb = d.class_box(40, 60, "GameBootstrap", ["-_cache: BundleCache", "-_client: BackendClient"],
                     ["+CheckMenuContent()"])
    cs = d.class_box(40, 260, "ContentService", [],
                     ["+Load(sources, out log): bool", "+Stage(bundle, sourceName)", "+ApplyStaged(): bool",
                      "+Apply(bundle, sourceName)", "+GetItem(id) / GetWeapon(id) / GetEnemy(id)",
                      "+TryGetPublished(out bundle): bool"])
    ibs = d.class_box(560, 60, "IBundleSource", ["+SourceName: string"], ["+TryLoad(out bundle, out error): bool"],
                      stereo="interface")
    bc = d.class_box(480, 260, "BundleCache", [],
                     ["+TryLoad(out bundle, out error): bool", "+Save(meta, bytes)", "+Sha256(bytes): string"])
    fb = d.class_box(860, 260, "FallbackBundleProvider", [],
                     ["+TryLoad(out bundle, out error): bool", "+TryParse(json, out bundle, out error, …): bool"])
    bf = d.class_box(1000, 60, "BundleFetcher", ["-_client: BackendClient", "-_cachedChecksum: string"],
                     ["+FetchAsync(ct): Task<Result>", "+Accept(result, cache, out bundle, out error): bool"])
    sv = d.class_box(860, 430, "SchemaValidator", [], ["+Validate(b: ContentBundle): List<string>"],
                     stereo="static")
    ts = d.class_box(40, 560, "TelemetryService", ["«MonoBehaviour»"],
                     ["+Attach(host, mapId, config): TelemetryService", "+End(upload = true): TelemetrySessionDto"])
    tp = d.class_box(480, 560, "TelemetryPipeline", [],
                     ["+Store(session, config, uploadJson): string", "+TryFlush(config, force): Task<FlushResult>"],
                     stereo="static")
    dq = d.class_box(480, 720, "DiskQueue", [],
                     ["+Enqueue(sessionId, json): string", "+Pending(): IReadOnlyList<string>", "+Complete(path)",
                      "+Reject(path)"])
    tu = d.class_box(960, 560, "TelemetryUploader", [],
                     ["+SendAsync(sessionId, json, ct): Task<UploadOutcome>", "+FlushAsync(queue, ct): Task<FlushResult>",
                      "+Classify(status): UploadOutcome"])
    rp = d.class_box(1250, 740, "RetryPolicy", ["BaseSeconds = 5", "MaxSeconds = 300"],
                     ["+DelaySeconds(failures): double"], stereo="static")
    sm = d.class_box(40, 740, "SessionUploadMapper", [], ["+ToUpload(…)"], stereo="static")
    conn(d, gb, cs, "dep", fa=0.3)
    d.link(
        [(gb.x + gb.w, gb.y + 30), (ibs.x - 20, gb.y + 30), (ibs.x - 20, 40), (bf.cx, 40), (bf.cx, bf.y)],
        dash=(8, 5), end="open", label="creates", at=(800, 40))
    d.link([(cs.x + cs.w * 0.85, cs.y), (cs.x + cs.w * 0.85, ibs.cy + 12), (ibs.x, ibs.cy + 12)], dash=(8, 5),
           end="open")
    conn(d, bc, ibs, "real")
    conn(d, fb, ibs, "real", via="v", fa=0.3, fb=0.7)
    d.link([(bf.x + 30, bf.y + bf.h), (bf.x + 30, 228), (bc.cx, 228), (bc.cx, bc.y)], dash=(8, 5), end="open",
           label="Accept() saves", at=(bf.x - 40, 228))
    conn(d, fb, sv, "dep", fa=0.5)
    conn(d, ts, tp, "dep", fa=0.3)
    conn(d, ts, sm, "dep", fa=0.5)
    conn(d, tp, dq, "dep", fa=0.5)
    conn(d, tp, tu, "dep", fa=0.3)
    conn(d, tu, dq, "dep", via="v", fa=0.3, fb=0.5)
    d.link(
        [(tp.x + tp.w * 0.9, tp.y + tp.h), (tp.x + tp.w * 0.9, rp.cy), (rp.x, rp.cy)], dash=(8, 5), end="open")
    d.save("r4_cls_content_telemetry.png")


def save():
    d = Diagram(1400, 600, "class", "Campaign save (game client)")
    ss = d.class_box(40, 60, "Map01SaveSystem", ["«MonoBehaviour»", "-mission, quest, inventory"],
                     ["+SaveSlot(slot, out error, automatic = false): bool", "+Load()", "-Capture(includeRetry): CheckpointData",
                      "-ManualSaveBlockReason(): string", "+MarkOperationCheckpoint()", "+RestartOperation(): bool"])
    fs = d.class_box(620, 60, "ForestSaveSlots", [],
                     ["+Write(slot, entry: Entry)", "+Read(slot): Entry", "+Parse(json): Entry", "+Exists(slot): bool",
                      "+Delete(slot)", "+Latest(): int", "+PathFor(slot): string"], stereo="static")
    en = d.class_box(1020, 60, "ForestSaveSlots.Entry", ["+sceneName: string", "+savedAt: string (UTC, ISO 8601)",
                                                         "+playSeconds: float", "+location: string",
                                                         "+checkpoint: string (JSON)", "+thumbnail: string"], [])
    cd = d.class_box(40, 360, "CheckpointData", ["+story", "+stage: int", "+stones: int", "+hp, stamina", "…"], [])
    m2 = d.class_box(620, 330, "Map02Mission", ["«MonoBehaviour»"],
                     ["+SaveSlot(slot, out error): bool", "+SaveBlockReason(): string", "+CanSave(): bool"])
    cdir = d.class_box(620, 470, "Map02ChapterDirector", ["«MonoBehaviour»"],
                       ["+Capture(): Map02ChapterState", "+Restore(state: Map02ChapterState)"])
    conn(d, ss, fs, "dep", fa=0.3, label="writes")
    conn(d, fs, en, "dep", fa=0.3)
    conn(d, ss, cd, "dep", fa=0.3, label="captures")
    conn(d, m2, fs, "dep", fa=0.5, label="writes")
    conn(d, m2, cdir, "dep", fa=0.5, label="captures")
    d.note(1020, 360, 340, "ForestSaveSlots.Write writes a temporary file and then replaces the slot file, so a "
                           "failed write leaves the earlier save loadable (BR-33).")
    d.save("r4_cls_save.png")


if __name__ == "__main__":
    publication()
    accounts()
    game_api()
    analytics()
    coordination()
    content_telemetry()
    save()
    print("ok")
