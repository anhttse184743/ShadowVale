"""Nguồn của các use case diagram trong Report 3 mục 4.2.

Chạy:  python Docs/SRS/diagrams/uc_diagrams.py
Kết quả: uc_web_content.png, uc_web_analytics.png, uc_game.png
cùng thư mục. Mã UC lấy theo Docs/SRS/ID_Registry.md; sửa UC ở registry trước rồi mới sửa file này.
Cần Pillow và font Arial của Windows.
"""
import math
import os

from PIL import Image, ImageDraw, ImageFont

S = 2  # hệ số phóng để ảnh nét khi chèn vào Word
OUT = os.path.dirname(os.path.abspath(__file__))
FONT_DIR = r"C:\Windows\Fonts"
F_UC = ImageFont.truetype(os.path.join(FONT_DIR, "arial.ttf"), 16 * S)
F_UC_ID = ImageFont.truetype(os.path.join(FONT_DIR, "arialbd.ttf"), 16 * S)
F_ACTOR = ImageFont.truetype(os.path.join(FONT_DIR, "arialbd.ttf"), 17 * S)
F_LABEL = ImageFont.truetype(os.path.join(FONT_DIR, "ariali.ttf"), 15 * S)
F_TITLE = ImageFont.truetype(os.path.join(FONT_DIR, "arialbd.ttf"), 18 * S)
INK = (20, 20, 20)
UC_FILL = (255, 252, 230)
UC_W, UC_H = 250, 76


class Diagram:
    def __init__(self, w, h):
        self.img = Image.new("RGB", (w * S, h * S), "white")
        self.d = ImageDraw.Draw(self.img)
        self.uc = {}
        self.actor = {}

    # ---------- primitives ----------
    def _p(self, x, y):
        return (x * S, y * S)

    def line(self, a, b, width=2, dash=None):
        if not dash:
            self.d.line([self._p(*a), self._p(*b)], fill=INK, width=S)
            return
        (x1, y1), (x2, y2) = a, b
        length = math.hypot(x2 - x1, y2 - y1)
        on, off = dash
        pos = 0.0
        while pos < length:
            e = min(pos + on, length)
            p1 = (x1 + (x2 - x1) * pos / length, y1 + (y2 - y1) * pos / length)
            p2 = (x1 + (x2 - x1) * e / length, y1 + (y2 - y1) * e / length)
            self.d.line([self._p(*p1), self._p(*p2)], fill=INK, width=S)
            pos = e + off

    def text_c(self, x, y, txt, font, fill=INK):
        self.d.text(self._p(x, y), txt, font=font, fill=fill, anchor="mm")

    def open_arrow(self, tip, frm, size=12):
        ang = math.atan2(tip[1] - frm[1], tip[0] - frm[0])
        for s in (-1, 1):
            a = ang + math.pi - s * math.radians(28)
            self.line(tip, (tip[0] + size * math.cos(a), tip[1] + size * math.sin(a)))

    def hollow_triangle(self, tip, frm, size=16):
        ang = math.atan2(tip[1] - frm[1], tip[0] - frm[0])
        pts = [tip]
        for s in (-1, 1):
            a = ang + math.pi - s * math.radians(30)
            pts.append((tip[0] + size * math.cos(a), tip[1] + size * math.sin(a)))
        self.d.polygon([self._p(*p) for p in pts], outline=INK, fill="white", width=S)

    # ---------- UML elements ----------
    def boundary(self, x1, y1, x2, y2, title):
        self.d.rectangle([self._p(x1, y1), self._p(x2, y2)], outline=INK, width=S + 1)
        self.text_c((x1 + x2) / 2, y1 + 22, title, F_TITLE)

    def add_actor(self, key, x, y, name, stereotype=None):
        d = self.d
        d.ellipse([self._p(x - 13, y - 52), self._p(x + 13, y - 26)], outline=INK, width=S + 1)
        self.line((x, y - 26), (x, y + 12))
        self.line((x - 26, y - 12), (x + 26, y - 12))
        self.line((x, y + 12), (x - 20, y + 44))
        self.line((x, y + 12), (x + 20, y + 44))
        yy = y + 62
        if stereotype:
            self.text_c(x, yy, f"«{stereotype}»", F_LABEL)
            yy += 20
        for part in name.split("\n"):
            self.text_c(x, yy, part, F_ACTOR)
            yy += 21
        self.actor[key] = (x, y)

    def add_uc(self, key, x, y, name, w=UC_W, h=UC_H):
        self.d.ellipse([self._p(x - w / 2, y - h / 2), self._p(x + w / 2, y + h / 2)],
                       outline=INK, width=S + 1, fill=UC_FILL)
        lines = self._wrap(name, w * 0.78)
        total = 19 * (len(lines) + 1)
        yy = y - total / 2 + 10
        self.text_c(x, yy, key, F_UC_ID)
        for ln in lines:
            yy += 19
            self.text_c(x, yy, ln, F_UC)
        self.uc[key] = (x, y, w, h)

    def _wrap(self, txt, maxw):
        words, lines, cur = txt.split(), [], ""
        for wd in words:
            trial = (cur + " " + wd).strip()
            if self.d.textlength(trial, font=F_UC) / S <= maxw or not cur:
                cur = trial
            else:
                lines.append(cur)
                cur = wd
        lines.append(cur)
        return lines

    def _edge(self, key, toward):
        x, y, w, h = self.uc[key]
        dx, dy = toward[0] - x, toward[1] - y
        t = 1 / math.sqrt((dx / (w / 2)) ** 2 + (dy / (h / 2)) ** 2)
        return (x + dx * t, y + dy * t)

    def assoc(self, actor_key, uc_key, to_side=False):
        ax, ay = self.actor[actor_key]
        ux, uy, uw, _ = self.uc[uc_key]
        start = (ax + (30 if ux > ax else -30), ay - 12)
        if to_side:  # nối vào điểm mép trái/phải để không cắt qua ellipse khác cùng cột
            end = (ux - uw / 2 if ux > ax else ux + uw / 2, uy)
        else:
            end = self._edge(uc_key, start)
        self.line(start, end)

    def dep(self, src, dst, label):
        """«include» / «extend»: mũi tên nét đứt từ src tới dst."""
        a = self._edge(src, self.uc[dst][:2])
        b = self._edge(dst, self.uc[src][:2])
        self.line(a, b, dash=(9, 6))
        self.open_arrow(b, a)
        mx, my = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
        tw = self.d.textlength(f"«{label}»", font=F_LABEL) / S
        self.d.rectangle([self._p(mx - tw / 2 - 3, my - 10), self._p(mx + tw / 2 + 3, my + 10)], fill="white")
        self.text_c(mx, my, f"«{label}»", F_LABEL)

    def generalize(self, points):
        """Đường tổng quát hóa; điểm cuối là đỉnh tam giác chạm actor cha."""
        for a, b in zip(points, points[1:]):
            self.line(a, b)
        self.hollow_triangle(points[-1], points[-2])

    def save(self, name):
        self.img.save(os.path.join(OUT, name), dpi=(200, 200))


def fig_web_content():
    g = Diagram(1500, 1170)
    g.boundary(260, 60, 1240, 980, "ShadowVale Web Platform – Content and Accounts")
    g.add_actor("guest", 120, 170, "Guest")
    g.add_actor("designer", 120, 560, "Designer")
    g.add_actor("admin", 1380, 560, "Admin")
    g.add_actor("auth", 750, 1065, "Authenticated User")
    g.add_uc("UC-01", 430, 150, "Log In to Web Platform")
    g.add_uc("UC-03", 440, 320, "Author Game Content")
    g.add_uc("UC-06", 440, 450, "Submit Content for Review")
    g.add_uc("UC-16", 775, 490, "Validate Content Bundle")
    g.add_uc("UC-04", 750, 650, "View Version History")
    g.add_uc("UC-05", 750, 800, "Compare Content Versions")
    g.add_uc("UC-14", 1060, 250, "Review Content Version")
    g.add_uc("UC-15", 1060, 400, "Publish Content Version")
    g.add_uc("UC-17", 1060, 550, "Roll Back Published Version")
    g.add_uc("UC-18", 1060, 760, "Manage Web Accounts")
    g.add_uc("UC-02", 610, 905, "Log Out of Web Platform")
    g.add_uc("UC-39", 890, 905, "Change Own Password")
    g.assoc("guest", "UC-01")
    for u in ("UC-03", "UC-06", "UC-16", "UC-04", "UC-05"):
        g.assoc("designer", u)
    for u in ("UC-14", "UC-15", "UC-17", "UC-18", "UC-04", "UC-05"):
        g.assoc("admin", u)
    for u in ("UC-02", "UC-39"):
        x, y, w, h = g.uc[u]
        start = (750 + (-12 if x < 750 else 12), 1065 - 56)
        g.line(start, g._edge(u, start))
    g.dep("UC-06", "UC-16", "include")
    g.dep("UC-15", "UC-16", "include")
    g.dep("UC-05", "UC-04", "extend")
    # Designer và Admin là con của Authenticated User (tam giác chạm cánh tay actor cha)
    g.generalize([(120, 640), (120, 1053), (718, 1053)])
    g.generalize([(1380, 640), (1380, 1053), (782, 1053)])
    g.save("uc_web_content.png")


def fig_web_analytics():
    g = Diagram(1400, 820)
    g.boundary(300, 60, 1100, 760, "ShadowVale Web Platform – Analytics and Solver Configuration")
    g.add_actor("analyst", 140, 400, "Analyst")
    g.add_actor("designer", 1260, 230, "Designer")
    g.add_actor("admin", 1260, 560, "Admin")
    g.add_uc("UC-22", 700, 180, "View Difficulty Heatmap")
    g.add_uc("UC-23", 700, 330, "Analyze Gameplay Metrics")
    g.add_uc("UC-24", 700, 480, "Compare AI Methods")
    g.add_uc("UC-25", 700, 650, "Manage Solver Configurations")
    for u in ("UC-22", "UC-23", "UC-24", "UC-25"):
        g.assoc("analyst", u)
        g.assoc("admin", u)
    for u in ("UC-22", "UC-23", "UC-24"):
        g.assoc("designer", u)
    g.save("uc_web_analytics.png")


def fig_game():
    g = Diagram(1620, 1220)
    g.boundary(260, 40, 1300, 1180, "ShadowVale Game Client")
    g.add_actor("player", 110, 610, "Player")
    g.add_actor("timer", 1470, 500, "Timer")
    g.add_actor("solver", 1470, 860, "Solver Service", stereotype="system")
    order = [
        ("UC-26", "Start New Game"), ("UC-27", "Load Saved Game"), ("UC-28", "Save Game"),
        ("UC-29", "Explore Map"), ("UC-40", "Manage Inventory"), ("UC-30", "Engage Enemies"),
        ("UC-34", "Take Cover"), ("UC-31", "Fight Enemy Squad"), ("UC-33", "Perform Silent Takedown"),
        ("UC-35", "Craft Item"), ("UC-36", "Repair Weapon"), ("UC-37", "Trade with NPC"),
        ("UC-38", "View Skill Progress"),
    ]
    for i, (k, n) in enumerate(order):
        g.add_uc(k, 540, 110 + 84 * i, n, h=72)
        g.assoc("player", k, to_side=True)
    g.add_uc("UC-32", 1000, 110 + 84 * 7, "Coordinate Enemy Squad")
    g.dep("UC-31", "UC-32", "include")
    g.assoc("timer", "UC-32")
    g.assoc("solver", "UC-32")
    g.save("uc_game.png")


if __name__ == "__main__":
    fig_web_content()
    fig_web_analytics()
    fig_game()
    print("ok")
