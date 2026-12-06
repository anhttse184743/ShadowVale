"""Nội dung Report 5 – Software Test Documentation (tiếng Anh, như các report khác).

Test case FR sinh từ tiêu chí Given/When/Then của Report 3 (report3_build/fr_data.py); NFR và AI lấy từ
nfr_data.py và ns_ai_data.py. Kết quả ở mục 5 là số chạy thật ngày 06/12/2026 (testruns trong scratchpad,
xem README). Ô vàng [[...]] là số liệu chưa đo hoặc quyết định của nhóm.
"""

CHANGES = [
    ("A", "Section 1: scope of testing, test levels with owners, inputs, focus and acceptance criteria, constraints."),
    ("A", "Section 2: testing types, test level matrix and supporting tools with the versions in the project files."),
    ("A", "Section 3: test team from Report 2 Table 4.1, test environment and milestones from the Report 2 schedule."),
    ("A", "Section 4: test cases TC-<FR>-nn refined from the acceptance criteria of Report 3 Section 4.3, plus "
          "non-functional (TC-NFRnn-01) and AI (TC-AInn-01) test procedures. They replace the separate xls files of "
          "the template."),
    ("A", "Section 5: results of the automated test runs of 06/12/2026 (solver, web backend, web frontend, game "
          "client) and the status of the tests that were not run."),
]

# ---------------------------------------------------------------- 1. Scope
SCOPE_INTRO = (
    "The targets of test are the four parts of ShadowVale described in Report 4 Section 1.1: the Unity game client, "
    "the ASP.NET Core web API with its PostgreSQL database, the React web platform and the Python solver service. "
    "The test basis is Report 3: functional requirements and acceptance criteria (Section 4.3), non-screen functions "
    "(Section 4.5), AI requirements (Section 4.6), non-functional requirements (Section 7) and business rules "
    "(Section 5).")

IN_SCOPE = [
    "All 53 functional requirements FR-G01 to FR-I05. The 46 Must requirements are tested through every acceptance "
    "criterion; Should and Could requirements through one test case each.",
    "Non-functional requirements NFR-01 to NFR-08 and the items Report 3 moved to this report: release defect limits "
    "(RE-7), ingest throughput (PE-5), HTTPS and CORS (SE-3) and the browser and Windows matrix (CM-1).",
    "AI requirements AI-01 to AI-08 and the six solver failure situations of Report 3 Section 4.6.2.",
    "Role and credential checks of every web API route group (Report 4 Table 1.3) and the game key of /api/game.",
]

OUT_SCOPE = [
    "Visual quality of art, animation and audio. These are reviewed by the team and the supervisor, not by test "
    "cases.",
    "The QPU solver: it is planned but not implemented (Report 4 Table 1.7).",
    "Hosting providers, the Unity engine, PostgreSQL and third-party libraries, beyond the behaviour ShadowVale relies "
    "on.",
    "Platforms outside the declared matrix: game builds other than Windows 64-bit and browsers outside CM-1.",
]

# (level, in charge, inputs and time, focus, acceptance criteria)
LEVELS = [
    ("Unit", "Owner of each part (Section 3.1)",
     "Source code of the class under test; written with the code, run on every pull request.",
     "Business rules in services and validators, solver mathematics, game systems written as plain C#.",
     "All unit tests pass in the build; no test skipped without a recorded reason."),
    ("Integration", "TaiND (web), ThinhNC (game ↔ backend, game ↔ solver)",
     "Built API with a disposable PostgreSQL database; game assemblies with stubbed transport; from iteration 1.",
     "HTTP contracts and status codes, role and game-key checks, persistence, content bundle contract, solver "
     "timeout and fallback.",
     "All integration tests pass on CI (PostgreSQL 17 service) before a package is tagged."),
    ("System", "KhoaND (game), TaiND (web), AnhTT (AI)",
     "Windows build of the game, deployed web platform and API, test cases of Section 4; weeks 12–13.",
     "Functional test cases end to end, non-functional measurements, AI requirements, fault injection.",
     "Every Must test case executed and passed; release criteria of Section 2.1 met."),
    ("Acceptance", "AnhTT with the supervisor; at least 5 playtesters",
     "Release candidate, user guides (Report 6); end of each iteration and week 14.",
     "Workflows WF-01 to WF-05 by real users; usability (NFR-08); playability of Map 1 and Map 2.",
     "Supervisor accepts the demo of each package; playtest findings are logged and triaged."),
]

CONSTRAINTS = [
    "Performance measurements are valid only on the reference PC of Section 3.2; its hardware is still to be "
    "recorded.",
    "Integration tests empty every table of the database they use (TRUNCATE … CASCADE in ApiFixture). They must run "
    "only against a disposable database named by SHADOWVALE_TEST_DB, never against a shared or hosted one.",
    "The game client keeps working without the backend and the solver (NFR-05, AI-01). Therefore system tests of "
    "game features are run both online and offline where the requirement mentions content or coordination.",
    "Solver timings depend on CPU load. Latency tests are run with the Unity Editor and other heavy processes "
    "closed, using the Windows build.",
    "Test cases assume the content of the published version used in the run. The version code is recorded with "
    "each result.",
]

# ---------------------------------------------------------------- 2.1 Testing types
# (type, objective, technique, completion criteria)
TYPES = [
    ("Functional",
     "Show that each functional requirement behaves as its acceptance criteria state.",
     "Black-box test cases from the Given/When/Then criteria (Section 4); equivalence classes and boundary values for "
     "numeric fields; positive and negative paths.",
     "Every Must test case executed; 100% of Must test cases passed; Should and Could results recorded."),
    ("Unit",
     "Find defects in single classes close to where they are written.",
     "xUnit with NSubstitute and Shouldly (web backend), pytest (solver), Unity Test Framework EditMode (game), "
     "node:test (frontend logic). Dependencies are replaced by substitutes or in-memory fakes.",
     "All tests pass; line coverage ≥ 70% on these parts (Report 2 Section 2.2), measured with coverlet and the "
     "Unity code coverage package. [[Coverage not measured yet]]"),
    ("Integration and API",
     "Check that components work together through their real contracts.",
     "WebApplicationFactory hosting the real API against a disposable PostgreSQL database; game-side tests of "
     "BundleFetcher, TelemetryUploader and RemoteSolverClient with stubbed HTTP; contract test that parses the same "
     "bundle in Unity and in the backend.",
     "All integration tests pass on CI; every route group of Report 4 Table 1.3 has at least one test of its access "
     "rule."),
    ("User interface",
     "Check screens, navigation, messages and states of the web platform and the game menus.",
     "Manual test cases on the screens of Report 3 Section 3; state checks of FR-W07 (forbidden, not found, "
     "loading, empty, recoverable error); readability at 1280×720 for game panels.",
     "All UI test cases passed in every browser of the CM-1 matrix."),
    ("Performance",
     "Measure the timing targets NFR-01 to NFR-04 and the ingest throughput PE-5.",
     "Frame-time capture with the Unity Profiler on the Windows build; request-to-apply timestamps for every solve; "
     "load tests of the API with a seeded dataset of 10,000 sessions. [[Load-test tool to be chosen by the team]]",
     "Each measured value meets its threshold under the stated condition; raw measurements are kept with the "
     "report."),
    ("Reliability and fault injection",
     "Show that failures of the backend, the solver, the disk or the network do not stop play or lose data.",
     "Stop or delay the API and the solver; corrupt the cached and remote bundles; kill the process during a save; "
     "cut the network during upload (NFR-05, NFR-06, AI-06, Report 3 Section 4.6.2).",
     "100% of trials meet the requirement; every fallback is labelled with its reason."),
    ("Security",
     "Check authentication, authorisation and input handling.",
     "Role matrix tests per route group; token rotation and reuse detection; password hashing; game key separated "
     "from user JWT; rate limits (10 requests per window for auth, 120 for game, answer 429); upload limit 2 MiB "
     "(answer 413); CSV formula guard; HTTPS and CORS on the deployed platform (SE-3).",
     "No access outside the role matrix; all security test cases passed."),
    ("AI and solver evaluation",
     "Check correctness and reproducibility of the coordination model and compare the solvers.",
     "Automated checks of feasibility, QUBO energy against the objective and seed determinism; seeded benchmark "
     "suites; paired comparisons with Wilcoxon or Mann–Whitney tests and Holm correction (solver bench tools).",
     "AI-01 to AI-08 met; every benchmark report states solver, budget, fallback rate and seed."),
    ("Usability and acceptance",
     "Confirm that real users can complete the main workflows.",
     "Observed sessions for NFR-08; playtest of the campaign with at least 5 testers; supervisor demos.",
     "NFR-08 met; no open Critical or High finding from the playtest."),
    ("Regression",
     "Keep fixed defects fixed.",
     "All automated suites run on every pull request (GitHub Actions) and before each package; system test cases "
     "of the affected feature are rerun after each fix.",
     "Automated suites green on the tagged commit."),
]

RELEASE_CRITERIA = (
    "**Release criteria (RE-7).** A package is released only when: no critical crash, save corruption, invalid "
    "publication or silent loss of an acknowledged session is unresolved; at most five Major defects are open; every "
    "Must test case has passed; all automated suites pass on the tagged commit. Severity follows the defect register "
    "in GitHub Issues (Critical, Major, Minor, Trivial).")

# (type, unit, integration, system, acceptance)
LEVEL_MATRIX = [
    ("Functional", "", "X", "X", "X"),
    ("Unit", "X", "", "", ""),
    ("Integration and API", "", "X", "", ""),
    ("User interface", "", "", "X", "X"),
    ("Performance", "", "X", "X", ""),
    ("Reliability and fault injection", "X", "X", "X", ""),
    ("Security", "X", "X", "X", ""),
    ("AI and solver evaluation", "X", "X", "X", ""),
    ("Usability and acceptance", "", "", "", "X"),
    ("Regression", "X", "X", "X", ""),
]

# (purpose, tool, vendor/in-house, version)
TOOLS = [
    ("Unit tests, web backend", "xUnit", ".NET Foundation", "2.9.3"),
    ("Test doubles and assertions", "NSubstitute; Shouldly", "Open source", "6.2.0; 4.3.0"),
    ("API integration tests", "Microsoft.AspNetCore.Mvc.Testing (WebApplicationFactory)", "Microsoft", "10.0.12"),
    ("Code coverage, web backend", "coverlet.collector", "Open source", "6.0.4"),
    ("Unit tests, solver", "pytest", "Open source", "9.1.1"),
    ("Unit and integration tests, game", "Unity Test Framework (EditMode)", "Unity Technologies", "1.6.0"),
    ("Unit tests, web frontend", "node:test (built into Node.js)", "OpenJS Foundation", "Node.js 26.13.0"),
    ("API smoke test of the admin workflow", "admin_api_smoke.py", "In-house", "—"),
    ("Replay of recorded encounters", "Replay harness (Unity) and replay module of the solver", "In-house",
     "svl-solver 0.1.0"),
    ("Benchmark and statistics", "Solver bench tools (Wilcoxon, Mann–Whitney, Holm, bootstrap)", "In-house",
     "svl-solver 0.1.0"),
    ("Frame-time profiling", "Unity Profiler", "Unity Technologies", "6000.3.24f1"),
    ("API load test", "[[Tool to be chosen]]", "[[ ]]", "[[ ]]"),
    ("Continuous integration", "GitHub Actions", "GitHub", "ubuntu-latest runner"),
    ("Defect tracking", "GitHub Issues and Projects", "GitHub", "—"),
]

# ---------------------------------------------------------------- 3. Test plan
# (worker, role, responsibilities)
HR = [
    ("AnhTT / SE184743", "Team leader; test reviewer",
     "Reviews the test plan and test cases (R in Report 2 Table 4.1); owns AI and coordination tests (AI-01, AI-02, "
     "AI-06, AI-07); organises the playtest and the acceptance demos with the supervisor."),
    ("KhoaND / SE184762", "Tester, game client",
     "Writes and runs the test cases of the game client (FR-G, FR-A01, FR-A07, FR-A06); Unity EditMode tests of "
     "gameplay; NFR-01 and NFR-03 measurements; leads the playtest sessions."),
    ("TaiND / SE161571", "Tester, web platform and backend",
     "Writes and runs the test cases of FR-C and FR-W; xUnit and integration tests; UI tests in the browser matrix; "
     "NFR-04, NFR-07, PE-5 and SE-3; keeps the CI pipeline green."),
    ("ThinhNC / DE160090", "Tester, integration and research",
     "Test cases of FR-I and FR-A02 to FR-A05; pytest suites of the solver; AI-03 to AI-05 and AI-08 benchmark "
     "runs; fault injection for NFR-05, NFR-06 and the solver failure situations."),
    ("Mr. Lại Đức Hùng", "Supervisor",
     "Accepts the package demos and the final test report."),
]

# (purpose, tool, provider, version)
ENV = [
    ("Operating system of the test PC", "Windows 11 Pro", "Microsoft", "10.0.26300"),
    ("Reference PC for performance", "[[CPU, GPU, RAM, storage]]", "—", "—"),
    ("Game engine and EditMode tests", "Unity Editor", "Unity Technologies", "6000.3.24f1"),
    ("Web backend build and tests", ".NET SDK", "Microsoft", "10.0.401"),
    ("Database for local runs", "PostgreSQL", "PostgreSQL Global Development Group", "18"),
    ("Database for CI integration tests", "PostgreSQL (service container)", "PostgreSQL Global Development Group",
     "17"),
    ("Solver service", "Python with FastAPI and NumPy", "Python Software Foundation; open source",
     "3.11.9; 0.161.0; 2.4.6"),
    ("Web frontend build and tests", "Node.js; React; Vite; TypeScript", "OpenJS Foundation; open source",
     "26.13.0; 19.2; 8.2; 6.0"),
    ("Browsers (CM-1)", "Chrome, Firefox, Edge", "Google; Mozilla; Microsoft", "[[declared supported versions]]"),
    ("Deployed web platform and API", "[[hosting of web, API and database]]", "[[ ]]", "—"),
]

# (milestone, start, end) – ngày theo lịch Report 2 (tuần 1 bắt đầu 07/09/2026)
MILESTONES = [
    ("Test plan and test design (first version of Report 5)", "28/09/2026", "11/10/2026"),
    ("Unit and integration tests, iteration 1 (Software Package 1)", "12/10/2026", "25/10/2026"),
    ("Unit and integration tests, iteration 2 (Software Package 2)", "26/10/2026", "08/11/2026"),
    ("Unit and integration tests, iteration 3 (Software Package 3)", "09/11/2026", "22/11/2026"),
    ("Solver benchmark runs on generated instances", "21/09/2026", "13/12/2026"),
    ("System test: all test cases, performance and fault injection", "23/11/2026", "06/12/2026"),
    ("Test report of the full software package (this revision)", "06/12/2026", "06/12/2026"),
    ("Playtest with at least 5 testers; regression of fixes", "07/12/2026", "13/12/2026"),
    ("Acceptance of the final package by the supervisor", "14/12/2026", "20/12/2026"),
]

# ---------------------------------------------------------------- 4. Test cases
TC_INTRO = (
    "Test cases are named TC-<requirement code>-<nn>. For a functional requirement the code is the FR code without "
    "the prefix FR-, so the criterion FR-C03.1 becomes TC-C03-01. Non-functional and AI requirements get one test "
    "procedure each, for example TC-NFR02-01 and TC-AI04-01. The Given part of a criterion is the precondition, the "
    "When part the test steps and the Then part the expected result. Requirements without acceptance criteria "
    "(Should and Could) get one test case written from the requirement. The column Automated tests names the test "
    "classes that already exercise the same behaviour (Section 5); a test case is closed only by its system test run.")

TC_RESULT_NOTE = (
    "The tables do not repeat a result column: system test results are recorded per run in the system test record "
    "(Section 5.4), with tester, date, build, content version and defect ID.")

# Test case cho FR không có tiêu chí (Should/Could): (fr, precondition, steps, expected)
EXTRA_TC = {
    "FR-G18": ("The settings menu is open.",
               "Change the key of one action, quit the game and start it again.",
               "The changed key is still assigned and triggers the action; the old key no longer does."),
    "FR-W06": ("A user is signed in on two browsers.",
               "On one browser change the password, first with a wrong current password, then with the right one.",
               "The wrong current password is refused with a field error; with the right one the password changes "
               "and the sessions of the user are signed out."),
    "FR-W07": ("A Designer is signed in.",
               "Open an Admin-only page, an unknown address, a list while it loads, an empty list, and a page while "
               "the API is stopped.",
               "Each case shows its own state: forbidden, not found, loading, empty, and an error with a retry "
               "action."),
    "FR-W10": ("An Admin is signed in; another user has an active session.",
               "Reset the other user's password.",
               "The new password works, the old one is refused and the other user's sessions are revoked."),
    "FR-W12": ("An Analyst is signed in; the database holds sessions and events.",
               "Export each supported dataset as CSV; include a text value starting with = in the data.",
               "Each file opens with a header row and UTF-8 BOM; the text value is guarded and does not run as a "
               "formula. A Designer cannot export."),
    "FR-W14": ("An Analyst is signed in; stored observations exist; a solver configuration exists.",
               "Start a replay run of the observations with that configuration.",
               "The run starts with the requested configuration even if it is inactive, and its results are kept "
               "apart from human sessions."),
}

# Lớp test tự động liên quan tới từng FR. Tiền tố: U = Unity EditMode, B = xUnit BLL, I = xUnit tích hợp,
# P = pytest solver, F = node:test frontend.
AUTO = {
    "FR-G01": "U: TutorialSceneTests, ForestMenuIntegrationTests, OpeningCutsceneTests",
    "FR-G09": "U: ThirdPersonCameraCollisionTests",
    "FR-G10": "U: ForestFlowTests, Map01InteractionReviewTests, Map02ProgressTests",
    "FR-G16": "U: Map02ArrivalTests, Map02WorldStateTests",
    "FR-G11": "U: Map02CheckpointRetryTests, MergedCheckpointTests",
    "FR-G02": "U: ForestSaveSlotsTests, MergedCheckpointTests",
    "FR-G12": "U: ForestSaveSlotsTests",
    "FR-G03": "U: ShotAccuracyTests, WeaponSpreadStateTests, HealthBulletModifierTests",
    "FR-G17": "U: MagazineTests, MosinReloadTimingTests",
    "FR-G13": "U: SightCoverTests",
    "FR-G04": "U: PerceptionTests (silent takedown)",
    "FR-G05": "U: LoadoutTests, ForestHudTests",
    "FR-G14": "U: LootRollerTests, SupplyPickupTests, CampChestTests",
    "FR-G06": "U: FieldCraftingTests, BenchTests",
    "FR-G15": "U: DurabilityTests",
    "FR-G07": "U: PlayerSkillsTests, SkillIntegrationTests, SkillCampaignPersistenceTests",
    "FR-G08": "U: CampTraderTests",
    "FR-G18": "—",
    "FR-A01": "U: EnemyBrainTests, TestMap1AITests",
    "FR-A07": "U: PerceptionTests, PerceptionScheduleTests, SightCoverTests",
    "FR-A03": "U: CoordinationTests, QuboParityTests, TacticalGraphTests; P: test_qubo_matches_objective, "
              "test_penalty_dominates",
    "FR-A04": "U: RemoteSolverClientTests, GreedySolverTests; P: test_api",
    "FR-A02": "U: CoordinationTests, TelemetryTests; B: SolverAssignmentTests",
    "FR-A06": "U: BossTests, BossIntegrationTests",
    "FR-A05": "P: test_generator_determinism, test_tune",
    "FR-C01": "B: ContentVersionServiceTests, ContentBundleValidatorTests; I: ContentApiTests; F: workflow, "
              "numericControl",
    "FR-C07": "B: ContentVersionServiceTests (Clone), ContentBundleComparisonTests; I: ContentApiTests",
    "FR-C05": "B: ContentVersionServiceTests; I: ContentApiTests",
    "FR-C08": "B: ContentVersionServiceTests (Compare), ContentBundleComparisonTests",
    "FR-C02": "B: ContentBundleValidatorTests, ContentVersionServiceTests; I: ContentApiTests",
    "FR-C09": "B: AdminContentVersionTests (Submit); I: ContentApiTests",
    "FR-C03": "B: AdminContentVersionTests (Review, Rejection, Approval)",
    "FR-C04": "B: AdminContentVersionTests (Publish, Concurrent); I: ContentApiTests",
    "FR-C06": "B: AdminContentVersionTests (Rollback); I: ContentApiTests",
    "FR-W01": "B: AuthServiceTests (Login), TokenServiceTests; I: PlatformTests",
    "FR-W05": "B: AuthServiceTests (Logout)",
    "FR-W08": "B: AuthServiceTests (Refresh), TokenServiceTests",
    "FR-W06": "B: AuthServiceTests (ChangePassword)",
    "FR-W07": "—",
    "FR-W02": "B: UserServiceTests (Create, Update)",
    "FR-W09": "B: UserServiceTests",
    "FR-W10": "B: UserServiceTests (Password_reset)",
    "FR-W11": "I: AnalyticsApiTests (Heatmap)",
    "FR-W03": "I: AnalyticsApiTests (Funnel, WeaponsAndPlaystyle)",
    "FR-W12": "B: CsvWriterTests; I: AnalyticsApiTests (Export)",
    "FR-W04": "B: SolverAssignmentTests; I: AnalyticsApiTests (AiComparison)",
    "FR-W13": "B: SolverConfigurationServiceTests, SolverParamsValidatorTests; I: SolverConfigurationApiTests",
    "FR-W14": "B: GameSessionValidatorTests, SolverAssignmentTests (ForReplay); U: ReplayHarnessTests; P: test_replay",
    "FR-I01": "U: BackendContentTests, BackendEndToEndTests; I: GameApiTests; F: gameDelivery",
    "FR-I03": "U: BackendContentTests, ContentBundleParseTests, PublishedContentTests",
    "FR-I04": "U: TelemetrySessionTests; B: GameSessionValidatorTests; I: GameApiTests",
    "FR-I02": "U: TelemetryTests, TelemetryIntegrationTests",
    "FR-I05": "U: TelemetryUploadTests; B: GameSessionValidatorTests; I: GameApiTests",
}

# Các tình huống lỗi solver (Report 3 mục 4.6.2) thành test case bổ sung của FR-A04
AI_FAIL_STEPS = [
    "Delay the solver answer beyond 120 ms during an encounter.",
    "Stop the solver service, trigger an encounter, then start the service and trigger another.",
    "Return a plan that gives two enemies the same exclusive target.",
    "Return an answer that breaks the solver contract (wrong field or matrix size).",
    "Configure an unknown solver variant for the session.",
    "Build an encounter with fewer valid candidate nodes than squad members.",
]

# Thủ tục test NFR: (id, precondition/condition, steps, expected) – điều kiện và ngưỡng từ Report 3 mục 7
NFR_STEPS = {
    "NFR-01": "Run the representative routes on Map 1 and Map 2 at 1920×1080 on the reference PC and capture frame "
              "times with the Unity Profiler.",
    "NFR-02": "Play encounters with the declared workload; log request and apply timestamps of every solve and "
              "profile the main thread.",
    "NFR-03": "Measure from process start to the first accepted main-menu input, cold and warm, online and offline.",
    "NFR-04": "Seed 10,000 sessions; run the load test against content CRUD and analytics routes after warm-up.",
    "NFR-05": "Make the backend unreachable, corrupt the remote bundle, corrupt the cache, then cold-start and start "
              "a mission in each case.",
    "NFR-06": "Kill the process, then make the disk write fail, while saving on Map 1 and Map 2; reopen and load the "
              "slot.",
    "NFR-07": "Run the health-check monitor against the deployed web and API over the observation window.",
    "NFR-08": "Give new Designers a 15-minute walkthrough; ask each to change, validate and submit a weapon "
              "statistic.",
}

# Mục R3 chuyển sang R5: (id, condition, steps, expected, source)
MOVED_TC = [
    ("TC-PE05-01", "Deployed API; seeded content; finished-session payloads within the 2 MiB limit.",
     "Upload finished sessions through the /api/game registration and upload contract under load.",
     "At least 50 finished-session uploads per minute are stored, with no duplicate sessions or events.",
     "SRS rev 1.1 PE-5"),
    ("TC-PE06-01", "Offline experiments on the reference PC.",
     "Run QAOA and the reference solvers on the benchmark instances.",
     "Each method reports problem and qubit size, timeout, hardware, repetitions and failures; none is on the "
     "gameplay path.",
     "SRS rev 1.1 PE-6; AI-08"),
    ("TC-SE03-01", "Deployed web platform and API.",
     "Request the API over HTTP and HTTPS; send requests from an approved and from an unapproved origin.",
     "Only HTTPS is served; CORS allows only the approved web origins.",
     "SRS rev 1.1 SE-3"),
    ("TC-CM01-01", "Windows 10 and 11 64-bit; Chrome, Firefox and Edge at the declared versions.",
     "Run the smoke test cases of the game and of the web platform on each combination of the matrix.",
     "All smoke test cases pass on every combination.",
     "SRS rev 1.1 CM-1"),
]

# ---------------------------------------------------------------- 5. Test reports
REPORT_INTRO = (
    "This revision reports the automated test runs made on 06/12/2026 on the test PC of Section 3.2. The system, "
    "performance and acceptance runs of the test cases in Section 4 have not been recorded in this revision; their "
    "results are left as placeholders and must come from real runs.")

BUILDS = [
    ("Game client", "ShadowVale (Unity), branch thinh, commit 4844ab00 (04/12/2026), no uncommitted code changes"),
    ("Web backend and frontend", "ShadowVale_web, branch merge/dev-designer-api, commit f2c8b8c, clean working tree"),
    ("Solver service", "svl-solver 0.1.0, source folder shadowvale-solver-main (not a Git checkout)"),
]

# Unity: NUnit ghi duration sau lần nạp lại domain cuối nên không dùng được; lấy giờ tiến trình và giờ ghi file kết quả
UNITY_RUN = ("06/12/2026 09:14", "≈ 9 h 46 min",
             "From the start of the Unity batch process (09:14) to the result file (19:00). Most of the time is spent "
             "entering Play Mode: the log records 476 Play Mode entries, each with a scene load and a domain reload.")

FE_RUN_DATE = "06/12/2026"

NOT_RUN = [
    ("Web API integration tests (49 tests in 8 classes)",
     "They empty every table of the database they use. No disposable database was set in SHADOWVALE_TEST_DB on the "
     "test PC, and the local database was not used for this reason. CI runs them against a PostgreSQL 17 service.",
     "[[Result of the latest CI run, or a local run against a disposable database]]"),
    ("Web frontend: workflow.test.ts (16 tests) and gameDelivery.test.ts (6 tests)",
     "The files could not load: package ajv 6.15.0 (a declared dependency) was not installed because node_modules "
     "is missing on the test PC. numericControl.test.ts has no such import and ran.",
     "[[Run again after npm ci]]"),
    ("System, performance, reliability and acceptance test cases (Section 4)",
     "Not recorded in this revision.", "[[Results of the system test run]]"),
]

ANALYSIS = [
    "Every automated test that could run on 06/12/2026 passed, apart from the game client results reported in "
    "Table 5.2.",
    "The web backend business rules (content workflow, accounts, solver configuration, upload validation) are "
    "covered by unit tests; the role checks and persistence of the same features are covered by the integration "
    "tests, whose result is still to be recorded.",
    "The solver mathematics required by AI-03 to AI-05 is covered by automated tests on test instances: energy "
    "equals the negative objective on every feasible assignment, every infeasible state scores worse than the best "
    "feasible one, and the same seed regenerates the same instance. The full benchmark runs of AI-03 to AI-05 are "
    "still to be reported.",
    "Two features have no automated test: the UI states of FR-W07 and persistent key rebinding FR-G18. They rely "
    "on their manual test cases.",
    "No result exists yet for any performance threshold (NFR-01 to NFR-04, PE-5), so the release criteria of "
    "Section 2.1 cannot be judged in this revision.",
]

AI_DECL = (
    "Generative AI (Claude, Anthropic) was used to draft the structure of this report from Report 3, to map "
    "acceptance criteria to test cases and to collect the automated test results from the test runs. All test "
    "results in Section 5 come from real runs on the test PC; values that were not measured are left as "
    "placeholders. The team reviewed the content against the source code and the requirement documents and is "
    "responsible for it. [[Team to confirm and complete according to Report 2 Section 8.4]]")
