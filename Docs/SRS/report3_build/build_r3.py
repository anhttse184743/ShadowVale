"""Build Report 3 revised Section 3 (Business Rules) and Section 4.2 (Use Cases) as .docx."""
import re
import sys

from docx import Document
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_COLOR_INDEX, WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor, Inches

OUT = sys.argv[1]
DIAG = sys.argv[2]

doc = Document()
sec = doc.sections[0]
sec.page_width, sec.page_height = Cm(21.0), Cm(29.7)
sec.left_margin = sec.top_margin = sec.bottom_margin = Cm(2.54)
sec.right_margin = Cm(2.5)

st = doc.styles
st["Normal"].font.name = "Calibri"
st["Normal"].font.size = Pt(11)
st["Normal"].paragraph_format.space_after = Pt(6)
for name, size in (("Heading 1", 16), ("Heading 2", 14), ("Heading 3", 12), ("Heading 4", 11)):
    s = st[name]
    s.font.name = "Calibri"
    s.font.size = Pt(size)
    s.font.bold = True
    s.font.color.rgb = RGBColor(0, 0, 0)
    rf = s.element.get_or_add_rPr().find(qn("w:rFonts"))
    if rf is None:
        rf = OxmlElement("w:rFonts")
        s.element.get_or_add_rPr().append(rf)
    for a in ("w:ascii", "w:hAnsi", "w:cs", "w:eastAsia"):
        rf.set(qn(a), "Calibri")
    for a in ("w:asciiTheme", "w:hAnsiTheme", "w:cstheme", "w:eastAsiaTheme"):
        if rf.get(qn(a)) is not None:
            del rf.attrib[qn(a)]
    s.paragraph_format.space_before = Pt(12)
    s.paragraph_format.space_after = Pt(6)
    s.paragraph_format.keep_with_next = True
cap = st["Caption"]
cap.font.name = "Calibri"
cap.font.size = Pt(10)
cap.font.italic = True
cap.font.bold = False
cap.font.color.rgb = RGBColor(0, 0, 0)

PH = re.compile(r"\[\[(.+?)\]\]")


def runs(par, text, bold=False, size=None):
    """Add text; segments in [[...]] become yellow-highlighted placeholders."""
    pos = 0
    for m in PH.finditer(text):
        if m.start() > pos:
            r = par.add_run(text[pos:m.start()])
            r.bold = bold
            if size:
                r.font.size = size
        r = par.add_run("[" + m.group(1) + "]")
        r.bold = bold
        r.font.highlight_color = WD_COLOR_INDEX.YELLOW
        if size:
            r.font.size = size
        pos = m.end()
    if pos < len(text):
        r = par.add_run(text[pos:])
        r.bold = bold
        if size:
            r.font.size = size


def para(text, style=None):
    p = doc.add_paragraph(style=style)
    runs(p, text)
    return p


_CNT = {"Table": 0, "Figure": 0}


def caption(text, keep_next=False):
    m = re.match(r"^(Table|Figure) 4\.\d+ ", text)
    if m:  # đánh số lại theo thứ tự xuất hiện trong mục 4
        _CNT[m.group(1)] += 1
        text = re.sub(r"^(Table|Figure) 4\.\d+", f"{m.group(1)} 4.{_CNT[m.group(1)]}", text)
    p = doc.add_paragraph(style="Caption")
    runs(p, text)
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.keep_with_next = keep_next
    return p


def shade(cell, hex_fill):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:color"), "auto")
    shd.set(qn("w:fill"), hex_fill)
    tcPr.append(shd)


def set_repeat_header(row):
    trPr = row._tr.get_or_add_trPr()
    el = OxmlElement("w:tblHeader")
    el.set(qn("w:val"), "true")
    trPr.append(el)


def cell_text(cell, value, bold=False, size=Pt(10)):
    """value: str or list of str (each list item a paragraph)."""
    items = value if isinstance(value, list) else [value]
    cell.paragraphs[0].text = ""
    for i, item in enumerate(items):
        p = cell.paragraphs[0] if i == 0 else cell.add_paragraph()
        p.paragraph_format.space_after = Pt(2)
        runs(p, item, bold=bold, size=size)


def table(headers, rows, widths_cm, header_fill="D9E2F3"):
    t = doc.add_table(rows=1, cols=len(headers))
    t.style = "Table Grid"
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    t.autofit = False
    for i, h in enumerate(headers):
        c = t.rows[0].cells[i]
        cell_text(c, h, bold=True)
        for hp in c.paragraphs:  # không để hàng tiêu đề nằm một mình cuối trang
            hp.paragraph_format.keep_with_next = True
        shade(c, header_fill)
    set_repeat_header(t.rows[0])
    for r in rows:
        cells = t.add_row().cells
        for i, v in enumerate(r):
            cell_text(cells[i], v)
    for row in t.rows:
        trPr = row._tr.get_or_add_trPr()
        cs = OxmlElement("w:cantSplit")
        cs.set(qn("w:val"), "true")
        trPr.append(cs)
        for i, w in enumerate(widths_cm):
            row.cells[i].width = Cm(w)
    return t


def spec(uc):
    t = doc.add_table(rows=0, cols=2)
    t.style = "Table Grid"
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    t.autofit = False
    order = [
        ("Use case", "name"), ("Primary actor", "actor"), ("Secondary actors", "secondary"),
        ("Description", "desc"), ("Trigger", "trigger"), ("Preconditions", "pre"),
        ("Postconditions", "post"), ("Normal flow", "flow"), ("Alternative flows", "alt"),
        ("Exceptions", "exc"), ("Business rules", "br"), ("Related requirements", "rel"),
    ]
    for label, key in order:
        val = uc.get(key, "None.")
        cells = t.add_row().cells
        cell_text(cells[0], label, bold=True)
        shade(cells[0], "F2F2F2")
        if key == "flow":
            val = [f"{i}. {s}" for i, s in enumerate(val, 1)]
        cell_text(cells[1], val, bold=(key == "name"))
    for row in t.rows:
        trPr = row._tr.get_or_add_trPr()
        cs = OxmlElement("w:cantSplit")
        cs.set(qn("w:val"), "true")
        trPr.append(cs)
        row.cells[0].width = Cm(3.6)
        row.cells[1].width = Cm(12.3)
    return t


# =====================================================================
# Section 3
# =====================================================================

# =====================================================================
# Record of Changes, Sections 1 and 2
# =====================================================================
from rest_data import CHANGES, SCOPE, GLOSSARY, ACTORS, STAKEHOLDERS, CONSTRAINTS, AI_DECL  # noqa: E402


def fig_front(fname, cap_text, width_cm=15.5):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.keep_with_next = True
    p.add_run().add_picture(f"{DIAG}/{fname}", width=Cm(width_cm))
    caption(cap_text)


doc.add_heading("Record of Changes", level=1)
para("Entries for this submission; add them to the template's Record of Changes table. A = Added, M = Modified, "
     "D = Deleted.")
table(["Date", "A*, M, D", "In charge", "Change description"], CHANGES, [2.2, 1.6, 2.6, 9.5])

h = doc.add_heading("1. Product Overview", level=1)
h.paragraph_format.page_break_before = True
doc.add_heading("1.1 Purpose and Scope", level=2)
para("This document specifies the requirements of ShadowVale: a single-player stealth-survival game whose enemy "
     "squads are coordinated by a QUBO-based engine with interchangeable solvers, together with a web platform "
     "for content authoring and analytics and an anonymous telemetry service. The release scope is the one defined "
     "in Report 1 Section 5: the problems PB-01 to PB-04 and the objectives OBJ-01 to OBJ-05 (Section 5.2) "
     "and the major features FE-01 to FE-10 (Section 5.5). Table 1.1 shows where each feature is specified.")
caption("Table 1.1 – Release scope and where it is specified", keep_next=True)
table(["Feature", "Summary", "Specified in", "Note"], SCOPE, [1.6, 6.0, 4.2, 4.1])
para("Out of scope, following Report 1 Section 5.6: multiplayer, console and mobile versions; player accounts, "
     "payment, leaderboards and social features; large-scale reinforcement learning and procedural level generation. "
     "Additional maps, a larger arsenal, real quantum hardware runs and a human A/B experiment are extensions unless "
     "the supervisor approves them.").paragraph_format.space_before = Pt(8)
doc.add_heading("1.2 Glossary", level=2)
para("Business terms used in this document. Technical terms of the design belong in Report 4.")
caption("Table 1.2 – Glossary", keep_next=True)
table(["Term", "Meaning"], GLOSSARY, [3.6, 12.3])
doc.add_heading("1.3 Context Diagram", level=2)
para("The context diagram of Report 1 Section 5.3 is reused here. Section 6 lists every numbered data flow.")
fig_front("context.png", "Figure 1.1 – Context diagram of ShadowVale (from Report 1)")

h = doc.add_heading("2. Actors and Stakeholders", level=1)
h.paragraph_format.page_break_before = True
doc.add_heading("2.1 Actors", level=2)
para("Actors are roles, not people. The backend, database and web front end are parts of the system, not actors.")
caption("Table 2.1 – Actors", keep_next=True)
table(["Actor", "Type", "Description", "Use cases"], ACTORS, [3.0, 2.8, 6.0, 4.1])
doc.add_heading("2.2 Stakeholders Who Are Not Actors", level=2)
caption("Table 2.2 – Stakeholders", keep_next=True)
table(["Stakeholder", "Interest", "How this document addresses it"], STAKEHOLDERS, [3.6, 5.0, 7.3])

doc.add_heading("3. Business Rules", level=1).paragraph_format.page_break_before = True
para("This section defines the business rules that the workflows (Section 4.1), use cases (Section 4.2), "
     "functional requirements (Section 4.3) and state transitions (Section 4.4) refer to. Each rule is one "
     "sentence. The Type column follows the classification of Wiegers and Beatty (Software Requirements, "
     "3rd ed.): Fact, Constraint, Action enabler, Inference and Computation. The Source column names the "
     "document that the rule comes from; rules marked Team decision are recorded in the project meeting "
     "minutes [[minutes reference]].")
para("Rule identifiers are stable. A withdrawn rule keeps its row so that references in earlier revisions "
     "can be traced, and new rules take the next free number.")

BR = [
    ("BR-01", "Content", "A content version can be submitted or published only if its bundle passes schema, value-range and same-version reference validation.", "Constraint", "Report 1 FE-07"),
    ("BR-02", "Account", "Only an Admin can approve, reject, publish or roll back a content version.", "Action enabler", "Report 1 FE-07, LI-7"),
    ("BR-03", "Content", "A version can be published only from the Approved state with a bundle checksum unchanged since validation.", "Constraint", "Report 1 FE-07"),
    ("BR-04", "Content", "At most one content version is Published at any time.", "Constraint", "Report 1 FE-07"),
    ("BR-05", "Content", "A published content snapshot is never modified; changes require a new Draft or clone.", "Constraint", "Team decision"),
    ("BR-06", "Delivery", "A game session uses exactly one compatible content snapshot taken from the remote, cached or built-in source.", "Constraint", "Report 1 FE-08"),
    ("BR-07", "AI", "Each participating enemy receives exactly one tactical target, and no exclusive target is assigned to two enemies.", "Constraint", "Report 1 FE-05"),
    ("BR-08", "AI", "A coordination request that has no valid plan within 120 ms is solved by the local greedy solver.", "Action enabler", "Report 1 FE-05"),
    ("BR-09", "AI", "A plan that is obsolete or infeasible on arrival is discarded and not applied.", "Constraint", "Team decision"),
    ("BR-10", "AI", "Every coordination result records the requested solver, the solver actually used and the fallback reason if any.", "Fact", "Report 1 FE-10; Report 2 §1.2"),
    ("BR-11", "Telemetry", "Telemetry stores only anonymous install and session IDs and never names, email addresses, free text or hardware identifiers.", "Constraint", "Report 1 FE-09, LI-6"),
    ("BR-12", "Telemetry", "Re-uploading an accepted session or event does not duplicate counts, events or coordination results.", "Constraint", "Team decision"),
    ("BR-13", "AI", "An AI comparison groups only observations with the same content version, data source and solver configuration.", "Constraint", "Report 1 FE-10"),
    ("BR-14", "AI", "A benchmark run with the same seed and parameters reproduces the same problem instance.", "Fact", "Report 2 §1.2"),
    ("BR-15", "Account", "Each web account has exactly one role: Admin, Designer or Analyst.", "Constraint", "Report 1 LI-7"),
    ("BR-16", "Game", "Tutorial checkpoints never write to campaign save slots.", "Constraint", "Team decision"),
    ("BR-17", "Game", "While a dialogue, cinematic, healing, reload or mission lock is active, conflicting player actions are rejected and objectives do not advance.", "Constraint", "Team decision"),
    ("BR-18", "Game", "On Map 1, manual or quick saving is blocked while an alerted or living guard is within 18 m of the player.", "Constraint", "Team decision"),
    ("BR-19", "Game", "Inventory, loot, crafting, trade and repair operations never create or remove items except through a committed generation, consumption or exchange.", "Constraint", "Team decision"),
    ("BR-20", "Game", "A silent takedown requires a living, unaware target approached from behind within [[distance]] m with an unobstructed path.", "Action enabler", "Approved proposal §3.1.c; Report 1 FE-02"),
    ("BR-21", "Game", "Shooting XP is awarded for qualifying lethal gun hits, Stealth XP for eligible takedowns and Engineering XP for paid full repairs.", "Computation", "Report 1 FE-03"),
    ("BR-22", "—", "Withdrawn in this revision: the former statement described scope (now in Section 1.1); the trade rule is BR-36.", "—", "—"),
    ("BR-23", "Content", "A content change with a missing or outdated revision number is rejected without any change.", "Constraint", "Team decision"),
    ("BR-24", "Account", "Web accounts are created only by an Admin; public registration is not available.", "Constraint", "Report 1 LI-7"),
    ("BR-25", "AI", "A new or cloned solver configuration starts inactive.", "Constraint", "Team decision"),
    ("BR-26", "Account", "Only an Admin or Analyst can create, change or activate a solver configuration.", "Action enabler", "Team decision"),
    ("BR-27", "Account", "Only an Admin or Analyst can export raw analytics datasets.", "Action enabler", "Team decision"),
    ("BR-28", "Content", "Publishing or rolling back a version archives the previously published version.", "Inference", "Report 1 FE-07"),
    ("BR-29", "Delivery", "Invalid remote content never replaces the last valid cached bundle.", "Constraint", "Report 1 FE-08"),
    ("BR-30", "AI", "Each AI comparison states whether fallback observations are included or excluded.", "Constraint", "Report 1 FE-10"),
    ("BR-31", "Account", "A deactivated account cannot sign in, and its authored content and history are retained.", "Constraint", "Team decision"),
    ("BR-32", "Game", "On Map 2, manual or quick saving is blocked during dialogue, reload, healing or chapter locks.", "Constraint", "Team decision"),
    ("BR-33", "Game", "A failed save write leaves the previous completed save unchanged.", "Constraint", "Approved proposal §3.1.c"),
    ("BR-34", "Game", "An action on a dead target awards no XP and no repeat loot.", "Constraint", "Team decision"),
    ("BR-35", "Game", "Failing a mission rolls back the Shooting and Stealth XP earned in that attempt, while paid Engineering XP is kept.", "Computation", "Team decision"),
    ("BR-36", "Game", "A trade either completes in full or changes neither the inventory nor the payment.", "Constraint", "Report 1 FE-03 [[pending scope decision]]"),
    ("BR-37", "Account", "An Admin cannot deactivate or demote their own account.", "Constraint", "Team decision"),
    ("BR-38", "Account", "Changing an account's role, active state or password revokes all of its active sessions.", "Action enabler", "Team decision"),
    ("BR-39", "AI", "A solver configuration referenced by any result cannot be deleted or have its algorithm parameters changed.", "Constraint", "Report 1 FE-06"),
    ("BR-40", "AI", "All active solver configurations use the same time budget and QUBO weights.", "Constraint", "Report 1 FE-06"),
    ("BR-41", "Telemetry", "A session upload larger than 2 MiB is rejected as a permanent error.", "Constraint", "Team decision"),
    ("BR-42", "Telemetry", "The client keeps at most 50 pending telemetry sessions and reports every session it drops.", "Constraint", "Team decision"),
    ("BR-43", "Game", "The player bag has 40 cells arranged in an 8 by 5 grid.", "Fact", "Team decision"),
    ("BR-44", "Game", "The campaign has three manual save slots, one quick slot and one separate exit autosave.", "Fact", "Team decision"),
    ("BR-45", "Content", "A content code cannot change after its record is created.", "Constraint", "Team decision"),
    ("BR-46", "Content", "A content record that another record references cannot be deleted.", "Constraint", "Team decision"),
    ("BR-47", "Content", "Content can be edited only while its version is Draft or Rejected.", "Constraint", "Team decision"),
    ("BR-48", "Content", "Rejecting a content version requires a non-blank review note.", "Constraint", "Team decision"),
    ("BR-49", "Content", "Rolling back a published version requires a non-blank reason.", "Constraint", "Team decision"),
    ("BR-50", "Content", "Only a version that was published before can be a rollback target.", "Constraint", "Team decision"),
    ("BR-51", "Game", "A weapon whose condition is zero cannot fire until it is repaired.", "Constraint", "Report 1 FE-01"),
    ("BR-52", "AI", "The boss calls reinforcements when its health falls below 50%.", "Action enabler", "Approved proposal §3.1.c"),
    ("BR-53", "Game", "A save that fails envelope or version validation is never partially restored.", "Constraint", "Team decision"),
    ("BR-54", "Content", "A content record is saved only if every field is within its allowed range and every reference points to a record in the same version.", "Constraint", "Team decision"),
]
caption("Table 3.1 – Business rules", keep_next=True)
table(["ID", "Area", "Rule", "Type", "Source"], BR, [1.5, 2.1, 6.9, 2.3, 3.1])


def figure(fname, cap_text, width_cm=15.5):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.keep_with_next = True
    p.add_run().add_picture(f"{DIAG}/{fname}", width=Cm(width_cm))
    caption(cap_text)


# =====================================================================
# Section 4.1
# =====================================================================
doc.add_heading("4. Functional Requirements", level=1)
para("This section specifies what the system does. Section 4.1 shows the business workflows as activity diagrams, "
     "Section 4.2 the actors' use cases, Section 4.3 the functional requirements with their acceptance criteria and "
     "the authorization matrix, Section 4.4 the state machines of the main business objects, Section 4.5 the "
     "functions without a screen and Section 4.6 the requirements on the AI coordination.")
doc.add_heading("4.1 Business Workflows", level=2)
para("Each core workflow defined in Report 1 Section 5.4 (WF-01 to WF-05) is shown as a UML "
     "activity diagram with one swimlane per actor or system. Every decision node is labelled with its guard and "
     "the business rule from Section 3 that decides it. Exception branches end in their own activity final node so "
     "that the main flow stays readable. The diagram source is kept in the repository at "
     "Docs/SRS/diagrams/activity_diagrams.py.")
WFS = [
    ("4.1.1 WF-01 Publish Game Content",
     "A Designer edits and validates a Draft, an Admin reviews and publishes it, and the next game session picks "
     "up the published bundle. Rolling back to an earlier version uses the same publication step and is "
     "specified in UC-17.",
     [("act_wf01.png", "Figure 4.1 – Activity diagram of WF-01 Publish game content", 14.0)]),
    ("4.1.2 WF-02 Coordinate an Enemy Squad",
     "When an enemy detects the player, the game client builds a QUBO problem and solves it with the configured "
     "solver. A late, missing or invalid answer falls back to the local greedy solver, and the Timer restarts the "
     "cycle while the encounter lasts.",
     [("act_wf02.png", "Figure 4.2 – Activity diagram of WF-02 Coordinate an enemy squad", 13.5)]),
    ("4.1.3 WF-03 Play the Campaign and Save Progress",
     "The player starts or loads a campaign, plays and saves progress. A save is refused while a map-specific "
     "restriction applies, and a failed write keeps the previous save.",
     [("act_wf03.png", "Figure 4.3 – Activity diagram of WF-03 Play the campaign and save progress", 11.5)]),
    ("4.1.4 WF-04 Collect and Upload Telemetry",
     "The game client records allowed telemetry events, queues finished sessions on disk and uploads them. Network "
     "and server failures are retried after a backoff interval; sessions the backend rejects are quarantined and "
     "reported instead of being retried.",
     [("act_wf04.png", "Figure 4.4 – Activity diagram of WF-04 Collect and upload telemetry", 11.5)]),
    ("4.1.5 WF-05 Analyze Gameplay and Compare AI Methods",
     "Web users read gameplay and AI comparison data (Figure 4.5). Analysts and Admins also maintain the solver "
     "configurations that the comparison depends on (Figure 4.6).",
     [("act_wf05a.png", "Figure 4.5 – Activity diagram of WF-05: analyze gameplay and compare AI methods", 15.5),
      ("act_wf05b.png", "Figure 4.6 – Activity diagram of WF-05: manage solver configurations", 11.0)]),
]
for head, text, figs in WFS:
    h = doc.add_heading(head, level=3)
    h.paragraph_format.page_break_before = True  # tiêu đề, đoạn mô tả và hình nằm cùng một trang
    para(text)
    for fname, cap_text, wcm in figs:
        figure(fname, cap_text, wcm)

# =====================================================================
# Section 4.2
# =====================================================================
doc.add_heading("4.2 Use Cases", level=2)
para("The use cases are grouped by subsystem in three diagrams. Authenticated User is the parent role of "
     "Designer, Admin and Analyst; a use case linked to Authenticated User is available to all three roles. "
     "Timer starts the periodic replanning of an enemy squad, and the Solver Service is the external "
     "optimisation service that the game calls during coordination. The diagram source is kept in the "
     "repository at Docs/SRS/diagrams/uc_diagrams.py.")

doc.add_heading("4.2.1 Use Case Diagrams", level=3)
figure("uc_web_content.png", "Figure 4.7 – Web platform use cases: content and accounts")
figure("uc_web_analytics.png", "Figure 4.8 – Web platform use cases: analytics and solver configuration")
figure("uc_game.png", "Figure 4.9 – Game client use cases")

doc.add_heading("4.2.2 Use Case List", level=3)
UCL = [
    ("UC-01", "Log In to Web Platform", "Guest", "—", "Sign in with a username or email and password and open the workspace of the account's role."),
    ("UC-02", "Log Out of Web Platform", "Authenticated User", "—", "End the current web session and return to the login screen."),
    ("UC-03", "Author Game Content", "Designer", "WF-01", "Create or clone a Draft and edit its items, weapons, consumables, skills, loot tables, enemy types, maps, recipes and quests."),
    ("UC-04", "View Version History", "Designer, Admin", "WF-01", "List content versions with their status, author and dates."),
    ("UC-05", "Compare Content Versions", "Designer, Admin", "WF-01", "Show field differences between two versions by content code."),
    ("UC-06", "Submit Content for Review", "Designer", "WF-01", "Send a validated Draft to Admin review and lock it for editing."),
    ("UC-14", "Review Content Version", "Admin", "WF-01", "Approve or reject an InReview version with a review note."),
    ("UC-15", "Publish Content Version", "Admin", "WF-01", "Make an Approved version the active content and archive the previous one."),
    ("UC-16", "Validate Content Bundle", "Designer; included by UC-06 and UC-15", "WF-01", "Check the schema, value ranges and references of a version's bundle."),
    ("UC-17", "Roll Back Published Version", "Admin", "WF-01", "Reactivate a previously published version with a reason."),
    ("UC-18", "Manage Web Accounts", "Admin", "—", "Create, update, deactivate and reactivate accounts and reset passwords."),
    ("UC-22", "View Difficulty Heatmap", "Analyst, Designer, Admin", "WF-05", "Show death and detection events of one map as a spatial heatmap."),
    ("UC-23", "Analyze Gameplay Metrics", "Analyst, Designer, Admin", "WF-05", "Show the mission funnel, weapon usage and stealth/combat distribution."),
    ("UC-24", "Compare AI Methods", "Analyst, Designer, Admin", "WF-05", "Compare solver outcomes on the same content version and data source."),
    ("UC-25", "Manage Solver Configurations", "Analyst, Admin", "WF-05", "Create, clone, activate, rename or deactivate solver configurations."),
    ("UC-26", "Start New Game", "Player", "WF-03", "Start a campaign with or without the tutorial."),
    ("UC-27", "Load Saved Game", "Player", "WF-03", "Restore a compatible save and its scene."),
    ("UC-28", "Save Game", "Player", "WF-03", "Store campaign progress in a save slot."),
    ("UC-29", "Explore Map", "Player", "WF-03", "Move through a map, follow objectives and interact with mission objects."),
    ("UC-30", "Engage Enemies", "Player", "WF-02", "Aim, fire and reload during combat."),
    ("UC-31", "Fight Enemy Squad", "Player", "WF-02", "Fight or evade a squad whose positions are coordinated."),
    ("UC-32", "Coordinate Enemy Squad", "Timer; included by UC-31", "WF-02", "Assign tactical targets to a squad by solving a QUBO problem."),
    ("UC-33", "Perform Silent Takedown", "Player", "—", "Eliminate an unaware enemy silently from behind."),
    ("UC-34", "Take Cover", "Player", "WF-02", "Use obstacles to block enemy fire."),
    ("UC-35", "Craft Item", "Player", "—", "Turn materials into a recipe output."),
    ("UC-36", "Repair Weapon", "Player", "—", "Spend materials to restore weapon condition."),
    ("UC-37", "Trade with NPC", "Player", "—", "Exchange items with a trader. [[pending scope decision]]"),
    ("UC-38", "View Skill Progress", "Player", "—", "Show Shooting, Engineering and Stealth levels and progress."),
    ("UC-39", "Change Own Password", "Authenticated User", "—", "Replace the account password after confirming the current one."),
    ("UC-40", "Manage Inventory", "Player", "—", "Move, stack, split, equip and drop items in the bag."),
]
caption("Table 4.1 – Use case list", keep_next=True)
table(["ID", "Use case", "Primary actor", "Workflow", "Description"], UCL, [1.5, 3.5, 3.2, 2.0, 5.7])

p_w = para("Earlier revisions split content editing and account management into one use case per data type or "
     "operation. These identifiers are withdrawn and not reused:")
p_w.paragraph_format.space_before = Pt(10)
caption("Table 4.2 – Withdrawn use case identifiers", keep_next=True)
table(["Withdrawn ID", "Former name", "Now part of"], [
    ("UC-07", "Create Recipe", "UC-03"), ("UC-08", "Edit Loot Entries", "UC-03"),
    ("UC-09", "Edit Enemy Stats", "UC-03"), ("UC-10", "Edit Weapons Stats", "UC-03"),
    ("UC-11", "Edit Skill Stats", "UC-03"), ("UC-12", "Edit Loot tables", "UC-03"),
    ("UC-13", "Edit Consumables Stats", "UC-03"), ("UC-19", "Update User", "UC-18"),
    ("UC-20", "Delete User", "UC-18"), ("UC-21", "Restore Previous User", "UC-18"),
], [3.0, 7.0, 5.9])

doc.add_heading("4.2.3 Use Case Specifications", level=3)
para("The use cases of the core workflows WF-01, WF-02, WF-03 and WF-05 are specified below. Each exception "
     "names the business rule from Section 3 that causes it. Message codes (MSGxx) refer to the message list "
     "in Section 5.4. The remaining use cases are specified by their functional "
     "requirements in Section 4.3.")

SPECS = [
    # ---------------- WF-01 ----------------
    dict(name="UC-03 Author Game Content", actor="Designer", secondary="None.",
         desc="The Designer creates or clones a Draft content version and edits its records: items, weapons, consumables, skills, loot tables and entries, enemy types, maps, recipes and quests.",
         trigger="The Designer chooses New Draft or Clone, or edits a record in Content authoring (UI-12).",
         pre="The Designer is signed in (UC-01). The version to edit is Draft or Rejected.",
         post="The Draft is saved with a new revision number, its earlier validation result and checksum are cleared, and published snapshots are unchanged.",
         flow=["The Designer opens Content authoring and selects a Draft, or chooses New Draft or Clone from a source version.",
               "The system creates the Draft; for a clone it copies the source with new record IDs and remapped internal references.",
               "The Designer edits version metadata or a content record.",
               "The Designer saves the change.",
               "The system checks field ranges, same-version references and the expected revision number.",
               "The system saves the change, increases the revision number, clears the previous validation result and shows MSG05."],
         alt=["A1 (step 3) The version is Rejected: on the first save the system returns it to Draft, then continues at step 5.",
              "A2 (step 3) The Designer deletes a record that no other record references: the system removes it at step 6."],
         exc=["E1 (step 5) A field is out of range or a reference points to a missing record: the system marks each field with MSG02 and saves nothing (BR-54).",
              "E2 (step 5) The revision number is missing or outdated: the system shows MSG08 and saves nothing (BR-23).",
              "E3 (step 3) The version is InReview, Approved or Published: the system opens it read-only (BR-47, BR-05).",
              "E4 (step 5) The Designer changes the code of an existing record: the system rejects the change (BR-45).",
              "E5 (step 5) The Designer deletes a record that another record references: the system rejects the deletion (BR-46)."],
         br="BR-05, BR-23, BR-45, BR-46, BR-47, BR-54", rel="FR-C01, FR-C07; UI-12"),
    dict(name="UC-16 Validate Content Bundle", actor="Designer", secondary="None. Also included by UC-06 and UC-15.",
         desc="The system checks a content version's bundle before it can be submitted or published.",
         trigger="The Designer chooses Validate in Content authoring (UI-12), or UC-06 or UC-15 reaches its validation step.",
         pre="The version exists and its current revision number is known.",
         post="On success the validation time and bundle checksum are stored with a new revision number. On failure the version is unchanged and an error report is shown.",
         flow=["The system builds a canonical bundle from the version.",
               "The system checks the JSON schema, the allowed value ranges and that every reference points to a record in the same version.",
               "The system checks the content rules, including exactly one Safe Camp definition.",
               "The system stores the validation time and bundle checksum, increases the revision number and reports success."],
         alt=["A1 (step 1) Called from UC-06 or UC-15 on an already validated version: the system compares the stored checksum with the current bundle and returns the result without a new revision."],
         exc=["E1 (step 2–3) One or more checks fail: the system lists each error with item code and field (MSG06) and stores no checksum (BR-01).",
              "E2 (step 1) The revision number is missing or outdated: the system shows MSG08 (BR-23)."],
         br="BR-01, BR-23", rel="FR-C02; NS-03; UI-12"),
    dict(name="UC-06 Submit Content for Review", actor="Designer", secondary="None.",
         desc="The Designer sends a validated Draft to the Admin for review.",
         trigger="The Designer chooses Submit for Review in Content authoring (UI-12).",
         pre="The version is Draft and has been validated (UC-16) at its current revision.",
         post="The version is InReview, its submission time is recorded and its content can no longer be edited.",
         flow=["The Designer chooses Submit for Review.",
               "The system includes UC-16 to confirm that the bundle checksum still matches the validated checksum.",
               "The system changes the status to InReview, records the submission time and locks the content.",
               "The system confirms the submission."],
         alt="None.",
         exc=["E1 (step 2) The version was not validated, or its content changed after validation: the system refuses and asks the Designer to validate again (BR-01).",
              "E2 (step 2) The revision number is missing or outdated: the system shows MSG08 (BR-23).",
              "E3 (step 1) The version is not Draft: the system refuses the submission (BR-47)."],
         br="BR-01, BR-23, BR-47", rel="FR-C09; UI-12"),
    dict(name="UC-14 Review Content Version", actor="Admin", secondary="None.",
         desc="The Admin inspects a submitted version and approves or rejects it.",
         trigger="The Admin opens an InReview version in Reviews (UI-14).",
         pre="The Admin is signed in. The version is InReview.",
         post="The version is Approved or Rejected, its revision number increases, and the reviewer, time and note are recorded.",
         flow=["The Admin opens Reviews and selects an InReview version.",
               "The system shows its metadata, validated snapshot and differences from the parent or a selected version.",
               "The Admin chooses Approve and may enter a note.",
               "The system checks the state and revision number, then records the reviewer, time, note and the Approved status."],
         alt=["A1 (step 3) The Admin chooses Reject and enters a note: the system records the Rejected status; the Designer can edit the version again (UC-03, A1)."],
         exc=["E1 (A1) The rejection note is blank: the system shows MSG20 and changes nothing (BR-48).",
              "E2 (step 1) A Designer or Analyst calls the review action: the system shows MSG10 (BR-02).",
              "E3 (step 4) The revision number is outdated or the version is no longer InReview: the system shows MSG08 (BR-23)."],
         br="BR-02, BR-23, BR-48", rel="FR-C03; UI-14"),
    dict(name="UC-15 Publish Content Version", actor="Admin", secondary="None.",
         desc="The Admin makes an Approved version the active content that new game sessions download.",
         trigger="The Admin chooses Publish for an Approved version in Versions (UI-13).",
         pre="The Admin is signed in. The version is Approved and its current revision number is known.",
         post="Exactly one version is Published, the previous one is Archived, and a publication history entry exists. Missions already running keep their snapshot.",
         flow=["The Admin selects an Approved version and chooses Publish.",
               "The system shows the target, the current published version and their differences, and asks for confirmation.",
               "The Admin confirms.",
               "The system includes UC-16 to confirm that the approved bundle is valid and unchanged.",
               "In one transaction the system archives the current Published version, sets the target to Published and writes the publication history.",
               "The system shows MSG07."],
         alt=["A1 (step 5) No version has been published yet: the system only sets the target to Published.",
              "A2 (step 3) The Admin cancels: nothing changes."],
         exc=["E1 (step 4) The version is not Approved or its checksum changed after approval: the system refuses (BR-03).",
              "E2 (step 4) The bundle is invalid: the system shows MSG06 and refuses (BR-01).",
              "E3 (step 5) The revision number is outdated: the system shows MSG08 (BR-23).",
              "E4 (step 5) The database transaction fails: nothing is committed and the previous Published version stays active (BR-04).",
              "E5 (step 1) A Designer or Analyst calls Publish: the system shows MSG10 (BR-02)."],
         br="BR-01, BR-02, BR-03, BR-04, BR-06, BR-23, BR-28", rel="FR-C04; NS-13; UI-13"),
    dict(name="UC-17 Roll Back Published Version", actor="Admin", secondary="None.",
         desc="The Admin makes a previously published version active again.",
         trigger="The Admin selects an archived, previously published version in Versions (UI-13) and chooses Roll back.",
         pre="The Admin is signed in. The target version is Archived and was published before.",
         post="The target is Published, the replaced version is Archived, the target snapshot is unchanged and the history entry records the reason.",
         flow=["The Admin selects a previously published Archived version and chooses Roll back.",
               "The system asks for a reason.",
               "The Admin enters the reason and confirms.",
               "The system checks that the target snapshot checksum is unchanged.",
               "In one transaction the system archives the current Published version, sets the target to Published and writes the history with the reason.",
               "The system shows MSG09."],
         alt=["A1 (step 3) The Admin cancels: nothing changes."],
         exc=["E1 (step 3) The reason is blank: the system shows MSG21 (BR-49).",
              "E2 (step 1) The target was never published, for example a Draft archived by deletion: the system refuses (BR-50).",
              "E3 (step 5) The revision number is outdated: the system shows MSG08 (BR-23).",
              "E4 (step 5) The database transaction fails: the previous Published version stays active (BR-04).",
              "E5 (step 1) A Designer or Analyst calls Roll back: the system shows MSG10 (BR-02)."],
         br="BR-02, BR-04, BR-05, BR-23, BR-28, BR-49, BR-50", rel="FR-C06; NS-13; UI-13"),
    # ---------------- WF-02 ----------------
    dict(name="UC-31 Fight Enemy Squad", actor="Player", secondary="Solver Service (through UC-32).",
         desc="The player fights or evades a squad of enemies whose tactical positions are coordinated.",
         trigger="An enemy of a squad detects the player by sight or noise.",
         pre="A mission is running with a squad of living enemies.",
         post="Enemy states and positions are valid and every coordination result is recorded.",
         flow=["An enemy detects the player and changes from Patrol or Investigate to SpotPlayer.",
               "The system includes UC-32 to assign tactical targets to the squad.",
               "The enemies move to their targets, take cover and engage.",
               "The player fights (UC-30), takes cover (UC-34) or evades.",
               "When the tactical situation changes or the replan cooldown ends, the system runs UC-32 again.",
               "The encounter ends when the squad is defeated, retreats or loses the player."],
         alt=["A1 (step 3) A badly damaged enemy changes to Retreat.",
              "A2 (step 3) The squad includes the boss: the boss relocates and throws cover-breaking grenades, and calls reinforcements when its health falls below 50%."],
         exc=["E1 (step 2) The solver does not return a valid plan within 120 ms or is unavailable: the greedy solver produces the plan (BR-08).",
              "E2 (step 2) The returned plan is obsolete or infeasible: the system discards it (BR-09).",
              "E3 (step 4) The player dies: the mission failure flow of FR-G11 starts."],
         br="BR-08, BR-09, BR-10, BR-52", rel="FR-A01, FR-A06, FR-A07; UI-04"),
    dict(name="UC-32 Coordinate Enemy Squad", actor="Timer (replan cooldown)", secondary="Solver Service. Also included by UC-31.",
         desc="The system assigns tactical targets to the enemies of a squad by solving a constrained QUBO problem.",
         trigger="An enemy detects the player, the tactical situation changes, or the Timer reports that the replan cooldown has ended.",
         pre="The squad has living participating enemies and a valid tactical graph of the area.",
         post="Each participating enemy has one valid target, the main game loop was not blocked, and the result is recorded.",
         flow=["The system collects player and enemy state, candidate tactical nodes, visibility, travel costs, cover and escape routes.",
               "The system builds the constrained QUBO problem.",
               "The system sends the problem asynchronously to the configured solver with a 120 ms budget.",
               "The Solver Service returns an assignment.",
               "The system checks that each enemy has exactly one target, no exclusive target is shared and the plan is not obsolete.",
               "The system applies the targets and records the requested solver, the solver actually used, the latency and the feasibility."],
         alt=["A1 (step 3) The configured solver is greedy: the system solves the problem in the game client and skips step 4."],
         exc=["E1 (step 4) No valid answer within 120 ms, or the service is unavailable: the greedy solver produces the plan and the reason is recorded (BR-08, BR-10).",
              "E2 (step 5) The plan is obsolete or infeasible: the system discards it and uses the greedy plan (BR-07, BR-09).",
              "E3 (step 3) The configured solver variant is unknown: the system uses greedy and records a diagnostic (BR-10)."],
         br="BR-07, BR-08, BR-09, BR-10", rel="FR-A02, FR-A03, FR-A04; NS-04, NS-05"),
    dict(name="UC-30 Engage Enemies", actor="Player", secondary="None.",
         desc="The player aims, fires and reloads an equipped weapon.",
         trigger="The player aims and fires, or reloads.",
         pre="The player can act and has an eligible weapon equipped.",
         post="Damage, ammunition and weapon condition match the resolved action.",
         flow=["The player aims.",
               "The player fires.",
               "The system checks the magazine and weapon condition, then uses one round and some weapon condition.",
               "The system traces the line of fire and applies weapon damage only if the trace reaches the target unobstructed.",
               "The system updates ammunition, condition and health on the HUD, and awards Shooting XP for a qualifying lethal hit."],
         alt=["A1 (step 2) The player reloads: the system moves rounds from the reserve to the magazine.",
              "A2 (step 4) A wall or cover blocks the trace: no damage is applied.",
              "A3 Enemy fire reduces the player's health; at zero health the mission failure flow of FR-G11 starts."],
         exc=["E1 (step 2) A dialogue, cinematic, reload or mission lock is active: the shot is refused (BR-17).",
              "E2 (A1) The reserve is empty: the reload is refused and ammunition is unchanged (BR-19).",
              "E3 (step 3) The weapon condition is zero: the weapon cannot fire until repaired (BR-51)."],
         br="BR-17, BR-19, BR-21, BR-51", rel="FR-G03, FR-G17; UI-04"),
    dict(name="UC-34 Take Cover", actor="Player", secondary="None.",
         desc="The player uses obstacles to block enemy fire during an encounter.",
         trigger="The player crouches or goes prone behind an obstacle.",
         pre="An encounter is active and the player can move.",
         post="Enemy shots that hit the obstacle cause no damage while the player stays in cover.",
         flow=["The player moves next to an obstacle and crouches or goes prone.",
               "The system blocks enemy line-of-fire traces that hit the obstacle.",
               "The player leaves cover by moving away or standing up."],
         alt=["A1 (step 2) The boss throws a cover-breaking grenade: the player must change position."],
         exc=["E1 (step 1) A dialogue, cinematic or mission lock is active: the posture change is refused (BR-17)."],
         br="BR-17, BR-52", rel="FR-G13; UI-04"),
    # ---------------- WF-03 ----------------
    dict(name="UC-26 Start New Game", actor="Player", secondary="None.",
         desc="The player starts a campaign and chooses whether to play the tutorial.",
         trigger="The player chooses New Game in the main menu (UI-02).",
         pre="The game has started with a valid content source (NS-01, NS-02).",
         post="The player is in Map 1 with a new campaign state.",
         flow=["The player chooses New Game.",
               "The system offers Play Tutorial or Skip Tutorial.",
               "The player chooses Play Tutorial.",
               "The system runs the tutorial (UI-03) with checkpoints inside the session.",
               "The player completes the tutorial; the system shows the opening sequence and loads Map 1."],
         alt=["A1 (step 3) The player chooses Skip Tutorial: the system continues at the opening sequence.",
              "A2 (step 4) The player retries a tutorial step from its checkpoint.",
              "A3 (step 4) The player skips the rest of the tutorial: the system continues at the opening sequence."],
         exc=["E1 (step 4) The player quits during the tutorial: no campaign save is written (BR-16)."],
         br="BR-16", rel="FR-G01; UI-02, UI-03"),
    dict(name="UC-27 Load Saved Game", actor="Player", secondary="None.",
         desc="The player restores a saved campaign and its scene.",
         trigger="The player chooses Continue or Load Game in the main menu or pause menu, or presses the quick-load key.",
         pre="At least one save slot holds a compatible save.",
         post="The saved scene and committed campaign state are restored without duplicated rewards or pickups.",
         flow=["The player chooses Load Game.",
               "The system lists the three manual slots, the quick slot and the exit autosave with scene, location, save time and play duration.",
               "The player selects a slot and confirms.",
               "The system validates the save envelope and payload version.",
               "The system loads the saved scene and restores the committed world and player state.",
               "The player resumes play."],
         alt=["A1 (step 1) The player chooses Continue: the system selects the latest valid save and continues at step 4.",
              "A2 (step 1) The player presses the quick-load key: the system selects the quick slot and continues at step 4."],
         exc=["E1 (step 4) The save is malformed or its version is not supported: the system shows MSG15, restores nothing and keeps the current screen (BR-53)."],
         br="BR-19, BR-35, BR-44, BR-53", rel="FR-G12; NS-12; UI-02, UI-09"),
    dict(name="UC-28 Save Game", actor="Player", secondary="None.",
         desc="The player stores campaign progress in a save slot.",
         trigger="The player chooses Save in the pause menu (UI-09) or presses the quick-save key.",
         pre="A campaign mission is running.",
         post="The selected slot holds a readable save, or the previous save is intact.",
         flow=["The player opens the pause menu, chooses Save and selects a slot.",
               "The system checks the save restrictions of the current map.",
               "If the slot already holds a save, the system asks for confirmation and the player confirms.",
               "The system writes the save envelope and campaign snapshot to a temporary file and replaces the slot in one step.",
               "The system shows MSG14."],
         alt=["A1 (step 1) The player presses the quick-save key: the system uses the quick slot.",
              "A2 The player quits the game: the system writes the exit autosave under its own rules and does not overwrite manual or quick slots."],
         exc=["E1 (step 2) On Map 1 an alerted or living guard is within 18 m, or on Map 2 a dialogue, reload, healing or chapter lock is active: the system shows MSG17 with the reason and writes nothing (BR-18, BR-32).",
              "E2 (step 4) Writing the file fails: the system shows MSG18, keeps the previous save and the game continues (BR-33)."],
         br="BR-18, BR-32, BR-33, BR-44", rel="FR-G02; NS-12; UI-09"),
    dict(name="UC-29 Explore Map", actor="Player", secondary="None.",
         desc="The player moves through a map, follows objectives and interacts with mission objects.",
         trigger="The player moves in Map 1 or Map 2.",
         pre="Map 1 or Map 2 is loaded.",
         post="The player is in a valid scene and the objective state is consistent.",
         flow=["The player moves with the keyboard relative to the camera and turns or zooms the camera with the mouse; the system resolves collisions and stamina.",
               "The system shows the current objective, prompts, minimap and world map (UI-04, UI-08).",
               "The player interacts with a mission object in range.",
               "The system checks range, state and prerequisites, then advances the objective.",
               "When the required Map 1 outcome is committed, the system moves the campaign to Map 2."],
         alt=["A1 A scripted sequence locks the controls for a time and then returns control to the player."],
         exc=["E1 (step 4) The object is out of range, blocked or its prerequisites are not met: the objective does not advance (BR-17).",
              "E2 The player dies or the mission fails: the system shows the failure screen (UI-10) and offers a retry from the checkpoint (FR-G11)."],
         br="BR-17", rel="FR-G09, FR-G10, FR-G11, FR-G16; UI-04, UI-08, UI-10"),
    # ---------------- WF-05 ----------------
    dict(name="UC-22 View Difficulty Heatmap", actor="Analyst", secondary="Designer and Admin can also use it.",
         desc="The user sees where players die or are detected on one map.",
         trigger="The user opens the Heatmap tab in Analytics (UI-16).",
         pre="The user is signed in.",
         post="The displayed cells match the selected filters.",
         flow=["The user opens Analytics and selects the Heatmap tab.",
               "The user selects a map, an event type (death or detection), a cell size, a date range, a content version and a data source.",
               "The system aggregates the matching events into spatial cells.",
               "The system shows the heatmap with its filters, units and sample count."],
         alt="None.",
         exc=["E1 (step 2) No map is selected: the system asks for a map before querying (FR-W11).",
              "E2 (step 3) No event matches the filters: the system shows MSG11 instead of zero values (FR-W11)."],
         br="BR-11", rel="FR-W11; NS-09; UI-16"),
    dict(name="UC-23 Analyze Gameplay Metrics", actor="Analyst", secondary="Designer and Admin can also use it.",
         desc="The user studies how players progress and play.",
         trigger="The user opens the Gameplay tab in Analytics (UI-16).",
         pre="The user is signed in.",
         post="The displayed counts match the active filters and the user's permissions.",
         flow=["The user opens the Gameplay tab.",
               "The user selects a date range, data source, content version, map and solver filter.",
               "The system shows the mission funnel, weapon shot usage and stealth/combat distribution with denominators and units."],
         alt=["A1 (step 3) An Admin or Analyst requests a raw dataset export: the system returns the CSV for the supported dataset."],
         exc=["E1 (A1) A Designer requests an export: the system shows MSG10 (BR-27).",
              "E2 (step 3) No observation matches the filters: the system shows MSG11 (FR-W03).",
              "E3 (step 3) The analytics service fails: the system shows an error state and no figures (FR-W03)."],
         br="BR-11, BR-27", rel="FR-W03, FR-W12; NS-09; UI-16"),
    dict(name="UC-24 Compare AI Methods", actor="Analyst", secondary="Designer and Admin can also use it.",
         desc="The user compares solver outcomes under the same controlled conditions.",
         trigger="The user opens the AI comparison tab in Analytics (UI-16).",
         pre="The user is signed in.",
         post="Only comparable observations are shown together, with their sample counts.",
         flow=["The user opens the AI comparison tab.",
               "The user selects a content version, a data source (human or replay) and the solver configurations to compare.",
               "The system groups only observations with the same content version, data source and configuration.",
               "The system shows capture rate, escape time, coordination score and solver latency with sample counts, and states whether fallback observations are included."],
         alt=["A1 (step 2) The user filters by replay source: the system shows stored replay observations; it does not start a new replay."],
         exc=["E1 (step 3) The selection mixes content versions or data sources: the system does not combine them (BR-13).",
              "E2 (step 4) A group has a small sample: the system shows MSG12 with the sample count (FR-W04)."],
         br="BR-10, BR-13, BR-30", rel="FR-W04; NS-09; UI-16"),
    dict(name="UC-25 Manage Solver Configurations", actor="Analyst", secondary="Admin can also use it.",
         desc="The user creates and maintains the solver configurations that game sessions use.",
         trigger="The user opens the Solver configurations tab in Analytics (UI-16).",
         pre="The user is signed in as Analyst or Admin.",
         post="Existing results keep the meaning of the configuration they used, and active configurations share one budget and one set of weights.",
         flow=["The user opens the Solver configurations tab.",
               "The user creates a configuration or clones an existing one, setting the algorithm family, parameters, time budget and QUBO weights.",
               "The system saves the configuration as inactive.",
               "The user activates the configuration.",
               "The system checks that its budget and weights equal those of the other active configurations, then activates it."],
         alt=["A1 (step 2) The user renames a configuration that results already reference: the system saves the new name only.",
              "A2 The user deactivates a configuration instead of deleting it."],
         exc=["E1 (step 2) A Designer tries to change a configuration: the system shows MSG10 (BR-26).",
              "E2 (step 2) The user changes the algorithm parameters of a referenced configuration: the system shows MSG22 and offers a clone (BR-39).",
              "E3 (step 5) The budget or weights differ from the active configurations: the system refuses activation (BR-40).",
              "E4 The user deletes a referenced configuration: the system refuses and offers deactivation (BR-39)."],
         br="BR-25, BR-26, BR-39, BR-40", rel="FR-W13, FR-A02; UI-16"),
]
first_tbl = 3
groups = {"UC-03": "WF-01 Publish game content", "UC-31": "WF-02 Coordinate an enemy squad",
          "UC-26": "WF-03 Play the campaign and save/load progress", "UC-22": "WF-05 Analyze gameplay and compare AI methods"}
for i, s in enumerate(SPECS):
    key = s["name"].split()[0]
    if key in groups:
        doc.add_heading(groups[key], level=4)
    caption(f"Table 4.{first_tbl + i} – Specification of {s['name']}", keep_next=True)
    spec(s)
    doc.add_paragraph()

# =====================================================================
# Section 4.3
# =====================================================================
from fr_data import GROUPS, AUTH_HEAD, AUTH  # noqa: E402

doc.add_heading("4.3 Functional Requirement List", level=2)
para("Each functional requirement states one behaviour in one sentence. Priority follows MoSCoW: Must covers "
     "the baseline of the approved proposal and Report 1 FE-01 to FE-10; Should and Could cover extensions. "
     "Every Must requirement has acceptance criteria in Given/When/Then form, numbered FR-xxx.n; Report 5 refines "
     "them into test cases TC-<FR>-nn. A requirement whose use case column shows an NS code is a non-screen "
     "function described in Section 4.5.")
para("Requirement identifiers kept from the previous revision keep their meaning. Requirements that were split "
     "keep the old identifier for their first part, and the other parts take new identifiers.")
GROUP_CAP = {"4.3.1": "game client", "4.3.2": "enemy AI and research", "4.3.3": "content platform",
             "4.3.4": "web accounts and analytics", "4.3.5": "game–backend integration"}
must_ids, ac_ids = set(), set()
for head, frs, acs in GROUPS:
    num = head.split()[0]
    doc.add_heading(head, level=3)
    caption(f"Table 4.0 – Functional requirements: {GROUP_CAP[num]}", keep_next=True)
    table(["ID", "Requirement", "Priority", "Use case", "Business rules", "Screen / function"],
          frs, [1.6, 6.4, 1.7, 1.9, 2.3, 2.0])
    must_ids |= {f[0] for f in frs if f[2].startswith("Must")}
    ac_ids |= {a[0].split(".")[0] for a in acs}
    pp = para("")
    caption(f"Table 4.0 – Acceptance criteria: {GROUP_CAP[num]}", keep_next=True)
    table(["Criterion", "Given", "When", "Then"], acs, [2.1, 4.3, 4.1, 5.4])
missing = sorted(must_ids - ac_ids)
assert not missing, f"Must FR without acceptance criteria: {missing}"

doc.add_heading("4.3.6 Authorization Matrix", level=3)
para("The matrix lists which actor may use each function. Yes means allowed and a dash means refused. The "
     "server checks every request, so hiding a menu item never replaces the check (BR-02, BR-26, BR-27). The "
     "game client calls the game API with the distributed game key and does not sign in as a web user.")
caption("Table 4.0 – Authorization matrix", keep_next=True)
table(AUTH_HEAD, AUTH, [3.4, 2.6, 1.6, 1.6, 1.7, 1.6, 1.7, 1.7])
para("[[Team decision: the current API also lets an Admin author, validate and submit content although the "
     "authoring screen is for Designers only. Decide whether Admin keeps this right, then replace the two "
     "marked cells with Yes or a dash.]]").paragraph_format.space_before = Pt(8)

# =====================================================================
# Section 4.4
# =====================================================================
doc.add_heading("4.4 State Transitions", level=2)
para("Three business objects have a lifecycle that the business rules depend on: content versions, solver "
     "configurations and web accounts. The enemy states Patrol, Investigate, SpotPlayer, TakeCover, Engage and "
     "Retreat describe game AI behaviour, not business states, and are specified in FR-A01. Each guard names the "
     "business rule that allows the transition. Any transition not listed in a transition table is forbidden; the "
     "forbidden transitions that users or the API could attempt are listed explicitly. The diagram source is kept "
     "in the repository at Docs/SRS/diagrams/state_diagrams.py.")
TW = [0.8, 2.2, 3.4, 3.6, 2.3, 3.6]
TH = ["#", "From", "Event", "Guard", "To", "Action"]
FW = [4.2, 7.7, 4.0]
FH = ["Attempted transition", "Why it is forbidden", "Rule"]

doc.add_heading("4.4.1 Content Version", level=3)
figure("stm_content_version.png", "Figure 4.10 – State machine of a content version")
caption("Table 4.21 – Content version transitions", keep_next=True)
table(TH, [
    ("1", "(initial)", "Designer creates or clones a version", "—", "Draft", "Copy the source with new record IDs when cloning"),
    ("2", "Draft", "Designer edits content", "Every record valid (BR-54); revision current (BR-23)", "Draft", "Increase the revision; clear the validation result"),
    ("3", "Draft", "Designer submits", "Bundle validated and unchanged (BR-01); revision current (BR-23)", "InReview", "Record the submission time; lock the content (BR-47)"),
    ("4", "InReview", "Admin approves", "Admin role (BR-02); revision current (BR-23)", "Approved", "Record reviewer, time and note"),
    ("5", "InReview", "Admin rejects", "Admin role (BR-02); non-blank note (BR-48)", "Rejected", "Record reviewer, time and note"),
    ("6", "Rejected", "Designer edits content", "Revision current (BR-23)", "Draft", "Increase the revision; content is editable again (BR-47)"),
    ("7", "Approved", "Admin publishes", "Admin role (BR-02); bundle valid (BR-01); checksum unchanged (BR-03)", "Published", "Archive the previous Published version (BR-04, BR-28); write publication history"),
    ("8", "Published", "Another version is published or rolled back", "—", "Archived", "Write publication history (BR-28)"),
    ("9", "Archived", "Admin rolls back", "Admin role (BR-02); published before (BR-50); non-blank reason (BR-49)", "Published", "Archive the current Published version (BR-28); write history with the reason; snapshot unchanged (BR-05)"),
    ("10", "Draft", "Designer deletes the Draft", "Version is Draft", "Archived", "Soft archive; the version can never be a rollback target (BR-50)"),
], TW)
para("Rollback is a publication action recorded in the publication history, not a separate state.").paragraph_format.space_before = Pt(8)
caption("Table 4.22 – Forbidden content version transitions", keep_next=True)
table(FH, [
    ("Draft → Published", "Skips review and approval.", "BR-03"),
    ("Draft → Approved", "Approval only follows a review of a submitted, validated version.", "BR-01, BR-02"),
    ("InReview → Published", "The version has not been approved.", "BR-03"),
    ("InReview, Approved or Published → Draft", "Content is locked once it is submitted.", "BR-47, BR-05"),
    ("Rejected → InReview", "A rejected version must be edited and validated again.", "BR-01, BR-47"),
    ("Archived (deleted Draft) → Published", "The version was never published.", "BR-50"),
    ("Second version → Published while one is Published", "Only one version can be Published.", "BR-04"),
    ("Published → Published with changed content", "Published snapshots are immutable.", "BR-05"),
], FW)

doc.add_heading("4.4.2 Solver Configuration", level=3)
figure("stm_solver_configuration.png", "Figure 4.11 – State machine of a solver configuration", 12.5)
caption("Table 4.23 – Solver configuration transitions", keep_next=True)
table(TH, [
    ("1", "(initial)", "Analyst or Admin creates or clones", "Analyst or Admin role (BR-26)", "Inactive", "Store algorithm family, parameters, budget and QUBO weights (BR-25)"),
    ("2", "Inactive", "Edit parameters", "Not referenced by any result (BR-39); role (BR-26)", "Inactive", "Save the new parameters"),
    ("3", "Inactive", "Activate", "Same budget and weights as the active configurations (BR-40); role (BR-26)", "Active", "Available to new game sessions"),
    ("4", "Active", "Deactivate", "Role (BR-26)", "Inactive", "No longer assigned to new sessions"),
    ("5", "Inactive", "Delete", "Not referenced by any result (BR-39); role (BR-26)", "(removed)", "—"),
], TW)
para("Renaming a configuration does not change its state and is allowed in both states.").paragraph_format.space_before = Pt(8)
caption("Table 4.24 – Forbidden solver configuration transitions", keep_next=True)
table(FH, [
    ("(initial) → Active", "New and cloned configurations start inactive.", "BR-25"),
    ("Referenced configuration → removed", "Existing results would lose their configuration.", "BR-39"),
    ("Parameter change on a referenced configuration", "It would change the meaning of existing results.", "BR-39"),
    ("Inactive → Active with a different budget or weights", "Comparisons between active configurations would be unfair.", "BR-40"),
    ("Any transition requested by a Designer", "Only Analysts and Admins manage configurations.", "BR-26"),
], FW)

doc.add_heading("4.4.3 Web Account", level=3)
figure("stm_web_account.png", "Figure 4.12 – State machine of a web account", 12.5)
caption("Table 4.25 – Web account transitions", keep_next=True)
table(TH, [
    ("1", "(initial)", "Admin creates the account", "Exactly one role (BR-15); created by an Admin (BR-24)", "Active", "—"),
    ("2", "Active", "Admin changes role or password", "Does not demote the Admin's own account (BR-37)", "Active", "Revoke all active sessions (BR-38)"),
    ("3", "Active", "Admin deactivates", "Not the Admin's own account (BR-37)", "Deactivated", "Revoke all sessions (BR-38); keep authored content and history (BR-31)"),
    ("4", "Deactivated", "Admin reactivates", "—", "Active", "Earlier sessions stay revoked (BR-38)"),
], TW)
caption("Table 4.26 – Forbidden web account transitions", keep_next=True)
table(FH, [
    ("(initial) → Active by self-registration", "Public registration is not available.", "BR-24"),
    ("Active → Deactivated for the Admin's own account", "An Admin cannot lock themself out.", "BR-37"),
    ("Admin demotes their own role", "An Admin cannot lock themself out.", "BR-37"),
    ("Deactivated account signs in", "Deactivated accounts have no access.", "BR-31"),
    ("Account removed with its history", "Authored content and history are retained.", "BR-31"),
], FW)

# =====================================================================
# Sections 4.5 and 4.6
# =====================================================================
from ns_ai_data import NS, AIR, AI_FAIL  # noqa: E402

doc.add_heading("4.5 Non-Screen Functions", level=2)
para("These functions run without a screen of their own. Each row names the event or actor that triggers the "
     "function; Timer triggers are periodic events of the Timer actor in Section 2. The FR column gives the "
     "functional requirements that the function realises.")
caption("Table 4.0 – Non-screen functions", keep_next=True)
table(["ID", "Function", "Trigger", "Behaviour", "FR", "BR"], NS, [1.3, 2.8, 3.5, 4.3, 2.2, 1.8])

doc.add_heading("4.6 AI Requirements", level=2)
para("ShadowVale uses AI in the enemy squad coordinator: a QUBO model chooses tactical targets, and classical, "
     "quantum-inspired and simulated quantum solvers share one interface. The enemy behaviour states (FR-A01) are "
     "deterministic rules and have no separate quality threshold. Coordination quality measures such as capture "
     "rate, escape time and coordination score are research outcomes reported with the experiment results, not "
     "acceptance thresholds. No result of a simulator or a quantum-inspired method may be presented as a quantum "
     "hardware speed-up (Report 1 LI-3).")
doc.add_heading("4.6.1 Thresholds", level=3)
para("Each requirement has a metric with a threshold, the condition under which it is measured and the method "
     "of measurement. The current remote solver client adds a 40 ms network margin to the solve budget, so the "
     "solve budget must leave the total within 120 ms [[configured solve budget]].")
caption("Table 4.0 – AI requirements", keep_next=True)
table(["ID", "Requirement", "Metric and threshold", "Condition", "How measured", "Source"], AIR,
      [1.2, 2.6, 3.6, 3.0, 3.5, 2.0])
doc.add_heading("4.6.2 Behaviour When the AI Fails or Does Not Respond", level=3)
para("The game never waits for the solver. Every failure is decided for the single solve in which it happens, "
     "so a later successful remote solve is recorded with the remote solver and not as greedy (BR-10).")
caption("Table 4.0 – Handling of AI failures", keep_next=True)
table(["Situation", "Detection", "System response", "Rule"], AI_FAIL, [3.4, 3.4, 6.6, 2.5])

# =====================================================================
# Section 5
# =====================================================================
from ui_data import UI, ACCESS_HEAD, ACCESS, MSGS  # noqa: E402

doc.add_heading("5. User Interface", level=1).paragraph_format.page_break_before = True
para("This section lists the screens of the game client and the web platform, shows how users move between them "
     "and states which roles may open each screen. Every screen realises at least one functional requirement from "
     "Section 4.3.")
doc.add_heading("5.1 Screen List", level=2)
caption("Table 5.1 – Screen list", keep_next=True)
table(["ID", "Screen", "Purpose", "Used by", "FR"], UI, [1.4, 3.0, 6.0, 2.4, 3.1])
doc.add_heading("5.2 Screen Flow", level=2)
para("The diagram sources are kept in the repository at Docs/SRS/diagrams/screen_flows.py.")
doc.add_heading("5.2.1 Game Client", level=3)
para("The game starts at boot and the main menu. A new game goes through the tutorial unless the player skips it; "
     "Continue and Load open the saved scene directly. The overlays in the dashed frame open from the map HUD and "
     "return to it when closed. UI-19 is drawn dashed because the trader is waiting for the scope decision.")
figure("flow_game.png", "Figure 5.1 – Screen flow of the game client")
doc.add_heading("5.2.2 Web Platform", level=3)
para("After login each role opens the first screen of its workspace. Inside a workspace the sidebar opens any "
     "screen in the same dashed frame, so the frames show exactly the screens a role may use; they match the "
     "authorization matrix in Section 4.3.6. Change password and the access and error states are reachable from "
     "every workspace, and logging out returns to login.")
para("The current web build lets an Admin open Analytics but leaves the link out of the Admin sidebar; this "
     "specification requires the link.")
figure("flow_web.png", "Figure 5.2 – Screen flow of the web platform")
doc.add_heading("5.3 Screen Access by Role", level=2)
para("The server checks every request; this table only states which screens each role sees.")
caption("Table 5.2 – Screen access by role", keep_next=True)
table(ACCESS_HEAD, ACCESS, [5.3, 1.6, 1.6, 2.6, 2.2, 2.6])
doc.add_heading("5.4 Application Messages", level=2)
para("Message codes are specification references used by the use cases and acceptance criteria; they do not claim "
     "that identical constants exist in every component. Web messages are in English and game messages in "
     "Vietnamese; both must carry the same meaning. The list is kept from revision 1.1.")
caption("Table 5.3 – Application messages", keep_next=True)
table(["Code", "Type", "Context", "Content"], MSGS, [1.6, 3.0, 4.4, 6.9])

# =====================================================================
# Section 6
# =====================================================================
from ei_data import EI  # noqa: E402

doc.add_heading("6. External Interfaces", level=1).paragraph_format.page_break_before = True
doc.add_heading("6.1 Context Diagram", level=2)
para("The context diagram shows ShadowVale as one system, with the people and the external system that exchange "
     "data with it. The game client, web platform, backend API and database are inside the boundary. The Solver "
     "Service is outside it, as in the use case and activity diagrams and in Report 1 Section 5.3. The "
     "Timer exchanges no data, so it is not drawn; its time events appear in Sections 4.1 and 4.5. The same diagram "
     "is Figure 5.1 of Report 1 and Figure 1.1 of this report. The diagram source is kept in the repository "
     "at Docs/SRS/diagrams/context_diagram.py.")
figure("context.png", "Figure 6.1 – Context diagram of ShadowVale")
doc.add_heading("6.2 Interface List", level=2)
para("Each row is one numbered data flow of Figure 6.1. Interfaces between the game client, the web platform, the "
     "backend and the database are internal to the system and are specified in Report 4, together with the API "
     "route table of the previous revision.")
caption("Table 6.1 – External interfaces", keep_next=True)
table(["#", "Data flow", "Data", "Type", "Medium and format", "FR / screen"], EI, [0.8, 2.9, 3.7, 2.0, 3.6, 2.9])
doc.add_heading("6.3 Interface Details", level=2)
doc.add_heading("6.3.1 User and Hardware Interfaces", level=3)
para("The game runs on Windows 10 or later, 64-bit, with keyboard and mouse. Game screens stay readable at "
     "1280×720, and performance is measured at 1920×1080 (NFR-01). Game labels and dialogue are mainly Vietnamese; "
     "the web platform is in English. The web platform is a desktop application for Chrome, Firefox and Edge with a "
     "content width of at least 1280 pixels. No special quantum hardware is needed; real quantum hardware is an "
     "optional research extension (Report 1 LI-3).")
doc.add_heading("6.3.2 Solver Service Interface", level=3)
para("The game client calls the Solver Service on the same computer at http://127.0.0.1:8001 by default. GET "
     "/health reports availability, GET /variants lists the solver variants and POST /solve takes a QUBO request with "
     "problem identity, agent and node data, matrix terms, the requested variant and the budget. The response is a "
     "coordination plan with the assignment, energy, timing, feasibility and recovery data. The greedy solver runs "
     "inside the game client and does not use this interface. Contract parity tests compare the Unity and Python "
     "serialisation of both messages. The client adds a 40 ms network margin to the solve budget (Section 4.6.1), "
     "and any failure is handled as in Section 4.6.2.")

# =====================================================================
# Sections 7, 8, 9 and AI declaration
# =====================================================================
from nfr_data import NFR, MOVED  # noqa: E402

doc.add_heading("7. Non-Functional Requirements", level=1).paragraph_format.page_break_before = True
para("The eight requirements below each have a metric with a threshold, the condition under which it is measured and "
     "the measurement method. The reference PC has a quad-core CPU, 8 GB RAM and a GTX 1650-class GPU on Windows 10 "
     "64-bit. Every measurement records the build, content checksum, solver configuration, dataset, hardware and "
     "duration. The values are acceptance targets, not measured results.")
caption("Table 7.1 – Non-functional requirements", keep_next=True)
table(["ID", "Attribute", "Requirement", "Metric and threshold", "Condition", "How measured", "Source"], NFR,
      [1.6, 2.3, 2.3, 2.6, 2.9, 2.5, 1.7])
para("The quality items of the previous revision that are not listed above were moved to the place where they "
     "can be verified:").paragraph_format.space_before = Pt(8)
caption("Table 7.2 – Quality items of revision 1.1 placed elsewhere", keep_next=True)
table(["Item", "Content", "Now in"], MOVED, [2.4, 6.5, 7.0])

doc.add_heading("8. Constraints", level=1).paragraph_format.page_break_before = True
para("Constraints come from the approved proposal, the supervisor or the earlier reports. Technology choices made "
     "by the team, such as the game engine, web framework, database and solver language, are design decisions "
     "recorded in Report 4 (ADR-01 to ADR-07). The proposal describes a 2.5D isometric presentation and a Python "
     "FastAPI backend; the built system uses a third-person camera and ASP.NET Core [[record the supervisor's "
     "decision here and in Report 4]].")
caption("Table 8.1 – Constraints", keep_next=True)
table(["#", "Constraint", "Source"], CONSTRAINTS, [0.8, 11.4, 3.7])

import re as _re  # noqa: E402
doc.add_heading("9. Requirements Traceability", level=1).paragraph_format.page_break_before = True
para("Table 9.1 links every functional requirement to its use case, business rules, screen or non-screen function, "
     "workflow and test cases; Table 9.2 shows where every business rule is used. Report 5 defines the test cases "
     "TC-<FR>-nn. A dash means: in the use case column, a non-screen function (Section 4.5); in the business rule "
     "column, no business rule constrains the behaviour; in the workflow column, the requirement is not part of a "
     "core workflow.")
UC_WF = {}
for wf, ucs in {"WF-01": "03 06 14 15 16 17", "WF-02": "30 31 32 34", "WF-03": "26 27 28 29",
                "WF-05": "22 23 24 25"}.items():
    for u in ucs.split():
        UC_WF[f"UC-{u}"] = wf
NS_WF = {"FR-I01": "WF-01", "FR-I03": "WF-01", "FR-I02": "WF-04", "FR-I04": "WF-04", "FR-I05": "WF-04"}
rows, br_use = [], {}
for _, frs, _ in GROUPS:
    for fid, req, pr, uc, br, scr in frs:
        wfs = sorted({UC_WF[u] for u in _re.findall(r"UC-\d+", uc) if u in UC_WF} | ({NS_WF[fid]} if fid in NS_WF else set()))
        pr_short = pr.split()[0]
        rows.append((fid, pr_short, uc, br, scr, ", ".join(wfs) or "—", f"TC-{fid[3:]}-nn"))
        for b in _re.findall(r"BR-\d+", br):
            br_use.setdefault(b, []).append(fid)
must_no_uc = [r[0] for r in rows if r[1] == "Must" and r[2] in ("—",)]
assert not must_no_uc, must_no_uc
caption("Table 9.1 – Functional requirement traceability", keep_next=True)
table(["FR", "Priority", "Use case", "Business rules", "Screen / function", "Workflow", "Tests"], rows,
      [1.6, 1.5, 2.0, 3.6, 2.6, 2.0, 2.6])
br_rows = []
for i in range(1, 55):
    b = f"BR-{i:02d}"
    br_rows.append((b, "Withdrawn (see Section 3)" if b == "BR-22" else ", ".join(br_use[b])))
missing = [r[0] for r in br_rows if not r[1]]
assert not missing, missing
para("Every Must requirement has a use case or, for the five integration requirements, a non-screen function, and "
     "every business rule except the withdrawn BR-22 is used by at least one requirement.").paragraph_format.space_before = Pt(8)
caption("Table 9.2 – Business rule coverage", keep_next=True)
half = (len(br_rows) + 1) // 2
pairs = [(a[0], a[1], b[0] if b else "", b[1] if b else "") for a, b in
         zip(br_rows[:half], br_rows[half:] + [None] * (2 * half - len(br_rows)))]
table(["Rule", "Used by", "Rule", "Used by"], pairs, [1.6, 6.3, 1.6, 6.4])

doc.add_heading("Declaration of AI Use", level=1).paragraph_format.page_break_before = True
para(AI_DECL)

doc.save(OUT)
print("saved", OUT, len(BR), "BR rows,", len(UCL), "UC rows,", len(SPECS), "specs")
