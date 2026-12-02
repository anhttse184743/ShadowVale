# Quy trình làm một clip (Reference → Blocking → Blocking+ → Spline → Polish)

Năm giai đoạn này giống nhau giữa các khoá học (Canimando gọi là "5 giai đoạn chuyên nghiệp"; Sir Wade Neistadt dạy pose-to-pose với "milestone technique"; "Alive" của Pierrick Picaut dùng blocking → breakdowns → blocking+ → splining → polishing). Mỗi giai đoạn có một câu hỏi cần trả lời trước khi sang giai đoạn sau.

## 0. Lên kế hoạch (Planning)
Trả lời "7 câu hỏi" (dạng của Canimando, rút gọn):
1. Nhân vật là ai, tính cách gì?
2. Muốn gì trong cảnh này?
3. Cái gì cản trở?
4. Cảm xúc lúc bắt đầu và lúc kết thúc?
5. Hành động chính là gì? Hành động phụ?
6. Có điểm riêng (peculiarity) nào? (tật, thói quen, vết thương)
7. Clip dùng ở đâu (cắt cảnh/gameplay, lặp hay không, nối với clip nào)?

Kết quả: một bảng kế hoạch.
| Khung | Tư thế / sự kiện | Cảm xúc/ý đồ | Ghi chú cơ học |
|---|---|---|---|

Kèm thumbnail (phác que, ảnh chụp tư thế bản thân, ảnh Mixamo) cho mỗi tư thế chính.

## 1. Reference
- Tự quay video mình diễn (cách được mọi khoá học khuyên), quay 3–5 lần, chọn lần tốt nhất, ghi khung quan trọng.
- Phân tích: khi nào trọng lượng chuyển, chân nào trụ, đầu nhìn đâu, tay làm gì.
- Không copy y nguyên: cường điệu và đơn giản hoá cho dễ đọc.
- **Câu hỏi qua cửa**: hiểu rõ hành động và đếm được timing chưa?

## 2. Blocking (stepped / Constant interpolation)
- Chỉ đặt **key poses** (storytelling poses) + một số breakdown quan trọng. Tất cả key đặt trên **mọi xương** (key toàn thân) để timing dễ dời.
- Nội suy Constant để thấy rõ tư thế và timing; không bị đường cong che lỗi.
- Duyệt: silhouette từ camera thật; timing đọc được ý đồ chưa?
- **Câu hỏi qua cửa**: chỉ xem các tư thế giật cục, người xem đã hiểu chuyện gì xảy ra chưa?

## 3. Blocking+ (vẫn stepped)
- Thêm breakdown và inbetween chính: ai dẫn trước, đường đi theo arc nào, overlap lớn (đầu trễ, tay trễ).
- Mật độ key: 2–4 khung ở đoạn nhanh, thưa hơn ở đoạn chậm. Nhiều key ở đây thì bước spline sẽ ít bất ngờ.
- Thêm mặt/biểu cảm, hướng nhìn.
- **Câu hỏi qua cửa**: bật Bezier lên mà chuyển động gần như đúng ý chưa?

## 4. Spline (Bezier)
- Đổi nội suy sang Bezier (Blender: chọn hết key, T ▸ Bezier; handle Auto Clamped).
- Dọn pop: Euler filter (Blender: Channel ▸ Discontinuity (Euler) Filter) nếu dùng Euler; quaternion thì kiểm tra dấu (q và −q).
- Kiểm tra arc bằng motion path; chỉnh spacing trong Graph Editor (ease, overshoot, hold).
- Xoá bớt key thừa ở đoạn trơn để curve sạch, nhưng giữ key mang ý đồ.
- **Câu hỏi qua cửa**: không còn pop, trôi (floaty), xuyên, trượt?

## 5. Polish
- Overlap/follow-through cho tóc, vải, đồ đeo, tay; settle sau dừng.
- Moving holds; thở; chớp mắt (tránh chớp vào lúc quan trọng).
- Ngón tay, bàn chân lăn đất, mắt (saccade: mắt đảo nhanh 2–3 khung, giữ).
- Secondary action nhỏ.
- Chạy checklist file 10 + so với reference lần cuối.

## Làm từ mocap/Mixamo (rất hay gặp trong dự án game)
Mocap cho chuyển động thật nhưng thường: chân trượt, khớp vặn, tư thế thiếu sức, tay không bám vật, thiếu ngón tay, timing "phẳng" không có điểm nhấn.
1. **Giữ nguyên clip gốc** (bản tham khảo), làm trên bản sao hoặc lớp riêng (NLA additive / action mới).
2. **Sửa lỗi kỹ thuật trước**: chân trượt (khoá chân bằng IK khi tiếp đất), xuyên đất, tay bám súng/vật, khớp vặn.
3. **Đẩy tư thế chính**: chọn 3–5 khung then chốt, cường điệu (hạ hông thấp hơn, xoay thân nhiều hơn), làm mượt vùng lân cận.
4. **Đổi timing để có điểm nhấn**: retime (Blender NLA strip scale, hoặc dời key) — nhanh hơn ở đoạn hành động, giữ lâu hơn ở khoảnh khắc cảm xúc.
5. **Giảm key** nếu cần chỉnh tay: bake mỗi 2–4 khung rồi chỉnh (mocap 1 key/khung rất khó sửa bằng tay).
6. **Polish** như bình thường.

## Nhận và áp dụng góp ý
- Ghi góp ý thành danh sách việc có số khung. Sửa các góp ý về **ý đồ/timing** trước, rồi tư thế, rồi chi tiết.
- Sau mỗi lượt, xuất contact sheet/video để so trước–sau.
