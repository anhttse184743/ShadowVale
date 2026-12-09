"""Dựng bản sửa Report 2 từ file gốc của nhóm.

Chạy:  python build_r2.py <Report2 gốc.docx> <file ra.docx>
Số UC (30), mã OBJ, AI-xx, NFR-xx lấy theo Docs/SRS/ID_Registry.md và bản sửa Report 3.
Dòng công nghệ solver đối chiếu với mã nguồn shadowvale-solver (pyproject.toml, svl_solver/solvers/registry.py, qaoa.py).
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from docx import Document  # noqa: E402

from docx_edit import Editor  # noqa: E402

SRC, OUT = sys.argv[1], sys.argv[2]
doc = Document(SRC)
E = Editor(doc)

BODY = E.p("The project is managed as a small iterative team")
H1 = E.p("II. Project Management Plan")
H2 = E.p("3. Project Deliverables", style="Heading2")
H3 = E.p("2.1 Project Process", style="Heading3")
LABEL = E.p("Quality")  # đoạn nhãn đậm trong 1.2
T_WBS, T_QUAL, T_RISK, T_TRAIN, T_DELIV, T_RACI, T_COMM, T_TOOLS = (E.tbl(i) for i in range(1, 9))
TT = T_TRAIN  # bảng mẫu cho bảng mới (4 cột, tiêu đề tô màu)

# ---------------------------------------------------------------- Record of Changes
CHANGES = [
    ("M", "Section 1.1: WBS items 4.2 and 4.4 aligned with the solver service (exact branch-and-bound instead of tabu "
          "search; QAOA on a NumPy statevector simulator)."),
    ("M", "Section 1.2: objectives OBJ-01…OBJ-05 of Report 1 Section 5.2 with their measures (Table 1.2); system test "
          "coverage changed from 37 to the 30 use cases of Report 3 Section 4.2."),
    ("M", "Section 2.2: system test cases derived from the 30 use cases of Report 3."),
    ("M", "Section 6.3: solver service technology corrected; generative AI tools added."),
    ("A", "Section 7: project monitoring, requirement change control and identifier management."),
    ("A", "Section 8: AI usage policy."),
    ("A", "Table and figure numbers with captions; declaration of AI use (Section III)."),
    ("M", "Sections 2.2 and 6.3: test tools, database and web libraries aligned with the code (WebApplicationFactory with "
          "a disposable PostgreSQL database instead of Testcontainers; React 19, React Router, axios, Tailwind CSS, ajv)."),
]
RC = E.tbl(0)
for i, (amd, desc) in enumerate(CHANGES, start=1):
    E.set_cell(RC, i, 0, "[[date]]", size=10)
    E.set_cell(RC, i, 1, amd, size=10)
    E.set_cell(RC, i, 2, "[[name]]", size=10)
    E.set_cell(RC, i, 3, desc, size=10)

# ---------------------------------------------------------------- 1.1 WBS
E.before(T_WBS, E.caption(BODY, "Table 1.1 – Work breakdown structure and estimated effort", keep_next=True))
# hàng: 0 tiêu đề, 1 nhóm 1, 2..6 = 1.1..1.5, 7 nhóm 2, ..., 13 nhóm 3, 14..17 = 3.1..3.4, 18 nhóm 4, 19..24 = 4.1..4.6
E.set_cell(T_WBS, 2, 1, "Third-person camera, player movement and collision")
E.set_cell(T_WBS, 20, 1, "Classical baselines: GA, simulated annealing, exact branch-and-bound [[replaces tabu "
                         "search of the proposal; confirm with the supervisor]]")
E.set_cell(T_WBS, 22, 1, "QAOA on a NumPy statevector simulator (small instances, at most 18 qubits)")
E.set_cell(T_WBS, 30, 1, "Safe Camp hub: quest NPC, storage, trade [[pending scope decision]]")

# ---------------------------------------------------------------- 1.2 Objectives
OBJ = [
    ("OBJ-01", "Deliver a playable single-player stealth-survival demo with 2–3 maps within 15 weeks.",
     "FE-01…FE-04 demonstrated to the supervisor; pilot playtest with at least 5 testers held.",
     "Acceptance test (Table 1.3, row 5)"),
    ("OBJ-02", "Coordinate enemy squads with a QUBO-based engine and interchangeable classical and "
               "quantum/quantum-inspired solvers.",
     "Report 3 AI-01…AI-03 met: p95 coordination latency ≤ 120 ms and 100% feasible plans.",
     "System test; benchmark"),
    ("OBJ-03", "Provide a web platform to author, validate, review and publish game content without rebuilding the "
               "game.", "FE-07 and FE-08 accepted; Report 3 NFR-08 met (a new Designer submits a change in ≤ 10 min).",
     "Acceptance test; Report 5"),
    ("OBJ-04", "Collect anonymous telemetry and present gameplay and AI analytics.",
     "FE-09 accepted; no personal data in telemetry (Report 3 BR-11).", "Acceptance test; Report 5"),
    ("OBJ-05", "Produce a reproducible experimental study that answers research questions RQ1–RQ5.",
     "Research quality targets below met; paper draft delivered on 13/12/2026 (Table 3.1, row 10).",
     "Supervisor review"),
]
ov = E.p("Overall objective:")
E.spacing(E.p("Specific targets:"), before=8)
E.after(ov,
        E.clone(BODY, "The overall objective is split into the project objectives of Report 1 Section 5.2. Table 1.2 "
                      "gives the measure by which each objective is judged at the end of the project."),
        E.caption(BODY, "Table 1.2 – Project objectives and measures", keep_next=True),
        E.table(TT, ["ID", "Objective", "Measure of success", "Checked by"], OBJ, [1.7, 5.4, 5.6, 3.0]))
E.before(T_QUAL, E.caption(BODY, "Table 1.3 – Quality targets per testing stage", keep_next=True))
E.set_cell(T_QUAL, 4, 2, "100% of the 30 use cases in Report 3 Section 4.2")
rq = E.p("Research quality:")
E.fill(rq, "**Research quality:** every solver passes the feasibility check on all benchmark instances; the QUBO energy "
           "equals the objective on every feasible assignment (automated test); results are reproducible from fixed "
           "seeds. These targets are specified as Report 3 AI-03, AI-04 and AI-05.")

# ---------------------------------------------------------------- 1.3, 2.x, 3–6 captions
E.before(T_RISK, E.caption(BODY, "Table 1.4 – Project risks", keep_next=True))
fig_cap = E.p("Figure 1 – ShadowVale development process")
E.keep_next(fig_cap.getprevious(), True)  # ảnh không tách khỏi chú thích
E.fill(fig_cap, "Figure 2.1 – ShadowVale development process", italic=True,
       size=10)
st_p = E.p("System testing: test cases derived from the 37 use cases")
E.fill(st_p, "**System testing:** test cases derived from the 30 use cases of Report 3 Section 4.2, executed on the "
             "Windows build and the deployed web platform in weeks 12–13; defects logged in GitHub Issues with "
             "severity and tracked to closure.")
rv = E.p("Reviewing:")
E.fill(rv, "**Reviewing:** every pull request needs one approving reviewer who is not the author; every report is "
           "cross-read by at least two members and by the leader before submission; the supervisor reviews the "
           "formulation and the architecture. AI-assisted work is reviewed in the same way (Section 8.3).")
E.before(T_TRAIN, E.caption(BODY, "Table 2.1 – Training plan", keep_next=True))
E.before(T_DELIV, E.caption(BODY, "Table 3.1 – Project deliverables", keep_next=True))
E.before(T_RACI, E.caption(BODY, "Table 4.1 – Responsibility assignment matrix", keep_next=True))
E.before(T_COMM, E.caption(BODY, "Table 5.1 – Communication plan", keep_next=True))
E.before(T_TOOLS, E.caption(BODY, "Table 6.1 – Tools and infrastructure", keep_next=True))
E.set_cell(T_TOOLS, 1, 1, "Unity 6 (6000.3) with URP, C# (game client); ASP.NET Core 10 Web API, EF Core (backend); "
                          "React 19 + Vite + TypeScript, React Router, axios, Tailwind CSS, ajv (web); Python 3.11, "
                          "NumPy, NetworkX, dimod and dwave-neal (D-Wave Ocean), FastAPI and Uvicorn (solver service; "
                          "QAOA is simulated with a NumPy statevector, Qiskit is an optional extra)")
# đối chiếu mã nguồn 06/12: PostgreSQL 18 cục bộ, 17 trong CI; test tích hợp dùng WebApplicationFactory + CSDL dùng một lần
E.set_cell(T_TOOLS, 2, 1, "PostgreSQL (version 18 on the development PC, 17 in CI)")
E.set_cell(T_TOOLS, 7, 1, "Unity Test Framework, xUnit with WebApplicationFactory and a disposable PostgreSQL database, "
                          "pytest, node:test; GitHub Actions")
E.set_cell(T_TRAIN, 3, 0, "React + TypeScript, React Router, axios, Tailwind CSS")
it = E.p("Integration testing:")
E.fill(it, "**Integration testing:** API tests with WebApplicationFactory against a disposable PostgreSQL database "
           "(service container in CI); contract tests that parse the same sample content bundle in Unity and in the "
           "backend; Unity ↔ sidecar tests including timeout and fallback.")
# thêm hàng công cụ AI: nhân bản hàng cuối của bảng công cụ
import copy  # noqa: E402
W = "{http://schemas.openxmlformats.org/wordprocessingml/2006/main}"
last_tr = T_TOOLS.findall(W + "tr")[-1]
new_tr = copy.deepcopy(last_tr)
last_tr.addnext(new_tr)
n = len(T_TOOLS.findall(W + "tr")) - 1
E.set_cell(T_TOOLS, n, 0, "Generative AI")
E.set_cell(T_TOOLS, n, 1, "Claude (Anthropic), ChatGPT / Codex (OpenAI), Gemini (Google), Meshy (draft 3D models); "
                          "used only as allowed by Section 8 [[confirm the tools the team actually used]]")

# ---------------------------------------------------------------- 7. Project Monitoring and Control
CR = [
    ("1. Raise", "Record the change request as a GitHub issue labelled change-request: what changes, why, and the "
                 "identifiers affected.", "Any member"),
    ("2. Analyse", "Check the impact on the identifier registry, the affected reports, the effort in Table 1.1 and "
                   "the deliverables in Table 3.1.", "Owner of the affected area (Table 4.1)"),
    ("3. Decide", "Changes inside the approved scope are decided at iteration planning. Changes to the approved "
                  "proposal (features, platforms, technology baseline) need the supervisor's approval at the weekly "
                  "meeting.", "Leader; supervisor for scope changes"),
    ("4. Record", "Write the decision, its date and the reason in the meeting minutes. Report 3 cites these minutes as "
                  "the source of business rules marked \"Team decision\".", "Leader"),
    ("5. Apply", "Update the identifier registry first, then each affected report with a Record of Changes entry; "
                 "close the issue with links to the changes.", "Owners of the affected reports"),
]
last_tools_anchor = T_TOOLS
cur = E.after(last_tools_anchor,
              E.clone(H2, "7. Project Monitoring and Control"),
              E.clone(H3, "7.1 Progress Tracking"),
              E.clone(BODY, "**Weekly:** each member updates their items on the GitHub Projects board; the leader sends "
                            "the weekly progress report (done, next, risks, blockers) before the supervisor meeting."),
              E.clone(BODY, "**Each iteration:** planned and actual effort for each WBS group of Table 1.1 are recorded "
                            "in the Report3_Project Tracking sheet at the iteration review; groups that are more than "
                            "20% over plan are discussed in the retrospective. [[Team to confirm the 20% threshold]]"),
              E.clone(BODY, "**Each milestone:** the status of every deliverable in Table 3.1 is recorded as on time or "
                            "late by a number of days, which is the measure of the milestone timeliness target in "
                            "Section 1.2."),
              E.clone(BODY, "**Every two weeks:** the risk table (Table 1.4) is reviewed; new risks are added and closed "
                            "risks are marked with the date."),
              E.clone(H3, "7.2 Requirement and Scope Change Control"),
              E.clone(BODY, "Every change to the requirements or the scope after Report 3 is submitted follows the "
                            "steps in Table 7.1."),
              E.caption(BODY, "Table 7.1 – Change control steps", keep_next=True),
              E.table(TT, ["Step", "What happens", "Who"], CR, [2.2, 10.0, 3.5]),
              E.clone(BODY, "Scope decisions still open at this revision: camera presentation, number of weapon "
                            "classes, Safe Camp and trade, the solver list (tabu search) and the system boundary of "
                            "the Solver Service (Report 1 Sections 5.3 and 5.5). [[Record the supervisor's decisions "
                            "and their dates]]"),
              E.clone(H3, "7.3 Identifier Management"),
              E.clone(BODY, "Reports 1–7 use one set of identifiers: PB, OBJ and WF (Report 1); BR, UC, FR, UI, NS, "
                            "NFR and AI (Report 3); ADR (Report 4); TC (Report 5). The registry is kept in the "
                            "repository at Docs/SRS/ID_Registry.md. An issued identifier never changes its meaning and "
                            "is never reused; a removed item is marked Deprecated with the identifier that replaces "
                            "it."))

# ---------------------------------------------------------------- 8. AI Usage Policy
TOOLS = [
    ("Claude (Anthropic)", "Drafting and restructuring report text, tables and diagram scripts from the team's own "
                           "documents and code; code and test assistance; reviewing drafts against checklists.",
     "Reports 1–7; Docs/SRS/diagrams"),
    ("ChatGPT / Codex (OpenAI)", "Code assistance; Blender scripts for rigging, animation and export.",
     "Game client; animation tools"),
    ("Gemini (Google)", "Literature lookup and second opinions in text.", "Research notes"),
    ("Meshy", "Draft 3D models that team members clean up, rig and finish.", "Characters and props"),
]
cur = E.after(cur,
              E.clone(H2, "8. AI Usage Policy"),
              E.clone(BODY, "This policy applies to every deliverable in Table 3.1: reports, source code, diagrams, game "
                            "assets, test artefacts and the research paper. Every report declares its AI use as "
                            "described in Section 8.4."),
              E.clone(H3, "8.1 Permitted Tools and Uses"),
              E.caption(BODY, "Table 8.1 – Permitted AI tools and uses", keep_next=True),
              E.table(TT, ["Tool", "Permitted use", "Typical deliverables"], TOOLS, [3.6, 8.4, 3.7]),
              E.clone(BODY, "[[Team to confirm the tools and uses; add or remove rows before submission]] A tool that "
                            "is not in Table 8.1 may be used only after the leader adds it to the table."),
              E.clone(H3, "8.2 Prohibited Uses"),
              E.clone(BODY, "• Producing or changing measured data, benchmark results, test results, playtest data or "
                            "statistics. Every number in a report comes from a recorded run, a log, a test report or "
                            "the source code."),
              E.clone(BODY, "• Inventing references, requirement identifiers, meeting decisions or quotations."),
              E.clone(BODY, "• Entering personal data of testers, account credentials, secrets or unpublished material "
                            "of the supervisor into an AI tool."),
              E.clone(BODY, "• Submitting AI output that no team member has reviewed."),
              E.clone(BODY, "• Using AI-generated text in the research paper beyond what the target venue allows. "
                            "[[Confirm the venue's policy with the supervisor]]"),
              E.clone(H3, "8.3 Review and Responsibility"),
              E.clone(BODY, "The member in charge of a deliverable (Table 4.1) is responsible for AI-assisted content "
                            "in the same way as for their own work. AI-assisted content goes through the normal review "
                            "of Section 2.2: one reviewer for code, two members and the leader for reports. The "
                            "reviewer checks identifiers against the registry (Section 7.3), numbers against their "
                            "source, and citations against the cited document."),
              E.clone(H3, "8.4 Declaration"),
              E.clone(BODY, "• Each report ends with a Declaration of AI Use that names the tool, what it was used for, "
                            "the sections affected, and who checked the result and when."),
              E.clone(BODY, "• Game assets drafted with an AI tool are listed in the credits with the tool and its "
                            "licence terms, like other third-party assets (Report 1 LI-5)."),
              E.clone(BODY, "• The research paper declares AI use as the venue requires."),
              E.clone(H3, "8.5 AI Usage Log"),
              E.clone(BODY, "The leader keeps an AI usage log on the shared Drive with the date, member, tool, task, "
                            "deliverable and section, and reviewer. Report 7 summarises the log."))

# ---------------------------------------------------------------- III. Declaration of AI Use
E.after(cur,
        E.clone(H1, "III. Declaration of AI Use"),
        E.clone(BODY, "Declared according to Section 8. Tool: Claude (Anthropic). Use: drafting Sections 7 and 8, "
                      "Table 1.2 and the corrections listed in the Record of Changes, from this report, Report 1, the "
                      "revised Report 3 and the solver source code. Checked by [[name]] on [[date]]. The team is "
                      "responsible for the content. [[Add any AI use in earlier revisions of this report]]"))

E.save(OUT)
print("ok", OUT)
