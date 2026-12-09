"""Hàm vẽ UML cho Report 4: deployment node, package, class, ERD (crow's foot) và sequence diagram.

Dựng trên diagram_kit.Canvas (Pillow, Arial). Tọa độ tính bằng điểm logic; ảnh xuất ra gấp S lần.
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from diagram_kit import Canvas, font, INK, FILL_ACTION, FILL_STATE, FILL_HEADER  # noqa: E402,F401

OUT = os.path.dirname(os.path.abspath(__file__))
F_TITLE = font(17, bold=True)
F_NAME = font(15, bold=True)
F_STEREO = font(13, italic=True)
F_ROW = font(13)
F_ROW_B = font(13, bold=True)
F_LBL = font(13)
F_TAG = font(13, bold=True)
FILL_PKG = (240, 244, 250)
FILL_NODE = (245, 245, 245)
FILL_EXT = (250, 236, 236)
FILL_CLASS = (255, 252, 230)
FILL_IFACE = (234, 248, 236)
ROW_H = 17


class Box:
    def __init__(self, x, y, w, h):
        self.x, self.y, self.w, self.h = x, y, w, h

    @property
    def cx(self):
        return self.x + self.w / 2

    @property
    def cy(self):
        return self.y + self.h / 2

    def side(self, s, f=0.5):
        """Điểm trên cạnh: s in 'l','r','t','b'; f là tỉ lệ dọc cạnh (0..1)."""
        if s == "l":
            return (self.x, self.y + self.h * f)
        if s == "r":
            return (self.x + self.w, self.y + self.h * f)
        if s == "t":
            return (self.x + self.w * f, self.y)
        return (self.x + self.w * f, self.y + self.h)


class Diagram:
    def __init__(self, w, h, kind, title):
        self.c = Canvas(w, h)
        self.w, self.h = w, h
        self.frame(kind, title)

    # ---------------- khung ----------------
    def frame(self, kind, title):
        c = self.c
        c.d.rectangle([c.p(6, 6), c.p(self.w - 6, self.h - 6)], outline=INK, width=2)
        tag = f"{kind} {title}"
        tw = c.d.textlength(tag, font=F_TAG) / 2
        c.d.polygon([c.p(6, 6), c.p(6 + tw + 20, 6), c.p(6 + tw + 20, 22), c.p(6 + tw + 10, 32), c.p(6, 32)],
                    outline=INK, fill="white", width=2)
        c.text_block(14, 19, [tag], F_TAG, anchor="lm")

    def save(self, name):
        # Bảng màu 64 màu: hình chỉ có vài màu nền + chữ khử răng cưa, nên nhỏ đi nhiều mà không mờ.
        self.c.img.quantize(colors=64).save(os.path.join(OUT, name), dpi=(200, 200), optimize=True)

    # ---------------- hình khối ----------------
    def rect(self, x, y, w, h, fill="white", dash=None, width=1):
        c = self.c
        if dash:
            for a, b in (((x, y), (x + w, y)), ((x + w, y), (x + w, y + h)), ((x + w, y + h), (x, y + h)), ((x, y + h), (x, y))):
                c.seg(a, b, dash)
            return Box(x, y, w, h)
        c.d.rectangle([c.p(x, y), c.p(x + w, y + h)], outline=INK, width=S_W(width), fill=fill)
        return Box(x, y, w, h)

    def node(self, x, y, w, h, name, stereo="device", fill=FILL_NODE, depth=12):
        """Deployment node dạng khối hộp 3D; trả về Box mặt trước."""
        c = self.c
        top = [(x, y), (x + depth, y - depth), (x + w + depth, y - depth), (x + w, y)]
        right = [(x + w, y), (x + w + depth, y - depth), (x + w + depth, y + h - depth), (x + w, y + h)]
        c.d.polygon([c.p(*q) for q in top], outline=INK, fill=(225, 225, 225), width=2)
        c.d.polygon([c.p(*q) for q in right], outline=INK, fill=(210, 210, 210), width=2)
        c.d.rectangle([c.p(x, y), c.p(x + w, y + h)], outline=INK, width=2, fill=fill)
        c.text_block(x + w / 2, y + 6, [f"«{stereo}»"], F_STEREO, anchor="ma")
        c.text_block(x + w / 2, y + 22, [name], F_NAME, anchor="ma")
        return Box(x, y, w, h)

    def component(self, x, y, w, h, name, stereo="component", fill=FILL_ACTION, lines=()):
        c = self.c
        c.d.rectangle([c.p(x, y), c.p(x + w, y + h)], outline=INK, width=2, fill=fill)
        ix, iy = x + w - 22, y + 6  # biểu tượng component
        c.d.rectangle([c.p(ix, iy), c.p(ix + 14, iy + 16)], outline=INK, width=2, fill="white")
        for dy in (3, 9):
            c.d.rectangle([c.p(ix - 4, iy + dy), c.p(ix + 4, iy + dy + 4)], outline=INK, width=2, fill="white")
        yy = y + 6
        if stereo:
            c.text_block(x + w / 2 - 8, yy, [f"«{stereo}»"], F_STEREO, anchor="ma")
            yy += 16
        nm = c.wrap(name, w - 34, F_NAME)
        c.text_block(x + w / 2 - 8, yy, nm, F_NAME, anchor="ma")
        yy += 18 * len(nm) + 2
        for ln in lines:
            for wl in c.wrap(ln, w - 12, F_ROW):
                c.text_block(x + w / 2, yy, [wl], F_ROW, anchor="ma")
                yy += ROW_H
        return Box(x, y, w, h)

    def package(self, x, y, w, h, name, fill=FILL_PKG, items=(), tab_w=None, cols=1):
        """Package dạng thư mục; tên trên tab, items liệt kê trong thân."""
        c = self.c
        tw = tab_w or min(w, c.d.textlength(name, font=F_NAME) / 2 + 18)
        c.d.rectangle([c.p(x, y), c.p(x + tw, y + 20)], outline=INK, width=2, fill=fill)
        c.d.rectangle([c.p(x, y + 20), c.p(x + w, y + h)], outline=INK, width=2, fill=fill)
        c.text_block(x + 8, y + 10, [name], F_NAME, anchor="lm")
        if items:
            per = math.ceil(len(items) / cols)
            colw = (w - 16) / cols
            for i, it in enumerate(items):
                col, row = divmod(i, per)
                c.text_block(x + 8 + col * colw, y + 28 + row * ROW_H, [it], F_ROW, anchor="la")
        return Box(x, y, w, h)

    def class_box(self, x, y, name, attrs=(), ops=(), w=None, stereo=None, fill=None, italic=False):
        """Class UML 3 ngăn. Bề rộng tự tính nếu không cho w. Trả về Box."""
        c = self.c
        fill = fill or (FILL_IFACE if stereo == "interface" else FILL_CLASS)
        fname = font(14, bold=True, italic=italic or stereo == "interface")
        rows = list(attrs) + list(ops)
        need = max([c.d.textlength(r, font=F_ROW) / 2 for r in rows] + [c.d.textlength(name, font=fname) / 2]) + 14
        w = w or max(120, need)
        head = 22 + (15 if stereo else 0)
        ha = ROW_H * len(attrs) + 6 if attrs else 6
        ho = ROW_H * len(ops) + 6 if ops else 6
        h = head + ha + ho
        c.d.rectangle([c.p(x, y), c.p(x + w, y + h)], outline=INK, width=2, fill=fill)
        yy = y + 4
        if stereo:
            c.text_block(x + w / 2, yy, [f"«{stereo}»"], F_STEREO, anchor="ma")
            yy += 15
        c.text_block(x + w / 2, yy, [name], fname, anchor="ma")
        y1 = y + head
        c.seg((x, y1), (x + w, y1))
        for i, a in enumerate(attrs):
            c.text_block(x + 6, y1 + 3 + i * ROW_H, [a], F_ROW, anchor="la")
        y2 = y1 + ha
        c.seg((x, y2), (x + w, y2))
        for i, o in enumerate(ops):
            c.text_block(x + 6, y2 + 3 + i * ROW_H, [o], F_ROW, anchor="la")
        return Box(x, y, w, h)

    def entity(self, x, y, name, cols, w=None):
        """Bảng ERD: cols là list (khóa, tên cột) với khóa in 'PK','FK','PK,FK','U','' ."""
        c = self.c
        need = max([c.d.textlength(n, font=F_ROW) / 2 for _, n in cols] + [c.d.textlength(name, font=F_NAME) / 2]) + 50
        w = w or max(150, need)
        h = 22 + ROW_H * len(cols) + 6
        c.d.rectangle([c.p(x, y), c.p(x + w, y + h)], outline=INK, width=2, fill="white")
        c.d.rectangle([c.p(x, y), c.p(x + w, y + 22)], outline=INK, width=2, fill=FILL_HEADER)
        c.text_block(x + w / 2, y + 11, [name], F_NAME)
        c.seg((x + 38, y + 22), (x + 38, y + h))
        for i, (k, n) in enumerate(cols):
            yy = y + 25 + i * ROW_H
            fnt = F_ROW_B if "PK" in k else F_ROW
            c.text_block(x + 5, yy, [k], F_ROW_B, anchor="la")
            c.text_block(x + 44, yy, [n], fnt, anchor="la")
        return Box(x, y, w, h)

    def note(self, x, y, w, text):
        c = self.c
        lines = c.wrap(text, w - 16, F_ROW)
        h = ROW_H * len(lines) + 12
        k = 10
        pts = [(x, y), (x + w - k, y), (x + w, y + k), (x + w, y + h), (x, y + h)]
        c.d.polygon([c.p(*q) for q in pts], outline=INK, fill=(255, 255, 240), width=2)
        c.polyline([(x + w - k, y), (x + w - k, y + k), (x + w, y + k)])
        c.text_block(x + 8, y + 6, lines, F_ROW, anchor="la")
        return Box(x, y, w, h)

    # ---------------- đường nối ----------------
    def link(self, pts, start="none", end="open", dash=None, label=None, at=None, anchor="mm", maxw=180,
             start_label=None, end_label=None):
        """Nối theo các điểm pts. Kiểu đầu: none, open (mũi tên hở), filled, triangle (tam giác rỗng),
        diamond (thoi rỗng), diamond_f (thoi đặc), và ERD: one, many, zero_one, zero_many, one_many."""
        c = self.c
        pts = [tuple(p) for p in pts]
        c.polyline(pts, dash)
        self._end(pts[0], pts[1], start)
        self._end(pts[-1], pts[-2], end)
        if label:
            if at is None:
                mid = len(pts) // 2
                a, b = pts[mid - 1], pts[mid]
                at = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
            c.text_block(at[0], at[1], c.wrap(label, maxw, F_LBL), F_LBL, anchor=anchor, bg=True)
        for lbl, (p, q) in ((start_label, (pts[0], pts[1])), (end_label, (pts[-1], pts[-2]))):
            if lbl:
                dx, dy = q[0] - p[0], q[1] - p[1]
                n = math.hypot(dx, dy) or 1
                ux, uy = dx / n, dy / n
                px, py = p[0] + ux * 16 - uy * 9, p[1] + uy * 16 + ux * 9
                c.text_block(px, py, [lbl], F_LBL, anchor="mm", bg=True)

    def _end(self, tip, frm, kind):
        c = self.c
        if kind == "none":
            return
        ang = math.atan2(tip[1] - frm[1], tip[0] - frm[0])
        ux, uy = math.cos(ang), math.sin(ang)
        nx, ny = -uy, ux

        def P(a, b):  # a dọc đường (lùi khỏi đầu), b ngang
            return (tip[0] - ux * a + nx * b, tip[1] - uy * a + ny * b)

        if kind == "open":
            c.polyline([P(11, 6), tip, P(11, -6)])
        elif kind == "filled":
            c.arrow_filled(tip, frm, 11)
        elif kind == "triangle":
            c.d.polygon([c.p(*q) for q in (tip, P(14, 8), P(14, -8))], outline=INK, fill="white", width=2)
        elif kind in ("diamond", "diamond_f"):
            c.d.polygon([c.p(*q) for q in (tip, P(9, 6), P(18, 0), P(9, -6))], outline=INK,
                        fill=INK if kind == "diamond_f" else "white", width=2)
        else:  # ERD
            bar_one = lambda a: c.seg(P(a, 7), P(a, -7))  # noqa: E731
            if kind in ("one", "one_many"):
                bar_one(14 if kind == "one" else 16)
            if kind == "one":
                bar_one(9)
            if kind in ("many", "zero_many", "one_many"):
                c.seg(P(11, 0), P(0, 8))
                c.seg(P(11, 0), P(0, -8))
                c.seg(P(11, 0), tip)
            if kind in ("zero_one", "zero_many"):
                r = 4.5
                cx, cy = P(17 if kind == "zero_many" else 15, 0)
                c.d.ellipse([c.p(cx - r, cy - r), c.p(cx + r, cy + r)], outline=INK, width=2, fill="white")
            if kind == "zero_one":
                bar_one(8)


def S_W(width):
    return max(2, int(width * 2))


# ======================= sequence diagram =======================
class Sequence:
    """Sequence diagram tự xếp dọc: thêm participant rồi gọi msg/ret/self_msg/frag theo thứ tự thời gian."""

    def __init__(self, w, title, participants, top=56, gap=None, head_w=190, step=34):
        self.w, self.title, self.top, self.step = w, title, top, step
        self.parts = []  # (key, label, kind, x)
        n = len(participants)
        gap = gap or (w - 60) / n
        for i, p in enumerate(participants):
            key, label = p[0], p[1]
            kind = p[2] if len(p) > 2 else "obj"
            self.parts.append((key, label, kind, 30 + gap * (i + 0.5)))
        self.x = {k: x for k, _, _, x in self.parts}
        self.head_w = min(head_w, gap - 12)
        self.ops = []  # ghi lại, vẽ khi save vì cần biết chiều cao
        self.y = top + 92
        self._m = Canvas(10, 10)  # chỉ để đo chữ khi xếp dòng
        self.act = {}  # key -> [start_y]
        self.acts = []  # (key, y0, y1, depth)
        self.frags = []
        self.stack = []

    # ---- thao tác ----
    def activate(self, k):
        self.act.setdefault(k, []).append(self.y - 4)

    def deactivate(self, k):
        y0 = self.act[k].pop()
        self.acts.append((k, y0, self.y - 10, len(self.act[k])))

    def _depth(self, k):
        return len(self.act.get(k, []))

    def _lines(self, text, w):
        return self._m.wrap(text, w, F_LBL)

    def msg(self, a, b, text, kind="sync", activate=False):
        n = len(self._lines(text, max(abs(self.x[b] - self.x[a]) - 10, 170)))
        self.y += (n - 1) * 16
        self.ops.append(("msg", a, b, text, kind, self.y, self._depth(a), self._depth(b) + (1 if activate else 0)))
        if activate:
            self.y += 4
            self.activate(b)
            self.y -= 4
        self.y += self.step

    def ret(self, a, b, text=""):
        self.msg(a, b, text, kind="return")

    def self_msg(self, a, text, activate=False):
        n = len(self._lines(text, 330))
        self.ops.append(("self", a, None, text, "sync", self.y, self._depth(a), 0))
        self.y += self.step + 10 + max(0, n - 1) * 16

    def frag_start(self, op, guard, left, right):
        self.stack.append([op, guard, left, right, self.y - 12, []])
        self.y += 40

    def frag_else(self, guard):
        self.stack[-1][5].append((self.y - 10, guard))
        self.y += 40

    def frag_end(self):
        op, guard, left, right, y0, elses = self.stack.pop()
        self.frags.append((op, guard, left, right, y0, self.y - 6, elses, len(self.stack)))
        self.y += 12

    def note(self, k, text, w=200, side="r"):
        n = len(self._m.wrap(text, w - 16, F_ROW))
        self.ops.append(("note", k, side, text, w, self.y, 0, 0))
        self.y += 14 + ROW_H * n

    def space(self, dy=12):
        self.y += dy

    # ---- vẽ ----
    def save(self, name):
        h = self.y + 30
        d = Diagram(self.w, h, "sd", self.title)
        c = d.c
        for op, guard, left, right, y0, y1, elses, depth in sorted(self.frags, key=lambda f: f[7]):
            xl = self.x[left] - self.head_w / 2 - 6 + depth * 8
            xr = self.x[right] + self.head_w / 2 + 6 - depth * 8
            c.d.rectangle([c.p(xl, y0), c.p(xr, y1)], outline=INK, width=2)
            tw = c.d.textlength(op, font=F_TAG) / 2
            c.d.polygon([c.p(xl, y0), c.p(xl + tw + 14, y0), c.p(xl + tw + 14, y0 + 12), c.p(xl + tw + 8, y0 + 18),
                         c.p(xl, y0 + 18)], outline=INK, fill="white", width=2)
            c.text_block(xl + 5, y0 + 9, [op], F_TAG, anchor="lm")
            for ye, g in elses:
                c.seg((xl, ye), (xr, ye), dash=(7, 5))
        for key, label, kind, x in self.parts:
            lines = c.wrap(label, self.head_w - 10, F_NAME)
            hh = max(34, 18 * len(lines) + 12)
            y0 = self.top + 34 - hh / 2
            if kind == "actor":
                hy = self.top
                c.d.ellipse([c.p(x - 8, hy - 2), c.p(x + 8, hy + 14)], outline=INK, width=2, fill="white")
                c.polyline([(x, hy + 14), (x, hy + 34)])
                c.polyline([(x - 14, hy + 20), (x + 14, hy + 20)])
                c.polyline([(x - 11, hy + 48), (x, hy + 34), (x + 11, hy + 48)])
                c.text_block(x, hy + 52, lines, F_NAME, anchor="ma")
                ytop = hy + 52 + 18 * len(lines)
            else:
                fill = FILL_EXT if kind == "ext" else (FILL_IFACE if kind == "db" else FILL_STATE)
                c.d.rectangle([c.p(x - self.head_w / 2, y0), c.p(x + self.head_w / 2, y0 + hh)], outline=INK, width=2,
                              fill=fill)
                c.text_block(x, y0 + hh / 2, lines, F_NAME)
                ytop = y0 + hh
            c.seg((x, ytop), (x, h - 16), dash=(6, 5))
        for k, y0, y1, depth in self.acts:
            x = self.x[k] + depth * 6
            c.d.rectangle([c.p(x - 5, y0), c.p(x + 5, max(y1, y0 + 12))], outline=INK, width=2, fill="white")
        for op, guard, left, right, y0, y1, elses, depth in self.frags:
            xl = self.x[left] - self.head_w / 2 - 6 + depth * 8
            tw = c.d.textlength(op, font=F_TAG) / 2
            if guard:
                c.text_block(xl + tw + 20, y0 + 10, [f"[{guard}]"], F_LBL, anchor="lm", bg=True)
            for ye, g in elses:
                c.text_block(xl + 8, ye + 11, [f"[{g}]"], F_LBL, anchor="lm", bg=True)
        for op in self.ops:
            typ = op[0]
            if typ == "msg":
                _, a, b, text, kind, y, da, db = op
                sgn = 1 if self.x[b] > self.x[a] else -1
                xa = self.x[a] + ((da - 1) * 6 + 5 * sgn if da else 0)
                xb = self.x[b] + ((db - 1) * 6 - 5 * sgn if db else 0)
                if kind == "return":
                    c.seg((xa, y), (xb, y), dash=(7, 5))
                    d._end((xb, y), (xa, y), "open")
                else:
                    c.seg((xa, y), (xb, y))
                    d._end((xb, y), (xa, y), "filled" if kind == "sync" else "open")
                lines = c.wrap(text, max(abs(self.x[b] - self.x[a]) - 10, 170), F_LBL)
                c.text_block((xa + xb) / 2, y - 3, lines, F_LBL, anchor="mb", bg=True)
            elif typ == "self":
                _, a, _, text, _, y, da, _ = op
                x = self.x[a] + (5 if da else 0)
                c.polyline([(x, y), (x + 34, y), (x + 34, y + 20), (x, y + 20)])
                d._end((x, y + 20), (x + 34, y + 20), "filled")
                c.text_block(x + 40, y + 10, c.wrap(text, 330, F_LBL), F_LBL, anchor="lm", bg=True)
            elif typ == "note":
                _, k, side, text, w, y, _, _ = op
                x = self.x[k] + 14 if side == "r" else self.x[k] - 14 - w
                d.note(x, y - 12, w, text)
        d.save(name)
        return h


KINDS = {  # (dash, start, end)
    "dep": ((8, 5), "none", "open"),
    "real": ((8, 5), "none", "triangle"),
    "gen": (None, "none", "triangle"),
    "assoc": (None, "none", "open"),
    "comp": (None, "diamond_f", "none"),
    "agg": (None, "diamond", "none"),
}


def conn(d, a, b, kind="dep", label=None, via=None, fa=0.5, fb=0.5, **kw):
    """Nối box a -> box b. Tự chọn đường thẳng khi hai box chồng nhau theo một trục, nếu không thì đi chữ L.
    via='h' ép L đi ngang trước, 'v' đi dọc trước. fa/fb: vị trí điểm nối trên đoạn chồng (0..1)."""
    dash, s, e = KINDS[kind]
    ox0, ox1 = max(a.x, b.x), min(a.x + a.w, b.x + b.w)
    oy0, oy1 = max(a.y, b.y), min(a.y + a.h, b.y + b.h)
    if via is None and ox1 - ox0 > 20:
        x = ox0 + (ox1 - ox0) * fa
        pts = [(x, a.y + a.h), (x, b.y)] if b.y > a.y else [(x, a.y), (x, b.y + b.h)]
    elif via is None and oy1 - oy0 > 20:
        y = oy0 + (oy1 - oy0) * fa
        pts = [(a.x + a.w, y), (b.x, y)] if b.x > a.x else [(a.x, y), (b.x + b.w, y)]
    elif via == "v":
        x = a.x + a.w * fa
        y = b.y + b.h * fb
        pts = [(x, a.y + a.h) if b.cy > a.cy else (x, a.y), (x, y), (b.x if x < b.x else b.x + b.w, y)]
    else:
        y = a.y + a.h * fa
        x = b.x + b.w * fb
        pts = [(a.x + a.w, y) if b.cx > a.cx else (a.x, y), (x, y), (x, b.y) if b.cy > a.cy else (x, b.y + b.h)]
    d.link(pts, start=s, end=e, dash=dash, label=label, **kw)
