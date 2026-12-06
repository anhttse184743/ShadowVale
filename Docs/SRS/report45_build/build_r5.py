"""Dựng Report 5 – Software Test Documentation trên template FLM của nhóm.

Chạy:  python -I build_r5.py <Report5 template.docx> <file ra.docx>
Nội dung: r5_data.py; test case FR/NFR/AI sinh từ ../report3_build (fr_data, nfr_data, ns_ai_data);
kết quả test thật: r5_results.json (tạo bằng collect_results.py).
"""
import copy
import json
import os
import re
import sys
from datetime import datetime

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, "..", "report12_build"))
sys.path.insert(0, os.path.join(HERE, "..", "report3_build"))
from docx import Document  # noqa: E402
from docx.oxml import OxmlElement  # noqa: E402
from docx.oxml.ns import qn  # noqa: E402

from docx_edit import Editor, W  # noqa: E402
import r5_data as D  # noqa: E402
import fr_data  # noqa: E402
import nfr_data  # noqa: E402
import ns_ai_data  # noqa: E402

SRC, OUT = sys.argv[1], sys.argv[2]
RES = json.load(open(os.path.join(HERE, "r5_results.json"), encoding="utf-8"))
# Kết quả đo tay và system test (tùy chọn): {"measured": {"NFR-01": {"result": "...", "evidence": "..."}},
#   "system_tests": [{"tc": "TC-G01-01", "tester": "...", "date": "...", "build": "...", "result": "Pass", "defect": ""}]}
_mp = os.path.join(HERE, "r5_measurements.json")
MEAS = json.load(open(_mp, encoding="utf-8")) if os.path.exists(_mp) else {}
MEASURED = MEAS.get("measured", {})
SYS = MEAS.get("system_tests", [])
doc = Document(SRC)
E = Editor(doc)

# ---------------------------------------------------------------- mẫu từ template
H1 = E.p("II. Testing Documentation", style="Heading1")
H2 = E.p("1. Scope of Testing", style="Heading2")
H3 = E.p("2.1 Testing Types", style="Heading3")
GUIDE = E.p("[Describe the scopes of the test.")
RC = E.tbl(0)
T_TMPL = copy.deepcopy(RC)
LAND_W = 22.5


def strip_color(p):
    for c in p.iter(W + "color"):
        c.getparent().remove(c)
    return p


def body(text, **kw):
    return strip_color(E.clone(GUIDE, text, **kw))


def bullet(text):
    return body("–  " + text)


def cap(text, keep_next=False):
    return strip_color(E.caption(GUIDE, text, keep_next=keep_next))


def table(caption, headers, rows, widths, size=10):
    t = E.table(T_TMPL, headers, rows, widths, body_size=size)
    for tag in ("color", "i", "iCs"):
        for e in list(t.iter(W + tag)):
            e.getparent().remove(e)
    return [cap(caption, keep_next=True), t, body("")]


# ---------------------------------------------------------------- hướng ngang (như build_r4.py)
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

el = H1.getnext()
while el is not None and el.tag != W + "sectPr":
    nxt = el.getnext()
    E.remove(el)
    el = nxt

out = []
add = out.extend

# ================================================================ 1. Scope
add([E.clone(H2, "1. Scope of Testing"), body(D.SCOPE_INTRO), body("**In scope:**")])
add([bullet(x) for x in D.IN_SCOPE])
add([body("**Out of scope:**")])
add([bullet(x) for x in D.OUT_SCOPE])
add([body("**Test levels.** Table 1.1 gives the owner, inputs, focus and acceptance criteria of each level.")])
add(table("Table 1.1 – Test levels", ["Level", "In charge", "Inputs and time", "Focus", "Acceptance criteria"],
          D.LEVELS, [2.5, 2.7, 3.7, 3.8, 3.8]))
add([body("**Constraints and assumptions:**")])
add([bullet(x) for x in D.CONSTRAINTS])

# ================================================================ 2. Strategy
add([E.clone(H2, "2. Test Strategy"),
     body("The strategy combines automated tests at unit and integration level, written with the code and run on "
          "every pull request, with manual and measured tests at system and acceptance level, run on the release "
          "candidate."),
     E.clone(H3, "2.1 Testing Types")])
add(table("Table 2.1 – Testing types", ["Type", "Objective", "Technique", "Completion criteria"],
          D.TYPES, [2.6, 3.8, 5.4, 4.7]))
add([body(D.RELEASE_CRITERIA)])
add([E.clone(H3, "2.2 Test Levels"),
     body("Table 2.2 shows at which level each testing type is performed. Unit and integration tests are automated; "
          "system and acceptance tests follow the test cases of Section 4.")])
add(table("Table 2.2 – Testing types per level", ["Type of tests", "Unit", "Integration", "System", "Acceptance"],
          D.LEVEL_MATRIX, [5.7, 2.7, 2.7, 2.7, 2.7]))
add([E.clone(H3, "2.3 Supporting Tools"),
     body("Versions are those in the project files (csproj, pyproject.toml, Packages/manifest.json, package.json) "
          "and of the installed tools on the test PC.")])
add(table("Table 2.3 – Test supporting tools", ["Purpose", "Tool", "Vendor / In-house", "Version"],
          D.TOOLS, [4.3, 5.6, 3.4, 3.2]))

# ================================================================ 3. Test plan
add([E.clone(H2, "3. Test Plan"), E.clone(H3, "3.1 Human Resources"),
     body("Test responsibilities follow the responsibility matrix of Report 2 Table 4.1: KhoaND and TaiND do Report 5, "
          "AnhTT reviews it, ThinhNC supports it. Each member tests the area they own and is backed up by another.")])
add(table("Table 3.1 – Test team", ["Worker / Doer", "Role", "Specific responsibilities"], D.HR, [3.4, 3.4, 9.7]))
add([E.clone(H3, "3.2 Test Environment")])
add(table("Table 3.2 – Test environment", ["Purpose", "Tool", "Provider", "Version"], D.ENV, [4.4, 4.6, 4.3, 3.2]))
add([E.clone(H3, "3.3 Test Milestones"),
     body("Dates follow the schedule of Report 2 Section 3 (week 1 starts on 07/09/2026).")])
add(table("Table 3.3 – Test milestones", ["Milestone task", "Start date", "End date"], D.MILESTONES,
          [10.5, 3.0, 3.0]))

# ================================================================ 4. Test cases
add([E.clone(H2, "4. Test Cases"), body(D.TC_INTRO), body(D.TC_RESULT_NOTE)])

TC_HEAD = ["Test case", "Precondition", "Steps", "Expected result", "Automated tests"]
TC_W = [2.6, 4.4, 5.3, 6.2, 4.0]
counts = []  # (nhóm, số FR, số TC, số FR có test tự động)
tables_out = []
tno = [1]


def tc_table(title, rows):
    els = table(f"Table 4.{tno[0]} – Test cases: {title}", TC_HEAD, rows, TC_W, size=9)
    tno[0] += 1
    return els


for gi, (gtitle, reqs, crits) in enumerate(fr_data.GROUPS, start=1):
    name = gtitle.split(" ", 1)[1].replace("–", "–")
    by_fr = {}
    for cid, given, when, then in crits:
        by_fr.setdefault(cid.split(".")[0], []).append((given, when, then))
    rows, ntc, nauto = [], 0, 0
    for fid, req, prio, *_ in reqs:
        items = by_fr.get(fid) or [D.EXTRA_TC[fid]]
        if fid == "FR-A04":
            items = items + [("An encounter is in progress with the configured solver.", step, s[2])
                             for s, step in zip(ns_ai_data.AI_FAIL[1:], D.AI_FAIL_STEPS[1:])]
        auto = D.AUTO[fid]
        nauto += auto != "—"
        prio_s = prio.replace("[[pending scope decision]]", "").strip()
        for k, (g, w, t) in enumerate(items, start=1):
            code = f"TC-{fid[3:]}-{k:02d}"
            first = [f"**{code}**", f"{fid}, {prio_s}"] if k == 1 else [f"**{code}**"]
            rows.append((first, g, w, t, auto if k == 1 else "″"))
            ntc += 1
    counts.append((name, len(reqs), ntc, nauto))
    tables_out.append((gi, name, rows, reqs))

add([E.clone(H3, "4.1 Functional Test Cases"),
     body("The test cases follow the groups of Report 3 Section 4.3. The requirement text is in Report 3; the first "
          "row of each requirement names it with its priority. In the column Automated tests, U is a Unity EditMode "
          "class, B a web backend unit test class, I a web integration test class, P a solver test module and F a "
          "frontend test file. FR-A04 has five more test cases for the other solver failure situations of Report 3 "
          "Section 4.6.2 (the timeout case is TC-A04-01). Tables 4.1 to 4.5 are on landscape pages.")])
land = []
for gi, name, rows, reqs in tables_out:
    land += tc_table(f"{name} (Report 3 Section 4.3.{gi})", rows)
add(landscape(land))
land = []

# NFR và AI
nfr_rows = []
for nid, attr, req, metric, cond, how, src in nfr_data.NFR:
    nfr_rows.append(([f"**TC-{nid.replace('-', '')}-01**", f"{nid}, {attr}"], cond, [D.NFR_STEPS[nid], how],
                     metric, src))
for tid, cond, steps, exp, src in D.MOVED_TC:
    nfr_rows.append(([f"**{tid}**"], cond, steps, exp, src))
land += table(f"Table 4.{tno[0]} – Non-functional test procedures", ["Test case", "Condition", "Steps",
                                                                     "Expected result (threshold)", "Source"],
              nfr_rows, TC_W, size=9)
tno[0] += 1
ai_rows = []
AI_AUTO = {"AI-03": "P: test_m6_solvers, test_exact, test_brute_force_hand, test_qiea",
           "AI-04": "P: test_qubo_matches_objective, test_penalty_dominates", "AI-05": "P: test_generator_determinism",
           "AI-06": "U: RemoteSolverClientTests; P: test_api", "AI-02": "U: CoordinationTests, GreedySolverTests"}
for aid, req, metric, cond, how, src in ns_ai_data.AIR:
    ai_rows.append(([f"**TC-{aid.replace('-', '')}-01**", aid], cond, how, metric,
                    [src, AI_AUTO[aid]] if aid in AI_AUTO else src))
land += table(f"Table 4.{tno[0]} – AI test procedures", ["Test case", "Condition", "Steps", "Expected result",
                                                          "Source; automated tests"], ai_rows, TC_W, size=9)
tno[0] += 1
add(landscape([E.clone(H3, "4.2 Non-functional and AI Test Procedures"),
     body("Non-functional and AI requirements are measured rather than checked by one action. Conditions, thresholds "
          "and methods are those of Report 3 Sections 4.6.1 and 7; the last four non-functional procedures cover the "
          "revision 1.1 items that Report 3 moved to this report.")] + land))

# ================================================================ 5. Test reports
add([E.clone(H2, "5. Test Reports"), body(D.REPORT_INTRO), E.clone(H3, "5.1 Builds under Test")])
add(table("Table 5.1 – Builds under test", ["Part", "Build"], D.BUILDS, [4.0, 12.5]))

add([E.clone(H3, "5.2 Automated Test Results")])


def hm(iso):
    return datetime.fromisoformat(iso[:19]).strftime("%d/%m/%Y %H:%M") if iso else "—"


S, B, F, U = RES.get("solver"), RES.get("bll"), RES.get("frontend"), RES.get("unity")
summary = []
summary.append(("Solver service", "Unit, integration", "pytest", str(S["tests"]), str(S["tests"] - S["failed"] -
                S["skipped"]), str(S["failed"]), str(S["skipped"]), f"{S['seconds']:.1f} s", hm(S["started"])))
summary.append(("Web backend (BLL)", "Unit", "xUnit", str(B["tests"]), str(B["tests"] - B["failed"] - B["skipped"]),
                str(B["failed"]), str(B["skipped"]), f"{B['seconds']:.1f} s", hm(B["started"])))
FE_OK = not F.get("failed_files")
summary.append(("Web frontend", "Unit", "node:test", "26", str(F["passed"]), str(F.get("failed", 0)),
                str(26 - F["passed"] - F.get("failed", 0)) + ("" if FE_OK else " ¹"), "—", D.FE_RUN_DATE))
if U:
    summary.append(("Game client", "Unit, integration", "Unity Test Framework", str(U["total"]), str(U["passed"]),
                    str(U["failed"]), str(U["skipped"] + U["inconclusive"]), D.UNITY_RUN[1] + " ³", D.UNITY_RUN[0]))
else:
    summary.append(("Game client", "Unit, integration", "Unity Test Framework", "[[ ]]", "[[ ]]", "[[ ]]", "[[ ]]",
                    "[[ ]]", "[[ ]]"))
IT = RES.get("integration")
if IT:
    summary.append(("Web API integration", "Integration", "xUnit + WebApplicationFactory", str(IT["tests"]),
                    str(IT["tests"] - IT["failed"] - IT["skipped"]), str(IT["failed"]), str(IT["skipped"]),
                    f"{IT['seconds']:.1f} s", hm(IT["started"])))
else:
    summary.append(("Web API integration", "Integration", "xUnit + WebApplicationFactory", "49", "—", "—", "49 ²", "—",
                    "Not run"))
add([body("Table 5.2 sums up every automated suite. Durations are wall-clock times of the run.")])
add(table("Table 5.2 – Automated test results, 06/12/2026",
          ["Suite", "Level", "Framework", "Tests", "Passed", "Failed", "Not run / skipped", "Duration",
           "Run at"], summary, [2.6, 1.9, 2.4, 1.2, 1.4, 1.3, 1.9, 1.7, 2.1], size=9))
add([body("¹ Two of the three test files could not load; see Table 5.6.  ² Not run; see Table 5.6.  ³ " +
          D.UNITY_RUN[2])])

add(table("Table 5.3 – Web backend unit tests by class", ["Test class", "Tests", "Passed", "Failed"],
          [(c, str(d["tests"]), str(d["tests"] - d["failed"] - d["skipped"]), str(d["failed"]))
           for c, d in B["by_class"].items()], [8.5, 2.6, 2.7, 2.7]))
add(table("Table 5.4 – Solver tests by module", ["Test module", "Tests", "Passed", "Failed"],
          [(m, str(d["tests"]), str(d["tests"] - d["failed"] - d["skipped"]), str(d["failed"]))
           for m, d in sorted(S["by_module"].items())], [8.5, 2.6, 2.7, 2.7]))
FAILS = U["failures"] if U else []
SEQ = [f for f in FAILS if "Sequence contains no elements" in f["message"]]
REV = [f for f in FAILS if f not in SEQ and re.search(r"\.(Record|Capture|Film|Zz)|Review|Movie|Demo|Qa", f["name"])]
OTH = [f for f in FAILS if f not in SEQ and f not in REV]
if U:
    add(table("Table 5.5 – Game client tests by assembly", ["Assembly", "Tests", "Passed", "Failed", "Skipped"],
              [(a, str(d["total"]), str(d["passed"]), str(d["failed"]), str(d["skipped"] + d["inconclusive"]))
               for a, d in U["by_assembly"].items()], [7.5, 2.2, 2.3, 2.2, 2.3]))
    if FAILS:
        add([body("Table 5.5a groups the failed game client tests by their failure message. The full list is in "
                  "Table 5.10 at the end of this section.")])
        add(table("Table 5.5a – Failed game client tests by cause", ["Cause", "Tests", "Note"], [
            ("Unhandled exception 'Sequence contains no elements' raised by Map02Arrival.PrepareShoeContacts "
             "(Map02Arrival.Feet.cs, line 86) while Map 2 loads after the boat arrival", str(len(SEQ)),
             "One defect stops every test that goes through the Map 2 arrival. SkinContactTests also reports that the "
             "baked ground-contact samples do not match the player model in use."),
            ("Review, capture and recording tests (names with Record, Capture, Film, Review, Movie, Demo, Qa)",
             str(len(REV)), "They measure poses or record review videos rather than check a requirement."),
            ("Other assertion failures in gameplay, story, audio, animation and coordination tests", str(len(OTH)),
             "Each needs triage: product defect, outdated test or batch-mode effect."),
        ], [8.0, 1.6, 6.9]))
else:
    add(table("Table 5.5 – Game client tests by assembly", ["Assembly", "Tests", "Passed", "Failed"],
              [(a, "[[ ]]", "[[ ]]", "[[ ]]") for a in ("ShadowVale.Tests.EditMode", "ShadowVale.Map01.Tests",
                                                        "ShadowVale.Map02.Tests")], [8.5, 2.6, 2.7, 2.7]))
not_run = [r for r, keep in zip(D.NOT_RUN, (not IT, not FE_OK, not SYS)) if keep]
if not_run:
    add(table("Table 5.6 – Tests not run", ["Suite", "Reason", "Result"], not_run, [4.2, 8.3, 4.0]))

add([E.clone(H3, "5.3 Requirement Coverage")])
GROUP_OF = {}
for gtitle, reqs, crits in fr_data.GROUPS:
    for fid, *_ in reqs:
        GROUP_OF[fid[3:4]] = gtitle.split(" ", 1)[1]
last = {}
for r in SYS:  # lần chạy sau cùng của mỗi test case
    last[r["tc"]] = r


def _sys(name):
    rows = [r for tc, r in last.items() if tc.startswith("TC-") and GROUP_OF.get(tc[3:4]) == name]
    if not SYS:
        return "[[ ]]", "[[ ]]"
    return str(len(rows)), str(sum(1 for r in rows if r["result"].lower() == "pass"))


cov = [(n, str(r), str(t), f"{a} of {r}", *_sys(n)) for n, r, t, a in counts]
tot = [sum(x[i] for x in counts) for i in (1, 2, 3)]
sys_tot = (("**%d**" % sum(int(c[4]) for c in cov), "**%d**" % sum(int(c[5]) for c in cov)) if SYS
           else ("[[ ]]", "[[ ]]"))
cov.append(("**Total**", f"**{tot[0]}**", f"**{tot[1]}**", f"**{tot[2]} of {tot[0]}**", *sys_tot))
add([body("Table 5.7 counts the test cases of Section 4.1 per group and how many requirements already have related "
          "automated tests. The system test columns are filled from the system test run.")])
add(table("Table 5.7 – Functional coverage", ["Group", "Requirements", "Test cases", "With automated tests",
                                              "Test cases executed", "Test cases passed"],
          cov, [4.6, 2.2, 2.0, 2.7, 2.5, 2.5], size=9))

fr_fail = []
for gtitle, reqs, crits in fr_data.GROUPS:
    for fid, *_ in reqs:
        m = re.match(r"U: ([^;]+)", D.AUTO[fid])
        if not m:
            continue
        classes = [c.strip().split(" ")[0] for c in m.group(1).split(",")]
        hit = {c: sum(1 for f in FAILS if f".{c}." in f["name"] or f["name"].startswith(c + ".")) for c in classes}
        hit = {c: n for c, n in hit.items() if n}
        if hit:
            fr_fail.append((fid, ", ".join(f"{c} ({n})" for c, n in hit.items())))
if fr_fail:
    add([body("Table 5.7a lists the functional requirements whose related game client test classes (Section 4.1) had "
              "failures in this run. Their test cases must be run and the failures triaged before they can pass.")])
    add(table("Table 5.7a – Requirements with failed related tests", ["Requirement", "Failed test class (failed tests)"],
              fr_fail, [3.0, 13.5]))

add([E.clone(H3, "5.4 System Test Record"),
     body("Each execution of a test case in Section 4 is recorded with the fields of Table 5.8. A failed execution "
          "opens a GitHub issue with severity, reproduction steps and the test case ID; the issue number goes in the "
          "Defect column.")])
add(table("Table 5.8 – System test record", ["Test case", "Tester", "Date", "Build / content version", "Result",
                                             "Defect"], [(r["tc"], r["tester"], r["date"], r["build"], r["result"], r.get("defect") or "—")
                                                        for r in SYS] or [("[[ ]]",) * 6],
          [2.8, 2.6, 2.2, 4.1, 2.2, 2.6]))

nf = []
for nid, attr, req, metric, *_ in nfr_data.NFR:
    m = MEASURED.get(nid)
    nf.append((nid, metric, m["result"], m["evidence"]) if m else (nid, metric, "[[ ]]", "Not measured in this revision"))
EVID = {"AI-03": "test_m6_solvers, test_exact, test_brute_force_hand, test_qiea passed on test instances",
        "AI-04": "test_qubo_matches_objective (12/12) and test_penalty_dominates (14/14) passed",
        "AI-05": "test_generator_determinism (6/6) passed, including the same-seed test",
        "AI-01": "Not measured; the timeout unit test RemoteSolverClientTests.ASlowSidecarIsCutOffAtTheBudget failed "
                 "on 06/12/2026"}
for aid, req, metric, *_ in ns_ai_data.AIR:
    m = MEASURED.get(aid)
    nf.append((aid, metric, m["result"], m["evidence"]) if m else
              (aid, metric, "[[ ]]", EVID.get(aid, "Not measured in this revision")))
add([E.clone(H3, "5.5 Non-functional and AI Results"),
     body("Table 5.9 lists the thresholds and the evidence available on 06/12/2026. Automated evidence on test "
          "instances supports AI-03 to AI-05 but does not replace the benchmark run on the full seeded suites.")])
add(table("Table 5.9 – Non-functional and AI results", ["ID", "Threshold", "Measured result", "Evidence"],
          nf, [1.6, 7.0, 2.6, 5.3], size=9))

add([E.clone(H3, "5.6 Analysis")])
first = ("Every automated test that ran on 06/12/2026 passed." if not (U and U["failed"]) else
         "All solver, web backend and runnable frontend tests passed; the game client run had failures (Table 5.5a).")
add([bullet(first)] + [bullet(x) for x in D.ANALYSIS[1:]])
if U and U["failed"]:
    add([bullet(f"The game client run had {U['failed']} failed tests out of {U['total']}. {len(SEQ)} of them come from one "
                "exception in the Map 2 arrival (Table 5.5a); fixing it first will show which of those tests hide other "
                "problems. RemoteSolverClientTests.ASlowSidecarIsCutOffAtTheBudget failed, so the solver timeout that "
                "FR-A04 and AI-01 rely on must be checked before the latency measurement."),
         bullet("With 113 failed game client tests and no system test results, the package does not meet the release "
                "criteria of Section 2.1 in this revision.")])
if FAILS:
    add(landscape(table("Table 5.10 – Failed game client tests (first line of each failure message)",
                        ["No", "Test", "Message"],
                        [(f"{i:03d}", f["name"].replace("ShadowVale.", ""), f["message"])
                         for i, f in enumerate(FAILS, start=1)], [1.1, 10.4, 11.0], size=8)))

# ================================================================ III
add([E.clone(H1, "III. Declaration of AI Use"), body(D.AI_DECL)])

E.after(H1, *out)
E.save(OUT)
print("ok", OUT, "TC tables:", tno[0] - 1, "coverage:", counts)
