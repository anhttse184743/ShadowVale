"""Nguồn state machine diagram của Report 3 mục 4.4.

Chạy:  python Docs/SRS/diagrams/state_diagrams.py
Kết quả: stm_content_version.png, stm_solver_configuration.png, stm_web_account.png cùng thư mục.
Nhãn chuyển trạng thái viết theo dạng UML: event [guard] / action, kèm mã BR theo Docs/SRS/ID_Registry.md.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from diagram_kit import Canvas, font, FILL_STATE  # noqa: E402

OUT = os.path.dirname(os.path.abspath(__file__))
F_STATE = font(18, bold=True)
F_LBL = font(16)
F_TAG = font(14, bold=True)
SW, SH = 170, 56


class StateDiagram:
    def __init__(self, w, h, title):
        self.c = Canvas(w, h)
        self.w, self.h, self.title = w, h, title
        self.states = {}

    def state(self, key, name, x, y):
        self.states[key] = (x, y)
        self.c.rrect(x, y, SW, SH, FILL_STATE, radius=16)
        self.c.text_block(x, y, [name], F_STATE)

    def initial(self, x, y):
        self.c.disc(x, y, 11)

    def final(self, x, y):
        self.c.bullseye(x, y, 13)

    def trans(self, pts, label, at, anchor, maxw=200):
        self.c.polyline(pts)
        self.c.arrow_filled(pts[-1], pts[-2])
        lines = self.c.wrap(label, maxw, F_LBL)
        self.c.text_block(at[0], at[1], lines, F_LBL, anchor=anchor, bg=True)

    def frame(self):
        c = self.c
        c.d.rectangle([c.p(8, 8), c.p(self.w - 8, self.h - 8)], outline=(20, 20, 20), width=2)
        tag = f"stm {self.title}"
        tw = c.d.textlength(tag, font=F_TAG) / 2
        c.d.polygon([c.p(8, 8), c.p(8 + tw + 20, 8), c.p(8 + tw + 20, 26), c.p(8 + tw + 10, 36), c.p(8, 36)],
                    outline=(20, 20, 20), fill="white", width=2)
        c.text_block(16, 22, [tag], F_TAG, anchor="lm")

    def save(self, name):
        self.c.save(os.path.join(OUT, name))


def content_version():
    g = StateDiagram(1480, 660, "ContentVersion")
    g.frame()
    y1, y2, h2 = 250, 480, SH / 2
    xs = dict(draft=230, review=570, approved=900, published=1220)
    g.initial(70, y1)
    # Đường nối vẽ trước để khối trạng thái che đầu mút
    g.trans([(81, y1), (xs["draft"] - SW / 2, y1)], "create or clone", (88, y1 - 6), "lb", 80)
    g.trans([(xs["draft"] - 30, y1 - h2), (xs["draft"] - 30, y1 - 90), (xs["draft"] + 30, y1 - 90),
             (xs["draft"] + 30, y1 - h2)],
            "edit [Draft, valid record] / new revision  BR-23, BR-54", (xs["draft"], y1 - 96), "mb", 260)
    g.trans([(xs["draft"] + SW / 2, y1), (xs["review"] - SW / 2, y1)],
            "submit [bundle validated, unchanged] / lock content  BR-01, BR-47",
            (xs["draft"] + SW / 2 + 8, y1 - 6), "lb", 150)
    g.trans([(xs["review"] + SW / 2, y1), (xs["approved"] - SW / 2, y1)],
            "approve [Admin] BR-02", (xs["review"] + SW / 2 + 8, y1 - 6), "lb", 150)
    g.trans([(xs["approved"] + SW / 2, y1), (xs["published"] - SW / 2, y1)],
            "publish [Admin, checksum unchanged] / archive previous  BR-03, BR-28",
            (xs["approved"] + SW / 2 + 8, y1 - 6), "lb", 140)
    g.trans([(xs["review"], y1 + h2), (xs["review"], y2 - h2)],
            "reject [Admin, note given]  BR-02, BR-48", (xs["review"] + 10, (y1 + y2) / 2), "lm", 170)
    g.trans([(xs["review"] - SW / 2, y2), (xs["draft"], y2), (xs["draft"], y1 + h2)],
            "edit [Designer]  BR-47", ((xs["draft"] + xs["review"]) / 2 - 20, y2 + 8), "ma", 200)
    g.trans([(xs["published"] - 22, y1 + h2), (xs["published"] - 22, y2 - h2)],
            "another version published or rolled back  BR-04, BR-28",
            (xs["published"] - 32, (y1 + y2) / 2), "rm", 190)
    g.trans([(xs["published"] + 22, y2 - h2), (xs["published"] + 22, y1 + h2)],
            "roll back [Admin, published before, reason given]  BR-49, BR-50",
            (xs["published"] + 32, (y1 + y2) / 2), "lm", 180)
    g.trans([(xs["draft"] - 50, y1 + h2), (xs["draft"] - 50, 600), (xs["published"], 600),
             (xs["published"], y2 + h2)],
            "delete Draft (soft archive; never a rollback target, BR-50)",
            ((xs["draft"] + xs["published"]) / 2, 594), "mb", 420)
    g.state("draft", "Draft", xs["draft"], y1)
    g.state("review", "InReview", xs["review"], y1)
    g.state("approved", "Approved", xs["approved"], y1)
    g.state("published", "Published", xs["published"], y1)
    g.state("rejected", "Rejected", xs["review"], y2)
    g.state("archived", "Archived", xs["published"], y2)
    g.save("stm_content_version.png")


def solver_configuration():
    g = StateDiagram(920, 470, "SolverConfiguration")
    g.frame()
    y, h2 = 220, SH / 2
    xi, xa = 330, 760
    g.initial(70, y)
    g.trans([(81, y), (xi - SW / 2, y)], "create or clone  BR-25", (88, y - 6), "lb", 140)
    g.trans([(xi - 30, y - h2), (xi - 30, y - 90), (xi + 30, y - 90), (xi + 30, y - h2)],
            "edit parameters [not referenced]  BR-39", (xi, y - 96), "mb", 260)
    g.trans([(xi + SW / 2, y - 14), (xa - SW / 2, y - 14)],
            "activate [same budget and weights as active ones]  BR-40", ((xi + xa) / 2, y - 20), "mb", 240)
    g.trans([(xa - SW / 2, y + 14), (xi + SW / 2, y + 14)], "deactivate", ((xi + xa) / 2, y + 20), "ma", 240)
    g.trans([(xi, y + h2), (xi, 400 - 13)], "delete [not referenced]  BR-39", (xi + 10, (y + 400) / 2 + 10), "lm", 200)
    g.final(xi, 400)
    g.state("inactive", "Inactive", xi, y)
    g.state("active", "Active", xa, y)
    g.save("stm_solver_configuration.png")


def web_account():
    g = StateDiagram(920, 360, "WebAccount")
    g.frame()
    y, h2 = 230, SH / 2
    xa, xd = 330, 760
    g.initial(70, y)
    g.trans([(81, y), (xa - SW / 2, y)], "Admin creates  BR-15, BR-24", (88, y - 6), "lb", 120)
    g.trans([(xa - 30, y - h2), (xa - 30, y - 90), (xa + 30, y - 90), (xa + 30, y - h2)],
            "change role or password / revoke sessions  BR-38", (xa, y - 96), "mb", 300)
    g.trans([(xa + SW / 2, y - 14), (xd - SW / 2, y - 14)],
            "deactivate [not own account] / revoke sessions  BR-37, BR-38", ((xa + xd) / 2, y - 20), "mb", 240)
    g.trans([(xd - SW / 2, y + 14), (xa + SW / 2, y + 14)],
            "reactivate / earlier sessions stay revoked  BR-38", ((xa + xd) / 2, y + 20), "ma", 240)
    g.state("active", "Active", xa, y)
    g.state("deactivated", "Deactivated", xd, y)
    g.save("stm_web_account.png")


if __name__ == "__main__":
    content_version(); solver_configuration(); web_account()
    print("ok")
