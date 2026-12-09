"""Dựng bản sửa Report 1 từ file gốc của nhóm.

Chạy:  python build_r1.py <Report1 gốc.docx> <file ra.docx> <thư mục diagrams>
Nguồn mã PB/OBJ/WF/FE: Docs/SRS/ID_Registry.md mục 1–4.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from docx import Document  # noqa: E402

from docx_edit import Editor  # noqa: E402

SRC, OUT, DIAG = sys.argv[1], sys.argv[2], sys.argv[3]
doc = Document(SRC)
E = Editor(doc)

BODY = E.p("Coordinated enemy behaviour")
H1 = E.p("II. Project Introduction")
H2 = E.p("4. Business Opportunity")
H3 = E.p("1.1 Project Information")
ITEM = E.p("FE-01:")
TT = E.tbl(1)  # bảng Project Team làm mẫu

# ---------------------------------------------------------------- Record of Changes
CHANGES = [
    ("M", "Restructured to the SEP490 · SET490 template: Section 5 now holds the product vision and the project scope; "
          "the former Section 6 is merged into it."),
    ("A", "Business problems PB-01…PB-04 and project objectives OBJ-01…OBJ-05 (Section 5.2)."),
    ("A", "Context diagram of the system with numbered data flows (Section 5.3, Figure 5.1)."),
    ("A", "Core business workflows WF-01…WF-05 (Section 5.4)."),
    ("M", "Major features FE-01…FE-10 linked to objectives (Section 5.5). FE-01 camera wording aligned with Report 2 "
          "WBS 1.1; FE-06 solver list aligned with the solver service."),
    ("M", "LI-4: QAOA limit stated as 18 qubits, the limit of the statevector simulator; LI-5 wording corrected."),
    ("M", "Section 3: the introduction of the reviewed systems moved to the start of the section."),
    ("A", "Table and figure numbers with captions; declaration of AI use (Section III)."),
]
RC = E.tbl(0)
for i, (amd, desc) in enumerate(CHANGES, start=1):
    E.set_cell(RC, i, 0, "[[date]]", size=10)
    E.set_cell(RC, i, 1, amd, size=10)
    E.set_cell(RC, i, 2, "[[name]]", size=10)
    E.set_cell(RC, i, 3, desc, size=10)

# ---------------------------------------------------------------- 1.2 Project Team
E.before(TT, E.caption(BODY, "Table 1.1 – Project team", keep_next=True))

# ---------------------------------------------------------------- 2. Product Background
p = E.p("ShadowVale is proposed by the student team")
E.fill(p, "ShadowVale is proposed by the student team as a Research-Based Learning (RBL) capstone project under the "
          "supervision of Mr. Lại Đức Hùng (FPT University, Ho Chi Minh City). The project idea combines the two "
          "problems above: a single-player tactical stealth-survival game is used as the testbed for a research study "
          "on QUBO-based squad coordination, and the game is surrounded by a web platform for data-driven content "
          "authoring and a telemetry service that measures how the different coordination algorithms behave in real "
          "play. The game world is fictional: an invented tropical nation with original factions and place names, "
          "with no real country, historical event or person depicted.")
E.after(p, E.clone(BODY, "Section 5.2 states these problems as PB-01 to PB-04 and links each of them to the "
                         "project objectives."))

# ---------------------------------------------------------------- 3. Existing Systems
intro = E.p("The team reviewed two groups of existing systems")
E.remove(intro)
E.after(E.p("3. Existing Systems", style="Heading2"), intro)

# ---------------------------------------------------------------- 5. Vision and Scope
h5 = E.p("5. Software Product Vision", style="Heading2")
E.fill(h5, "5. Software Product Vision and Scope")
vision = E.p("For players who enjoy tactical stealth games")
E.fill(vision, "For players who enjoy tactical stealth games and for the designers and researchers who build their "
               "enemy AI, ShadowVale is a single-player stealth-survival game together with a content and telemetry "
               "platform, in which enemy squads coordinate by solving a QUBO optimization problem with "
               "interchangeable classical, quantum-simulated and quantum-inspired solvers. Unlike games whose squads "
               "follow fixed scripts and greedy rules, ShadowVale lets designers change content and switch the "
               "coordination algorithm without rebuilding the game, and lets analysts compare the algorithms on the "
               "same content version using real play data. The result is enemy behaviour that is harder to exploit, "
               "balancing that is based on evidence, and a reproducible research testbed for optimization-based "
               "game AI.")
E.after(h5, E.clone(H3, "5.1 Software Product Vision"))

cur = vision

# 5.2 ---------------------------------------------------------------
PB = [
    ("PB-01", "Enemy squads built from state machines and greedy rules are predictable and easy to exploit.",
     "Players, designers", "Section 2 (paragraph 1); Sections 3.1–3.3"),
    ("PB-02", "Game content is hard-coded, so every balance change needs a new build.",
     "Designers", "Section 2 (paragraph 3); Section 4"),
    ("PB-03", "Balancing decisions are made by intuition instead of real play data.",
     "Designers, analysts", "Section 2 (paragraph 3); Section 4"),
    ("PB-04", "There is no common testbed to compare classical and quantum-inspired coordination on identical "
              "instances and content versions.", "Researchers", "Section 3, Summary of the gap (b); Section 4"),
]
OBJ = [
    ("OBJ-01", "Deliver a playable single-player stealth-survival demo with 2–3 maps within 15 weeks.",
     "— (provides the game in which the other objectives are reached)", "FE-01…FE-04"),
    ("OBJ-02", "Coordinate enemy squads with a QUBO-based engine and interchangeable classical and "
               "quantum/quantum-inspired solvers.", "PB-01, PB-04", "FE-04, FE-05, FE-06"),
    ("OBJ-03", "Provide a web platform to author, validate, review and publish game content without rebuilding "
               "the game.", "PB-02", "FE-07, FE-08"),
    ("OBJ-04", "Collect anonymous telemetry and present gameplay and AI analytics.", "PB-03", "FE-09"),
    ("OBJ-05", "Produce a reproducible experimental study that answers research questions RQ1–RQ5.",
     "PB-04", "FE-10"),
]
cur = E.after(cur,
              E.clone(H3, "5.2 Business Problems and Objectives"),
              E.clone(BODY, "The project addresses the four business problems found in Sections 2–4 (Table 5.1). "
                            "Each objective in Table 5.2 names the problems it solves and the features that deliver "
                            "it. The measures by which the objectives are judged are planned in Report 2 Section 1.2."),
              E.caption(BODY, "Table 5.1 – Business problems", keep_next=True),
              E.table(TT, ["ID", "Problem", "Affected", "Evidence in this report"], PB, [1.7, 7.2, 2.6, 4.2]),
              E.caption(BODY, "Table 5.2 – Project objectives", keep_next=True),
              E.table(TT, ["ID", "Objective", "Solves", "Features"], OBJ, [1.8, 7.4, 3.6, 2.9]))

# 5.3 ---------------------------------------------------------------
FLOWS = [
    ("1", "Player → ShadowVale", "Movement, combat, interaction and menu commands"),
    ("2", "ShadowVale → Player", "Game screens, HUD, sound and messages"),
    ("3", "Guest → ShadowVale", "Sign-in credentials"),
    ("4", "ShadowVale → Guest", "Sign-in result"),
    ("5", "Designer → ShadowVale", "Content edits, validation and submission requests, analytics filters"),
    ("6", "ShadowVale → Designer", "Validation reports, version lists, comparisons and analytics"),
    ("7", "Admin → ShadowVale", "Review decisions, publish and rollback commands, account and configuration changes"),
    ("8", "ShadowVale → Admin", "Review queue, publication results, account lists and analytics"),
    ("9", "Analyst → ShadowVale", "Analytics filters, export requests and solver configuration changes"),
    ("10", "ShadowVale → Analyst", "Charts, heatmaps, AI comparisons and CSV files"),
    ("11", "ShadowVale → Solver Service", "QUBO problem with the requested solver and time budget"),
    ("12", "Solver Service → ShadowVale", "Coordination plan: assignment, energy, timing and feasibility"),
]
cur = E.after(cur,
              E.clone(H3, "5.3 Context Diagram"),
              E.picture(BODY, f"{DIAG}/context.png", 13.5),
              E.caption(BODY, "Figure 5.1 – Context diagram of ShadowVale (source: Docs/SRS/diagrams/"
                              "context_diagram.py)"),
              E.clone(BODY, "Figure 5.1 shows ShadowVale as one system. The Windows game client, the web platform, "
                            "the backend API and the database are inside the boundary. The Solver Service is outside "
                            "it: it is a separate local optimisation process that the game calls over HTTP and that "
                            "can be replaced or stopped; when it fails or answers late, the game coordinates the squad "
                            "with its built-in greedy solver. [[Team to confirm this system boundary with the "
                            "supervisor]] Time-triggered events, such as squad replanning and telemetry retries, start "
                            "inside the system and are not drawn as external entities."),
              E.clone(BODY, "Each numbered arrow is one data flow (Table 5.3). Report 3 Section 6 specifies the "
                            "interface of each flow."),
              E.caption(BODY, "Table 5.3 – Data flows of the context diagram", keep_next=True),
              E.table(TT, ["No.", "From → To", "Data"], FLOWS, [1.3, 4.6, 9.8]))

# 5.4 ---------------------------------------------------------------
WF = [
    ("WF-01", "Publish game content and deliver it to the game", "A Designer finishes editing a content version",
     "Designer, Admin, web platform, game client",
     "A validated, approved version becomes the published version and new game sessions use it", "FE-07, FE-08"),
    ("WF-02", "Coordinate an enemy squad during an encounter", "Enemies of a squad detect the player, or the "
     "replan interval expires", "Player, game client, Solver Service",
     "Each enemy receives a tactical position within 120 ms, or the greedy fallback plan is applied",
     "FE-04, FE-05, FE-06"),
    ("WF-03", "Play the campaign and save/load progress", "The player starts a new game or loads a save",
     "Player, game client", "The player progresses through the missions and the progress is kept in a save slot",
     "FE-01, FE-02, FE-03"),
    ("WF-04", "Collect and upload telemetry", "A play session produces gameplay events", "Game client, backend",
     "Anonymous session events are stored for analysis, with retries while the backend is unreachable", "FE-09"),
    ("WF-05", "Analyze gameplay and compare AI methods", "An Analyst, Designer or Admin opens the analytics",
     "Analyst, Designer, Admin, web platform",
     "Charts and a solver comparison on the same content version and data source; solver configurations are "
     "maintained", "FE-09, FE-10"),
]
cur = E.after(cur,
              E.clone(H3, "5.4 Core Business Workflows"),
              E.clone(BODY, "The five workflows in Table 5.4 carry the main business value of the product. Report 3 "
                            "Section 4.1 draws each of them as an activity diagram with its business rules."),
              E.caption(BODY, "Table 5.4 – Core business workflows", keep_next=True),
              E.table(TT, ["ID", "Workflow", "Trigger", "Participants", "Result", "Features"], WF,
                      [1.5, 3.0, 3.0, 2.7, 3.6, 1.9]))

# 5.5 ---------------------------------------------------------------
FE = [
    ("FE-01", "Play a single-player third-person stealth-survival game: movement, combat with 5–6 weapon classes, "
              "cover, ammunition, weapon durability and repair. [[Confirm with the supervisor: the approved proposal "
              "describes a 2.5D isometric view, while Report 2 WBS 1.1 and the build use a third-person camera; the "
              "number of weapon classes is also pending]]", "OBJ-01"),
    ("FE-02", "Stealth mechanics: action-dependent noise radius, line-of-sight detection and silent takedowns.",
     "OBJ-01"),
    ("FE-03", "Survival systems: slot-based inventory, recipe-based crafting, tiered probabilistic loot, usage-based "
              "skill progression and the Safe Camp hub (quests, storage, trade, save). [[Pending scope decision: "
              "Safe Camp and trade]]", "OBJ-01"),
    ("FE-04", "Enemy AI: a six-state finite state machine per enemy (Patrol, Investigate, Spot Player, Take Cover, "
              "Suppress/Engage, Retreat) with navigation and noise-driven alerting, plus a human boss encounter.",
     "OBJ-01, OBJ-02"),
    ("FE-05", "Squad coordination engine: when the player is detected, tactical assignment is formulated as a QUBO "
              "problem and solved within a 120 ms latency budget, with an in-game greedy fallback.", "OBJ-02"),
    ("FE-06", "Interchangeable solvers behind one interface: classical baselines (greedy, genetic algorithm, simulated "
              "annealing, exact branch-and-bound) and quantum / quantum-inspired solvers (QAOA on a statevector "
              "simulator, simulated quantum annealing, QIEA), selectable per session. [[The proposal also lists tabu "
              "search, which the solver service does not implement; confirm the removal with the supervisor]]",
     "OBJ-02"),
    ("FE-07", "Content & Balancing web platform: authenticated authoring of maps, enemy archetypes, loot tables, "
              "recipes, quests and weapons with schema validation, version history, compare/rollback, "
              "review/approval and one-click publish of a content bundle.", "OBJ-03"),
    ("FE-08", "Data-driven game client: the game downloads the active content bundle at start-up and keeps working "
              "offline with the cached or built-in bundle.", "OBJ-03"),
    ("FE-09", "Telemetry & Analytics: anonymized session events are uploaded in batches and shown as difficulty "
              "heatmaps, quest funnels, weapon usage and stealth-versus-combat charts.", "OBJ-04"),
    ("FE-10", "Research evaluation: a reproducible benchmark of generated coordination instances, a deterministic "
              "replay harness and an AI-variant comparison view (capture rate, escape time, coordination score, "
              "solver latency).", "OBJ-05"),
]
h61 = E.p("6.1 Major Features", style="Heading3")
h62 = E.p("6.2 Limitations & Exclusions", style="Heading3")
h6 = E.p("6. Project Scope & Limitations", style="Heading2")
for el in [E.p(f"FE-{i:02d}:") for i in range(1, 11)]:
    E.remove(el)
E.remove(h61)
E.remove(h6)
cur = E.after(cur,
              E.clone(H3, "5.5 Major Features"),
              E.clone(BODY, "Table 5.5 lists the features of the release and the objective each one serves. Report 3 "
                            "Section 1.1 shows where each feature is specified."),
              E.caption(BODY, "Table 5.5 – Major features", keep_next=True),
              E.table(TT, ["ID", "Feature", "Objective"], FE, [1.7, 11.6, 2.4]))
E.fill(h62, "5.6 Limitations & Exclusions")
E.fill(E.p("LI-4:"), "**LI-4:** QAOA is evaluated offline on small instances only (at most 18 qubits, the limit of the "
                     "statevector simulator in the solver service); only solvers that meet the 120 ms budget are used "
                     "during gameplay.")
E.fill(E.p("LI-5:"), "**LI-5:** Third-party art and audio come from licensed or Creative Commons asset packs with "
                     "attribution; the team also creates original 3D assets.")

# ---------------------------------------------------------------- III. Declaration of AI Use
last = E.p("LI-8:")
E.after(last,
        E.clone(H1, "III. Declaration of AI Use"),
        E.clone(BODY, "Declared according to Report 2 Section 8. Tool: Claude (Anthropic). Use: restructuring this "
                      "revision to the new template; drafting Sections 5.2–5.4, the table captions and the script of "
                      "Figure 5.1 from Sections 2–4 of this report, Report 2 and the solver source code. Checked by "
                      "[[name]] on [[date]]. The team is responsible for the content. [[Add any AI use in earlier "
                      "revisions of this report]]"))

E.save(OUT)
print("ok", OUT)
