"""Nguồn activity diagram của Report 3 mục 4.1 (WF-01…WF-05).

Chạy:  python Docs/SRS/diagrams/activity_diagrams.py
Kết quả: act_wf01.png … act_wf05b.png cùng thư mục. Mã WF/UC/BR theo Docs/SRS/ID_Registry.md.
Mỗi nút đặt theo (làn, cột phụ, hàng); nhánh lỗi đi sang cột phụ bên phải và kết thúc ở nút final riêng.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from diagram_kit import Canvas, font, FILL_ACTION, FILL_HEADER  # noqa: E402

OUT = os.path.dirname(os.path.abspath(__file__))
F_ACT = font(15)
F_GUARD = font(12.5, italic=True)
F_LANE = font(15, bold=True)
F_TAG = font(14, bold=True)
F_TIME = font(13)


class Activity:
    def __init__(self, title, lanes, rows, colw=190, rowh=72):
        self.title, self.lanes, self.colw, self.rowh = title, lanes, colw, rowh
        self.margin = 16
        self.top = 16 + 30 + 40  # khung + thẻ tên + tiêu đề làn
        self.lane_x = []
        x = self.margin
        for _, n in lanes:
            self.lane_x.append((x, x + n * colw))
            x += n * colw
        self.width = x + self.margin
        self.height = self.top + rows * rowh + 24
        self.c = Canvas(self.width, self.height)
        self.nodes, self.edges = {}, []

    def xy(self, lane, sub, row):
        return self.lane_x[lane][0] + (sub + 0.5) * self.colw, self.top + row * self.rowh + self.rowh / 2

    def add(self, nid, kind, lane, sub, row, text=""):
        x, y = self.xy(lane, sub, row)
        w = h = 0
        lines = []
        if kind == "action":
            w = self.colw - 34
            lines = self.c.wrap(text, w - 14, F_ACT)
            h = max(44, 18 * len(lines) + 12)
        elif kind in ("decision", "merge"):
            w = h = 34
        elif kind == "start":
            w = h = 20
        elif kind == "end":
            w = h = 24
        elif kind == "time":
            w, h = 22, 28
            lines = self.c.wrap(text, self.colw - 30, F_TIME)
        self.nodes[nid] = dict(kind=kind, x=x, y=y, w=w, h=h, lines=lines, lane=lane)

    def anchor(self, nid, side):
        n = self.nodes[nid]
        return {"top": (n["x"], n["y"] - n["h"] / 2), "bottom": (n["x"], n["y"] + n["h"] / 2),
                "left": (n["x"] - n["w"] / 2, n["y"]), "right": (n["x"] + n["w"] / 2, n["y"])}[side]

    def edge(self, a, b, guard=None, mode="auto", late=False, loop_x=None, side=None):
        self.edges.append(dict(a=a, b=b, guard=guard, mode=mode, late=late, loop_x=loop_x, side=side))

    def lane_left(self, lane):
        return self.lane_x[lane][0]

    def lane_right(self, lane):
        return self.lane_x[lane][1]

    # ---------- render ----------
    def _route(self, e):
        A, B = self.nodes[e["a"]], self.nodes[e["b"]]
        m = e["mode"]
        if m == "auto":
            s, t = self.anchor(e["a"], "bottom"), self.anchor(e["b"], "top")
            if abs(s[0] - t[0]) < 1:
                return [s, t]
            gap = min(20, (t[1] - s[1]) / 2)
            ym = t[1] - gap if e["late"] else s[1] + gap
            return [s, (s[0], ym), (t[0], ym), t]
        if m == "side":
            if abs(A["y"] - B["y"]) < 1:  # cùng hàng: nối thẳng
                if B["x"] > A["x"]:
                    return [self.anchor(e["a"], "right"), self.anchor(e["b"], "left")]
                return [self.anchor(e["a"], "left"), self.anchor(e["b"], "right")]
            s = self.anchor(e["a"], "right" if B["x"] > A["x"] else "left")
            t = self.anchor(e["b"], "top")
            return [s, (t[0], s[1]), t]
        if m == "into":
            s = self.anchor(e["a"], "bottom")
            t = self.anchor(e["b"], "left" if A["x"] < B["x"] else "right")
            return [s, (s[0], t[1]), t]
        if m == "loop":
            sd = e["side"]
            s, t = self.anchor(e["a"], sd), self.anchor(e["b"], sd)
            x = e["loop_x"]
            return [s, (x, s[1]), (x, t[1]), t]
        raise ValueError(m)

    def _guard(self, pts, text, loop=False):
        (x1, y1), (x2, y2) = pts[0], pts[1]
        if loop:  # vòng lặp: chữ nằm trên đoạn ngang, giữa đường vòng và nút
            lines = self.c.wrap(text, abs(x2 - x1) - 14, F_GUARD)
            self.c.text_block(min(x1, x2) + 6, y1 - 3, lines, F_GUARD, anchor="lb", bg=True)
            return
        lines = self.c.wrap(text, 158, F_GUARD)
        if abs(y1 - y2) < 1:  # đoạn đầu nằm ngang: chữ phía trên
            if x2 > x1:
                self.c.text_block(x1 + 6, y1 - 3, lines, F_GUARD, anchor="lb", bg=True)
            else:  # nhánh sang trái: chữ phía dưới để không đè đường đi vào nút quyết định
                self.c.text_block(x1 - 6, y1 + 3, lines, F_GUARD, anchor="ra", bg=True)
        else:  # đoạn đầu đi xuống
            goes_right = len(pts) > 2 and pts[2][0] > pts[1][0]
            if goes_right:  # chữ dưới đoạn ngang, ngay sau chỗ rẽ
                self.c.text_block(pts[1][0] + 10, pts[1][1] + 3, lines, F_GUARD, anchor="la", bg=True)
            else:
                self.c.text_block(x1 + 6, y1 + 3, lines, F_GUARD, anchor="la", bg=True)

    def render(self, fname):
        c = self.c
        top_frame = 16
        c.d.rectangle([c.p(self.margin - 6, top_frame), c.p(self.width - self.margin + 6, self.height - 8)],
                      outline=(20, 20, 20), width=2)
        tag = f"act {self.title}"
        tw = c.d.textlength(tag, font=F_TAG) / 2
        tx0, ty0 = self.margin - 6, top_frame
        c.d.polygon([c.p(tx0, ty0), c.p(tx0 + tw + 20, ty0), c.p(tx0 + tw + 20, ty0 + 18),
                     c.p(tx0 + tw + 10, ty0 + 28), c.p(tx0, ty0 + 28)], outline=(20, 20, 20), fill="white", width=2)
        c.text_block(tx0 + 8, ty0 + 14, [tag], F_TAG, anchor="lm")
        hy0, hy1 = top_frame + 34, top_frame + 34 + 36
        for (name, _), (x0, x1) in zip(self.lanes, self.lane_x):
            c.d.rectangle([c.p(x0, hy0), c.p(x1, hy1)], outline=(20, 20, 20), fill=FILL_HEADER, width=2)
            c.text_block((x0 + x1) / 2, (hy0 + hy1) / 2, [name], F_LANE)
            c.d.line([c.p(x0, hy1), c.p(x0, self.height - 8)], fill=(20, 20, 20), width=2)
            c.d.line([c.p(x1, hy1), c.p(x1, self.height - 8)], fill=(20, 20, 20), width=2)
        routes = [(e, self._route(e)) for e in self.edges]
        for e, pts in routes:
            c.polyline(pts)
            c.arrow_filled(pts[-1], pts[-2])
        for n in self.nodes.values():
            k, x, y = n["kind"], n["x"], n["y"]
            if k == "action":
                c.rrect(x, y, n["w"], n["h"], FILL_ACTION)
                c.text_block(x, y, n["lines"], F_ACT, lh=18)
            elif k in ("decision", "merge"):
                c.diamond(x, y, n["w"] / 2)
            elif k == "start":
                c.disc(x, y, 10)
            elif k == "end":
                c.bullseye(x, y, 12)
            elif k == "time":
                c.hourglass(x, y)
                c.text_block(x, y - 18, n["lines"], F_TIME, anchor="mb", bg=True)
        for e, pts in routes:
            if e["guard"]:
                self._guard(pts, e["guard"], loop=e["mode"] == "loop")
        c.save(os.path.join(OUT, fname))


def wf01():
    a = Activity("WF-01 Publish game content", [("Designer", 1), ("Admin", 1), ("Web system", 2), ("Game client", 2)], 22)
    D, A, W, G = 0, 1, 2, 3
    a.add("s0", "start", D, 0, 0)
    a.add("a1", "action", D, 0, 1, "Edit Draft content (UC-03)")
    a.add("a2", "action", W, 0, 2, "Check field ranges, references and revision")
    a.add("d1", "decision", W, 0, 3)
    a.add("e1", "action", W, 1, 4, "Reject save; show MSG02 or MSG08")
    a.add("f1", "end", W, 1, 5)
    a.add("a3", "action", W, 0, 4, "Save Draft with a new revision")
    a.add("a4", "action", D, 0, 5, "Request validation")
    a.add("a5", "action", W, 0, 6, "Validate bundle (UC-16)")
    a.add("d2", "decision", W, 0, 7)
    a.add("e2", "action", W, 1, 8, "Show error report (MSG06)")
    a.add("f2", "end", W, 1, 9)
    a.add("a6", "action", D, 0, 8, "Submit for review (UC-06)")
    a.add("a7", "action", W, 0, 9, "Set InReview; lock content")
    a.add("a8", "action", A, 0, 10, "Review version (UC-14)")
    a.add("d3", "decision", A, 0, 11)
    a.add("e3", "action", W, 1, 12, "Record Rejected with the note")
    a.add("f3", "end", W, 1, 13)
    a.add("a9", "action", W, 0, 12, "Record Approved")
    a.add("a10", "action", A, 0, 13, "Confirm publication (UC-15)")
    a.add("d4", "decision", W, 0, 14)
    a.add("e4", "action", W, 1, 15, "Refuse; keep the current version")
    a.add("f4", "end", W, 1, 16)
    a.add("a11", "action", W, 0, 15, "Archive old version, publish target, write history")
    a.add("a12", "action", G, 0, 17, "Start session; request manifest and bundle")
    a.add("d5", "decision", G, 0, 18)
    a.add("a13", "action", G, 0, 19, "Cache bundle; apply it to the session")
    a.add("e5", "action", G, 1, 19, "Use last valid cache or built-in content")
    a.add("m1", "merge", G, 0, 20)
    a.add("f5", "end", G, 0, 21)
    E = a.edge
    E("s0", "a1"); E("a1", "a2"); E("a2", "d1")
    E("d1", "e1", "[record invalid or revision stale] BR-54, BR-23", "side"); E("e1", "f1")
    E("d1", "a3", "[valid]"); E("a3", "a4"); E("a4", "a5"); E("a5", "d2")
    E("d2", "e2", "[bundle invalid] BR-01", "side"); E("e2", "f2")
    E("d2", "a6", "[valid]"); E("a6", "a7"); E("a7", "a8"); E("a8", "d3")
    E("d3", "e3", "[reject, note given] BR-48", "side"); E("e3", "f3")
    E("d3", "a9", "[approve] BR-02"); E("a9", "a10"); E("a10", "d4")
    E("d4", "e4", "[not Approved or checksum changed] BR-03", "side"); E("e4", "f4")
    E("d4", "a11", "[valid] BR-04, BR-28"); E("a11", "a12", late=True); E("a12", "d5")
    E("d5", "a13", "[valid and compatible] BR-06")
    E("d5", "e5", "[unavailable or invalid] BR-29", "side")
    E("a13", "m1"); E("e5", "m1", mode="into"); E("m1", "f5")
    a.render("act_wf01.png")


def wf02():
    a = Activity("WF-02 Coordinate an enemy squad",
                 [("Player", 1), ("Game client", 2), ("Solver Service", 1), ("Timer", 1)], 19)
    P, G, S, T = 0, 1, 2, 3
    a.add("s0", "start", P, 0, 0)
    a.add("a1", "action", P, 0, 1, "Move or make noise near a squad")
    a.add("a2", "action", G, 1, 2, "Enemy detects player; state SpotPlayer")
    a.add("m1", "merge", G, 1, 3)
    a.add("a3", "action", G, 1, 4, "Collect tactical state; build QUBO")
    a.add("d1", "decision", G, 1, 5)
    a.add("a4", "action", S, 0, 6, "Solve QUBO within the 120 ms budget")
    a.add("d2", "decision", G, 1, 7)
    a.add("m2", "merge", G, 0, 7)
    a.add("d3", "decision", G, 1, 8)
    a.add("m3", "merge", G, 0, 8)
    a.add("a5", "action", G, 0, 9, "Solve with local greedy; record the reason")
    a.add("m4", "merge", G, 1, 10)
    a.add("a6", "action", G, 1, 11, "Apply targets; record the solver used")
    a.add("a7", "action", G, 1, 12, "Enemies take cover and engage")
    a.add("a8", "action", P, 0, 13, "Fight, take cover or evade (UC-30, UC-34)")
    a.add("d4", "decision", G, 1, 14)
    a.add("a9", "action", G, 0, 15, "Boss calls reinforcements")
    a.add("m5", "merge", G, 1, 16)
    a.add("d5", "decision", G, 1, 17)
    a.add("t1", "time", T, 0, 17, "Replan cooldown ends")
    a.add("f1", "end", G, 1, 18)
    E = a.edge
    E("s0", "a1"); E("a1", "a2"); E("a2", "m1"); E("m1", "a3"); E("a3", "d1")
    E("d1", "a4", "[remote solver configured]")
    E("d1", "m2", "[greedy configured]", "side")
    E("a4", "d2")
    E("d2", "m2", "[no valid answer in 120 ms] BR-08", "side")
    E("d2", "d3", "[answer received]")
    E("d3", "m3", "[obsolete or infeasible] BR-07, BR-09", "side")
    E("m2", "m3"); E("m3", "a5")
    E("d3", "m4", "[valid plan]"); E("a5", "m4", mode="into")
    E("m4", "a6"); E("a6", "a7"); E("a7", "a8"); E("a8", "d4")
    E("d4", "a9", "[boss health below 50%] BR-52", "side")
    E("d4", "m5", "[otherwise]"); E("a9", "m5", mode="into"); E("m5", "d5")
    E("d5", "f1", "[encounter over]")
    E("d5", "t1", "[encounter continues]", "side")
    E("t1", "m1", mode="loop", side="right", loop_x=a.lane_right(T) - 10)
    a.render("act_wf02.png")


def wf03():
    a = Activity("WF-03 Play the campaign and save progress", [("Player", 1), ("Game client", 3)], 18)
    P, G = 0, 1
    a.add("s0", "start", P, 0, 0)
    a.add("a1", "action", P, 0, 1, "Choose New Game or Load Game")
    a.add("d1", "decision", P, 0, 2)
    a.add("d2", "decision", P, 0, 3)
    a.add("a2", "action", G, 0, 4, "Run tutorial; checkpoints stay in the session")
    a.add("m1", "merge", P, 0, 5)
    a.add("a3", "action", G, 0, 6, "Show opening; load Map 1")
    a.add("a4", "action", G, 1, 3, "Validate save envelope and version")
    a.add("d3", "decision", G, 1, 4)
    a.add("e1", "action", G, 2, 5, "Show MSG15; stay in the menu")
    a.add("f1", "end", G, 2, 6)
    a.add("a5", "action", G, 1, 5, "Restore saved scene and state")
    a.add("m2", "merge", G, 0, 7)
    a.add("m3", "merge", P, 0, 8)
    a.add("a6", "action", P, 0, 9, "Explore and complete objectives (UC-29)")
    a.add("a7", "action", P, 0, 10, "Request save")
    a.add("d4", "decision", G, 0, 11)
    a.add("e2", "action", G, 2, 12, "Show MSG17 with the reason")
    a.add("a8", "action", G, 0, 12, "Write temporary file; replace the slot")
    a.add("d5", "decision", G, 0, 13)
    a.add("e3", "action", G, 1, 14, "Show MSG18; keep the previous save")
    a.add("a9", "action", G, 0, 14, "Show MSG14")
    a.add("m4", "merge", G, 1, 15)
    a.add("d6", "decision", P, 0, 16)
    a.add("f2", "end", P, 0, 17)
    E = a.edge
    E("s0", "a1"); E("a1", "d1")
    E("d1", "d2", "[New Game]")
    E("d1", "a4", "[Load or Continue]", "side")
    E("d2", "a2", "[play tutorial] BR-16", "side")
    E("d2", "m1", "[skip tutorial]"); E("a2", "m1", mode="into")
    E("m1", "a3")
    E("a4", "d3")
    E("d3", "e1", "[invalid or unsupported] BR-53", "side"); E("e1", "f1")
    E("d3", "a5", "[valid] BR-19, BR-35")
    E("a3", "m2"); E("a5", "m2", mode="into")
    E("m2", "m3"); E("m3", "a6"); E("a6", "a7"); E("a7", "d4")
    E("d4", "e2", "[save blocked] BR-18, BR-32", "side")
    E("d4", "a8", "[allowed]"); E("a8", "d5")
    E("d5", "e3", "[write failed] BR-33", "side")
    E("d5", "a9", "[written]")
    E("e3", "m4"); E("a9", "m4", mode="into"); E("e2", "m4", mode="into")
    E("m4", "d6")
    E("d6", "f2", "[quit]")
    E("d6", "m3", "[continue playing]", mode="loop", side="left", loop_x=a.lane_left(P) + 10)
    a.render("act_wf03.png")


def wf04():
    a = Activity("WF-04 Collect and upload telemetry", [("Game client", 2), ("Backend", 2)], 18)
    G, B = 0, 1
    a.add("s0", "start", G, 0, 0)
    a.add("a1", "action", G, 0, 1, "Start game session")
    a.add("d1", "decision", G, 0, 2)
    a.add("a2", "action", B, 0, 3, "Register session; assign solver configuration")
    a.add("m1", "merge", G, 0, 4)
    a.add("a3", "action", G, 0, 5, "Record allowed events")
    a.add("a4", "action", G, 0, 6, "Session ends: spool it to the disk queue")
    a.add("d2", "decision", G, 0, 7)
    a.add("a5", "action", G, 1, 8, "Drop the oldest session and report it")
    a.add("m2", "merge", G, 0, 9)
    a.add("m3", "merge", G, 0, 10)
    a.add("a6", "action", G, 0, 11, "Upload session to the backend")
    a.add("d3", "decision", G, 0, 12)
    a.add("t1", "time", G, 1, 12, "Backoff interval elapses")
    a.add("d4", "decision", B, 0, 13)
    a.add("e1", "action", B, 1, 14, "Reject as permanent error")
    a.add("a7", "action", B, 0, 14, "Store session and events; skip duplicates")
    a.add("a8", "action", G, 0, 15, "Reconcile counts; remove session from queue")
    a.add("f1", "end", G, 0, 16)
    a.add("a9", "action", G, 1, 16, "Quarantine and report the rejection")
    a.add("f2", "end", G, 1, 17)
    E = a.edge
    E("s0", "a1"); E("a1", "d1")
    E("d1", "a2", "[online]", "side")
    E("d1", "m1", "[offline]"); E("a2", "m1", mode="into")
    E("m1", "a3"); E("a3", "a4"); E("a4", "d2")
    E("d2", "a5", "[more than 50 pending] BR-42", "side")
    E("d2", "m2", "[otherwise]"); E("a5", "m2", mode="into")
    E("m2", "m3"); E("m3", "a6"); E("a6", "d3")
    E("d3", "t1", "[network or server failure]", "side")
    E("t1", "m3", mode="loop", side="right", loop_x=a.lane_right(G) - 10)
    E("d3", "d4", "[delivered]")
    E("d4", "e1", "[over 2 MiB or invalid] BR-41", "side")
    E("d4", "a7", "[valid] BR-12")
    E("a7", "a8"); E("a8", "f1")
    E("e1", "a9", late=True); E("a9", "f2")
    a.render("act_wf04.png")


def wf05a():
    a = Activity("WF-05 Analyze gameplay and compare AI methods", [("Web user", 1), ("Web system", 4)], 7, rowh=86)
    U, W = 0, 1
    a.add("s0", "start", U, 0, 0)
    a.add("a1", "action", U, 0, 1, "Open Analytics; choose a view and filters")
    a.add("d1", "decision", W, 0, 2)
    a.add("a2", "action", W, 0, 3, "Aggregate matching events (BR-11)")
    a.add("d2", "decision", W, 0, 4)
    a.add("e1", "action", W, 1, 5, "Show MSG11 (empty state)")
    a.add("f1", "end", W, 1, 6)
    a.add("a3", "action", W, 0, 5, "Show charts with units and denominators")
    a.add("f2", "end", W, 0, 6)
    a.add("d3", "decision", W, 2, 3)
    a.add("e2", "action", W, 3, 4, "Do not combine; ask to narrow the filters")
    a.add("f3", "end", W, 3, 5)
    a.add("a4", "action", W, 2, 4, "Group comparable observations")
    a.add("a5", "action", W, 2, 5, "Show metrics, sample counts and fallback rule (BR-30)")
    a.add("f4", "end", W, 2, 6)
    E = a.edge
    E("s0", "a1"); E("a1", "d1")
    E("d1", "a2", "[Gameplay or Heatmap]")
    E("d1", "d3", "[AI comparison]", "side")
    E("a2", "d2")
    E("d2", "e1", "[no matching data]", "side"); E("e1", "f1")
    E("d2", "a3", "[data found]"); E("a3", "f2")
    E("d3", "e2", "[versions or sources mixed] BR-13", "side"); E("e2", "f3")
    E("d3", "a4", "[compatible]"); E("a4", "a5"); E("a5", "f4")
    a.render("act_wf05a.png")


def wf05b():
    a = Activity("WF-05 Manage solver configurations", [("Web user", 1), ("Web system", 2)], 8)
    U, W = 0, 1
    a.add("s0", "start", U, 0, 0)
    a.add("a1", "action", U, 0, 1, "Create or clone a solver configuration")
    a.add("d1", "decision", W, 0, 2)
    a.add("e1", "action", W, 1, 3, "Show MSG10")
    a.add("f1", "end", W, 1, 4)
    a.add("a2", "action", W, 0, 3, "Save the configuration as inactive")
    a.add("a3", "action", U, 0, 4, "Activate the configuration")
    a.add("d2", "decision", W, 0, 5)
    a.add("e2", "action", W, 1, 6, "Refuse activation")
    a.add("f2", "end", W, 1, 7)
    a.add("a4", "action", W, 0, 6, "Activate the configuration")
    a.add("f3", "end", W, 0, 7)
    E = a.edge
    E("s0", "a1"); E("a1", "d1")
    E("d1", "e1", "[user is a Designer] BR-26", "side"); E("e1", "f1")
    E("d1", "a2", "[Analyst or Admin] BR-25"); E("a2", "a3"); E("a3", "d2")
    E("d2", "e2", "[budget or weights differ] BR-40", "side"); E("e2", "f2")
    E("d2", "a4", "[same as active configurations]"); E("a4", "f3")
    a.render("act_wf05b.png")


if __name__ == "__main__":
    wf01(); wf02(); wf03(); wf04(); wf05a(); wf05b()
    print("ok")
