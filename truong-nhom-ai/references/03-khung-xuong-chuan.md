# 03 — Khung xương chuẩn ShadowVale và cách nâng rig Meshy

## Chuẩn = `Player_Rig` của Nam (62 xương, tất cả deform)
- Thân: `root, Hips, Spine, Spine1, Spine2, Neck, Head, Head_end`
- Mỗi tay (Left/Right): `Shoulder, Arm, ForeArm, Hand, Hand_end`, ngón `HandThumb1-3, HandIndex1-3, HandMiddle1-3,
  HandRing1-3, HandPinky1-3` (15), xoắn `ForeArmTwist1, ForeArmTwist2`
- Mỗi chân: `UpLeg, Leg, Foot, ToeBase, ToeBase_end`
Lý do giữ chuẩn này: 29 clip của Nam, các script đo (`measure_nam_clips.py`, `check_*`), retarget Mixamo (`mixamo_on_nam.py`,
`mixamo_retarget_lib.py`) và `NamModelSetup` / `ForearmTwist` trong Unity đều dựa vào đúng tên và cấu trúc này.

## Rig của Meshy (đo 2026-11-06, bài thử Nam): 24 xương, đơn vị FBX cm
`Hips → Spine02 → Spine01 → Spine → neck → Head (+ head_end, headfront)`; vai `Left/RightShoulder` con của `Spine`;
`Arm, ForeArm, Hand`; `UpLeg, Leg, Foot, ToeBase`. Không ngón, không xoắn, xương `Hand` dài bằng cẳng tay (đầu mút giả).

| Meshy | Chuẩn | Ghi chú |
|---|---|---|
| — | `root` | thêm, ở gốc tọa độ |
| `Hips` | `Hips` | |
| `Spine02` / `Spine01` / `Spine` | `Spine` / `Spine1` / `Spine2` | thứ tự ngược tên — đổi tên theo cấp cha-con, đừng theo chữ |
| `neck` | `Neck` | |
| `Head`, `head_end` | `Head`, `Head_end` | `headfront` bỏ |
| `Left/RightShoulder, Arm, ForeArm` | giữ tên | |
| `Left/RightHand` | `…Hand` + `…Hand_end` | rút đầu mút về giữa bàn tay (khớp gốc ngón giữa) |
| — | 15 ngón mỗi tay | thêm (bên dưới) |
| — | `…ForeArmTwist1/2` | thêm ở 1/3 và 2/3 cẳng tay |
| `UpLeg, Leg, Foot, ToeBase` | giữ tên | thêm `…ToeBase_end` |

## Việc giao Codex sol (nâng rig) — làm trên bản sao, file mới có ngày
1. Nhập `rig.fbx` (hoặc lưới không xương + rig) của Meshy; áp transform; cỡ thật (m), chân chạm z = 0, mặt trước −Y.
2. Lấy **mẫu xương** từ BẢN SAO của master (append `Player_Rig`), đặt đầu/đuôi xương thân theo khớp Meshy (bảng trên);
   **giữ bone roll của mẫu** để trục xoay khớp với clip (skill `character-animation` file 18).
3. Ngón: đặt khớp theo lưới bàn tay (đầu ngón, khớp đốt) và tỉ lệ đốt ~1 : 0,6–0,7 : 0,45–0,55; ngón cái từ khớp CMC; khớp bản
   lề gập một trục (file 15–16). Xoắn cẳng tay: chia trọng lượng như `blender_scripts\forearm_weights.py`.
4. Trọng lượng: thân lấy từ vertex group Meshy (đổi tên theo bảng); bàn tay + ngón: automatic weights giới hạn vùng tay rồi
   làm mượt; ≤ 4 xương / đỉnh, chuẩn hoá; không đỉnh nào trọng lượng 0.
5. Tư thế nghỉ: nhân vật mới → giữ A-pose của Meshy, clip đi qua đường retarget Mixamo. **Thay Nam** → tư thế nghỉ phải trùng
   rest của `Player_Rig` (avatar rest = rig rest) và **xuất lại cả 29 clip** (độ dài xương ngón nằm trong mọi clip) bằng
   `export_unity_clips.py` (30 fps) — chỉ khi giám đốc duyệt.
6. Thử: clip ROM (mỗi khớp qua tầm vận động file 15), 3 clip mẫu (đứng, đi, ngắm súng); chạy `check_joint_limits` (không tệ
   hơn mẫu), `check_penetration` (tay–súng ≤ 1 mm), `check_foot_slide`, `check_loop`; ảnh cận vai/khuỷu/cổ tay/gối/ngón.
7. Nộp: `.blend` làm việc, FBX, `do\` (JSON kiểm), `anh\` (ảnh + video ROM), `BAOCAO.md` (bảng số + chỗ chưa đạt).

## Đường dự phòng
- Mixamo auto-rig (65 xương có ngón) cần giám đốc tự tải lên Adobe Mixamo — chỉ dùng khi đường trên thất bại 3 vòng.
- Rig Meshy 24 xương dùng thẳng được cho NPC xa camera không cầm vật (không cần ngón) — hỏi giám đốc trước.
