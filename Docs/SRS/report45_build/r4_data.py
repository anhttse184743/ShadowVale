"""Nội dung Report 4 (Software Design Document). Tên lớp, bảng, route và giới hạn lấy từ mã nguồn ngày 06/12/2026."""

CHANGES = [
    ("A", "Section 1.1: deployment view, components, internal interfaces and the Web API route table (moved from "
          "Report 3 revision 1.1, Section 4.1.2)."),
    ("A", "Section 1.2: package diagrams and package descriptions of the web backend, web frontend, game client and "
          "solver service."),
    ("A", "Section 1.3: design decisions ADR-01 to ADR-07."),
    ("A", "Section 2: database design (moved from Report 3 revision 1.1, Section 3.1.5), extended to all 23 tables "
          "with primary and foreign keys."),
    ("A", "Section 3: detailed design of workflows WF-01 to WF-05 and web accounts, with class diagrams, class "
          "specifications and sequence diagrams."),
    ("A", "Figure and table numbers with captions; declaration of AI use (Section III)."),
]

ARCH_INTRO = (
    "ShadowVale consists of four deployable parts (Figure 1.1). The game client runs on the player's Windows PC "
    "together with a local solver sidecar. The web platform runs in a browser and talks to the ShadowVale Web API, "
    "which is the only component that accesses the PostgreSQL database. The game reaches the Web API only for "
    "content delivery and telemetry; it keeps playing without it, using a cached or built-in content bundle, the "
    "local telemetry queue and the in-process greedy solver.")

COMPONENTS = [
    ("01", "Game client", "Unity 6000.3.24f1, C#",
     "Map 1 and Map 2 campaign, player systems, enemy AI and squad coordination, content loading, local save, "
     "telemetry collection and upload."),
    ("02", "Solver sidecar", "Python 3.11, FastAPI, NumPy (package svl_solver)",
     "Local HTTP service on 127.0.0.1:8001 (GET /health, GET /variants, POST /solve). Runs GA, SA, SQA, QIEA, "
     "exact and QAOA solvers on the QUBO sent by the game."),
    ("03", "Web platform", "React 19, TypeScript 6, Vite 8, react-router 7, axios, Tailwind CSS 3, ajv 6",
     "Content authoring, validation, review and publication; user administration; analytics and AI comparison; "
     "solver configuration."),
    ("04", "Web API", "ASP.NET Core on .NET 10, EF Core 10 with Npgsql",
     "REST API for the web platform (JWT) and the game (X-Game-Key); business rules, validation, publication, "
     "telemetry ingestion and analytics queries."),
    ("05", "Database", "PostgreSQL, schema shadowvale",
     "Accounts, versioned content, publication history, players, sessions, telemetry events, solver "
     "configurations and coordination results (Section 2)."),
    ("06", "Local files", "JSON files on the player PC",
     "Save slots (three manual slots, quick slot, exit autosave), the telemetry disk queue and the cached content "
     "bundle with its checksum. They are never stored in the database."),
]

INTERFACES = [
    ("01", "Web platform → Web API", "HTTPS, JSON, /api/*",
     "JWT bearer access token; the backend also issues a rotating refresh token (POST /api/auth/refresh). Errors "
     "are application/problem+json. The web platform does not call /refresh yet: on 401 it clears the stored "
     "session [[decide whether to add refresh to axiosClient]]."),
    ("02", "Game client → Web API", "HTTPS, JSON, /api/game/*",
     "X-Game-Key header (limits casual misuse; not a player identity). Manifest and bundle carry a SHA-256 checksum "
     "and ETag. Session upload is limited to 2 MiB. Rate limit policy \"game\" (120 requests per window by default); "
     "429 when exceeded."),
    ("03", "Game client → Solver sidecar", "HTTP, JSON, 127.0.0.1:8001",
     "POST /solve with a QuboRequest, answered with a CoordinationPlan. Client timeout = solve budget + 40 ms. "
     "Timeout, HTTP error, empty plan or an offline sidecar make the client use the greedy solver."),
    ("04", "Web API → Database", "EF Core 10 / Npgsql",
     "Schema shadowvale, snake_case names. Revision columns are concurrency tokens; publication uses a transaction "
     "with pg_advisory_xact_lock."),
    ("05", "Game client → Local files", "File system",
     "Save envelope version 1 written through a temporary file and File.Replace or File.Move; telemetry files move "
     "from pending to completed or rejected."),
]

ROUTES = [
    ("POST", "/api/auth/login, /refresh, /logout", "Credentials or refresh token",
     "Create, rotate or revoke a web session. Rate limit policy \"auth\" (10 requests per window by default)."),
    ("GET / PUT", "/api/auth/me; /api/auth/me/password", "JWT", "Read own account; change own password."),
    ("GET / POST / PUT", "/api/users; /{id}; /{id}/password", "Admin", "List, create, update users; reset a password."),
    ("GET / POST / PUT / DELETE", "/api/content-versions; /{id}", "Admin, Designer",
     "Search, read, create and update version metadata; delete an eligible Draft."),
    ("POST", "/api/content-versions/{id}/validate, /submit", "Admin, Designer",
     "Validate the bundle; submit a Draft for review (revision checked)."),
    ("POST", "/api/content-versions/{id}/approve, /reject, /publish, /rollback", "Admin",
     "Review and publication commands with expected revision and note or reason."),
    ("GET", "/api/content-versions/{id}/compare; /{id}/bundle", "Admin, Designer",
     "Compare two versions; download the validated bundle."),
    ("CRUD", "/api/content-versions/{versionId}/{collection}", "Admin, Designer",
     "Collections: items, skills, loot-tables, enemy-types, maps, recipes, quests."),
    ("GET", "/api/content-publications", "Admin", "Paged publication and rollback history."),
    ("GET", "/api/game/content/manifest; /content/bundle", "X-Game-Key",
     "Manifest and bundle of the live version (checksum, ETag)."),
    ("GET", "/api/game/content/versions/{versionId}/bundle", "X-Game-Key",
     "Bundle of a version that was published before (reproducible runs)."),
    ("POST", "/api/game/sessions", "X-Game-Key", "Register a session; the response names the assigned solver."),
    ("PUT", "/api/game/sessions/{sessionId}", "X-Game-Key",
     "Upload final counters, events and coordination results (at most 2 MiB, idempotent)."),
    ("GET", "/api/analytics/{view}", "Admin, Analyst, Designer",
     "overview, heatmap, funnel, weapons, playstyle, versions/compare, ai/comparison, ai/scalability."),
    ("GET", "/api/analytics/export/{dataset}", "Admin, Analyst", "CSV export: sessions, events, encounters, results."),
    ("GET / POST / PUT / PATCH / DELETE", "/api/solver-configurations; /{id}; /{id}/clone; /{id}/active",
     "Read: all web roles; change: Admin, Analyst", "List, create, update, clone, activate and delete."),
    ("GET", "/api/meta/enums", "JWT", "Enumeration values for the web forms."),
]
ROUTES_NOTE = (
    "The generated OpenAPI description is the detailed contract for request and response fields. The content "
    "controllers map validation errors to 400, a missing object to 404 and lifecycle or revision conflicts to 409. "
    "The game treats 2xx and 409 as done, 400 and 413 as rejected and any other status as \"retry later\" "
    "(GameController, TelemetryUploader.Classify).")

PKG_BACKEND = [
    ("01", "ShadowVale.API", "ASP.NET Core host. Controllers (Auth, Users, ContentVersions, content authoring, Game, "
                             "Analytics, SolverConfigurations, Meta), JWT and X-Game-Key authentication, problem+json "
                             "middleware, request size and rate limits, OpenAPI. Depends on BLL and Contracts only."),
    ("02", "ShadowVale.BLL", "Business services behind interfaces (content versions and authoring, auth and tokens, "
                             "users, game content, game sessions, analytics, solver configurations), validators "
                             "(content bundle, GameSessionValidator, SolverParamsValidator), DTOs, mappings, bundle "
                             "schema and seeding."),
    ("03", "ShadowVale.DAL", "EF Core entities, ShadowValeDbContext (schema shadowvale, snake_case naming), entity "
                             "configurations with check constraints and unique indexes, repositories, analytics "
                             "queries and migrations."),
    ("04", "ShadowVale.Contracts", "Types shared by API and BLL: content bundle schema 1.0, game manifest and session "
                                   "contracts, telemetry payloads."),
    ("05", "tests", "ShadowVale.BLL.Tests (xUnit, NSubstitute, Shouldly), ShadowVale.IntegrationTests (xUnit with "
                    "WebApplicationFactory over a PostgreSQL test database), admin_api_smoke.py."),
]
PKG_FRONTEND = [
    ("01", "routes, layouts, pages", "Route table (react-router 7), page layouts and the admin, common, marketing and "
                                     "public pages."),
    ("02", "features", "One folder per business area: auth, content (editor, workflow, ajv validation), releases "
                       "(releases and reviews), gameDelivery, changeReports, analytics, administration (users, "
                       "roles, settings), dashboard and shared controls."),
    ("03", "contexts, hooks", "AuthContext and useAuth (current user and role), WorkspaceProvider, "
                              "GameDeliveryProvider."),
    ("04", "services", "axiosClient (base URL, bearer token, clears the session on 401), authService, "
                       "storageService."),
    ("05", "components, types, config", "Shared components (LoginForm, modal, ui), TypeScript types, environment and "
                                        "demo configuration."),
]
PKG_UNITY = [
    ("01", "ShadowVale.Core / ShadowVale.Data", "Event bus and service helpers; data definitions and DTO used by all "
                                                "other assemblies."),
    ("02", "ShadowVale.Networking", "BackendClient: HTTP calls, game key, status classification, endpoints."),
    ("03", "ShadowVale.Content", "ContentService, IBundleSource, BundleCache, FallbackBundleProvider, BundleFetcher, "
                                 "SchemaValidator, BundleV1Mapper."),
    ("04", "ShadowVale.AI", "EnemyBrain (FSM), SquadCoordinator, CoordinationInstance, QuboBuilder, ISquadSolver, "
                            "GreedySolver, RemoteSolverClient, SolverFactory, CoordinationRecorder."),
    ("05", "ShadowVale.Persistence", "Save envelope helpers."),
    ("06", "ShadowVale.Telemetry", "TelemetryService, TelemetryPipeline, DiskQueue, TelemetryUploader, RetryPolicy, "
                                   "SessionUploadMapper, InstallId."),
    ("07", "ShadowVale.Gameplay / ShadowVale.UI", "Player, weapons, inventory, crafting and skills; HUD and menus."),
    ("08", "ShadowVale.Bootstrap", "GameBootstrap: content loading at start-up and in the main menu, scene flow."),
    ("09", "ShadowVale.Map01 / ShadowVale.Map02", "Map 1 mission, rescue, save system (Map01SaveSystem, "
                                                  "ForestSaveSlots); Map 2 chapters (Map02Mission, "
                                                  "Map02ChapterDirector)."),
    ("10", "ShadowVale.Debugging", "Developer overlays; not part of the player-facing build logic."),
]
PKG_SOLVER = [
    ("01", "api", "FastAPI application and request/response schemas: /health, /variants, /solve."),
    ("02", "solvers", "Greedy, brute force, exact, GA, SA, SQA, QIEA and QAOA (NumPy statevector, at most 18 "
                      "qubits) behind one registry; a QPU solver is planned, not implemented."),
    ("03", "qubo", "QUBO construction and penalty terms from the problem model."),
    ("04", "model", "Problem model shared by all packages."),
    ("05", "instances / external", "Scenario generator and readers for external instance formats."),
    ("06", "bench / tools", "Benchmark runner and statistics; command-line tools."),
]

# ADR: (id, decision, context and alternatives, consequences, status)
ADRS = [
    ("ADR-01", "Third-person camera.",
     "The approved proposal described a 2.5D isometric view. The built game uses a third-person camera that the "
     "player turns and zooms with the mouse (FR-G09).",
     "Line-of-sight, cover and stealth checks are 3D; screens and test cases follow the third-person view.",
     "[[Awaiting supervisor decision]]"),
    ("ADR-02", "ASP.NET Core Web API with EF Core.",
     "The proposal named a Python FastAPI backend. The team built the web backend on .NET 10 with a layered "
     "API/BLL/DAL/Contracts structure.",
     "Strong typing shared with Unity C# conventions; Python remains only in the solver sidecar.",
     "[[Awaiting supervisor decision]]"),
    ("ADR-03", "PostgreSQL for accounts, content and telemetry.",
     "Bundles and telemetry payloads are JSON; publication needs a single live version under concurrent use.",
     "jsonb columns, a partial unique index on status = 'Published' and pg_advisory_xact_lock serialize "
     "publication; integration tests need a PostgreSQL database.", "Proposed"),
    ("ADR-04", "React with TypeScript for the web platform.",
     "Content forms are large and must reject invalid data before it reaches the API.",
     "Typed DTOs; the same bundle JSON schema is checked in the browser with ajv and again by the backend.",
     "Proposed"),
    ("ADR-05", "Solver as a local Python sidecar (127.0.0.1:8001).",
     "Quantum-inspired and quantum solvers are written in Python; the web backend must stay out of the real-time "
     "decision loop.", "The game calls the sidecar directly with a time budget and keeps playing when it is "
     "missing; experiments need the sidecar running on the same PC.", "Proposed"),
    ("ADR-06", "Greedy solver inside Unity as the fallback.",
     "Every encounter must get a plan within budget even without the sidecar.",
     "RemoteSolverClient and SquadCoordinator fall back to GreedySolver; fallback reasons are recorded with each "
     "result.", "Proposed"),
    ("ADR-07", "QAOA on a NumPy statevector simulator.",
     "Report 2 previously named Qiskit/Aer. The code (qaoa.py) uses NumPy; Qiskit is an optional extra in "
     "pyproject.toml.", "No heavy runtime dependency; instances are limited to 18 qubits, so QAOA results are "
     "simulator results on small instances.", "Checked against the source code on 06/12/2026"),
]

DB_INTRO = (
    "The Web API stores its data in the PostgreSQL schema shadowvale through EF Core with the snake_case naming "
    "convention. All tables except telemetry_events use a UUID primary key id and created_at/updated_at columns; "
    "telemetry_events uses a bigint identity key. Figures 2.1–2.3 show the 23 tables in three groups. Local save "
    "files, the telemetry disk queue and the cached bundle on the player PC are not database records.")

# (table, description, PK, FK)
TABLES = [
    ("users", "Web accounts with one role and an active flag; username and email are unique.", "id", "—"),
    ("refresh_tokens", "Hashed rotating refresh tokens of web sessions; token_hash is unique.", "id", "user_id → users"),
    ("content_versions", "Versioned content snapshot: version number, parent, status, revision (concurrency token), "
                         "validated bundle (jsonb) and checksum, author, reviewer and publisher. At most one row has "
                         "status Published (partial unique index).", "id",
     "parent_version_id → content_versions; authored_by_id, reviewed_by_id, published_by_id → users"),
    ("content_publication_history", "One row per publish or rollback with reason and actor.", "id",
     "content_version_id, previous_version_id → content_versions; actor_id → users"),
    ("items", "Item definitions of a version: type, rarity, stack, weight, value, stats.", "id",
     "content_version_id → content_versions"),
    ("weapons", "Weapon statistics of an item (zero or one per item).", "id",
     "item_id (unique) → items; ammo_item_id → items"),
    ("consumables", "Consumable effects of an item (zero or one per item).", "id", "item_id (unique) → items"),
    ("skills", "Shooting, Engineering or Stealth skill with level curve and effects.", "id",
     "content_version_id → content_versions"),
    ("loot_tables", "Named loot table with roll range.", "id", "content_version_id → content_versions"),
    ("loot_table_entries", "Weighted item entry of a loot table with tier and quantity range.", "id",
     "loot_table_id → loot_tables; item_id → items"),
    ("enemy_types", "Enemy archetype: health, speed, perception, accuracy, FSM parameters.", "id",
     "content_version_id → content_versions; weapon_id → weapons; loot_table_id → loot_tables"),
    ("maps", "Map definition: scene key, safe camp flag, order, navigation graph, layout.", "id",
     "content_version_id → content_versions"),
    ("enemy_placements", "Enemy of a type placed on a map with squad tag, position, facing and patrol route.", "id",
     "map_id → maps; enemy_type_id → enemy_types"),
    ("map_loot_tables", "Loot table used by a container on a map.", "id", "map_id → maps; loot_table_id → loot_tables"),
    ("crafting_recipes", "Recipe output, craft time, station and required skill level.", "id",
     "content_version_id → content_versions; output_item_id → items; required_skill_id → skills"),
    ("crafting_recipe_ingredients", "Item and quantity consumed by a recipe.", "id",
     "recipe_id → crafting_recipes; item_id → items"),
    ("quests", "Quest title, objectives, main flag, order and XP reward.", "id", "content_version_id → content_versions"),
    ("quest_rewards", "Item reward of a quest.", "id", "quest_id → quests; item_id → items"),
    ("players", "Anonymous game installation (install_id unique), independent of web accounts.", "id", "—"),
    ("game_sessions", "One play session: source, map code, start/end, outcome, client version, platform, stats.",
     "id", "player_id → players; content_version_id → content_versions; solver_configuration_id → "
           "solver_configurations (all optional)"),
    ("telemetry_events", "Gameplay event with type, position, time and payload; (session_id, client_event_id) is "
                         "unique so a retried upload stores each event once.", "id (bigint)",
     "session_id → game_sessions"),
    ("solver_configurations", "Solver code, algorithm, family, library, parameters, QUBO weights, time budget and "
                              "active flag.", "id", "—"),
    ("coordination_results", "One squad re-plan: task, sizes, objective value, latency, within-budget and fallback "
                             "flags, assignment and coordination score.", "id",
     "session_id → game_sessions; solver_configuration_id → solver_configurations"),
]

# ---------------- Section 3 ----------------
SPEC_PUBLICATION = [
    ("ContentVersionsController", "Maps /api/content-versions routes to IContentVersionService and service errors "
                                  "to 400, 404 or 409."),
    ("ContentVersionService", "Lifecycle rules: only Draft is editable; SubmitAsync, ApproveAsync, RejectAsync, "
                              "PublishAsync, RollbackAsync; CheckReviewBundleAsync recomputes the canonical SHA-256 "
                              "and revalidates the stored bundle before review and publication."),
    ("ContentBundleValidator / ContentBundleBuilder", "Validate a bundle against schema 1.0 and references; rebuild "
                                                      "the bundle from the version's rows."),
    ("ContentVersionRepository", "Snapshot loading and GoLiveAsync: one transaction with pg_advisory_xact_lock that "
                                 "archives the live version, promotes the new one and writes the history row."),
    ("GameController / GameContentService", "Serve the manifest and bundle of the live version and earlier "
                                            "published bundles to the game."),
    ("GameBootstrap / ContentService", "Load the cached or built-in bundle at start-up; stage a downloaded bundle "
                                       "and apply it on the next scene load."),
    ("BundleFetcher / BundleCache", "Download manifest and bundle, check SHA-256 and ETag, parse and cache them."),
]
SPEC_COORDINATION = [
    ("SquadCoordinator", "Groups engaged enemies, decides when to re-plan, builds the instance, calls the solver and "
                         "applies or discards the plan (Begin, Finish, Discard)."),
    ("CoordinationInstance / QuboBuilder", "Build the sub-graph, features and QUBO matrix of one encounter; compute "
                                           "roles, flank angles and the coordination score."),
    ("ISquadSolver", "Common solver contract: VariantId, LatencyBudgetMs, SolveAsync(QuboRequest)."),
    ("GreedySolver", "In-process solver; always returns a plan within budget; used as fallback."),
    ("RemoteSolverClient", "Calls POST /solve with timeout budget + 40 ms; falls back to greedy and backs off when "
                           "the sidecar is offline."),
    ("SolverFactory", "Creates the solver for a variant and reports why it fell back."),
    ("EnemyBrain", "Per-enemy state machine; receives ShareContact and Assign from the coordinator."),
    ("CoordinationRecorder", "Writes each applied plan for telemetry and research."),
]
SPEC_SAVE = [
    ("Map01SaveSystem", "SaveSlot checks that saving is allowed (no cinematic, failed mission or busy action; manual "
                        "save also checks ManualSaveBlockReason), captures CheckpointData and writes the slot."),
    ("ForestSaveSlots", "Slot paths, Write through a temporary file and File.Replace/File.Move, Read and Parse, "
                        "Latest for Continue."),
    ("ForestSaveSlots.Entry", "Save envelope: scene name, UTC time, play seconds, location, checkpoint JSON, "
                              "thumbnail."),
    ("Map02Mission / Map02ChapterDirector", "Map 2 saving: SaveBlockReason, SaveSlot and the chapter snapshot "
                                            "(Capture, Restore)."),
]
SPEC_TELEMETRY = [
    ("TelemetryService", "Registers the session at map start, collects events and builds the upload at map end."),
    ("TelemetryPipeline", "Stores the finished session in the disk queue and flushes the queue with back-off."),
    ("DiskQueue", "Pending, completed and rejected session files on the player PC."),
    ("TelemetryUploader / RetryPolicy", "PUT each pending file; classify the status; delay = min(300, 5·2^(n-1)) "
                                        "seconds after n failed flushes."),
    ("GameSessionService", "StartAsync assigns a solver configuration; UploadAsync validates, upserts the player, "
                           "inserts the session if missing and stores only new events and results in one "
                           "transaction."),
]
SPEC_ANALYTICS = [
    ("AnalyticsController / AnalyticsService", "Analytics views and CSV export; GetAiComparisonAsync merges "
                                               "encounter and re-plan metrics per content version and group."),
    ("AnalyticsRepository", "Aggregation queries over game_sessions, telemetry_events and coordination_results."),
    ("SolverConfigurationsController / SolverConfigurationService", "Solver configuration CRUD, clone and "
                                                                    "activation; parameters checked by "
                                                                    "SolverParamsValidator."),
]
SPEC_ACCOUNTS = [
    ("AuthController / AuthService", "Login with one message for unknown user and wrong password; refresh-token "
                                     "rotation and revocation of all sessions when a revoked token is replayed; "
                                     "logout; change password."),
    ("TokenService", "Creates the JWT access token and the refresh token; stores only the refresh token hash."),
    ("UsersController / UserService", "Admin user management and password reset."),
]

AI_DECL = ("Declared according to Report 2 Section 8. Tool: Claude (Anthropic). Use: drafting the text, tables and "
           "the diagram scripts of this report from the project source code (web backend, web frontend, game "
           "client, solver service) and Reports 1–3. Checked by [[name]] on [[date]]. The team is responsible for "
           "the content.")
