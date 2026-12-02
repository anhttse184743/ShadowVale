# Dự án ShadowVale — chỉ dẫn (kiểm tra đường dẫn còn tồn tại trước khi dùng)

- Game Unity 6 (6000.3.x): `D:\DO_AN_GAME\ShadowVale` (có thể có nhiều bản sao/nhánh: `ShadowVale_DevAI`, `ShadowVale_TichHop`...). Nhân vật đưa vào dạng **Humanoid**.
- Thư mục animation: `D:\DO_AN_GAME\chuyen_dong\`
  - `Danh_sach_animation.md` — danh sách clip cần làm (Tải / Blender / Unity), quy ước tải Mixamo: FBX Binary · Without Skin · 30 FPS · Keyframe Reduction none · In Place.
  - `blender_scripts\README.md` — **đọc trước khi làm**: quy trình Mixamo → rig Nam (`Player_Rig`), tay bám súng (`hands_on_gun.py`), kiểm tra (`joint_check.py`, `wrist_off.py`, `gear_collide.py`...), render duyệt (`render_sheet.py`...), cầu nối Blender trực tiếp (`bridge.ps1`, chỉ lưu khi người dùng nói "lưu").
  - Các file ghi chú theo ngày (ví dụ `GHI_CHU_NguyenLieu_Quy_2026-10-18.md`) mô tả file master (chỉ đọc), file làm việc, ảnh duyệt.
- Blender 5.2: `C:\Program Files\Blender Foundation\Blender 5.2\blender.exe`. Script dùng action slot (`ad.action_slot = act.slots[0]`).
- Nhân vật: Nam (người chơi, AK47/K54/Mosin), Hùng (NPC bị thương/bị trói), lính địch (Ám sát, Chỉ huy, Lính).
- Lưu ý đã ghi nhận trong README: Nam có cổ ngắn, đầu đội mũ to → báng súng dễ xuyên mặt khi ngắm; kiểm tra khoảng cách báng–mặt ở mọi clip ngắm/bắn.

Cách dùng skill này trong dự án: kỹ thuật trong `blender_scripts` lo phần đúng/sai kỹ thuật; skill này bổ sung phần **nghề**: kế hoạch tư thế và timing, cường điệu, overlap, diễn xuất, cảm giác điều khiển, và báo cáo duyệt theo file 10. Không chỉnh file master khi chưa được đồng ý.
