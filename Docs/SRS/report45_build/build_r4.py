"""Dựng Report 4 – Software Design Document trên template FLM của nhóm.

Chạy:  python build_r4.py <Report4 template.docx> <file ra.docx> <thư mục diagrams>
Giữ bìa và bảng Record of Changes của template; xóa toàn bộ hướng dẫn màu xanh và dựng lại mục II theo r4_data.py.
Hình lấy từ Docs/SRS/diagrams (r4_*.png, nguồn r4_structure.py, r4_erd.py, r4_classes.py, r4_sequences.py).
"""
import copy
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, "..", "report12_build"))
from docx import Document  # noqa: E402
from docx.oxml import OxmlElement  # noqa: E402
from docx.oxml.ns import qn  # noqa: E402
from PIL import Image  # noqa: E402

from docx_edit import Editor, W  # noqa: E402
import r4_data as D  # noqa: E402

SRC, OUT, DIAG = sys.argv[1], sys.argv[2], sys.argv[3]
doc = Document(SRC)
E = Editor(doc)

# ---------------------------------------------------------------- mẫu từ template
H1 = E.p("II. Software Design Document", style="Heading1")
H2 = E.p("1. System Design", style="Heading2")
H3 = E.p("1.1 System Architecture", style="Heading3")
H4 = E.p("3.1.1 Class Diagram", style="Heading4")
GUIDE = E.p("[The content of this section includes")
RC = E.tbl(0)
T_TMPL = copy.deepcopy(RC)  # bảng mẫu: hàng tiêu đề tô màu + hàng thân chữ thường (lấy trước khi điền Record of Changes)

PORTRAIT_W, LAND_W, MAX_H = 16.0, 22.5, 20.5


def strip_color(p):
    for c in p.iter(W + "color"):
        c.getparent().remove(c)
    return p


def body(text, **kw):
    return strip_color(E.clone(GUIDE, text, **kw))


def cap(text, keep_next=False):
    return strip_color(E.caption(GUIDE, text, keep_next=keep_next))


def fig(name, caption, width=PORTRAIT_W, max_h=MAX_H):
    path = os.path.join(DIAG, name)
    w, h = Image.open(path).size
    width = min(width, max_h * w / h)
    return [E.picture(GUIDE, path, width), cap(caption)]


def table(caption, headers, rows, widths):
    t = E.table(T_TMPL, headers, rows, widths)
    for tag in ("color", "i", "iCs"):
        for e in list(t.iter(W + tag)):
            e.getparent().remove(e)
    return [cap(caption, keep_next=True), t, body("")]


# ---------------------------------------------------------------- hướng ngang cho hình rộng
FINAL = E.body.find(W + "sectPr")


def _sect(landscape, keep_title):
    s = copy.deepcopy(FINAL)
    if not keep_title:
        for t in s.findall(W + "titlePg"):
            s.remove(t)
        for n in s.findall(W + "pgNumType"):
            if n.get(qn("w:start")) is not None:
                del n.attrib[qn("w:start")]
    sz = s.find(W + "pgSz")
    w, h = int(sz.get(qn("w:w"))), int(sz.get(qn("w:h")))
    if landscape:
        sz.set(qn("w:w"), str(max(w, h))); sz.set(qn("w:h"), str(min(w, h))); sz.set(qn("w:orient"), "landscape")
    else:
        sz.set(qn("w:w"), str(min(w, h))); sz.set(qn("w:h"), str(max(w, h)))
        if sz.get(qn("w:orient")) is not None:
            del sz.attrib[qn("w:orient")]
    return s


_first_break = [True]


def _break_para(sect):
    p = OxmlElement("w:p")
    ppr = OxmlElement("w:pPr")
    ppr.append(sect)
    p.append(ppr)
    return p


def landscape(els):
    """Đặt các phần tử els trên trang ngang: ngắt đoạn trước (kết thúc phần dọc) và sau (kết thúc phần ngang)."""
    before = _break_para(_sect(False, _first_break[0]))
    _first_break[0] = False
    after = _break_para(_sect(True, False))
    return [before] + els + [after]


# ---------------------------------------------------------------- bìa và Record of Changes
cover = E.p("– Hanoi, August 2019 –")
E.fill(cover, "– Hanoi, December 2026 –", rpr=E._rpr_of(cover))
for i, (amd, desc) in enumerate(D.CHANGES, start=1):
    E.set_cell(RC, i, 0, "[[date]]", size=10)
    E.set_cell(RC, i, 1, amd, size=10)
    E.set_cell(RC, i, 2, "[[name]]", size=10)
    E.set_cell(RC, i, 3, desc, size=10)

# ---------------------------------------------------------------- xóa hướng dẫn của template sau tiêu đề mục II
el = H1.getnext()
while el is not None and el.tag != W + "sectPr":
    nxt = el.getnext()
    E.remove(el)
    el = nxt

out = []
add = out.extend

# ================================================================ 1. System Design
add([E.clone(H2, "1. System Design"), E.clone(H3, "1.1 System Architecture"), body(D.ARCH_INTRO)])
add(fig("r4_architecture.png", "Figure 1.1 – Deployment view of ShadowVale"))
add([body("Table 1.1 explains each element of Figure 1.1. Versions are those in the project files (Unity project "
          "settings, csproj, package.json, pyproject.toml).")])
add(table("Table 1.1 – System components", ["No", "Component", "Technology", "Responsibility"],
          D.COMPONENTS, [1.0, 2.8, 4.5, 8.2]))
add([body("**Internal interfaces.** The external interfaces of Report 3 Section 6 describe what users and outside "
          "systems see. Table 1.2 lists the interfaces between the components of the system.")])
add(table("Table 1.2 – Internal interfaces", ["No", "From → To", "Protocol", "Contract and rules"],
          D.INTERFACES, [1.0, 3.4, 3.0, 9.1]))
add([body("**Web API routes.** Table 1.3 is the route table moved from Report 3 revision 1.1. Access names the role "
          "or credential required.")])
add(table("Table 1.3 – Web API routes", ["Method", "Route or group", "Access", "Purpose"],
          D.ROUTES, [2.4, 5.6, 3.2, 5.3]))
add([body(D.ROUTES_NOTE)])

add([E.clone(H3, "1.2 Package Diagram"),
     body("Each sub-system has its own package diagram. Dashed arrows are «use» dependencies taken from project "
          "references (csproj), assembly definitions (asmdef) and Python imports.")])
for fname, figcap, tcap, rows in (
        ("r4_pkg_backend.png", "Figure 1.2 – Package diagram of the web backend", "Table 1.4 – Web backend packages",
         D.PKG_BACKEND),
        ("r4_pkg_frontend.png", "Figure 1.3 – Package diagram of the web frontend", "Table 1.5 – Web frontend packages",
         D.PKG_FRONTEND),
        ("r4_pkg_unity.png", "Figure 1.4 – Assembly diagram of the game client", "Table 1.6 – Game client assemblies",
         D.PKG_UNITY),
        ("r4_pkg_solver.png", "Figure 1.5 – Package diagram of the solver service", "Table 1.7 – Solver packages",
         D.PKG_SOLVER)):
    add(fig(fname, figcap))
    add(table(tcap, ["No", "Package", "Description"], rows, [1.0, 4.2, 11.3]))

add([E.clone(H3, "1.3 Design Decisions"),
     body("Table 1.8 records the architecture decisions referred to by Report 3 Section 8 (constraints). "
          "Decisions that change the approved proposal need the supervisor's confirmation before the final "
          "revision.")])
add(table("Table 1.8 – Architecture decision records", ["ID", "Decision", "Context and alternatives", "Consequences",
                                                         "Status"],
          D.ADRS, [1.6, 3.0, 5.0, 4.6, 2.3]))

# ================================================================ 2. Database Design
add([E.clone(H2, "2. Database Design"), body(D.DB_INTRO)])
add(fig("r4_erd_accounts.png", "Figure 2.1 – Accounts and publication tables"))
add(landscape(fig("r4_erd_content.png", "Figure 2.2 – Content definition tables", width=LAND_W, max_h=14.5)))
add(fig("r4_erd_telemetry.png", "Figure 2.3 – Session, telemetry and coordination tables"))
rows = [(f"{i:02d}", t, [desc, f"Primary key: {pk}", f"Foreign keys: {fk}"]) for i, (t, desc, pk, fk) in
        enumerate(D.TABLES, start=1)]
add(table("Table 2.1 – Table descriptions", ["No", "Table", "Description"], rows, [1.0, 4.4, 11.1]))

# ================================================================ 3. Detailed Design
add([E.clone(H2, "3. Detailed Design"),
     body("The detailed design follows the workflows of Report 1 Section 5.4 (WF-01 to WF-05), plus web accounts, "
          "which every web workflow uses. Each part gives the class diagram, the responsibilities of the main "
          "classes and the sequence diagrams. Operation parameters are shortened to (…); DTOs are not drawn.")])


def spec(caption, rows):
    return table(caption, ["Class", "Responsibility"], rows, [5.0, 11.5])


# 3.1 WF-01
add([E.clone(H3, "3.1 Publish Game Content and Deliver It to the Game (WF-01)"),
     E.clone(H4, "3.1.1 Class Diagram"),
     body("Figure 3.1 shows the publication classes of the web backend, Figure 3.2 the game integration API and "
          "Figure 3.3 the classes of the game client that load content (upper part) and telemetry (lower part, used "
          "in Section 3.4).")])
add(landscape(fig("r4_cls_publication.png", "Figure 3.1 – Class diagram: content publication", width=LAND_W,
                  max_h=14.5)))
add(fig("r4_cls_game_api.png", "Figure 3.2 – Class diagram: game integration API"))
add(landscape(fig("r4_cls_content_telemetry.png", "Figure 3.3 – Class diagram: content acquisition and telemetry "
                                                   "in the game client", width=LAND_W, max_h=14.5)))
add([E.clone(H4, "3.1.2 Class Specifications")])
add(spec("Table 3.1 – Classes of WF-01", D.SPEC_PUBLICATION))
add([E.clone(H4, "3.1.3 Submit a Content Version for Review")])
add(fig("r4_sd_submit.png", "Figure 3.4 – Sequence diagram: submit for review"))
add([E.clone(H4, "3.1.4 Publish and Roll Back a Version"),
     body("Approve and reject follow the submit pattern (FindInStatusAsync on InReview, then save). Rollback uses "
          "the publish path with action Rollback (note in Figure 3.5).")])
add(fig("r4_sd_publish.png", "Figure 3.5 – Sequence diagram: publish an approved version"))
add([E.clone(H4, "3.1.5 Acquire Published Content in the Game")])
add(fig("r4_sd_acquire.png", "Figure 3.6 – Sequence diagram: acquire published content"))

# 3.2 WF-02
add([E.clone(H3, "3.2 Coordinate an Enemy Squad (WF-02)"), E.clone(H4, "3.2.1 Class Diagram")])
add(landscape(fig("r4_cls_coordination.png", "Figure 3.7 – Class diagram: squad coordination", width=LAND_W,
                  max_h=14.5)))
add([E.clone(H4, "3.2.2 Class Specifications")])
add(spec("Table 3.2 – Classes of WF-02", D.SPEC_COORDINATION))
add([E.clone(H4, "3.2.3 Coordinate a Squad with Fallback")])
add(fig("r4_sd_coordinate.png", "Figure 3.8 – Sequence diagram: squad coordination with fallback"))

# 3.3 WF-03
add([E.clone(H3, "3.3 Play the Campaign and Save Progress (WF-03)"), E.clone(H4, "3.3.1 Class Diagram")])
add(fig("r4_cls_save.png", "Figure 3.9 – Class diagram: campaign save"))
add([E.clone(H4, "3.3.2 Class Specifications")])
add(spec("Table 3.3 – Classes of WF-03", D.SPEC_SAVE))
add([E.clone(H4, "3.3.3 Save to a Slot"),
     body("Map 2 follows the same sequence with Map02Mission.SaveSlot and Map02ChapterDirector.Capture. Loading "
          "reads the slot with ForestSaveSlots.Read and Parse; an unreadable or incompatible file restores nothing "
          "(BR-53).")])
add(fig("r4_sd_save.png", "Figure 3.10 – Sequence diagram: save to a slot"))

# 3.4 WF-04
add([E.clone(H3, "3.4 Collect and Upload Telemetry (WF-04)"),
     E.clone(H4, "3.4.1 Class Diagram"),
     body("The classes are those of Figure 3.2 (GameController, GameSessionService and its repositories) and the "
          "lower part of Figure 3.3 (TelemetryService to RetryPolicy).")])
add([E.clone(H4, "3.4.2 Class Specifications")])
add(spec("Table 3.4 – Classes of WF-04", D.SPEC_TELEMETRY))
add([E.clone(H4, "3.4.3 Register, Store and Upload a Session")])
add(fig("r4_sd_telemetry.png", "Figure 3.11 – Sequence diagram: telemetry upload with retry"))

# 3.5 WF-05
add([E.clone(H3, "3.5 Analyze Gameplay and Compare AI Methods (WF-05)"), E.clone(H4, "3.5.1 Class Diagram")])
add(fig("r4_cls_analytics.png", "Figure 3.12 – Class diagram: analytics and solver configuration"))
add([E.clone(H4, "3.5.2 Class Specifications")])
add(spec("Table 3.5 – Classes of WF-05", D.SPEC_ANALYTICS))
add([E.clone(H4, "3.5.3 Compare AI Methods"),
     body("The other analytics views (overview, heatmap, funnel, weapons, playstyle, versions/compare, "
          "ai/scalability) follow the same controller → service → repository pattern with one aggregation query "
          "each.")])
add(fig("r4_sd_ai_compare.png", "Figure 3.13 – Sequence diagram: compare AI methods"))

# 3.6 accounts
add([E.clone(H3, "3.6 Web Accounts and Sessions"), E.clone(H4, "3.6.1 Class Diagram")])
add(fig("r4_cls_accounts.png", "Figure 3.14 – Class diagram: web accounts and sessions"))
add([E.clone(H4, "3.6.2 Class Specifications")])
add(spec("Table 3.6 – Classes of web accounts", D.SPEC_ACCOUNTS))
add([E.clone(H4, "3.6.3 Sign In and Refresh a Session")])
add(fig("r4_sd_login.png", "Figure 3.15 – Sequence diagram: sign in and refresh"))

# ================================================================ III. Declaration
add([E.clone(H1, "III. Declaration of AI Use"), body(D.AI_DECL)])

E.after(H1, *out)
E.save(OUT)
print("ok", OUT)
