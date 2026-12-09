"""Nguồn screen flow của Report 3 mục 5 (game client và web platform).

Chạy:  python Docs/SRS/diagrams/screen_flows.py
Kết quả: flow_game.png, flow_web.png cùng thư mục. Mã UI theo Docs/SRS/ID_Registry.md; quyền truy cập
khớp ma trận phân quyền R3 mục 4.3.6.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from diagram_kit import Canvas, font, FILL_ACTION, FILL_STATE  # noqa: E402

OUT = os.path.dirname(os.path.abspath(__file__))
F_ID = font(15, bold=True)
F_NAME = font(15)
F_LBL = font(13.5, italic=True)
F_FRAME = font(14, bold=True)
BW, BH = 200, 62


class Flow:
    def __init__(self, w, h):
        self.c = Canvas(w, h)
        self.box = {}

    def screen(self, key, ui, name, x, y, dashed=False, fill=FILL_STATE):
        c = self.c
        c.rrect(x, y, BW, BH, fill, radius=10)
        if dashed:  # viền nét đứt cho màn hình còn chờ quyết định phạm vi
            c.rrect(x, y, BW, BH, "white", radius=10)
            for (a, b) in [((x - BW / 2, y - BH / 2), (x + BW / 2, y - BH / 2)),
                           ((x - BW / 2, y + BH / 2), (x + BW / 2, y + BH / 2)),
                           ((x - BW / 2, y - BH / 2), (x - BW / 2, y + BH / 2)),
                           ((x + BW / 2, y - BH / 2), (x + BW / 2, y + BH / 2))]:
                c.d.line([c.p(*a), c.p(*b)], fill="white", width=4)
                c.seg(a, b, dash=(7, 5))
        lines = c.wrap(name, BW - 16, F_NAME)
        c.text_block(x, y - 9 * len(lines), [ui], F_ID)
        c.text_block(x, y + 9, lines, F_NAME, lh=17)
        self.box[key] = (x, y)

    def side(self, key, s):
        x, y = self.box[key]
        return {"l": (x - BW / 2, y), "r": (x + BW / 2, y), "t": (x, y - BH / 2), "b": (x, y + BH / 2)}[s]

    def arrow(self, pts, label=None, at=None, anchor="lb", maxw=170, both=False):
        c = self.c
        c.polyline(pts)
        c.arrow_filled(pts[-1], pts[-2])
        if both:
            c.arrow_filled(pts[0], pts[1])
        if label:
            lines = c.wrap(label, maxw, F_LBL)
            c.text_block(at[0], at[1], lines, F_LBL, anchor=anchor, bg=True)

    def frame(self, x0, y0, x1, y1, title):
        c = self.c
        for a, b in [((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0))]:
            c.seg(a, b, dash=(8, 6))
        c.text_block(x0 + 10, y0 + 6, [title], F_FRAME, anchor="la", bg=True)

    def save(self, name):
        self.c.save(os.path.join(OUT, name))


def game():
    f = Flow(1360, 700)
    f.frame(980, 60, 1330, 650, "Gameplay overlays")
    f.screen("01", "UI-01", "Boot and loading", 130, 110)
    f.screen("02", "UI-02", "Main menu and tutorial choice", 430, 110)
    f.screen("03", "UI-03", "Tutorial", 430, 300)
    f.screen("04", "UI-04", "Map 1 / Map 2 HUD", 760, 300)
    f.screen("09", "UI-09", "Pause and save/load", 760, 510)
    f.screen("10", "UI-10", "Failure and chapter events", 380, 510)
    ox = 1155
    for i, (k, ui, n) in enumerate([("05", "UI-05", "Inventory and equipment"), ("06", "UI-06", "Crafting and repair"),
                                    ("07", "UI-07", "Skills"), ("08", "UI-08", "Quest journal and maps")]):
        f.screen(k, ui, n, ox, 140 + 105 * i)
    f.screen("19", "UI-19", "Trader and Safe Camp services [pending scope]", ox, 140 + 105 * 4 + 40, dashed=True)
    f.arrow([f.side("01", "r"), f.side("02", "l")], "content ready", (f.side("01", "r")[0] + 8, 104), "lb", 90)
    f.arrow([f.side("02", "b"), f.side("03", "t")], "New Game, play tutorial", (440, 150), "la", 150)
    f.arrow([f.side("02", "r"), (760, 110), f.side("04", "t")], "Skip tutorial, Continue or Load",
            (f.side("02", "r")[0] + 10, 104), "lb", 200)
    f.arrow([f.side("03", "r"), f.side("04", "l")], "finish or skip", (540, 294), "lb", 110)
    f.arrow([(f.side("04", "r")[0], 300), (980, 300)], "open / close", (868, 294), "lb", 110, both=True)
    f.arrow([f.side("04", "b"), f.side("09", "t")], "Esc / Resume", (770, 380), "la", 120, both=True)
    f.arrow([(720, 331), (720, 450), (600, 450), (600, 510), f.side("10", "r")], "mission failed or chapter event",
            (594, 456), "ra", 105)
    f.arrow([f.side("10", "t"), (380, 410), (690, 410), (690, 331)], "retry or continue", (440, 404), "lb", 140)
    f.arrow([f.side("09", "b"), (760, 620), (250, 620), (250, 170), (360, 170), (360, 141)], "Return to title",
            (520, 626), "ma", 160)
    f.arrow([(840, 541), (840, 620), (888, 620)], None)
    f.c.bullseye(900, 620, 12)
    f.c.text_block(918, 620, ["Quit"], F_LBL, anchor="lm", bg=True)
    f.save("flow_game.png")


def web():
    f = Flow(1580, 680)
    rows = [("Designer workspace", 130, [("12", "UI-12", "Content authoring"), ("13d", "UI-13", "Versions and compare"),
                                         ("16d", "UI-16", "Analytics (read only)")]),
            ("Admin workspace", 330, [("14", "UI-14", "Reviews"), ("13a", "UI-13", "Versions, publish and roll back"),
                                      ("15", "UI-15", "Users"), ("16a", "UI-16", "Analytics and solver configurations")]),
            ("Analyst workspace", 530, [("16n", "UI-16", "Analytics and solver configurations")])]
    xs = [440, 670, 900, 1130]
    for title, y, screens in rows:
        f.frame(310, y - 70, 1245, y + 60, title)
        for (k, ui, n), x in zip(screens, xs):
            f.screen(k, ui, n, x, y + 8)
    f.screen("11", "UI-11", "Login", 130, 330, fill=FILL_ACTION)
    lx, ly = f.side("11", "r")
    f.arrow([(lx, ly - 14), (300, ly - 14), (300, 138), (340, 138)], "[Designer]", (lx + 8, ly - 20), "lb")
    f.arrow([(lx, ly + 8), (340, ly + 8)], "[Admin]", (lx + 8, ly + 2), "la")
    f.arrow([(lx, ly + 22), (290, ly + 22), (290, 538), (340, 538)], "[Analyst]", (lx + 8, ly + 28), "la")
    # Màn hình dùng chung cho mọi tài khoản đã đăng nhập
    f.c.seg((1275, 130), (1275, 590))
    for y in (130, 330, 530):
        f.c.seg((1245, y), (1275, y))
    f.screen("17", "UI-17", "Change password", 1465, 230, fill=FILL_ACTION)
    f.screen("18", "UI-18", "Access and error states", 1465, 430, fill=FILL_ACTION)
    f.arrow([(1275, 230), f.side("17", "l")], None)
    f.arrow([(1275, 430), f.side("18", "l")], None)
    f.c.text_block(1282, 222, ["account", "menu"], F_LBL, anchor="lb", bg=True)
    f.c.text_block(1282, 422, ["forbidden or", "failed request"], F_LBL, anchor="lb", bg=True)
    f.arrow([(1275, 590), (1275, 640), (130, 640), f.side("11", "b")], "Log out (any workspace)", (700, 634), "mb", 260)
    f.save("flow_web.png")


if __name__ == "__main__":
    game(); web()
    print("ok")
