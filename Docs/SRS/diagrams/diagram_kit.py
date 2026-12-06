"""Hàm vẽ dùng chung cho activity diagram và state machine của Report 3 (Pillow + font Arial)."""
import math
import os

from PIL import Image, ImageDraw, ImageFont

S = 2  # hệ số phóng
FONT_DIR = r"C:\Windows\Fonts"
INK = (20, 20, 20)
FILL_ACTION = (255, 252, 230)
FILL_STATE = (234, 242, 255)
FILL_HEADER = (230, 230, 230)


def font(size, bold=False, italic=False):
    name = {(False, False): "arial.ttf", (True, False): "arialbd.ttf",
            (False, True): "ariali.ttf", (True, True): "arialbi.ttf"}[(bold, italic)]
    return ImageFont.truetype(os.path.join(FONT_DIR, name), int(size * S))


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.img = Image.new("RGB", (int(w * S), int(h * S)), "white")
        self.d = ImageDraw.Draw(self.img)

    def p(self, x, y):
        return (x * S, y * S)

    # ---------- lines ----------
    def polyline(self, pts, dash=None):
        for a, b in zip(pts, pts[1:]):
            self.seg(a, b, dash)

    def seg(self, a, b, dash=None):
        if not dash:
            self.d.line([self.p(*a), self.p(*b)], fill=INK, width=S)
            return
        (x1, y1), (x2, y2) = a, b
        length = math.hypot(x2 - x1, y2 - y1)
        if length == 0:
            return
        on, off = dash
        pos = 0.0
        while pos < length:
            e = min(pos + on, length)
            self.d.line([self.p(x1 + (x2 - x1) * pos / length, y1 + (y2 - y1) * pos / length),
                         self.p(x1 + (x2 - x1) * e / length, y1 + (y2 - y1) * e / length)], fill=INK, width=S)
            pos = e + off

    def arrow_filled(self, tip, frm, size=11):
        ang = math.atan2(tip[1] - frm[1], tip[0] - frm[0])
        pts = [tip]
        for s in (-1, 1):
            a = ang + math.pi - s * math.radians(22)
            pts.append((tip[0] + size * math.cos(a), tip[1] + size * math.sin(a)))
        self.d.polygon([self.p(*q) for q in pts], fill=INK)

    # ---------- shapes ----------
    def rrect(self, cx, cy, w, h, fill, radius=12):
        self.d.rounded_rectangle([self.p(cx - w / 2, cy - h / 2), self.p(cx + w / 2, cy + h / 2)],
                                 radius=radius * S, outline=INK, width=S, fill=fill)

    def diamond(self, cx, cy, r):
        pts = [(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)]
        self.d.polygon([self.p(*q) for q in pts], outline=INK, fill="white", width=S)

    def disc(self, cx, cy, r):
        self.d.ellipse([self.p(cx - r, cy - r), self.p(cx + r, cy + r)], fill=INK)

    def bullseye(self, cx, cy, r):
        self.d.ellipse([self.p(cx - r, cy - r), self.p(cx + r, cy + r)], outline=INK, width=S, fill="white")
        self.disc(cx, cy, r * 0.6)

    def hourglass(self, cx, cy, w=22, h=28):
        pts = [(cx - w / 2, cy - h / 2), (cx + w / 2, cy - h / 2), (cx - w / 2, cy + h / 2), (cx + w / 2, cy + h / 2)]
        self.d.polygon([self.p(*q) for q in pts], outline=INK, fill="white", width=S)

    # ---------- text ----------
    def wrap(self, txt, maxw, f):
        lines = []
        for para in txt.split("\n"):
            cur = ""
            for wd in para.split():
                trial = (cur + " " + wd).strip()
                if self.d.textlength(trial, font=f) / S <= maxw or not cur:
                    cur = trial
                else:
                    lines.append(cur)
                    cur = wd
            lines.append(cur)
        return lines

    def text_block(self, x, y, lines, f, anchor="mm", lh=None, bg=False):
        """anchor: 'mm' centred block at (x,y); 'la' left-top; 'ra' right-top; 'lb' left-bottom; 'rb' right-bottom."""
        lh = lh or f.size / S * 1.18
        n = len(lines)
        if anchor[1] == "m":
            y0 = y - lh * n / 2
        elif anchor[1] == "a":
            y0 = y
        else:
            y0 = y - lh * n
        for i, ln in enumerate(lines):
            tw = self.d.textlength(ln, font=f) / S
            if anchor[0] == "m":
                x0 = x - tw / 2
            elif anchor[0] == "l":
                x0 = x
            else:
                x0 = x - tw
            yy = y0 + i * lh
            if bg:
                self.d.rectangle([self.p(x0 - 2, yy), self.p(x0 + tw + 2, yy + lh)], fill="white")
            self.d.text(self.p(x0, yy + lh / 2), ln, font=f, fill=INK, anchor="lm")

    def save(self, path):
        self.img.save(path, dpi=(200, 200))
