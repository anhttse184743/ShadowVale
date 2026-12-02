# 04 — Duyệt và bắt sửa

Đo trước, nhìn sau. Mỗi mục ghi số + ảnh; "đẹp" phải nói được vì sao (tỉ lệ, silhouette, biến dạng), không chấm cảm tính.

## Model (mọi loại) — `blender -b --factory-startup -P Meshy\kiem_tra_blender.py -- <file> [ảnh.png]`
- Silhouette đọc được ở 3 góc (trước / nghiêng / 3/4), cỡ nhỏ như camera game.
- Cỡ thật: nhân vật 1,60–1,75 m (không tính mũ); đạo cụ theo số thật ± 5 %; gốc ở đáy, chân/đáy ở z = 0, mặt trước −Y.
- Mặt trong ngân sách ± 10 %; không lỗ, không mặt thừa bên trong, không đỉnh trùng (Codex báo số non-manifold).
- Texture có base color ≥ 2K, không bóng đổ / ánh sáng nướng sẵn, không vệt nối lộ ở mặt / tay; màu hợp thời kỳ, hợp bộ.
- Nhân vật: 7–7,5 đầu; cổ thấy rõ (mũ cách cằm, báng súng có chỗ áp má); bàn tay ≈ 10,5–11 % chiều cao; khớp đơn giản.

## Khung xương
- Đúng 62 tên chuẩn (file 03), cấu trúc cha-con đúng, tất cả deform; không xương thừa.
- Trọng lượng: không đỉnh 0, ≤ 4 xương / đỉnh; ROM không gãy (vai nâng 90°, khuỷu 140°, gối 130°, cổ tay ± 70°, cẳng tay xoắn
  ± 90° không thắt "kẹo", ngón nắm hết không xuyên lòng bàn tay).
- `check_joint_limits` không nhiều lỗi hơn mẫu Nam; `check_penetration` tay–súng ≤ 1 mm; clip mẫu: trượt chân ≤ 0,3 cm/khung
  khi trụ, vòng lặp khép.

## Ghi `DUYET.md` (trong thư mục việc)
```
# DUYET <mã> — Claude, <ngày giờ>
**Quyết định: ĐẠT | GIAO SỬA LẠI (vòng n) | CLAUDE TỰ SỬA**
Đạt: … (số)
Không đạt: <bộ phận> — <lỗi> — <số đo / khung / ảnh> — <cách sửa> — <giao ai>
Credit Meshy đã dùng: …
```
## Luật vòng sửa
- Giao sửa lại cho tới khi đạt; mỗi vòng chỉ liệt kê lỗi còn lại, kèm số cũ → số mới.
- Cùng một lỗi 3 vòng không qua → đổi cách (route Meshy khác, prompt khác, sol thay terra, đường dự phòng file 03) hoặc hỏi
  giám đốc kèm ảnh + 2 lựa chọn.
- Đạt → trình giám đốc: 1 ảnh turnaround so với bản cũ + video ROM/clip + bảng số + credit đã tiêu. Không vào game trước khi duyệt.
