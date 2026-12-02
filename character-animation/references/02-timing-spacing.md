# Timing, spacing và đọc đồ thị (Graph Editor)

## Khái niệm
- **Timing** = khi nào và bao lâu (số khung giữa các tư thế).
- **Spacing** = vật di chuyển bao xa giữa hai khung liên tiếp. Khoảng cách nhỏ = chậm, lớn = nhanh.
- **Key / Extreme**: tư thế chính, điểm cực trị. **Breakdown**: tư thế giữa quyết định *cách* đi từ key này sang key kia (đường đi, ai dẫn trước). **Inbetween**: khung lấp giữa.
- **Favoring**: đặt breakdown lệch về một phía (ví dụ 1/3 thay vì 1/2) để tạo ease mà không cần nhiều key. Richard Williams dùng "timing chart" (biểu đồ khoảng cách) vẽ trên key để ghi ý đồ spacing.
- **Holds**: giữ tư thế. **Moving hold**: giữ nhưng vẫn trôi nhẹ (1–3% biên độ) để không "chết".

## Đổi giây ⇄ khung
khung = giây × fps. Dự án dùng 30 fps (Mixamo xuất 30 fps): 0,1 s = 3 khung; 0,5 s = 15 khung; 1 s = 30 khung.
Tài liệu cổ điển dùng 24 fps: nhân 1,25 để đổi sang 30 fps (ví dụ "đi trên 12s" ở 24 fps ≈ 15 khung/bước ở 30 fps).

## Bảng điểm xuất phát (30 fps) — luôn kiểm lại bằng reference
| Hành động | Khung (30 fps) | Ghi chú |
|---|---|---|
| Chớp mắt | 5–8 | đóng nhanh (2), giữ 1, mở chậm hơn (3–4) |
| Quay đầu nhìn | 8–15 | mắt đi trước đầu 1–3 khung; đầu thường nhấp nhẹ xuống ở giữa (arc) |
| Bước đi bình thường | 14–16 / bước (cycle 28–32) | "đi trên 12s" của Richard Williams ở 24 fps |
| Đi chậm / mệt / khập khiễng | 18–24 / bước | chân đau: thời gian đứng trên chân đau ngắn hơn |
| Chạy | 8–11 / bước | có pha bay (cả hai chân rời đất) |
| Chạy nước rút | 6–8 / bước | |
| Ngồi xuống / quỳ xuống | 25–45 | có anticipation nhỏ, settle 4–8 khung |
| Đứng dậy từ quỳ | 25–45 | đẩy người về trước (trọng tâm lên trên chân trước) trước khi lên |
| Ném đồ vật nhẹ | 15–25 tổng | anticipation 6–10, ném 2–4, follow-through 8–12 |
| Đòn đánh người chơi (game) | anticipation 1–4, va chạm 1–2, recovery 8–20 | xem file 06 |
| Đòn đánh kẻ địch (game) | anticipation 10–30 | để người chơi đọc được |
| Trúng đạn nhẹ (hit react) | 10–20 | va chạm gần như tức thì (0–1 khung), hồi phục chậm |
| Hit stop (game) | 2–6 | thường 50–150 ms; tuỳ sức nặng đòn |

Đây là con số khởi đầu tổng hợp từ thực hành phổ biến, không phải luật. Nặng, mệt, già, bị thương → chậm hơn. Nhẹ, tức giận, hoảng → nhanh hơn.

## Đọc F-curve (Graph Editor)
- Trục ngang = thời gian, trục dọc = giá trị (vị trí/góc).
- **Độ dốc = tốc độ.** Phẳng = đứng yên. Dốc đứng = nhanh.
- **Độ cong = gia tốc.** Cong lên dần = tăng tốc (ease in), dần phẳng = giảm tốc (ease out).
- **Đường thẳng nghiêng** = tốc độ đều (máy móc, hợp vật trôi đều, băng chuyền).
- **Vượt rồi về (overshoot & settle)**: curve vượt giá trị cuối một chút rồi dao động nhỏ quay lại → cảm giác có quán tính.
- **Răng cưa nhỏ / gai (spike)** giữa hai key = "pop", thường do Euler xoay qua ±180° hoặc tay cầm Bezier vượt.

## Kỹ thuật chỉnh nhanh trong đồ thị
- **Overlap**: chọn curve của bộ phận con (đầu, tay, ngón), dịch toàn bộ key sang phải 1–3 khung.
- **Cường điệu**: scale curve theo trục dọc quanh giá trị trung bình (Blender: S + Y với pivot là 2D cursor hoặc "Individual Centers").
- **Ease gắt vào va chạm**: tay cầm key va chạm để kiểu Vector/Free, phía trước dốc đứng.
- **Hold có sống**: thay hai key giống nhau bằng hai key lệch nhỏ (moving hold), ease out–in nhẹ.
- **Bỏ overshoot không mong muốn ở hold**: Blender handle "Auto Clamped" (mặc định) đã chặn vượt ở cực trị; nếu dùng "Auto"/"Aligned" sẽ vượt.
- **Cycle**: key đầu và cuối giống hệt nhau + độ dốc tay cầm khớp. Blender: modifier Cycles trên F-curve, xương gốc dùng "Repeat with Offset" nếu nhân vật tiến về trước.

## Nhịp (rhythm) và tương phản
- Tránh khoảng cách đều đặn giữa các key (8–8–8–8): người xem thấy nhịp máy. Xen nhanh–chậm (6–12–4–10).
- Tương phản: một khoảnh khắc tĩnh làm cho khoảnh khắc nhanh mạnh hơn và ngược lại.

## Lên nhịp bằng âm thanh/hành động game
Nếu clip phải khớp tiếng súng, tiếng bước, sự kiện gameplay, đặt khung sự kiện trước (ví dụ khung 12 = lúc nổ súng), rồi xếp anticipation và follow-through quanh nó.
