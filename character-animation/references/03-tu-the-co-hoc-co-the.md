# Tư thế (posing) và cơ học cơ thể (body mechanics)

Các khoá học body mechanics (Canimando/Udemy, "Alive" của Pierrick Picaut, CG Cookie Body Mechanics, Blender Studio Animation Fundamentals) đều đi cùng một trình tự: tư thế → trọng lượng & cân bằng → từng bộ phận cơ thể → đi/chạy → hành động phức tạp. File này tóm tắt các điểm cốt lõi.

## A. Tư thế mạnh (strong pose)
1. **Đường hành động (line of action)**: một đường cong C hoặc S chạy từ đầu xuống chân chịu lực. Tư thế yếu = cột sống thẳng đứng, không có hướng.
2. **Silhouette**: tô đen vẫn đọc được hành động. Tách tay ra khỏi thân, tránh tay chồng lên ngực ở góc camera chính.
3. **Cân bằng**: khi đứng yên, trọng tâm (gần rốn/hông) nằm trên vùng chân đế (đa giác nối hai bàn chân). Nghiêng ra ngoài vùng đó = đang ngã hoặc đang đi.
4. **Contrapposto**: dồn trọng lượng lên một chân → hông nghiêng lên phía chân chịu lực, vai nghiêng ngược lại. Tự nhiên hơn đứng thẳng đều hai chân.
5. **Tránh đối xứng (twinning)**: hai tay, hai chân không làm cùng một góc. Xoay nhẹ hông/vai, lệch độ cao bàn tay.
6. **Nguồn lực (origin of force)**: lực xuất phát từ chân và hông, truyền qua thân lên tay. Đẩy vật nặng: chân sau duỗi, thân nghiêng về trước, lưng thẳng thành một đường lực.
7. **Trọng lượng & gắng sức**: vật nặng → nhân vật hạ thấp trọng tâm, gối khuỵu, thời gian dài hơn, anticipation rõ (nhấc thử), overlap ở thân khi đặt xuống.
8. **Golden poses**: mỗi clip có 1–3 tư thế "đinh" mà người xem nhớ. Đầu tư nhiều nhất vào chúng.

## B. Từng bộ phận (thứ tự làm: hông → chân → thân → đầu → tay → ngón)
- **Hông (hips/root)**: điều khiển trọng tâm. Đường đi của hông theo arc; lên xuống theo bước chân. Làm hông trước, mọi thứ khác bám vào.
- **Bàn chân**: khi chạm đất phải *đứng yên tuyệt đối* (không trượt). Lăn gót → lòng bàn → mũi (heel–ball–toe). Dùng IK cho chân khi tiếp đất.
- **Gối**: hướng gối đi theo hướng mũi chân. Tránh gối "giật" khi chân gần duỗi thẳng (IK snap) — lùi hông xuống một chút hoặc giảm độ duỗi.
- **Thân (spine/chest)**: xoay ngược chiều hông (counter-rotation) khi đi. Ngực trễ hơn hông 1–2 khung.
- **Vai**: nhún, đẩy theo tay. Khi tay giơ cao, xương đòn (clavicle) phải nâng theo, nếu không vai bị "gãy".
- **Đầu/cổ**: giữ đầu ổn định (mắt nhìn ngang) trong khi thân lắc. Đầu trễ thân 1–3 khung. Mắt dẫn trước đầu.
- **Tay**: cổ tay trễ khuỷu, khuỷu trễ vai (overlap dạng roi — successive breaking of joints). Dùng IK khi tay chạm vật cố định (bàn, súng), FK khi tay vung tự do.
- **Ngón tay**: không để thẳng cứng. Tư thế nghỉ: các ngón cong dần từ ngón trỏ đến ngón út. Ngón cái xoay theo trục riêng.

## C. Đi (walk cycle)
Bốn tư thế chính cho mỗi bước (theo Richard Williams):
1. **Contact (tiếp đất)**: hai chân dang rộng nhất, gót chân trước vừa chạm đất, tay ngược chân.
2. **Down (thấp nhất)**: ngay sau contact, chân trước khuỵu gối nhận trọng lượng, hông thấp nhất.
3. **Passing (qua nhau)**: chân sau nhấc lên đi ngang qua chân trụ, hông cao lên.
4. **Up (cao nhất)**: chân trụ đẩy mũi, hông cao nhất, chuẩn bị rơi vào contact kế tiếp.

Quy trình (theo Canimando): contact → passing → down/up → hoàn thiện blocking → spline/dọn pop → Euler filter → polish → biến đổi tính cách bằng graph editor.
- Hông: lên xuống 2 lần mỗi chu kỳ; nghiêng trái phải; xoay theo chân đang bước.
- Vai xoay ngược hông. Tay đung đưa theo arc, đỉnh trễ hơn chân 1–2 khung.
- Tính cách đổi qua: độ nảy hông, độ dài bước, độ cúi/ưỡn người, tốc độ, biên độ tay.
- In-place: hông giữ tại chỗ, chân trụ trượt về sau với **vận tốc đều** = tốc độ di chuyển của nhân vật trong game.

## D. Chạy (run)
- Khác đi: có **pha bay** (cả hai chân rời đất), thân nghiêng về trước nhiều hơn, tay gập khuỷu ~90°.
- Tư thế: contact → down (nén sâu) → push off → flight (cao nhất) → contact.
- Down nằm thấp hơn và flight cao hơn so với đi. Đầu ổn định hơn mức nghĩ.

## E. Nhảy (jump)
Anticipation (ngồi thấp, tay ra sau) → push off (duỗi hết, tay vung lên) → bay (hông đi theo parabol; tốc độ chậm ở đỉnh) → đón đất (chân duỗi chờ) → nén (squash, gối khuỵu sâu theo độ cao rơi) → hồi lại. Đường đi của hông trong lúc bay **phải là parabol**: trên đồ thị Z là một đường cong đều, không có ease ở key cất cánh/tiếp đất.

## F. Quỳ xuống / đứng dậy / ngồi
- Quỳ xuống: dồn trọng lượng sang chân trụ, bước chân kia ra sau, hạ hông có kiểm soát (ease out cuối), gối chạm đất nhẹ (gối "nện" mạnh = sai trừ khi bị đẩy ngã), settle 4–8 khung, tay có thể chống lên đùi.
- Đứng dậy: **dời trọng tâm về trước cho tới khi nằm trên bàn chân trước**, rồi mới đẩy lên. Tay đẩy lên đùi nếu mệt/bị thương. Đứng dậy mà trọng tâm còn sau gót = nhìn như bị kéo bằng dây.
- Ngồi: hông đi xuống-ra-sau theo arc, nhìn/chạm ghế trước khi ngồi nếu ghế không quen.

## G. Bị trúng đạn, bị đẩy, ngã (hit reaction & falls)
- Va chạm: bộ phận trúng đạn bị đẩy **trước** (0–1 khung), phần còn lại theo sau (overlap mạnh). Hướng đẩy = hướng viên đạn.
- Lực lớn → nhân vật mất cân bằng, phải bước chân cứu (catch step) hoặc ngã.
- Ngã: trọng tâm rời vùng chân đế → rơi tăng tốc → chạm đất: phần chạm trước dừng ngay, phần khác tiếp tục, nảy nhẹ, settle. Đầu không nảy như bóng cao su.
- Bị thương kéo dài (khập khiễng): thời gian đứng trên chân đau ngắn, hông nhấc phía chân đau, thân nghiêng tránh đau, tay có thể ôm vết thương.

## H. Vật dụng (súng, ba lô, dao)
- Vật cầm tay có trọng lượng: tay và vai phải "gánh" nó (nghiêng thân, khuỷu chịu lực).
- Súng dài: báng tì vai, má tì báng khi ngắm, tay trước đỡ ốp lót tay; khuỷu tay sau không chĩa thẳng lên trời trừ phong cách cố ý.
- Đổi tay/chuyển vật: dùng parent constraint chuyển chủ sở hữu tại một khung, không để vật "trôi" giữa hai tay.
- Vật đeo (ba lô, bao đạn): overlap và settle sau mỗi bước/nhảy; không xuyên thân.
