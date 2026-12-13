# Thuyền "chạy trước" khi chuyển Map 1 → Map 2 — 13/12/2026

## Triệu chứng được báo
Trong cảnh chèo vào bến Map 2 ("Hùng: Bến làng ở phía trước rồi."), ba người ngồi trên mặt nước, còn một chiếc thuyền nằm dưới cầu "Southern orchard footbridge", phía trước khoảng 6–10 m.

## Kiểm tra trên code nhánh Khoa (afe334e7 + 0d21a34b)
Ghi mỗi 0,5 s: vị trí gốc thuyền, tâm vùng vẽ (bounds) của thân thuyền, vị trí 3 người, các thuyền khác trong cảnh, kèm ảnh.

| Luồng | Cách chụp | Kết quả |
|---|---|---|
| Chơi liền mạch từ cuối Map 1 | Camera render (batch) | Thân thuyền trùng gốc thuyền, lệch 0,00 m |
| Chơi liền mạch từ cuối Map 1 | Game View 1920×1080 | Thuyền chở đủ 3 người, cập bậc thang, dưới cầu không có thuyền |
| Tải checkpoint đã xong Map 1 | Số liệu | Lệch 0,00 m suốt 48 s |
| Vào từ 01_MainMenu, Map 1 nạp lúc chạy | Game View 1920×1080 | Lệch 0 m, thuyền hiện đúng |

"Canal boat" phía nam đã bị ẩn, bản lưới gốc của Map 1 vẫn tắt.

## Kết luận
Chưa tái hiện được lỗi trên code hiện tại, nên không sửa code. Ảnh lỗi nhiều khả năng được chụp trên bản trước khi nhánh nhận các commit từ dev ngày 12/12 (lần chạy Unity cuối có log là 09:25 ngày 12/12, trước 85896ac1). Chưa thử luồng qua màn hướng dẫn tân thủ (Map00) rồi chơi hết Map 1 bằng tay.

## Video
- `Map1_sang_Map2_GameView.mp4`: chơi liền mạch, Game View, phát nhanh x2.
- `Map1_sang_Map2_TuMenu.mp4`: vào từ menu, Game View, phát nhanh x2.
