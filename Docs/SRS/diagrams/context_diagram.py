"""Nguồn Context diagram (DFD mức 0) của ShadowVale, dùng ở Report 1 mục 5, Report 3 mục 1 và mục 6.

Chạy:  python Docs/SRS/diagrams/context_diagram.py
Kết quả: context.png cùng thư mục. Số trên mỗi luồng dữ liệu trùng số dòng trong bảng External Interfaces (R3 mục 6).
Hệ thống là một khối; Solver Service là hệ thống ngoài, khớp với use case và activity diagram.
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from diagram_kit import Canvas, font, FILL_STATE, FILL_ACTION  # noqa: E402

OUT = os.path.dirname(os.path.abspath(__file__))
F_ENT = font(21, bold=True)
F_SUB = font(17, italic=True)
F_SYS = font(24, bold=True)
F_SYS2 = font(18)
F_FLOW = font(19)
TW, TH = 230, 78
CX, CY, R = 780, 470, 175

ENTITIES = {
    "player": ("Player", None, 170, 470),
    "guest": ("Guest", None, 230, 200),
    "designer": ("Designer", None, 780, 95),
    "admin": ("Admin", None, 1330, 200),
    "analyst": ("Analyst", None, 1390, 470),
    "solver": ("Solver Service", "external system", 780, 860),
}
# (entity, flow into system label, flow out of system label, number in, number out)
FLOWS = [
    ("player", "Commands", "Screens, HUD, sound", 1, 2),
    ("guest", "Credentials", "Sign-in result", 3, 4),
    ("designer", "Content edits, requests", "Reports, versions, analytics", 5, 6),
    ("admin", "Decisions, commands", "Review queue, results", 7, 8),
    ("analyst", "Filters, configurations", "Charts, comparisons, CSV", 9, 10),
    ("solver", "Coordination plan", "QUBO problem", 12, 11),
]


def rect_edge(cx, cy, tx, ty, w, h):
    """Điểm trên cạnh hình chữ nhật tâm (cx, cy) theo hướng tới (tx, ty)."""
    dx, dy = tx - cx, ty - cy
    sx = (w / 2) / abs(dx) if dx else math.inf
    sy = (h / 2) / abs(dy) if dy else math.inf
    s = min(sx, sy)
    return cx + dx * s, cy + dy * s


def main():
    c = Canvas(1580, 960)
    # Luồng dữ liệu vẽ trước
    for key, lab_in, lab_out, n_in, n_out in FLOWS:
        _, _, ex, ey = ENTITIES[key]
        ux, uy = (CX - ex), (CY - ey)
        L = math.hypot(ux, uy)
        ux, uy = ux / L, uy / L
        nx, ny = -uy, ux  # pháp tuyến
        if ny > 0 or (abs(ny) < 1e-6 and nx < 0):  # cho nhãn "vào hệ thống" luôn nằm phía trên/trái
            nx, ny = -nx, -ny
        off = 11
        a0 = rect_edge(ex, ey, CX, CY, TW, TH)
        b0 = (CX - ux * R, CY - uy * R)
        # luồng vào hệ thống (+n), luồng ra (-n)
        p_in = [(a0[0] + nx * off, a0[1] + ny * off), (b0[0] + nx * off, b0[1] + ny * off)]
        p_out = [(b0[0] - nx * off, b0[1] - ny * off), (a0[0] - nx * off, a0[1] - ny * off)]
        for pts in (p_in, p_out):
            c.polyline(pts)
            c.arrow_filled(pts[-1], pts[-2], size=12)
        for pts, lab, num, sgn in ((p_in, lab_in, n_in, 1), (p_out, lab_out, n_out, -1)):
            t = 0.5
            mx, my = pts[0][0] + (pts[1][0] - pts[0][0]) * t, pts[0][1] + (pts[1][1] - pts[0][1]) * t
            lx, ly = mx + sgn * nx * 14, my + sgn * ny * 14
            vx, vy = sgn * nx, sgn * ny
            h = "l" if vx > 0.35 else ("r" if vx < -0.35 else "m")
            v = "a" if vy > 0.35 else ("b" if vy < -0.35 else "m")
            lines = c.wrap(f"{num}  {lab}", 230, F_FLOW)
            c.text_block(lx, ly, lines, F_FLOW, anchor=h + v, bg=True)
    # Hệ thống
    c.d.ellipse([c.p(CX - R, CY - R), c.p(CX + R, CY + R)], outline=(20, 20, 20), width=4, fill=FILL_STATE)
    c.text_block(CX, CY - 46, ["0"], F_SYS)
    c.text_block(CX, CY - 12, ["ShadowVale"], F_SYS)
    c.text_block(CX, CY + 40, ["game client, web platform,", "backend API and database"], F_SYS2)
    # Thực thể ngoài
    for key, (name, sub, x, y) in ENTITIES.items():
        c.d.rectangle([c.p(x - TW / 2, y - TH / 2), c.p(x + TW / 2, y + TH / 2)], outline=(20, 20, 20), width=4,
                      fill=FILL_ACTION)
        if sub:
            c.text_block(x, y - 10, [f"«{sub}»"], F_SUB)
            c.text_block(x, y + 12, [name], F_ENT)
        else:
            c.text_block(x, y, [name], F_ENT)
    c.save(os.path.join(OUT, "context.png"))


if __name__ == "__main__":
    main()
    print("ok")
