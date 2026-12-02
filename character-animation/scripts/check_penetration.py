"""Kiểm tra bàn tay/ngón tay (hoặc bất kỳ phần thân nào) xuyên vào vật thể — Blender 5.x.

Chạy (luôn trên BẢN SAO file):
  blender -b file.blend --python check_penetration.py -- --body Player_LeftHand,Player_RightHand \
      --props AK47_Player,AK47_Magazine [--action TEN --armature Player_Rig] [--frames 1 120] \
      [--groups "Hand|Thumb|Index|Middle|Ring|Pinky"] [--tol 1.0] [--out report.json]

Cách đo: mỗi khung, lấy mesh đã biến dạng (sau armature) của --body, chỉ xét các đỉnh có trọng số lớn nhất
thuộc nhóm đỉnh khớp --groups; dựng BVH của --props trong toạ độ thế giới; một đỉnh bị coi là "xuyên" khi
nằm trong vật (bắn tia theo 3 hướng, đếm số lần cắt lẻ) — độ sâu = khoảng cách tới bề mặt gần nhất.
Modifier MASK trên --body tạm tắt trong bộ nhớ để giữ nguyên chỉ số đỉnh (không lưu file).
"""
import bpy, sys, re, json, argparse
from mathutils import Vector
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ap = argparse.ArgumentParser()
ap.add_argument("--body", required=True)
ap.add_argument("--props", required=True)
ap.add_argument("--armature")
ap.add_argument("--action")
ap.add_argument("--frames", nargs=2, type=int)
ap.add_argument("--groups", default="Hand|Thumb|Index|Middle|Ring|Pinky")
ap.add_argument("--tol", type=float, default=1.0, help="mm, bỏ qua xuyên nông hơn mức này")
ap.add_argument("--step", type=int, default=1)
ap.add_argument("--he-tia", choices=["vat", "the-gioi"], default="vat",
                help="trục bắn tia: 'vat' = trục cục bộ của vật đầu tiên trong --props (mặc định, ổn định khi tay+vật "
                     "xoay cùng nhau); 'the-gioi' = trục thế giới (cách cũ trước 2026-11-06)")
ap.add_argument("--out")
args = ap.parse_args(argv)
# Vì sao mặc định 'vat' (T001, 2026-11-06): lưới súng AK47_Player hở (~13.000 cạnh biên). Phép đếm chẵn lẻ bắn theo trục
# THẾ GIỚI đổi kết luận trong/ngoài khi cả cụm tay+súng xoay, dù đỉnh tay đứng yên so với súng (< 0,001 mm): báo
# "xuyên tăng" 13 → 38 mm không có thật. Bắn theo trục của vật thì kết luận đi theo vật, so trước/sau mới có nghĩa.
# Vẫn là phép thử trên lưới hở: số tuyệt đối có thể sai, nên mở khung đó ra nhìn.

sc = bpy.context.scene
if args.armature and args.action:
    arm = bpy.data.objects[args.armature]
    ad = arm.animation_data or arm.animation_data_create()
    ad.action = bpy.data.actions[args.action]
    if ad.action.slots and ad.action_slot is None:
        ad.action_slot = ad.action.slots[0]
    fr = ad.action.frame_range
else:
    fr = (sc.frame_start, sc.frame_end)
f0, f1 = args.frames if args.frames else (int(fr[0]), int(fr[1]))

bodies = [bpy.data.objects[n] for n in args.body.split(",")]
props = [bpy.data.objects[n] for n in args.props.split(",")]
grp_re = re.compile(args.groups)

# đỉnh cần xét + nhóm chi phối (theo trọng số lớn nhất)
sel = {}
for ob in bodies:
    for m in ob.modifiers:
        if m.type == 'MASK': m.show_viewport = False
    names = {g.index: g.name for g in ob.vertex_groups}
    pick = []
    for v in ob.data.vertices:
        if not v.groups: continue
        g = max(v.groups, key=lambda e: e.weight)
        nm = names.get(g.group, "")
        if g.weight > 0.3 and grp_re.search(nm):
            pick.append((v.index, nm.split(":")[-1]))
    sel[ob.name] = pick

def world_bvh(obs, dg):
    verts, polys, off = [], [], 0
    for ob in obs:
        ev = ob.evaluated_get(dg); me = ev.to_mesh()
        mw = ob.matrix_world
        verts += [mw @ v.co for v in me.vertices]
        polys += [[i + off for i in p.vertices] for p in me.polygons]
        off += len(me.vertices); ev.to_mesh_clear()
    return BVHTree.FromPolygons(verts, polys, all_triangles=False)

DIRS = [Vector((1, 0, 0)), Vector((0, 1, 0.0001)).normalized(), Vector((0.0001, 0, 1)).normalized()]
def ray_dirs():
    if args.he_tia == "the-gioi":
        return DIRS
    R = props[0].matrix_world.to_3x3().normalized()
    return [(R @ d).normalized() for d in DIRS]
def inside(bvh, p, dirs):
    votes = 0
    for d in dirs:
        n, o = 0, p.copy()
        for _ in range(64):
            hit = bvh.ray_cast(o, d)
            if hit[0] is None: break
            n += 1; o = hit[0] + d * 1e-5
        votes += n % 2
    return votes >= 2

frames_out, worst = [], {}
for f in range(f0, f1 + 1, args.step):
    sc.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get()
    bvh = world_bvh(props, dg)
    dirs = ray_dirs()
    per = {}
    for ob in bodies:
        ev = ob.evaluated_get(dg); me = ev.to_mesh(); mw = ob.matrix_world
        nv = len(me.vertices)
        for idx, gname in sel[ob.name]:
            if idx >= nv: continue
            p = mw @ me.vertices[idx].co
            near = bvh.find_nearest(p)
            if near[0] is None or near[3] > 0.05: continue      # xa > 5 cm: chắc chắn ngoài
            if not inside(bvh, p, dirs): continue
            depth_mm = near[3] * 1000
            if depth_mm < args.tol: continue
            k = gname
            per[k] = max(per.get(k, 0), depth_mm)
        ev.to_mesh_clear()
    if per:
        frames_out.append({"khung": f, "xuyen_mm": {k: round(v, 1) for k, v in sorted(per.items(), key=lambda kv: -kv[1])}})
        for k, v in per.items():
            if v > worst.get(k, (0, 0))[0]: worst[k] = (v, f)

res = {
    "body": args.body, "props": args.props, "frames": [f0, f1], "tol_mm": args.tol, "he_tia": args.he_tia,
    "so_khung_co_xuyen": len(frames_out),
    "sau_nhat_theo_xuong": {k: {"mm": round(v[0], 1), "khung": v[1]} for k, v in sorted(worst.items(), key=lambda kv: -kv[1][0])},
    "chi_tiet": frames_out,
}
txt = json.dumps(res, ensure_ascii=False, indent=1)
if args.out: open(args.out, "w", encoding="utf-8").write(txt)
print("PEN_REPORT_BEGIN"); print(json.dumps({k: res[k] for k in res if k != "chi_tiet"}, ensure_ascii=False, indent=1)); print("PEN_REPORT_END")
