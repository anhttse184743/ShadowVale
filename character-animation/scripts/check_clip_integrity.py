"""Kiểm tra "sức khoẻ" dữ liệu của một clip (Blender 5.x) — những lỗi máy móc mà mắt khó thấy trên contact sheet
nhưng làm hỏng clip khi xuất FBX / vào Unity. Học từ cổng báo cáo của GameFactory-3A (OpenDCAI, Apache-2.0):
`non_finite_motion`, `bone_length`, ổn định dấu quaternion, giữ nguyên khoảng khung khi retarget, kiểm trọng lượng skin.

Chạy (luôn trên BẢN SAO file):
  blender -b ban_sao.blend --python check_clip_integrity.py -- --armature Player_Rig --action TEN \
      [--source-action TEN_GOC] [--mesh Player_Body,Player_Head] [--tol-len 0.5] [--tol-scale 0.001] [--out suc_khoe.json]

Mục kiểm:
  khong_huu_han     : key/giá trị F-curve là NaN hoặc vô cực → Unity/FBX hỏng clip. Phải = 0.
  scale_key         : xương có key scale lệch 1 (> --tol-scale). Humanoid bỏ scale, Generic thì giữ → tay chân phồng/teo.
  do_dai_xuong      : chiều dài xương THẾ GIỚI (đã đánh giá constraint/IK) lệch so với rest > --tol-len %.
                      Bắt IK "Stretch", Stretch To, scale cha, retarget sai tỉ lệ. Humanoid không giữ độ giãn → tay lệch vật.
  lat_dau_quaternion: hai key quaternion liền nhau có tích vô hướng < 0 → nội suy đi đường dài, khớp quay vòng (pop).
                      Sửa: chuẩn hoá dấu (file 14, mục pop).
  nhay_euler        : hai key Euler liền nhau lệch > 180° trên một trục → Discontinuity (Euler) Filter.
  thoi_gian         : (cần --source-action) khoảng khung clip so với clip gốc; retarget/bake phải giữ nguyên.
  skin              : (cần --mesh) đỉnh có > 4 xương ảnh hưởng (Unity mặc định 4 → mất trọng lượng, vỡ lưới),
                      tổng trọng lượng ≠ 1, đỉnh không có trọng lượng, nhóm đỉnh không trùng xương deform nào.
Script chỉ đọc: không sửa action, không lưu file (trừ --out).
"""
import bpy, sys, math, json, argparse

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ap = argparse.ArgumentParser()
ap.add_argument("--armature", required=True)
ap.add_argument("--action")
ap.add_argument("--source-action")
ap.add_argument("--mesh", help="tên mesh skin, cách nhau bằng dấu phẩy")
ap.add_argument("--frames", nargs=2, type=int)
ap.add_argument("--tol-len", type=float, default=0.5, help="% lệch chiều dài xương cho phép")
ap.add_argument("--tol-scale", type=float, default=0.001)
ap.add_argument("--max-influences", type=int, default=4)
ap.add_argument("--top", type=int, default=15)
ap.add_argument("--out")
args = ap.parse_args(argv)

arm = bpy.data.objects[args.armature]
ad = arm.animation_data or arm.animation_data_create()
if args.action:
    ad.action = bpy.data.actions[args.action]
act = ad.action
if act is None:
    raise SystemExit("Armature không có action; truyền --action")
if act.slots and ad.action_slot is None:
    ad.action_slot = act.slots[0]


def fcurves_of(action, slot):
    """F-curve của action: Blender 5 dùng channelbag theo slot; bản cũ dùng action.fcurves."""
    try:
        from bpy_extras.anim_utils import action_get_channelbag_for_slot
        cb = action_get_channelbag_for_slot(action, slot) if slot else None
        if cb is not None:
            return list(cb.fcurves)
    except ImportError:
        pass
    return list(getattr(action, "fcurves", []))


def bone_of(path):
    if path.startswith('pose.bones["'):
        return path.split('"')[1]
    return None


fcs = fcurves_of(act, ad.action_slot)
sc = bpy.context.scene
f0, f1 = (args.frames if args.frames else (int(act.frame_range[0]), int(act.frame_range[1])))
res = {"armature": arm.name, "action": act.name, "khung": [f0, f1], "fps": sc.render.fps / sc.render.fps_base,
       "so_kenh_fcurve": len(fcs)}
if not fcs:
    print("CANH BAO: action không có F-curve đọc được (slot sai?) — các mục key sẽ trống, đừng coi là đạt.")

# 1) NaN / vô cực
bad = []
for fc in fcs:
    for kp in fc.keyframe_points:
        vals = (kp.co[0], kp.co[1], kp.handle_left[1], kp.handle_right[1])
        if not all(math.isfinite(v) for v in vals):
            bad.append({"kenh": f"{fc.data_path}[{fc.array_index}]", "khung": kp.co[0]})
            break
res["khong_huu_han"] = {"so_kenh": len(bad), "chi_tiet": bad[:args.top]}

# 2) key scale lệch 1
scale_dev = {}
for fc in fcs:
    b = bone_of(fc.data_path)
    if b and fc.data_path.endswith(".scale"):
        for kp in fc.keyframe_points:
            d = abs(kp.co[1] - 1.0)
            if math.isfinite(d) and d > args.tol_scale:
                scale_dev[b] = max(scale_dev.get(b, 0.0), d)
res["scale_key"] = {"so_xuong": len(scale_dev),
                    "chi_tiet": [{"xuong": k, "lech_max": round(v, 4)} for k, v in
                                 sorted(scale_dev.items(), key=lambda x: -x[1])[:args.top]]}

# 3) quaternion lật dấu / Euler nhảy giữa hai key liền nhau
groups = {}
for fc in fcs:
    b = bone_of(fc.data_path)
    if not b:
        continue
    if fc.data_path.endswith("rotation_quaternion"):
        groups.setdefault((b, "q"), {})[fc.array_index] = fc
    elif fc.data_path.endswith("rotation_euler"):
        groups.setdefault((b, "e"), {})[fc.array_index] = fc
flips, ejumps = [], []
for (b, kind), chans in groups.items():
    frames = sorted({round(kp.co[0], 3) for fc in chans.values() for kp in fc.keyframe_points})
    if kind == "q" and len(chans) == 4:
        prev = None
        for fr in frames:
            q = [chans[i].evaluate(fr) for i in range(4)]
            if prev is not None and sum(a * c for a, c in zip(q, prev)) < 0:
                flips.append({"xuong": b, "khung": fr})
            prev = q
    elif kind == "e":
        for i, fc in chans.items():
            ks = sorted(fc.keyframe_points, key=lambda k: k.co[0])
            for a, c in zip(ks, ks[1:]):
                if abs(c.co[1] - a.co[1]) > math.pi:
                    ejumps.append({"xuong": b, "truc": "XYZ"[i], "khung": c.co[0],
                                   "lech_do": round(math.degrees(abs(c.co[1] - a.co[1])), 1)})
res["lat_dau_quaternion"] = {"so_lan": len(flips), "chi_tiet": flips[:args.top]}
res["nhay_euler"] = {"so_lan": len(ejumps), "chi_tiet": ejumps[:args.top]}

# 4) chiều dài xương thế giới (tư thế đã đánh giá)
mw = arm.matrix_world
rest_len = {}
for pb in arm.pose.bones:
    if pb.bone.use_deform:
        rest_len[pb.name] = ((mw @ pb.bone.tail_local) - (mw @ pb.bone.head_local)).length
len_dev = {}
frame_before = sc.frame_current
for f in range(f0, f1 + 1):
    sc.frame_set(f)
    for pb in arm.pose.bones:
        L0 = rest_len.get(pb.name)
        if not L0 or L0 < 1e-6:
            continue
        L = ((mw @ pb.tail) - (mw @ pb.head)).length
        pct = abs(L - L0) / L0 * 100.0
        if pct > args.tol_len and pct > len_dev.get(pb.name, (0, 0))[0]:
            len_dev[pb.name] = (pct, f)
sc.frame_set(frame_before)
res["do_dai_xuong"] = {"so_xuong": len(len_dev), "nguong_pct": args.tol_len,
                       "chi_tiet": [{"xuong": k, "lech_pct": round(v[0], 2), "khung": v[1]} for k, v in
                                    sorted(len_dev.items(), key=lambda x: -x[1][0])[:args.top]]}

# 5) thời gian so với clip gốc
if args.source_action:
    src = bpy.data.actions[args.source_action]
    a_rng = [round(act.frame_range[0], 3), round(act.frame_range[1], 3)]
    s_rng = [round(src.frame_range[0], 3), round(src.frame_range[1], 3)]
    res["thoi_gian"] = {"clip": a_rng, "goc": s_rng, "giu_nguyen": a_rng == s_rng}

# 6) skin
if args.mesh:
    deform = {b.name for b in arm.data.bones if b.use_deform}
    skin = {}
    for name in [m.strip() for m in args.mesh.split(",") if m.strip()]:
        me = bpy.data.objects[name]
        gname = {g.index: g.name for g in me.vertex_groups}
        over, unnorm, zero, orphan = [], [], 0, set()
        for v in me.data.vertices:
            ws = [(gname[g.group], g.weight) for g in v.groups if g.weight > 1e-4]
            dws = [w for n, w in ws if n in deform]
            orphan.update(n for n, w in ws if n not in deform and n in arm.data.bones.keys())
            if not dws:
                zero += 1
                continue
            if len(dws) > args.max_influences:
                over.append(len(dws))
            if abs(sum(dws) - 1.0) > 0.01:
                unnorm.append(round(sum(dws), 3))
        missing = sorted({n for n in gname.values() if n not in arm.data.bones.keys()})
        skin[name] = {"so_dinh": len(me.data.vertices),
                      f"vuot_{args.max_influences}_xuong": len(over), "nhieu_xuong_nhat": max(over, default=0),
                      "tong_khac_1": len(unnorm), "khong_trong_luong": zero,
                      "nhom_xuong_khong_deform": sorted(orphan), "nhom_khong_co_xuong": missing[:args.top]}
    res["skin"] = skin

res["dat"] = {
    "khong_huu_han": res["khong_huu_han"]["so_kenh"] == 0,
    "scale_key": res["scale_key"]["so_xuong"] == 0,
    "do_dai_xuong": res["do_dai_xuong"]["so_xuong"] == 0,
    "lat_dau_quaternion": res["lat_dau_quaternion"]["so_lan"] == 0,
    "nhay_euler": res["nhay_euler"]["so_lan"] == 0,
}
if "thoi_gian" in res:
    res["dat"]["thoi_gian"] = res["thoi_gian"]["giu_nguyen"]
if "skin" in res:
    res["dat"]["skin"] = all(s[f"vuot_{args.max_influences}_xuong"] == 0 and s["tong_khac_1"] == 0
                             and s["khong_trong_luong"] == 0 for s in res["skin"].values())

txt = json.dumps(res, ensure_ascii=False, indent=1)
print(txt)
if args.out:
    with open(args.out, "w", encoding="utf-8") as fh:
        fh.write(txt)
