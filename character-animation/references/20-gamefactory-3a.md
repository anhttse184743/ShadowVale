# Học từ GameFactory-3A (OpenDCAI) — chỉ phần mình chưa có

Nguồn: https://github.com/OpenDCAI/GameFactory-3A (Apache-2.0), bài báo arXiv 2611.30013 "3AGameFactory-Motion".
Đã đọc 2026-12-02: `agent_skills/asset_qa/motion/SKILL.md` + `SKILL_old.md`, `operators/gen_motion/metrics`,
`retarget_utils/world_delta.py`, `rigging_utils/skin_checks.py`, `motion_utils/mesh_checks.py`, `agent_skills/game-feel`.

## Kết luận chọn lọc (so với skill này)

| Phần của repo | So với skill hiện có | Quyết định |
|---|---|---|
| Bộ sinh chuyển động "vibe" (agent viết JSON → IK → BVH/GLB) | Chính benchmark của họ: Claude + bộ này đạt ~50/100, chất lượng ~52/100. Kém mocap Mixamo + lớp sửa (cách đang làm). Dựng IK theo key pose trông "nhựa" (đã gặp). | **Không dùng cho Nam/Hùng/lính.** Chỉ cân nhắc cho vật không phải người (chó, chim, cờ, máy móc) khi không có mocap — xem cuối file |
| Cổng báo cáo: `failures` phải rỗng trước khi xem mắt | Skill có 4 script đo nhưng thiếu kiểm "dữ liệu hỏng" | **Lấy** → `scripts/check_clip_integrity.py` |
| Kiểm NaN, độ dài xương, dấu quaternion, giữ khoảng khung khi retarget, skin ≤ 4 xương / tổng = 1 | Chưa có (chỉ có ghi chú sửa dấu quaternion ở file 14) | **Lấy** (cùng script trên) |
| Công thức retarget theo delta thế giới | File 08 chỉ ghi "map xương, bù rest pose" | **Lấy** → mục dưới + 1 dòng ở file 08 |
| `pole_frame: body` khi thân lật; chân trên không key theo thân | File 14 có pole xa khớp, chưa có trường hợp nằm/lăn/nhảy | **Lấy** → file 14 |
| Thử uốn ngẫu nhiên để kiểm skin | File 18 có sửa khuỷu bằng shape key, chưa có phép thử | **Lấy** → file 18 |
| Ghi timing bằng sự kiện có tên + độ lệch | File 02/04 dùng bảng key pose theo khung | **Lấy** dạng ghi chú kế hoạch (mục dưới) |
| Ghi chú "hợp lý vật lý" (tiếp đất có đệm, đòn mạnh nhanh + xoắn thân, giật lùi, bay lơ lửng nhấp nhô) | File 03, 14, 17 đã có tiếp đất, trọng lượng, giật lùi | Bỏ, trừ "bay lơ lửng phải nhấp nhô nhẹ" (ít dùng) |
| `game-feel` (camera rung) | Ngoài phạm vi animation | Một ý đáng nhớ ở cuối file |
| Kiểm FBX/Unity import (`ImportGeneratedMotion.cs`) | Chỉ đặt Humanoid + loopTime; file 08 + `NamPubgRifleSetup.cs` đã kỹ hơn | Bỏ |

## 1. Cổng "dữ liệu sạch" trước khi duyệt bằng mắt

Thứ tự của họ: chạy → mở báo cáo → `failures` phải rỗng → đọc `warnings` → mới render xem. Áp dụng cho mình:

1. `check_clip_integrity.py` — mọi mục `dat` phải `true` (trừ `thoi_gian` khi cố ý cắt clip). Lỗi ở đây là lỗi dữ liệu,
   không phải lỗi nghề: sửa trước, vì nó làm sai số đo của các script khác.
2. Sau đó mới tới `check_joint_limits` / `check_penetration` / `check_foot_slide` / `check_loop` và xem video.

```
blender -b ban_sao.blend --python scripts/check_clip_integrity.py -- --armature Armature --action TEN \
    [--source-action TEN_GOC] [--mesh Character_Game,Player_LeftHand,Player_RightHand] --out suc_khoe.json
```

Đọc kết quả:
- `so_kenh_fcurve` = 0 → slot action sai, mọi mục key trống — **không** được coi là đạt.
- `khong_huu_han` > 0 → key NaN/vô cực; Unity sẽ hỏng clip. Tìm khung trong `chi_tiet`, xoá key đó, key lại.
- `scale_key` > 0 → key scale ≠ 1. Humanoid bỏ qua scale (nên trong game không thấy), Generic/đạo cụ thì phồng/teo.
- `do_dai_xuong` > 0 → xương **sau khi đánh giá ràng buộc** bị giãn/co. Nguyên nhân hay gặp: IK bật Stretch, Stretch To,
  scale trên xương điều khiển, retarget khác tỉ lệ. Humanoid không giữ độ giãn → trong game tay không còn tới vật.
- `lat_dau_quaternion` > 0 → nội suy đi đường dài, khớp quay vòng → chuẩn hoá dấu (file 14 mục pop).
- `nhay_euler` > 0 → Discontinuity (Euler) Filter.
- `thoi_gian.giu_nguyen = false` khi retarget/bake → bake sai khoảng khung (hụt khung đầu/cuối, lệch event).
- `skin.vuot_4_xuong` > 0 → Unity mặc định 4 xương/đỉnh, phần dư bị cắt → lưới méo. `tong_khac_1` → Normalize All.
  `khong_trong_luong` → đỉnh đứng yên khi rig chạy (mảnh áo "bay" khỏi người).

Bẫy đã gặp khi thử (2026-12-02, `Nam_K54_RutCat_30-11.blend`): xương deform của Nam phần lớn là **Copy Transforms**
từ rig điều khiển (56/62). Key scale đặt thẳng lên xương deform bị ràng buộc đè → `scale_key` báo nhưng `do_dai_xuong`
không báo, và FBX xuất ra vẫn đúng. Ngược lại scale trên xương **điều khiển** không hiện ở `scale_key` của xương deform
nhưng hiện ở `do_dai_xuong`. Luôn đọc hai mục cùng nhau.

## 2. Retarget theo delta thế giới (không phụ thuộc bone roll)

Với mỗi xương đã map, mỗi khung:

```
delta_thegioi = tu_the_nguon_thegioi @ rest_nguon_thegioi⁻¹
dich_thegioi  = delta_thegioi @ rest_dich_thegioi
xoay_cuc_bo   = (tu_the_cha_dich_thegioi⁻¹ @ dich_thegioi)  → đổi về quaternion, chuẩn hoá dấu theo khung trước
```

Vì sao tốt: không cần roll xương nguồn và đích giống nhau (Mixamo vs rig Meshy 62 xương khác roll). Chỉ lấy **xoay**
từ delta; vị trí chỉ lấy cho hông (nhân tỉ lệ chiều dài chân đích/nguồn), các xương khác giữ độ dài của đích.
Rest pose hai bên phải cùng kiểu (T với T, A với A) hoặc bù trước — giống luật "rest turn" đã có.

Kiểm sau retarget (từ `metrics._retarget_metrics`): đủ 5 chuỗi `spine, left_arm, right_arm, left_leg, right_leg`;
tỉ lệ xương nguồn/đích được map; khoảng khung giữ nguyên; fps giữ nguyên. Chuỗi thiếu → tay/chân đó đứng ở rest.

## 3. Ghi timing bằng sự kiện có tên

Thay vì chỉ ghi số khung, kế hoạch clip ghi thời điểm theo **sự kiện**, rồi suy ra khung theo fps:

```
thoi_luong 1,6 s @ 30 fps
su_kien: nhac_chan 0,10 · roi_dat 0,32 · cham_dat 0,55 · nen_thap_nhat 0,62 · dung_vung 0,85   (phân số thời lượng)
pha: bay = [roi_dat, cham_dat]
tay_trai.nang = "cham_dat-0.05s" … "dung_vung"
```

Lợi: đổi thời lượng hoặc fps (30 ↔ 60) thì mọi key đi theo; các bộ phận bám chung một sự kiện nên khó lệch nhau
ngoài ý muốn; overlap ghi rõ ràng bằng độ lệch (`+0.05s`). Vẫn dùng bảng key pose của file 04 — đây chỉ là cách ghi cột thời điểm.

## 4. Mẹo IK lấy thêm

- **Thân lật (nằm sấp, lăn, ngã ngửa)**: hướng pole tính theo **hệ của thân/hông**, không theo hệ thế giới hay root
  chỉ xoay theo hướng đi. Nếu không, khi thân lật thì gối/khuỷu gập sai bên. Blender: đặt pole là con của xương hông/ngực
  (hoặc Child Of hông) trong đoạn nằm/lăn.
- **Chân khi ở trên không (nhảy, lộn)**: key đích IK chân **tương đối với thân** (con của hông) trong đoạn bay, ví dụ
  co chân +0,5 chiều dài chân lên trên. Để đích ở thế giới thì chân bị kéo duỗi thẳng về phía đất và IK không tới
  (họ gọi là `ik_residual`). Hết đoạn bay mới đổi lại đích thế giới (đổi chủ trong 1 khung, file 17).
- **Giữa hai lần đặt chân**: đích chân trượt dọc mặt đất từ chỗ đặt này sang chỗ đặt kia — dùng làm đường cơ sở,
  rồi mới cộng độ nhấc chân.
- **Không tới được đích** (residual lớn): đừng ép bằng giãn xương; giảm biên độ, thêm key trên không, nới giới hạn gập,
  hoặc kiểm đích chân có mâu thuẫn với chuyển động hông không.

## 5. Thử uốn để kiểm skin (rig Meshy mới)

Từ `skin_checks.bend_pose`: mỗi xương xoay một góc ngẫu nhiên (vd 30–60°) quanh trục vuông góc với xương, rồi đo
độ giãn cạnh lưới so với rest: `edge_stretch_max` và `edge_compression_p01` (phân vị 1% độ co). Cạnh giãn/co mạnh
tụ ở một vùng = trọng lượng xấu ở đó (nách, háng, khuỷu). Làm với vài seed khác nhau; nhìn vùng có số xấu nhất.
Đi kèm: ≤ 4 xương/đỉnh, tổng = 1 (đã có trong `check_clip_integrity.py --mesh`).
Mảnh rời (cúc áo, khoá, túi đạn): cho đi theo **một** xương (cứng cả mảnh) thay vì trộn trọng lượng — tránh mảnh bị bóp méo.

## 6. Bộ sinh chuyển động của họ — khi nào mới dùng

Chỉ khi: vật **không phải người** (thú, chim, đuôi/dây, máy), không có mocap, cần chuyển động đơn giản theo nhịp.
Cần clone repo, Python 3.11 + NumPy/SciPy; chạy `GenMotionOperator(output_dir=...).run({"task_type": "vibe", ...})`,
ví dụ config ở `test/vibe_motion_examples/*.json` (có ngựa, cáo). Ra BVH/GLB → nhập Blender → vẫn qua đủ cổng ở mục 1
và các script đo trước khi vào Unity. Hỏi người dùng trước khi cài.

## 7. Một ý từ `game-feel` (camera, không phải animation)

Rung camera / giật lùi màn hình là **độ lệch tạm** cộng lên tư thế camera gốc; không bao giờ cộng dồn rung khung trước
vào tư thế gốc, và tia ngắm/bắn dùng hướng ngắm gốc, không dùng hướng đang rung. Làm mượt theo `1 - exp(-k*dt)`.
