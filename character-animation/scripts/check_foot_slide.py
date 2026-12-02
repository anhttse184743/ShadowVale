"""Kiểm tra bàn chân với mặt đất (Blender 5.x): trượt chân khi đang trụ, xuyên đất, chân kéo lê khi bước,
tốc độ bước của clip tại chỗ so với tốc độ di chuyển trong game.

Chạy (luôn trên BẢN SAO file):
  blender -b file.blend --python check_foot_slide.py -- --armature Player_Rig --action TEN [--frames 1 31] \
      [--mesh Mesh_0.001] [--ground 0.0] [--che-do auto|tai-cho|di-chuyen] [--speed 1.6] \
      [--tol-cham 2] [--tol-truot 0.3] [--tol-xuyen 0.5] [--keo-le 3] [--out chan.json]

Đo trên ĐỈNH LƯỚI THẬT (mesh đã biến dạng theo armature), không đo trên xương — xương cổ chân cách đế giày
vài cm nên đo trên xương sẽ bỏ sót lún đế. Cách đo (ngưỡng mặc định theo references/10-kiem-tra-chat-luong.md):
- Đỉnh bàn chân: đỉnh có tổng trọng số nhóm Foot/Toe bên trái (hoặc phải) ≥ 0,5.
- Chạm đất: đỉnh thấp nhất của bàn chân ≤ MỨC ĐỨNG + --tol-cham (cm). Mức đứng = phân vị 20% độ cao thấp nhất của hai
  bàn chân trong clip (chính clip đứng ở đâu), để clip lún/hổng đều cả bài vẫn tách đúng pha trụ và pha vung.
  Xuyên đất thì vẫn so với mặt đất thật (--ground); --ground auto = lấy mức đứng làm mặt đất.
  Báo kèm độ cao đế giày ở tư thế gốc (rest) để biết lún là do clip hay do model.
- Trượt: ở bước khung f → f+1 mà bàn chân chạm đất cả hai khung, xét các đỉnh đang chạm ở cả hai khung; độ trượt =
  dịch ngang NHỎ NHẤT trong số đó (điểm tựa: gót khi tiếp đất, mũi khi đẩy đi). > --tol-truot (cm/khung) = lỗi, chia 2 loại:
    "truot"   : bàn chân trụ lướt trên mặt đất → khoá IK bàn chân / chỉnh hông (file 14).
    "cay_dat" : trong lúc đó đáy giày chìm > 1 cm dưới mức đứng → mũi/gót cày xuyên sàn khi đặt/nhấc chân
                → sửa gập cổ chân/mũi chân (pitch), thường gặp khi bàn chân model dài hơn bàn chân nguồn Mixamo.
  Clip tại chỗ (in-place): chân trụ phải lùi đều như băng chuyền → trừ vận tốc băng chuyền (trung vị của chân trụ).
- Xuyên đất: đỉnh thấp nhất của TOÀN THÂN dưới mặt đất − --tol-xuyen (cm) — bắt cả gối, mông khi quỳ/ngồi;
  báo xương chứa đỉnh đó.
- Kéo lê (học từ cổng minSwingClearance của skill rig-it, theorcdev/skills): pha nhấc chân đi ngang > 10 cm mà
  điểm cao nhất của đế < --keo-le % chiều cao người.
- --che-do auto: hông đi ngang > 15 cm trong clip → "di-chuyen" (chân trụ phải đứng yên trong thế giới),
  ngược lại "tai-cho".
Modifier làm đổi số đỉnh (Mask, Subdivision…) được tắt TẠM trong bộ nhớ rồi bật lại; đỉnh bị Mask ẩn bị loại khỏi phép đo.
Script chỉ đọc: không sửa action, không lưu file (trừ --out).
"""
import bpy, sys, re, json, argparse, math
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ap = argparse.ArgumentParser()
ap.add_argument("--armature", required=True)
ap.add_argument("--action")
ap.add_argument("--frames", nargs=2, type=int)
ap.add_argument("--mesh", help="tên mesh, cách nhau dấu phẩy; mặc định: mọi mesh hiện khi render có Armature trỏ vào rig")
ap.add_argument("--ground", default="0.0", help="độ cao mặt đất, mét (thế giới), hoặc auto = mức đứng của clip")
ap.add_argument("--che-do", choices=["auto", "tai-cho", "di-chuyen"], default="auto")
ap.add_argument("--speed", type=float, help="tốc độ di chuyển trong code, m/s (để so với clip tại chỗ)")
ap.add_argument("--tol-cham", type=float, default=2.0, help="cm")
ap.add_argument("--tol-truot", type=float, default=0.3, help="cm/khung")
ap.add_argument("--tol-xuyen", type=float, default=0.5, help="cm")
ap.add_argument("--keo-le", type=float, default=3.0, help="% chiều cao người")
ap.add_argument("--top", type=int, default=15)
ap.add_argument("--out")
args = ap.parse_args(argv)

DEFORM_OK = {"ARMATURE", "CORRECTIVE_SMOOTH", "LATTICE", "MESH_DEFORM", "SURFACE_DEFORM", "HOOK", "SIMPLE_DEFORM",
             "CAST", "SMOOTH", "LAPLACIANSMOOTH", "DISPLACE", "WARP", "WAVE", "SHRINKWRAP", "DATA_TRANSFER",
             "NORMAL_EDIT", "WEIGHTED_NORMAL", "MESH_CACHE", "MESH_SEQUENCE_CACHE"}


def side_of(gname):
    n = gname.split(":")[-1]
    if re.search(r"(^Left|[._]L$|^L[._])", n):
        return "trai"
    if re.search(r"(^Right|[._]R$|^R[._])", n):
        return "phai"
    return None


sc = bpy.context.scene
frame_before = sc.frame_current
arm = bpy.data.objects[args.armature]
if args.action:
    ad = arm.animation_data or arm.animation_data_create()
    ad.action = bpy.data.actions[args.action]
    if ad.action.slots and ad.action_slot is None:
        ad.action_slot = ad.action.slots[0]
act = arm.animation_data.action if arm.animation_data else None
if args.frames:
    f0, f1 = args.frames
elif act:
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
else:
    f0, f1 = sc.frame_start, sc.frame_end
frames = list(range(f0, f1 + 1))
fps = sc.render.fps / sc.render.fps_base
g = None if args.ground == "auto" else float(args.ground)
tol_c, tol_s, tol_p = args.tol_cham / 100.0, args.tol_truot / 100.0, args.tol_xuyen / 100.0

if args.mesh:
    meshes = [bpy.data.objects[n.strip()] for n in args.mesh.split(",")]
else:
    meshes = [o for o in sc.objects if o.type == "MESH" and not o.hide_render and
              any(m.type == "ARMATURE" and m.object == arm for m in o.modifiers)]
if not meshes:
    raise SystemExit("Không tìm thấy mesh nào gắn Armature vào " + args.armature)

# --- chuẩn bị: tắt tạm modifier đổi số đỉnh, tìm đỉnh bàn chân, đỉnh bị Mask ẩn, xương chính của từng đỉnh
disabled, info = [], []
for o in meshes:
    names = {vg.index: vg.name for vg in o.vertex_groups}
    hidden = np.zeros(len(o.data.vertices), dtype=bool)
    for m in o.modifiers:
        if m.type == "MASK" and m.show_viewport and m.mode == "VERTEX_GROUP" and m.vertex_group in o.vertex_groups:
            gi = o.vertex_groups[m.vertex_group].index
            ing = np.array([any(gg.group == gi and gg.weight > m.threshold for gg in v.groups) for v in o.data.vertices])
            hidden |= ing if m.invert_vertex_group else ~ing
        if m.type not in DEFORM_OK and m.show_viewport:
            m.show_viewport = False
            disabled.append(m)
    foot = {"trai": [], "phai": []}
    dom = []
    for v in o.data.vertices:
        ws = {"trai": 0.0, "phai": 0.0}
        best, bw = "", -1.0
        for gg in v.groups:
            nm = names.get(gg.group, "")
            if gg.weight > bw:
                best, bw = nm, gg.weight
            s = side_of(nm)
            if s and re.search(r"(Foot|Toe)", nm, re.I):
                ws[s] += gg.weight
        dom.append(best.split(":")[-1])
        for s in ws:
            if ws[s] >= 0.5 and not hidden[v.index]:
                foot[s].append(v.index)
    info.append({"obj": o, "n": len(o.data.vertices), "foot": {s: np.array(i, dtype=np.int64) for s, i in foot.items()},
                 "keep": np.where(~hidden)[0], "dom": dom})

# chiều cao người + độ cao đế giày: từ lưới thân (mesh có đỉnh bàn chân) ở tư thế gốc (rest), toạ độ thế giới
zs, rest_sole = [], []
for it in info:
    if not any(len(i) for i in it["foot"].values()):
        continue                                   # đồ đeo, tay rời… không tính chiều cao
    co = np.empty(it["n"] * 3, dtype=np.float64); it["obj"].data.vertices.foreach_get("co", co)
    M = np.array(it["obj"].matrix_world)
    w = co.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
    zs.append(w[it["keep"], 2])
    rest_sole += [float(w[i, 2].min()) for i in it["foot"].values() if len(i)]
if not zs:
    raise SystemExit("Không mesh nào có nhóm đỉnh Foot/Toe — truyền --mesh là mesh thân có bàn chân")
zs = np.concatenate(zs)
height = float(zs.max() - zs.min())

hips_name = next((pb.name for pb in arm.pose.bones if re.search(r"(Hips|Pelvis)$", pb.name)), None)

# --- lấy mẫu từng khung
feet = {"trai": [], "phai": []}          # mỗi khung: mảng (k,3) đỉnh bàn chân
low_body, hips_xy, warn = [], [], []
try:
    for f in frames:
        sc.frame_set(f)
        dg = bpy.context.evaluated_depsgraph_get()
        fr_feet = {"trai": [], "phai": []}
        best = (1e9, "", -1)
        for it in info:
            oe = it["obj"].evaluated_get(dg)
            me = oe.to_mesh()
            if len(me.vertices) != it["n"]:
                if f == frames[0]:
                    warn.append(f"{it['obj'].name}: số đỉnh sau modifier khác lưới gốc → bỏ qua mesh này")
                oe.to_mesh_clear()
                continue
            co = np.empty(it["n"] * 3, dtype=np.float64); me.vertices.foreach_get("co", co)
            M = np.array(oe.matrix_world)
            w = co.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
            oe.to_mesh_clear()
            for s in fr_feet:
                if len(it["foot"][s]):
                    fr_feet[s].append(w[it["foot"][s]])
            k = it["keep"][np.argmin(w[it["keep"], 2])]
            if w[k, 2] < best[0]:
                best = (float(w[k, 2]), it["dom"][k], it["obj"].name)
        for s in feet:
            feet[s].append(np.concatenate(fr_feet[s]) if fr_feet[s] else np.zeros((0, 3)))
        low_body.append(best)
        if hips_name:
            h = arm.matrix_world @ arm.pose.bones[hips_name].head
            hips_xy.append((h.x, h.y))
finally:
    for m in disabled:
        m.show_viewport = True
    sc.frame_set(frame_before)

n = len(frames)
if args.che_do == "auto":
    travel = math.dist(hips_xy[0], hips_xy[-1]) if hips_xy else 0.0
    mode = "di-chuyen" if travel > 0.15 else "tai-cho"
else:
    mode = args.che_do


def ranges(items):
    """items: [(khung, giá trị, ghi chú)] → gộp khung liền nhau."""
    out = []
    for f, v, e in sorted(items):
        if out and f == out[-1]["den"] + 1:
            r = out[-1]; r["den"] = f
            if v > r["max"]:
                r["max"], r["khung_max"], r["ghi_chu"] = v, f, e
        else:
            out.append({"tu": f, "den": f, "max": v, "khung_max": f, "ghi_chu": e})
    return out


lows_all = np.concatenate([[fp[:, 2].min() for fp in feet[s]] for s in feet if len(feet[s][0])])
stance = float(np.percentile(lows_all, 20))
if g is None:
    g = stance
res = {"armature": args.armature, "action": act.name if act else None, "frames": [f0, f1], "fps": fps,
       "che_do": mode, "mat_dat_m": round(g, 4), "muc_dung_cua_clip_cm": round((stance - g) * 100, 2),
       "de_giay_tu_the_goc_cm": round((min(rest_sole) - g) * 100, 2), "chieu_cao_nguoi_m": round(height, 3),
       "mesh": [it["obj"].name for it in info],
       "nguong": {"cham_cm": args.tol_cham, "truot_cm_khung": args.tol_truot, "xuyen_cm": args.tol_xuyen, "keo_le_pt": args.keo_le},
       "canh_bao": warn, "chan": {}}

contact = {}
steps = {}
level = {}
for s in feet:
    if not len(feet[s][0]):
        res["canh_bao"].append(f"không tìm thấy đỉnh bàn chân bên {s} (nhóm đỉnh Foot/Toe)")
        continue
    low = np.array([fp[:, 2].min() for fp in feet[s]])
    # mức đứng riêng từng chân, không thấp hơn mức chung: tư thế lệch (quỳ một gối) vẫn tách đúng chân trụ
    level[s] = max(float(np.percentile(low, 20)), stance)
    if level[s] > stance + 0.10:
        contact[s] = np.zeros(n, dtype=bool)      # chân này giơ lên gần như cả clip
    else:
        contact[s] = low <= level[s] + tol_c
    st = []
    for i in range(n - 1):
        if contact[s][i] and contact[s][i + 1]:
            A, B = feet[s][i], feet[s][i + 1]
            mk = (A[:, 2] <= level[s] + tol_c) & (B[:, 2] <= level[s] + tol_c)
            if mk.any():
                depth = level[s] - min(A[:, 2].min(), B[:, 2].min())   # đáy giày thấp hơn mức đứng bao nhiêu
                st.append((i, B[mk, :2] - A[mk, :2], depth))
    steps[s] = st
    if not contact[s].any():
        res["canh_bao"].append(f"bàn chân {s} không lần nào xuống tới mức đứng + {args.tol_cham} cm — clip nhảy/ngồi?")
    res["chan"][s] = {"so_khung_cham": int(contact[s].sum()), "muc_dung_cm": round((level[s] - g) * 100, 2),
                      "thap_nhat_cm": round(float(low.min() - g) * 100, 2), "_low": low}

v_tread = np.zeros(2)
if mode == "tai-cho":
    meds = [np.median(d, axis=0) for s in steps for _, d, _ in steps[s]]
    if meds:
        v_tread = np.median(np.array(meds), axis=0)
speed = float(np.linalg.norm(v_tread) * fps)
res["toc_do"] = {}
if mode == "tai-cho":
    res["toc_do"]["bang_chuyen_m_s"] = round(speed, 3)
    if args.speed:
        res["toc_do"]["toc_do_game_m_s"] = args.speed
        res["toc_do"]["chenh_lech_pt"] = round((speed - args.speed) / args.speed * 100, 1)
elif len(hips_xy) > 1:
    res["toc_do"]["hong_di_m_s"] = round(math.dist(hips_xy[0], hips_xy[-1]) / ((n - 1) / fps), 3)

all_slide, all_drag = [], []
for s, st in steps.items():
    sl, vals, deep = [], [], {}
    for i, d, depth in st:
        m = float(np.linalg.norm(d - v_tread, axis=1).min())
        vals.append(m)
        if m > tol_s:
            sl.append((frames[i], round(m * 100, 2), s))
            deep[frames[i]] = depth
    r = ranges(sl)
    for x in r:
        dmax = max(deep[f] for f in range(x["tu"], x["den"] + 1))
        # mũi/gót chìm sâu hơn mức đứng > 1 cm trong lúc di chuyển = cày qua sàn (sửa gập cổ chân/mũi), không phải trượt trụ (khoá IK)
        x["loai"] = "cay_dat" if dmax > 0.01 else "truot"
        x["chim_duoi_muc_dung_cm"] = round(dmax * 100, 2)
        x["ghi_chu"] = s
    res["chan"][s]["truot_max_cm_khung"] = round(max(vals) * 100, 2) if vals else None
    res["chan"][s]["truot"] = r[:args.top]
    all_slide += r
    # kéo lê: các đoạn không chạm
    low = res["chan"][s].pop("_low")
    i = 0
    while i < n:
        if contact[s][i]:
            i += 1; continue
        j = i
        while j + 1 < n and not contact[s][j + 1]:
            j += 1
        if j > i:
            peak = float(low[i:j + 1].max() - level[s])
            trav = float(np.linalg.norm(feet[s][j][:, :2].mean(0) - feet[s][i][:, :2].mean(0)))
            if trav > 0.10 and peak < args.keo_le / 100.0 * height:
                all_drag.append({"chan": s, "tu": frames[i], "den": frames[j], "cao_nhat_cm": round(peak * 100, 2),
                                 "di_ngang_cm": round(trav * 100, 1)})
        i = j + 1
for s in res["chan"]:
    res["chan"][s].pop("_low", None)

pen = [(frames[i], round((g - z) * 100, 2), f"{bone} ({obj})") for i, (z, bone, obj) in enumerate(low_body) if z < g - tol_p]
res["xuyen_dat"] = ranges(pen)[:args.top]
res["keo_le"] = all_drag[:args.top]
res["thap_nhat_toan_than_cm"] = round(min(z for z, _, _ in low_body) * 100 - g * 100, 2)

dat = not all_slide and not pen and not all_drag
res["dat"] = dat
if dat:
    res["ket_luan"] = "Bàn chân ổn: không trượt khi trụ, không xuyên đất, không kéo lê."
else:
    parts = []
    for kind, label in (("truot", "trượt chân khi trụ"), ("cay_dat", "mũi/gót cày qua sàn khi đặt/nhấc chân")):
        rs = [r for r in all_slide if r["loai"] == kind]
        if rs:
            w = max(rs, key=lambda r: r["max"])
            parts.append(f"{len(rs)} đoạn {label} (nặng nhất chân {w['ghi_chu']} {w['max']} cm/khung, khung {w['tu']}–{w['den']}"
                         + (f", chìm {w['chim_duoi_muc_dung_cm']} cm dưới mức đứng)" if kind == "cay_dat" else ")"))
    if pen:
        w = max(pen, key=lambda x: x[1])
        parts.append(f"xuyên đất ở {len(pen)}/{n} khung (sâu nhất {w[1]} cm, khung {w[0]}, {w[2]})")
        if stance < g - tol_p:
            parts.append(f"cả clip đứng thấp hơn mặt đất {round((g - stance) * 100, 1)} cm "
                         f"(tư thế gốc: đế ở {res['de_giay_tu_the_goc_cm']} cm) → lún do clip, không do model")
    if all_drag:
        parts.append(f"{len(all_drag)} bước kéo lê")
    res["ket_luan"] = "; ".join(parts) + ". Xem cách sửa ở references/14-loi-va-cach-sua.md."
if mode == "tai-cho" and args.speed and abs(res["toc_do"]["chenh_lech_pt"]) > 10:
    res["ket_luan"] += f" Tốc độ băng chuyền {speed:.2f} m/s lệch {res['toc_do']['chenh_lech_pt']}% so với game → chân sẽ trượt trong game."

txt = json.dumps(res, ensure_ascii=False, indent=1)
if args.out:
    open(args.out, "w", encoding="utf-8").write(txt)
print("FOOT_REPORT_BEGIN"); print(txt); print("FOOT_REPORT_END")
