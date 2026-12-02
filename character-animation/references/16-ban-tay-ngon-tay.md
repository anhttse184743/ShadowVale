# Bàn tay và ngón tay — tạo dáng, animate, khi nào cần và không cần

Nguồn chính (đã đọc lời thoại): Alessandro Camporota "3 tips to immediately improve hands animation"; Filip Animation "How to animate fingers in 3D"; AnimSchool blog "Posing Hands for Animation", "Hand Posing 101"; Animation Mentor "How to animate hand gestures"; CGDive "Easy Hand Rig"; MK Graphics "Hand & Finger Rig"; tầm khớp ở file 15.

## 1. Khi nào cần animate ngón tay, khi nào không
| Tình huống | Làm gì |
|---|---|
| Ngón không thấy rõ (xa camera, trong găng, khuất) | **Giữ một tư thế tĩnh đẹp** cho cả clip, không key thêm. Key thừa = rủi ro pop/xuyên. |
| Tay cầm vật suốt clip (súng, dao) | **Một tư thế cầm cố định** khớp với vật, chỉ đổi khi tay thật sự đổi cách cầm (bóp cò, đổi tay). |
| Tay thả lỏng khi đi/chạy | Tư thế thả lỏng + **overlap rất nhẹ** (trễ 1–2 khung so với cổ tay, biên độ 5–10°). |
| Cầm lên / thả ra / nắm đấm / chỉ tay / bóp cò | **Phải animate**: đây là hành động; có thứ tự đóng mở ngón (mục 4). |
| Cận cảnh, cắt cảnh, diễn xuất | Animate đầy đủ, thêm biến thể giữa các ngón. |
| Mixamo có sẵn ngón | Giữ ngón Mixamo nếu không chạm vật; khi chạm vật thì **thay bằng tư thế cầm** (mục 5), không "bẻ thêm" từng ngón trên nền Mixamo. |

Nguyên tắc: ít key ngón nhưng mỗi tư thế đều đúng giải phẫu, còn hơn nhiều key mà mỗi khung bẻ một kiểu.

## 2. Tư thế thả lỏng chuẩn (relaxed hand)
1. Bắt đầu: chọn **cùng lúc** các đốt cùng cấp, xoay cùng lượng (Filip). Không xoay từng đốt rời rạc từ đầu.
2. Khép khe hở giữa các ngón: ngón khép vào nhau tự nhiên hơn xoè (xoè = có lực/căng) (Camporota).
3. Cong tạo **chữ C** qua các khớp gốc: đường nối các đốt ngón là một cung, không thẳng hàng (Filip, AnimSchool).
4. Độ cong **tăng dần từ ngón trỏ đến ngón út** (ngón út cong nhất).
5. Không chia đều khoảng cách; nhóm các ngón (ví dụ giữa–áp út–út sát nhau, trỏ hơi tách) (AnimSchool).
6. Cổ tay không thẳng; hơi gập/xoắn để nối dòng chảy từ cẳng tay qua ngón (AnimSchool, Filip: "đỡ" cung của cẳng tay khi nhìn từ trên).
7. Ngón cái: xoay quanh trục riêng, nằm phía trước ngón trỏ, không nằm cùng mặt phẳng với các ngón.
8. Có thể cho một ngón lệch nhịp (ngón út hơi vểnh) để có tính cách, nhưng chỉ một (Filip, Animator Island).

## 3. Silhouette bàn tay
Xoay bàn tay để camera thấy cạnh/khoảng âm giữa các ngón thay vì một tấm "xẻng" phẳng (spatula hand) (Filip; Animation Mentor).

## 4. Thứ tự và timing khi đóng/mở bàn tay (Camporota, AnimSchool)
- **Nắm vào**: thêm 1 tư thế gần cuối; đốt gốc và giữa đóng phần lớn, **đốt đầu ngón gần như đứng yên** tới mấy khung cuối rồi "chốt"; khi bóp chặt khớp gốc hơi trồi ra trước. Ease in–out rồi kiểm Graph Editor.
- **Lệch nhau**: ngón út đóng trước, mở sau; lệch tối đa **1 khung** giữa các ngón; không lệch tất cả các ngón.
- Có thể thêm rung nhẹ khi gắng sức.
- Cổ tay/cánh tay luôn có chuyển động nhỏ đi kèm; ngón không bao giờ là thứ duy nhất chuyển động.
- **Chạm mặt phẳng** (đặt tay lên bàn, chống tay): ngón xoè ra trên mặt, đốt đầu gập ngược để thể hiện lực ép; ngón không thẳng cứng.

## 5. Tạo tư thế cầm vật (grip) không xuyên
Phân loại theo GRASP taxonomy (Feix và cộng sự, 2016, 33 kiểu): **power grip** (lòng bàn tay + ngón bao quanh vật: tay cầm súng, cán dao, chai), **precision grip** (kẹp giữa đầu ngón: cầm bút, viên đạn, chốt), **intermediate** (lẫn).

Quy trình dựng tư thế cầm:
1. Đặt **gốc (origin) của vật tại điểm cầm** (cán/báng), để vật xoay quanh chỗ tay cầm (MK Graphics; Colby Weaver).
2. Đặt **cổ tay** đúng vị trí và hướng trước (IK tay), lòng bàn tay áp vào vật. Đừng bù vị trí sai của cổ tay bằng cách bẻ ngón.
3. Ngón cái đặt trước (ở phía đối diện các ngón), rồi các ngón: chọn cả 3 đốt, "Individual Origins", R X X cuộn dần **cho tới khi gần chạm**, dừng cách bề mặt 1–2 mm. Ngón trỏ chỉnh riêng (cò súng) (MK Graphics, Colby Weaver).
4. Mỗi ngón bao vật theo đường cong của vật; đốt đầu song song bề mặt; không có đốt nào gập ngang.
5. Chạy `scripts/check_penetration.py` để đo xuyên; sửa ngón xuyên bằng **giảm gập ở đốt gốc**, không bằng gập ngược đốt đầu.
6. Lưu tư thế vào **Pose Library/Asset** ("Grip_AK_Right", "Grip_AK_Handguard_Left", "Relaxed"...) và **dùng lại** cho mọi clip (Filip: studio luôn có thư viện tư thế tay).

## 6. Rig ngón tay — cách các video làm
- **Điều khiển bằng scale** (Rigify/CGDive): một xương điều khiển mỗi ngón; xoay nó = xoay cả ngón (Copy Rotation, local, mix Add); **scale nhỏ lại = cuộn ngón** bằng Transformation constraint (map scale 0..1 → xoay 90..0°, Extrapolate nếu muốn duỗi ngược nhẹ).
- **Điều khiển bằng di chuyển** (MK Graphics): driver Location Y của xương điều khiển → xoay X của đốt 1; đốt 2–3 Copy Rotation chỉ trục X (local–local); Limit Location để giới hạn hành trình = giới hạn góc gập.
- **Xương bàn tay (palm/metacarpal)**: xương ngoài (út) dẫn, các xương trong Copy Rotation local với ảnh hưởng 0.5 → 0.25; biên độ rất nhỏ (~5°).
- Tránh dùng "thanh trượt chung" (attribute) điều khiển cả bàn tay song song với key trên từng ngón: hai nguồn chồng nhau gây rối (Filip).
- Mixamo thiếu xương ngón: do ngón trên mesh quá sát nhau khi auto-rig; tách nhẹ ngón trên mesh rồi đưa lại Mixamo (TrueYouProductions).
