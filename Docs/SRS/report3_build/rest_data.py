"""Report 3 data for Record of Changes, Sections 1, 2, 8 and the AI declaration."""

CHANGES = [
    ("[[date]]", "M", "[[name]]", "Restructured the report to the SEP490 · SET490 template (Sections 1–9)."),
    ("[[date]]", "A", "[[name]]", "Context diagram, glossary, actor and stakeholder lists."),
    ("[[date]]", "A", "[[name]]", "Business rules BR-01…BR-54 with type and source; BR-22 withdrawn."),
    ("[[date]]", "A", "[[name]]", "Activity diagrams WF-01…WF-05, state machines and screen flows."),
    ("[[date]]", "M", "[[name]]", "Use cases merged to 30; UC-07…UC-13 and UC-19…UC-21 withdrawn; specifications for core workflows."),
    ("[[date]]", "M", "[[name]]", "Functional requirements split to one behaviour each (53 FR) with priority, Given/When/Then criteria and an authorization matrix."),
    ("[[date]]", "A", "[[name]]", "Non-screen functions with triggers, AI requirements AI-01…AI-08, NFR-01…NFR-08, constraints and traceability."),
    ("[[date]]", "D", "[[name]]", "Physical data model and API route table moved to Report 4."),
    ("[[date]]", "M", "[[name]]", "References updated to the revised Report 1 (Sections 5.2–5.6) and the AI policy in Report 2 Section 8."),
    ("[[date]]", "A", "[[name]]", "Section 5.4: application message list MSG01…MSG24 kept from revision 1.1."),
]

SCOPE = [
    ("FE-01", "Stealth-survival game with combat, cover, ammunition, durability and repair", "WF-03; FR-G01…G18", "[[Pending scope decision: camera presentation and weapon classes]]"),
    ("FE-02", "Noise, line of sight and silent takedowns", "FR-G04, FR-A07", ""),
    ("FE-03", "Inventory, crafting, loot, skills and Safe Camp", "FR-G05…G08, G14, G15", "[[Pending scope decision: Safe Camp and trade]]"),
    ("FE-04", "Six-state enemy behaviour and boss encounter", "FR-A01, FR-A06", ""),
    ("FE-05", "QUBO squad coordination within 120 ms with greedy fallback", "WF-02; FR-A03, FR-A04; NFR-02", ""),
    ("FE-06", "Interchangeable classical and quantum-inspired solvers", "FR-A02, FR-W13; AI-03", "[[Pending: the proposal lists tabu search, which Report 1 FE-06 now marks for removal]]"),
    ("FE-07", "Content authoring, validation, review, publication and rollback", "WF-01; FR-C01…C09", ""),
    ("FE-08", "Game downloads the published bundle and works offline", "FR-I01, FR-I03; NFR-05", ""),
    ("FE-09", "Anonymous telemetry and gameplay analytics", "WF-04, WF-05; FR-I02, I04, I05, FR-W03, W11", ""),
    ("FE-10", "Reproducible benchmark and AI comparison", "FR-A05, FR-W04, FR-W14; AI-02…AI-07", ""),
]

GLOSSARY = [
    ("Bundle", "The complete game content of one content version, delivered to the game as one validated package."),
    ("Content version", "A numbered set of game content records that passes through Draft, InReview, Approved or Rejected, Published and Archived (Section 4.4.1)."),
    ("Validation", "The check of a bundle against its schema, allowed value ranges and same-version references."),
    ("Publication", "Making an Approved content version the one that new game sessions use."),
    ("Rollback", "Making a previously published version the active one again; it is recorded in the publication history, not a state."),
    ("Safe Camp", "The hub location that offers quests, storage, crafting, trade and saving."),
    ("Mission checkpoint", "The point from which a failed mission restarts."),
    ("Save slot", "One of three manual slots or the quick slot that holds a campaign save; the exit autosave is kept separately."),
    ("Silent takedown", "A close-range attack from behind that eliminates an unaware enemy without raising the alarm."),
    ("Skill XP", "Experience in Shooting, Engineering or Stealth that the player earns through qualifying actions."),
    ("Loot table", "A weighted list of items and quantity ranges from which looted items are drawn."),
    ("Weapon condition", "The durability of a weapon; it falls with use and is restored by repair."),
    ("Squad", "A group of enemies whose tactical positions are chosen together."),
    ("Tactical node", "A candidate position, such as cover or a flanking point, that a squad member can be sent to."),
    ("Coordination plan", "The assignment of squad members to tactical nodes for one solve."),
    ("QUBO", "Quadratic Unconstrained Binary Optimization: the form in which the squad assignment problem is written for the solvers."),
    ("Solver", "An algorithm that solves the QUBO problem; ShadowVale compares classical, quantum-inspired and simulated quantum solvers."),
    ("Greedy fallback", "Solving the problem with the local greedy solver when the configured solver fails or is late."),
    ("Solver configuration", "A named set of solver family, parameters, time budget and QUBO weights used by game sessions."),
    ("Replan cooldown", "The interval after which a squad's coordination plan is recomputed during an encounter."),
    ("Telemetry session", "The anonymous record of one play session: its events, counters and coordination results."),
    ("Data source", "Whether observations come from human play or from replays."),
    ("Heatmap", "A map view that counts death or detection events per spatial cell."),
    ("Mission funnel", "The number of sessions that reach each step of a mission."),
]

ACTORS = [
    ("Player", "Human role", "Plays the campaign on Windows; needs no web account.", "UC-26…UC-31, UC-33…UC-38, UC-40"),
    ("Guest", "Human role", "Web visitor who has not signed in.", "UC-01"),
    ("Authenticated User", "Human role (abstract)", "Any signed-in web user; parent role of Designer, Admin and Analyst.", "UC-02, UC-39"),
    ("Designer", "Human role", "Authors, validates and submits game content; reads analytics.", "UC-03…UC-06, UC-16, UC-22…UC-24"),
    ("Admin", "Human role", "Reviews, publishes and rolls back content; manages accounts and solver configurations; reads analytics.", "UC-04, UC-05, UC-14, UC-15, UC-17, UC-18, UC-22…UC-25"),
    ("Analyst", "Human role", "Studies gameplay and AI results; manages solver configurations and exports data.", "UC-22…UC-25"),
    ("Solver Service", "External system", "Local optimisation service that solves QUBO problems for the game client.", "UC-32 (secondary)"),
    ("Timer", "Time actor", "Starts periodic events: squad replanning and telemetry upload retries.", "UC-32; NS-04, NS-08"),
]

STAKEHOLDERS = [
    ("Project supervisor", "Scope, research quality and progress of the capstone.", "Scope in Section 1.1 follows the approved proposal; open decisions are marked for confirmation."),
    ("Capstone council and reviewers", "A complete, consistent and verifiable specification.", "Identifiers match Reports 1, 2, 4 and 5; every Must requirement has acceptance criteria (Section 9)."),
    ("Project team", "Requirements they can design, build and test.", "One behaviour per requirement, measurable thresholds and a traceability matrix."),
    ("Research community", "Honest, reproducible results about quantum-inspired coordination.", "AI-02…AI-08, BR-10, BR-13, BR-14 and constraint 3 in Section 8."),
    ("Playtest participants", "Anonymous, safe participation.", "BR-11 and constraint 6 in Section 8."),
    ("Asset authors and licensors", "Correct licensing and attribution of third-party art and audio.", "Constraint 5 in Section 8."),
]

CONSTRAINTS = [
    ("1", "The game is single-player on Windows 10 or later, 64-bit; there is no multiplayer, console or mobile version.", "Report 1 LI-1"),
    ("2", "The playable demo contains 2–3 maps and 5–6 weapon classes; more maps are stretch goals. [[Pending scope decision on weapon classes]]", "Report 1 LI-2"),
    ("3", "Quantum algorithms run on classical simulators; real quantum hardware is an optional demonstration on very small instances, and no quantum speed-up is claimed.", "Report 1 LI-3"),
    ("4", "QAOA is evaluated offline on small instances only (at most 18 qubits); only solvers that meet the 120 ms budget run during gameplay.", "Report 1 LI-4"),
    ("5", "Third-party art and audio are used only under a licence or Creative Commons terms, with author, licence and source recorded in the credits.", "Report 1 LI-5"),
    ("6", "Telemetry is anonymous; the game has no player accounts, payment, leaderboard or social features.", "Report 1 LI-6"),
    ("7", "The web platform serves the team's Designers, Analysts and Admins only; it is not a public content marketplace.", "Report 1 LI-7"),
    ("8", "Large-scale reinforcement learning and procedural level generation are out of scope.", "Report 1 LI-8"),
    ("9", "The game world is fictional; no real country, historical event or person is depicted.", "Report 1 §2"),
    ("10", "The project runs for 15 weeks, from 07/09/2026 to 20/12/2026.", "Report 1 §1.1"),
    ("11", "The pilot playtest involves at least 5 testers.", "Report 2 §1.2"),
    ("12", "Research results must be reproducible from fixed seeds and must label simulator and quantum-inspired runs as such.", "Report 1 §4; Report 2 §1.2"),
    ("13", "The deployed web platform and API are served over HTTPS, and cross-origin requests are limited to approved web origins.", "SRS rev 1.1 SE-3 [[confirm with supervisor]]"),
    ("14", "The web platform supports the desktop versions of Chrome, Firefox and Edge with a content width of at least 1280 pixels.", "SRS rev 1.1 CM-1"),
]

AI_DECL = ("Declared according to Report 2 Section 8. Tool: Claude (Anthropic). Use: drafting the text, tables "
           "and diagram scripts of this revision (Sections 1–9) from the previous revision 1.1, Reports 1 and 2 and "
           "the project source code. Checked by [[name]] on [[date]]: every requirement was compared with those "
           "sources. The team is responsible for the content.")
