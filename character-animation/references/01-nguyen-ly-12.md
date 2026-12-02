# 12 nguyên lý hoạt hình — áp dụng cho 3D và game

Nguồn gốc: Frank Thomas & Ollie Johnston, *The Illusion of Life* (1981). Có loạt video minh hoạ từng nguyên lý: "12 Principles of Animation" của Alan Becker trên YouTube. Bên dưới, mỗi nguyên lý có 3 phần: **là gì**, **thấy nó ở đâu trong 3D/đồ thị**, **lỗi hay gặp**.

## 1. Co giãn (Squash & Stretch)
- Vật thể giữ thể tích nhưng đổi hình khi chịu lực: dẹt khi va chạm, dài ra khi tăng tốc.
- Nhân vật thực tế (lính, người): không bóp méo xương. Thay bằng **nén và duỗi của cả cơ thể**: gối khuỵu, lưng cong lúc tiếp đất (squash), duỗi thẳng người lúc bật nhảy (stretch). Mặt: má, mắt khi cười hoặc nheo.
- Lỗi: thể tích thay đổi (nhỏ đi hoặc to ra); hoặc nhân vật thực tế mà chân/tay "cứng như que" khi tiếp đất.

## 2. Chuẩn bị (Anticipation)
- Chuyển động ngược hướng nhỏ trước hành động chính: ngồi thấp trước khi nhảy, vung tay ra sau trước khi ném.
- Độ dài anticipation báo trước độ lớn của hành động. Nặng → chuẩn bị lâu hơn.
- Game: người chơi cần phản hồi nhanh, nên anticipation của người chơi rất ngắn (vài khung) hoặc "giấu" vào khung đầu. Kẻ địch thì cần anticipation dài và rõ để người chơi đọc được (xem file 06).
- Lỗi: hành động bắt đầu "từ con số 0" → cảm giác giật, không có lực.

## 3. Dàn dựng (Staging)
- Trình bày ý đồ rõ nhất: góc máy, tư thế, ánh sáng hướng mắt người xem về một điểm.
- 3D: kiểm tra từ góc camera thực tế (camera gameplay ngang vai, góc trên cao...). Tư thế đẹp ở góc chính diện có thể vô nghĩa ở góc camera game.
- Lỗi: hai việc quan trọng xảy ra cùng lúc ở hai nơi; hành động bị che bởi thân người hoặc vật thể.

## 4. Vẽ thẳng vs tư thế-tới-tư thế (Straight Ahead vs Pose to Pose)
- Pose to pose: đặt tư thế chính trước, điền giữa sau → kiểm soát timing tốt, hợp với 3D.
- Straight ahead: làm từng khung nối tiếp → tự nhiên, bất ngờ, hợp cho lửa, nước, tóc, hoặc lớp overlap.
- 3D thường kết hợp: pose to pose cho thân chính, "layered/straight ahead" cho đuôi, tóc, dây đeo (cách layered của Pierrick Picaut: làm từng bộ phận một, từ hông ra ngoài).

## 5. Theo đà và chồng lấp (Follow Through & Overlapping Action)
- Bộ phận lỏng (tóc, áo, đuôi, ba lô, bao súng, tay buông thõng) tiếp tục chuyển động sau khi thân dừng, rồi lắc nhẹ và lắng lại (settle).
- Các bộ phận không dừng cùng lúc: hông dừng trước, ngực, rồi đầu, rồi tay.
- Đồ thị: curve của bộ phận con **trễ hơn** (dịch phải) 1–4 khung so với cha, đỉnh thường **vượt** (overshoot) một chút rồi về.
- Lỗi: mọi xương cùng đạt cực trị ở cùng một khung → "robot".

## 6. Tăng tốc/giảm tốc (Slow In & Slow Out / Ease)
- Gần tư thế chính, các khung dày hơn (chậm), ở giữa thưa ra (nhanh).
- Đồ thị: curve phẳng ở hai đầu, dốc ở giữa. Graph Editor: tay cầm (handle) Bezier nằm ngang ở key = ease.
- Lưu ý: không phải mọi thứ đều ease cả hai đầu. Cú đấm: ease-in (tăng tốc) mạnh, gần như không ease-out vào điểm va chạm — rồi dừng gắt. Vật rơi: tăng tốc đến khi chạm đất, dừng đột ngột.
- Lỗi: ease đều mọi nơi (mặc định Auto Clamped) → mềm nhũn, "lơ lửng".

## 7. Đường cong (Arcs)
- Khớp xoay tạo ra cung tròn: cổ tay, mũi chân, đầu đi theo cung.
- Kiểm tra: bật Motion Path cho xương (Blender: Pose ▸ Motion Paths). Cung mượt, các chấm (spacing) đều đặn theo ý đồ.
- Lỗi: đường đi thẳng tuyến tính giữa hai key (nội suy tuyến tính trong không gian thế giới), hoặc zigzag do IK/FK xung đột.

## 8. Hành động phụ (Secondary Action)
- Hành động nhỏ hỗ trợ hành động chính: vừa đi vừa chỉnh mũ, thở dốc sau khi chạy, ngón tay gõ.
- Không được lấn át hành động chính. Thường thêm ở bước polish.

## 9. Thời gian (Timing)
- Số khung cho một hành động → trọng lượng, cảm xúc, tính cách. Ít khung = nhanh, nhẹ, gắt. Nhiều khung = chậm, nặng, mệt hoặc cẩn trọng.
- Xem chi tiết và bảng khung tham khảo ở file 02.

## 10. Cường điệu (Exaggeration)
- Đẩy tư thế/ý đồ xa hơn thực tế để đọc rõ hơn — kể cả với phong cách thực tế (đẩy 10–20% so với mocap thường làm clip "sống" hơn).
- Đẩy cái quan trọng, giữ phần còn lại vừa phải. Cường điệu mọi thứ = hỗn loạn.

## 11. Hình khối vững (Solid Drawing)
- 3D: tư thế có trọng lượng, cân bằng, không xuyên mesh, khớp không gập sai giải phẫu, không bị đối xứng, đúng phối cảnh từ camera.
- Kiểm tra giới hạn khớp: gối không gập ngược, khuỷu không xoay vặn quá ~90° quanh trục cẳng tay, cổ tay không gập quá 70–80°.

## 12. Sức hút (Appeal)
- Nhân vật dễ đọc, thú vị để nhìn: silhouette rõ, đường nét có chủ đích (thẳng đối với cong), tỉ lệ có nhịp điệu (to–vừa–nhỏ), tính cách thể hiện qua tư thế.
- Không có nghĩa là "dễ thương". Phản diện cũng cần appeal.

## Cách dùng nhanh khi duyệt clip
Đi lần lượt 12 mục, mỗi mục hỏi: "Ở đâu trong clip nguyên lý này bị vi phạm?" Ghi khung + bộ phận. Ưu tiên sửa theo thứ tự: Timing/Staging → Tư thế (Solid, Exaggeration) → Arc/Ease → Overlap/Secondary → Appeal.
