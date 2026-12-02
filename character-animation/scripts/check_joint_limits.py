"""Kiểm tra góc khớp (Blender 5.x) — phát hiện khớp xoay phi giải phẫu, gập ngược, xoắn, giật.

Chạy (luôn trên BẢN SAO file):
  blender -b file.blend --python check_joint_limits.py -- --armature Player_Rig [--action TEN] \
      [--source Mixamo_Source] [--frames 1 120] [--out report.json] [--only "Hand|Finger"]

Đo trên tư thế ĐÃ ĐÁNH GIÁ (sau constraint/IK), tính xoay của mỗi xương so với xương cha
trong khung rest của chính nó, tách thành:
  - twist  : xoắn quanh trục dài của xương (Y)
  - swing  : gập (tổng), chia ra thành phần quanh trục X và trục Z của xương
Khớp bản lề (khuỷu, gối, đốt ngón 2-3) tự xác định trục gập chính của clip; thành phần còn lại = gập ngang.
Gập ngược = thành phần chính đổi dấu so với hướng gập chiếm đa số, vượt mức duỗi quá cho phép.
--source: armature thứ hai (vd. Mixamo gốc) để so cùng tên xương (bỏ tiền tố "mixamorig:").
Giới hạn mặc định lấy theo biên độ khớp lâm sàng (xem references/15-giai-phau-khop.md), chia theo từng xương.
"""
import bpy, sys, re, math, json, argparse
from mathutils import Quaternion, Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ap = argparse.ArgumentParser()
ap.add_argument("--armature", required=True)
ap.add_argument("--action")
ap.add_argument("--source")
ap.add_argument("--source-action")
ap.add_argument("--frames", nargs=2, type=int)
ap.add_argument("--only", default="")
ap.add_argument("--out")
ap.add_argument("--top", type=int, default=25)
args = ap.parse_args(argv)

# (tên, regex, swing tối đa, twist tối đa, bản lề?, gập ngang tối đa, duỗi quá tối đa)
RULES = [
    ("thumb_cmc",  r"Thumb1$",                 75, 45, False, None, None),
    ("thumb_mcp",  r"Thumb2$",                 65, 20, True,  20,   40),
    ("thumb_ip",   r"Thumb3$",                 90, 15, True,  15,   30),
    ("finger_mcp", r"(Index|Middle|Ring|Pinky)1$", 100, 20, False, None, None),
    ("finger_pip", r"(Index|Middle|Ring|Pinky)2$", 115, 15, True,  15,   10),
    ("finger_dip", r"(Index|Middle|Ring|Pinky)3$",  90, 15, True,  15,   30),
    ("forearm_twist", r"ForeArmTwist\d*$",     20, 90, False, None, None),
    ("wrist",      r"Hand$",                   85, 90, False, None, None),
    ("elbow",      r"(ForeArm|LowerArm|Forearm)$", 155, 100, True, 20, 10),
    ("shoulder",   r"(Arm|UpperArm)$",        180, 100, False, None, None),
    ("clavicle",   r"(Shoulder|Clavicle)$",    40, 45, False, None, None),
    ("knee",       r"(?<!Up)(Leg|Shin|LowerLeg|Calf)$", 155, 30, True, 15,  5),
    ("hip",        r"(UpLeg|Thigh|UpperLeg)$", 130, 50, False, None, None),
    ("ankle",      r"Foot$",                   60, 35, False, None, None),
    ("toe",        r"Toe(Base)?$",             70, 20, False, None, None),
    ("neck",       r"Neck\d*$",                50, 60, False, None, None),
    ("head",       r"Head$",                   50, 60, False, None, None),
    ("spine",      r"(Spine\d*|Chest)$",       35, 30, False, None, None),
]
def rule_for(name):
    n = name.split(":")[-1]
    for r in RULES:
        if re.search(r[1], n):
            return r
    return None

def get_arm(name, action):
    o = bpy.data.objects[name]
    if action:
        ad = o.animation_data or o.animation_data_create()
        ad.action = bpy.data.actions[action]
        if ad.action.slots and ad.action_slot is None:
            ad.action_slot = ad.action.slots[0]
    return o

def swing_twist(q):
    """q = xoay cục bộ (khung rest của xương). Trả (twist°, swing°, sx°, sz°)."""
    q = q.normalized()
    if q.w < 0: q = -q
    tw = Quaternion((q.w, 0.0, q.y, 0.0))
    if tw.magnitude < 1e-9: tw = Quaternion()
    else: tw.normalize()
    sw = q @ tw.inverted()
    if sw.w < 0: sw = -sw
    ang = 2 * math.acos(max(-1.0, min(1.0, sw.w)))
    s = math.sqrt(max(1e-12, 1 - sw.w * sw.w))
    ax = Vector((sw.x / s, sw.y / s, sw.z / s)) if ang > 1e-6 else Vector((1, 0, 0))
    twd = 2 * math.degrees(math.atan2(tw.y, tw.w))
    if twd > 180: twd -= 360
    if twd < -180: twd += 360
    return twd, math.degrees(ang), math.degrees(ang) * ax.x, math.degrees(ang) * ax.z

def local_rot(pb):
    """Xoay của xương so với 'nếu chỉ đi theo cha', trong khung rest của xương (sau constraint)."""
    b = pb.bone
    if pb.parent:
        exp = pb.parent.matrix @ pb.parent.bone.matrix_local.inverted() @ b.matrix_local
    else:
        exp = b.matrix_local
    return (exp.inverted() @ pb.matrix).to_quaternion()

def sample(arm, frames, only):
    data = {}
    sc = bpy.context.scene
    for f in frames:
        sc.frame_set(f)
        for pb in arm.pose.bones:
            r = rule_for(pb.name)
            if not r or (only and not re.search(only, pb.name)): continue
            q = local_rot(pb)
            data.setdefault(pb.name.split(":")[-1], []).append((f, q) + swing_twist(q))
    return data

def analyse(data, fps):
    issues, summary = [], {}
    for name, rows in data.items():
        r = rule_for(name); cat, _, mx_sw, mx_tw, hinge, mx_side, mx_hyper = r
        bad = []
        if hinge:
            # Trục gập chính = hướng chủ đạo của vector swing (sx, sz) trong cả clip (không phụ thuộc bone roll)
            sxx = sum(x[4] * x[4] for x in rows); szz = sum(x[5] * x[5] for x in rows); sxz = sum(x[4] * x[5] for x in rows)
            th = 0.5 * math.atan2(2 * sxz, sxx - szz)
            u = (math.cos(th), math.sin(th))
            main_of = lambda x: x[4] * u[0] + x[5] * u[1]
            side_of = lambda x: abs(x[4] * u[1] - x[5] * u[0])
            flex_sign = 1 if sum(main_of(x) for x in rows) >= 0 else -1
        prev_q = None
        for i, (f, q, tw, sw, sx, sz) in enumerate(rows):
            row = (f, q, tw, sw, sx, sz)
            if sw > mx_sw: bad.append((f, "gập quá giới hạn", round(sw, 1), mx_sw))
            if abs(tw) > mx_tw: bad.append((f, "xoắn quá giới hạn", round(tw, 1), mx_tw))
            if hinge:
                side = side_of(row)
                if side > mx_side: bad.append((f, "khớp bản lề bị gập ngang", round(side, 1), mx_side))
                if main_of(row) * flex_sign < -mx_hyper:
                    bad.append((f, "gập ngược (duỗi quá)", round(-main_of(row) * flex_sign, 1), mx_hyper))
            # vận tốc góc giữa hai khung liên tiếp (độ/khung), dùng để tìm pop ở dưới
            row_vel = math.degrees(prev_q.rotation_difference(q).angle) if prev_q is not None else 0.0
            rows[i] = row + (row_vel,)
            prev_q = q
        vels = [x[-1] for x in rows]
        for i in range(1, len(rows) - 1):
            win = sorted(vels[max(1, i - 3):i] + vels[i + 1:i + 4])
            med = win[len(win) // 2] if win else 0
            if vels[i] > 8 and vels[i] > 3 * max(med, 1.0):
                bad.append((rows[i][0], "giật (pop) – vận tốc góc vọt", round(vels[i], 1), round(3 * max(med, 1.0), 1)))
        summary[name] = {
            "loai": cat,
            "gap_max": round(max(x[3] for x in rows), 1),
            "xoan_max": round(max(abs(x[2]) for x in rows), 1),
            "so_khung_loi": len({b[0] for b in bad}),
        }
        for b in bad:
            issues.append({"xuong": name, "khung": b[0], "loi": b[1], "gia_tri": b[2], "gioi_han": b[3]})
    return issues, summary

sc = bpy.context.scene
arm = get_arm(args.armature, args.action)
act = arm.animation_data.action if arm.animation_data else None
if args.frames: f0, f1 = args.frames
elif act: f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
else: f0, f1 = sc.frame_start, sc.frame_end
frames = list(range(f0, f1 + 1))
fps = sc.render.fps / sc.render.fps_base

res = {"armature": args.armature, "action": act.name if act else None, "frames": [f0, f1], "fps": fps}
data = sample(arm, frames, args.only)
issues, summary = analyse(data, fps)
res["tong_khung_loi_theo_xuong"] = {k: v for k, v in sorted(summary.items(), key=lambda kv: -kv[1]["so_khung_loi"]) if v["so_khung_loi"]}
res["so_loi"] = len(issues)
res["loi_nang_nhat"] = sorted(issues, key=lambda x: -(x["gia_tri"] / max(1e-6, x["gioi_han"])))[:args.top]

if args.source:
    src = get_arm(args.source, args.source_action)
    sdata = sample(src, frames, args.only)
    sissues, ssum = analyse(sdata, fps)
    cmp = {}
    for k, v in summary.items():
        if k in ssum:
            cmp[k] = {"loi_ban_nay": v["so_khung_loi"], "loi_ban_goc": ssum[k]["so_khung_loi"],
                      "xoan_max": [v["xoan_max"], ssum[k]["xoan_max"]], "gap_max": [v["gap_max"], ssum[k]["gap_max"]]}
    res["so_voi_ban_goc"] = {k: c for k, c in sorted(cmp.items(), key=lambda kv: -(kv[1]["loi_ban_nay"] - kv[1]["loi_ban_goc"])) if c["loi_ban_nay"] > c["loi_ban_goc"]}

txt = json.dumps(res, ensure_ascii=False, indent=1)
if args.out:
    open(args.out, "w", encoding="utf-8").write(txt)
print("JOINT_REPORT_BEGIN"); print(txt); print("JOINT_REPORT_END")
