"""Gom kết quả test thật thành r5_results.json cho build_r5.py.

Chạy:  python -I collect_results.py <thư mục testruns>
Thư mục testruns chứa: solver.xml (pytest --junitxml), bll.trx (dotnet test --logger trx), fe.txt (npm test, chép
nguyên đầu ra), unity_editmode.xml (Unity -runTests -testResults, NUnit 3). Thiếu file nào thì mục đó là null.
"""
import collections
import json
import os
import re
import sys
import xml.etree.ElementTree as ET
from datetime import datetime


def num(v):
    """Unity ghi số thập phân theo locale máy (dấu phẩy)."""
    return float(str(v or 0).replace(",", "."))

RUNS = sys.argv[1]
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "r5_results.json")
res = {}


def path(name):
    p = os.path.join(RUNS, name)
    return p if os.path.exists(p) else None


# ---------------------------------------------------------------- pytest
if path("solver.xml"):
    r = ET.parse(path("solver.xml")).getroot()
    s = next(r.iter("testsuite"))
    mods = collections.OrderedDict()
    for tc in r.iter("testcase"):
        m = tc.get("classname").split(".")[-1]
        d = mods.setdefault(m, {"tests": 0, "failed": 0, "skipped": 0})
        d["tests"] += 1
        if tc.find("failure") is not None or tc.find("error") is not None:
            d["failed"] += 1
        if tc.find("skipped") is not None:
            d["skipped"] += 1
    res["solver"] = {"tests": int(s.get("tests")), "failed": int(s.get("failures")) + int(s.get("errors")),
                     "skipped": int(s.get("skipped")), "seconds": float(s.get("time")),
                     "started": s.get("timestamp"), "by_module": mods}

# ---------------------------------------------------------------- xUnit (trx): bll.trx = BLL, it.trx = tích hợp
def read_trx(p):
    t = ET.parse(p).getroot()
    ns = t.tag.split("}")[0][1:]
    q = lambda tag: "{%s}%s" % (ns, tag)  # noqa: E731
    cls_of = {}
    for u in t.iter(q("UnitTest")):
        cls_of[u.get("id")] = u.find(q("TestMethod")).get("className").split(".")[-1]
    by = collections.OrderedDict()
    for r_ in t.iter(q("UnitTestResult")):
        c = cls_of[r_.get("testId")]
        d = by.setdefault(c, {"tests": 0, "failed": 0, "skipped": 0})
        d["tests"] += 1
        if r_.get("outcome") == "Failed":
            d["failed"] += 1
        elif r_.get("outcome") not in ("Passed",):
            d["skipped"] += 1
    c = t.find(q("ResultSummary")).find(q("Counters"))
    times = t.find(q("Times"))
    st = datetime.fromisoformat(times.get("start")[:26])
    fi = datetime.fromisoformat(times.get("finish")[:26])
    return {"tests": int(c.get("total")), "failed": int(c.get("failed")),
            "skipped": int(c.get("total")) - int(c.get("passed")) - int(c.get("failed")),
            "seconds": round((fi - st).total_seconds(), 1), "started": times.get("start"),
            "by_class": dict(sorted(by.items()))}


if path("bll.trx"):
    res["bll"] = read_trx(path("bll.trx"))
if path("it.trx"):
    res["integration"] = read_trx(path("it.trx"))

# ---------------------------------------------------------------- node:test (đầu ra chữ)
if path("fe.txt"):
    txt = open(path("fe.txt"), encoding="utf-8", errors="replace").read()
    passed = len(re.findall(r"^\s*✔ ", txt, re.M))
    failed = len([x for x in re.findall(r"^\s*✖ (.*)$", txt, re.M)
                  if not x.startswith("tests") and not x.startswith("failing tests")])
    failed_files = sorted(set(re.findall(r"✖ tests\\(\S+?\.ts)", txt)))
    missing = sorted(set(re.findall(r"Cannot find package '([^']+)'", txt)))
    res["frontend"] = {"passed": passed, "failed": failed, "failed_files": failed_files, "missing_packages": missing}

# ---------------------------------------------------------------- Unity (NUnit 3)
if path("unity_editmode.xml"):
    r = ET.parse(path("unity_editmode.xml")).getroot()
    asm = collections.OrderedDict()
    failures = []
    for s in r.iter("test-suite"):
        if s.get("type") == "Assembly":
            name = os.path.splitext(os.path.basename(s.get("name")))[0]
            asm[name] = {k: int(s.get(k, 0)) for k in ("total", "passed", "failed", "skipped", "inconclusive")}
            asm[name]["seconds"] = num(s.get("duration"))
    for tc in r.iter("test-case"):
        if tc.get("result") == "Failed":
            msg = tc.find("failure/message")
            failures.append({"name": tc.get("fullname"),
                             "message": (msg.text or "").strip().splitlines()[0][:300] if msg is not None else ""})
    res["unity"] = {k: int(r.get(k, 0)) for k in ("total", "passed", "failed", "skipped", "inconclusive")}
    res["unity"].update({"seconds": num(r.get("duration")), "started": r.get("start-time"),
                         "ended": r.get("end-time"), "by_assembly": asm, "failures": failures})

json.dump(res, open(OUT, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
print(json.dumps({k: {kk: vv for kk, vv in v.items() if not isinstance(vv, (dict, list))} for k, v in res.items()},
                 indent=1, ensure_ascii=False))
