"""Kiểm tra chỗ nối vòng lặp (Blender 5.x) — clip lặp (đi, chạy, đứng thở) có bị nhảy (pop) hay khựng tốc độ (hitch)
ở chỗ khung cuối quay về khung đầu không.

Chạy (luôn trên BẢN SAO file):
  blender -b file.blend --python check_loop.py -- --armature Player_Rig --action TEN [--frames 1 31] \
      [--kieu trung|lien] [--root-motion root] [--tol-deg 0.5] [--tol-mm 2] [--he-so-giat 1.6] [--out loop.json]

--kieu trung (mặc định, kiểu Mixamo/Unity "Loop Time"): khung cuối là BẢN LẶP của khung đầu.
    Pop  = tư thế khung cuối khác khung đầu (xoay cục bộ từng xương, độ; vị trí các xương chính, mm).
    Giật = vận tốc đi vào khung cuối (cuối-1 → cuối) khác vận tốc đi ra khỏi khung đầu (đầu → đầu+1).
--kieu lien: khung cuối nối thẳng sang khung đầu (không có khung lặp); bước nối là (cuối → đầu).
--root-motion XƯƠNG: clip có quãng đi trên xương đó → bỏ dịch ngang X/Y của nó (và mọi xương con) khi so.

Đo trên tư thế ĐÃ ĐÁNH GIÁ (sau constraint/IK/driver). Xoay cục bộ = xoay của xương so với "nếu chỉ đi theo cha",
trong khung rest của chính nó (cùng cách với check_joint_limits.py) → lỗi chỉ đúng vào xương gây ra nó.
Giật: vận tốc góc mỗi bước = log(q_i⁻¹·q_i+1) (độ/khung); gia tốc ở chỗ nối so với gia tốc LỚN NHẤT bên trong clip.
Gắn cờ khi gia tốc nối > --he-so-giat × lớn nhất bên trong VÀ > --san-giat (để bỏ qua xương gần như đứng yên).
Vị trí đo trong toạ độ THẾ GIỚI (mét → báo mm), nên tỉ lệ 0,01 của rig Mixamo không làm sai số liệu.
Ngưỡng mặc định: xoay < 0,5°, vị trí < 2 mm (references/10-kiem-tra-chat-luong.md); hệ số 1,6 lấy từ cổng
seamAcceleration của skill rig-it (theorcdev/skills). Cách đo pop/hitch học từ loop_check.py của EL4CTEO/blender-skills (MIT).
Script chỉ đọc: không sửa action, không lưu file (trừ --out).
"""
import bpy, sys, re, math, json, argparse
from mathutils import Quaternion, Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ap = argparse.ArgumentParser()
ap.add_argument("--armature", required=True)
ap.add_argument("--action")
ap.add_argument("--frames", nargs=2, type=int)
ap.add_argument("--kieu", choices=["trung", "lien"], default="trung")
ap.add_argument("--root-motion")
ap.add_argument("--tol-deg", type=float, default=0.5)
ap.add_argument("--tol-mm", type=float, default=2.0)
ap.add_argument("--he-so-giat", type=float, default=1.6)
ap.add_argument("--san-giat", type=float, default=1.0, help="độ/khung²; gia tốc nối dưới mức này luôn ổn")
ap.add_argument("--top", type=int, default=15)
ap.add_argument("--out")
args = ap.parse_args(argv)

KEY_BONES = r"(Hips|Pelvis|Head|(Left|Right)(Hand|Foot)|root)$"


def get_arm(name, action):
    o = bpy.data.objects[name]
    if action:
        ad = o.animation_data or o.animation_data_create()
        ad.action = bpy.data.actions[action]
        if ad.action.slots and ad.action_slot is None:
            ad.action_slot = ad.action.slots[0]
    return o


def local_rot(pb):
    b = pb.bone
    if pb.parent:
        exp = pb.parent.matrix @ pb.parent.bone.matrix_local.inverted() @ b.matrix_local
    else:
        exp = b.matrix_local
    return (exp.inverted() @ pb.matrix).to_quaternion().normalized()


def step(qa, qb):
    """Vận tốc góc từ qa sang qb trong khung của qa, dạng vector trục×góc (độ)."""
    d = qa.rotation_difference(qb)
    if d.w < 0:
        d = Quaternion((-d.w, -d.x, -d.y, -d.z))
    return Vector(d.to_exponential_map()) * (180.0 / math.pi)


def angle(qa, qb):
    a = qa.rotation_difference(qb).angle          # 0..2π; lấy đường ngắn
    return math.degrees(min(a, 2.0 * math.pi - a))


sc = bpy.context.scene
frame_before = sc.frame_current
arm = get_arm(args.armature, args.action)
act = arm.animation_data.action if arm.animation_data else None
if args.frames:
    f0, f1 = args.frames
elif act:
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
else:
    f0, f1 = sc.frame_start, sc.frame_end
frames = list(range(f0, f1 + 1))
n = len(frames)
if n < 4:
    raise SystemExit("Cần ít nhất 4 khung")
fps = sc.render.fps / sc.render.fps_base

Q = {pb.name: [] for pb in arm.pose.bones}
P = {pb.name: [] for pb in arm.pose.bones}
for f in frames:
    sc.frame_set(f)
    for pb in arm.pose.bones:
        Q[pb.name].append(local_rot(pb))
        P[pb.name].append(arm.matrix_world @ pb.head)   # toạ độ THẾ GIỚI (m) — rig Mixamo có tỉ lệ 0,01
sc.frame_set(frame_before)

if args.root_motion:
    rp = P[args.root_motion]
    trav = [Vector((v.x - rp[0].x, v.y - rp[0].y, 0.0)) for v in rp]
    for name in P:
        P[name] = [p - trav[i] for i, p in enumerate(P[name])]

short = lambda s: s.split(":")[-1]
lech_xoay, lech_vitri, giat, tong = [], [], [], {}
for name, qs in Q.items():
    w = [step(qs[i], qs[i + 1]) for i in range(n - 1)]          # bước i: khung i → i+1
    if args.kieu == "trung":
        rot_err = angle(qs[-1], qs[0])
        w_in, w_out = w[-1], w[0]
        inner = [(w[i] - w[i - 1]).length for i in range(1, n - 1)]
        seam = (w_out - w_in).length
    else:
        s = step(qs[-1], qs[0])
        rot_err = None
        inner = [(w[i] - w[i - 1]).length for i in range(1, n - 1)]
        seam = max((s - w[-1]).length, (w[0] - s).length)
    inner_max = max(inner) if inner else 0.0
    if rot_err is not None and rot_err > args.tol_deg:
        lech_xoay.append({"xuong": short(name), "lech_do": round(rot_err, 2)})
    if seam > args.san_giat and seam > args.he_so_giat * inner_max:
        giat.append({"xuong": short(name), "gia_toc_noi": round(seam, 2), "lon_nhat_ben_trong": round(inner_max, 2),
                     "ti_le": round(seam / max(inner_max, 1e-6), 2)})
    if re.search(KEY_BONES, short(name)):
        ps = P[name]
        if args.kieu == "trung":
            pos_err = (ps[-1] - ps[0]).length * 1000.0
            v_in, v_out = ps[-1] - ps[-2], ps[1] - ps[0]
        else:
            pos_err = None
            v_in, v_out = ps[0] - ps[-1], ps[1] - ps[0]
        acc_seam = (v_out - v_in).length * 1000.0
        acc_inner = max(((ps[i + 1] - ps[i]) - (ps[i] - ps[i - 1])).length for i in range(1, n - 1)) * 1000.0
        tong[short(name)] = {"lech_vi_tri_mm": None if pos_err is None else round(pos_err, 2),
                             "gia_toc_noi_mm": round(acc_seam, 2), "gia_toc_lon_nhat_ben_trong_mm": round(acc_inner, 2)}
        if pos_err is not None and pos_err > args.tol_mm:
            lech_vitri.append({"xuong": short(name), "lech_mm": round(pos_err, 2)})

lech_xoay.sort(key=lambda x: -x["lech_do"])
lech_vitri.sort(key=lambda x: -x["lech_mm"])
giat.sort(key=lambda x: -x["ti_le"])
dat = not lech_xoay and not lech_vitri and not giat
res = {
    "armature": args.armature, "action": act.name if act else None, "frames": [f0, f1], "fps": fps,
    "kieu": args.kieu, "root_motion": args.root_motion,
    "nguong": {"xoay_do": args.tol_deg, "vi_tri_mm": args.tol_mm, "he_so_giat": args.he_so_giat, "san_giat": args.san_giat},
    "dat": dat,
    "so_xuong_lech_xoay": len(lech_xoay), "lech_xoay": lech_xoay[:args.top],
    "lech_vi_tri": lech_vitri[:args.top],
    "so_xuong_giat": len(giat), "giat_o_cho_noi": giat[:args.top],
    "xuong_chinh": tong,
}
if dat:
    res["ket_luan"] = "Vòng lặp liền: không pop, không khựng ở chỗ nối."
else:
    parts = []
    if lech_xoay:
        parts.append(f"{len(lech_xoay)} xương lệch xoay ở chỗ nối (nặng nhất {lech_xoay[0]['xuong']} {lech_xoay[0]['lech_do']}°)")
    if lech_vitri:
        parts.append(f"lệch vị trí {lech_vitri[0]['xuong']} {lech_vitri[0]['lech_mm']} mm")
    if giat:
        parts.append(f"{len(giat)} xương khựng tốc độ (nặng nhất {giat[0]['xuong']} gấp {giat[0]['ti_le']} lần bên trong)")
    res["ket_luan"] = "; ".join(parts) + ". Xem cách sửa ở references/14-loi-va-cach-sua.md (vòng lặp)."

txt = json.dumps(res, ensure_ascii=False, indent=1)
if args.out:
    open(args.out, "w", encoding="utf-8").write(txt)
print("LOOP_REPORT_BEGIN"); print(txt); print("LOOP_REPORT_END")
