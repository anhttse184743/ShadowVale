# Cầm nắm và tương tác với vật thể

Nguồn (đã đọc lời thoại): MK Graphics "Holding Objects in Blender 4.2", "How to Pick up and Throw objects", "How to Make a Character Hold a Rifle with Both Hands"; Colby Weaver "How to Rig 2-Handed Weapons"; Kridaran Art "Comfortable two-handed weapon rig"; Haydn Cooper "How to Rig a Gun in Blender"; Level Pixel Level "Child Of Constraint Shot Example"; My CG Tutor, MBC (Maya, parent constraint); GarageFarm "prop interaction"; Doodley "Animating ARMS (FK vs IK)"; Sir Wade Neistadt "Animating HEAVY Weight"; AnimSchool "How to Animate Weight"; Animation Mentor "How to animate your character when he's holding a prop"; Blender Artists thread "pick up and set down with Child Of".

## 1. Chọn cách gắn vật
| Tình huống | Cách gắn | Vì sao |
|---|---|---|
| Vật cầm một tay suốt clip (kiếm, khiên, dao) | Ở **rest position**, đặt vật vào tay, **Parent to Bone** (Ctrl+P ▸ Bone) vào xương bàn tay (MK Graphics) | Đơn giản, vật theo tay chính xác |
| Vật dài cầm hai tay (súng, gậy, giáo) | **Tay chính lái vật, tay phụ bám vào vật** (xem mục 2) | Một điểm quyết định; tay phụ không bao giờ trượt khỏi vật |
| Vật dài cần chính xác ở đầu mút (mũi kiếm, nòng súng) | **Ràng buộc tay vào vật, animate vật** (Animation Mentor) | Xoay tay 5° có thể làm đầu kiếm lệch cả gang tay; animate vật thì đầu mút đúng ý |
| Cầm lên, đặt xuống, ném, trao tay | **Child Of có key influence** (mục 3) | Đổi "cha" của vật theo thời gian |
| Vật chỉ để trông như được cầm, không cần chính xác | Hai bản sao vật, bật/tắt hiển thị ở khung chạm (GarageFarm) | Mẹo nhanh, không hợp game |

## 2. Súng/vật hai tay (Colby Weaver, MK Graphics, Kridaran Art)
1. Đặt **origin của súng ở tay cầm** của tay chính (báng/cán), để súng xoay quanh tay cầm.
2. Tạo **Empty "GunCtrl"** ở tay cầm → parent Empty vào **xương IK tay phải** (Ctrl+P ▸ Bone); súng parent vào Empty (Keep Transform). Xoay súng 90° nếu cần cho khớp hướng bàn tay.
3. Tạo **Empty "LeftGrip"** ở ốp lót tay (nơi tay trái nắm), **parent vào súng**.
4. Xương **IK tay trái**: Copy Location + Copy Rotation → LeftGrip. Muốn buông tay trái: key influence về 0.
5. Uốn ngón cho từng tay theo file 16; chỉnh khuỷu bằng **pole target**, không bằng xoay cẳng tay.
6. Rig chuyên nghiệp hơn (Kridaran): xương "root" của vũ khí, "anchor" chỉ trượt dọc tay cầm (Limit Location chỉ trục Y), "slot" để gắn tay; chuyển tay bằng driver theo scale; khi đổi pivot thì đổi trong **đúng 1 khung**.
7. Bộ phận rời (băng đạn, cò, khoá nòng, chốt an toàn): mỗi bộ phận một vertex group và một xương cùng tên, Parent "With Empty Groups" (Haydn Cooper). Băng đạn dùng **Child Of** giữa thân súng và tay trái để rút ra/lắp vào.

## 3. Cầm lên – đặt xuống – ném bằng Child Of (Level Pixel Level, MK Graphics, Blender Artists)
1. Tìm khung **tay chạm vật** (frame chạm). Key loc/rot/scale của vật ở khung đó.
2. Thêm Child Of → Target = armature, Bone = xương tay (IK). Bấm **Set Inverse đúng một lần**; bấm lại nhiều lần là tạo pivot mới mỗi lần và làm hỏng (Level Pixel Level).
3. Key **Influence = 1** ở khung chạm, **= 0** ở khung trước đó.
4. **Đặt xuống/thả**: ở khung cuối còn cầm, dùng **Apply Visual Transform** (Pose/Object ▸ Apply ▸ Visual Transform) rồi key loc/rot/scale; khung kế tiếp key Influence = 0. Không làm bước này thì vật **nhảy về chỗ cũ**.
5. Chuyển influence trong **1 khung**, nội suy **Constant** cho key influence; Bezier làm vật trôi lửng giữa hai cha.
6. Ném: sau khung buông, animate vật tự do theo **parabol**, xoay theo đà.
7. Dùng nhiều Child Of (tay → bàn → tay kia): Child Of không trộn mà ghi đè; bật cái sau = 1 mà không cần hạ cái trước (Blender Artists).

## 4. IK, FK và "không gian" (space) của tay (Doodley, CGDive)
- **FK**: hợp chuyển động xoay, vung, cung tròn (vung tay khi đi, ném). **IK**: hợp vị trí, đường thẳng, **bám cố định** (đặt tay lên bàn, đẩy tường, tay trên súng, đấm thẳng).
- IK không phải lúc nào cũng "dính thế giới". Khi không chạm gì, cho IK **đi theo thân trên** (shoulder/chest space). Lỗi người mới: thân chuyển động mà bàn tay đứng im giữa không trung (Doodley).
- Khuỷu cũng có thể đổi space: tì khuỷu lên tường/bàn thì khoá khuỷu ở world space để không xuyên mặt.
- Chuỗi đập tay xuống bàn: nâng bằng FK, khuỷu dẫn; khuỷu chạm thì khoá world; cẳng tay hạ; nắm tay chuyển IK và dính. Thân phản ứng còn tay đứng yên (Richard Williams, qua Doodley).
- Đổi IK⇄FK giữa clip: **snap** (FK→IK / IK→FK) trước, key thuộc tính switch bằng nội suy **Constant**, chỉ hai key (CGDive).

## 5. Trọng lượng của vật (Sir Wade Neistadt, AnimSchool)
- Công thức: **độ nặng của vật × sức mạnh nhân vật**. Phải **cho thấy vật nặng trước** (khựng, gắng, chưa nhấc lên được) rồi mới cho thấy sức mạnh vượt qua.
- **Effort vs effect**: gắng nhiều mà vật nhích ít = nặng. Gắng ít mà vật bay = nhẹ. Không lặp lại cùng một mức cố gắng; thất bại thì đổi cách, tăng lực.
- Tư thế nâng vật nặng: **trọng tâm vật sát trọng tâm người**, chân đỡ ngay dưới; lưng thẳng, lực từ chân đẩy lên. Tay **duỗi thẳng** khi xách nặng trông nặng hơn tay gập (gập = chỉ cơ tay đỡ được → nhẹ).
- Vật nặng: chậm đổi hướng, tăng tốc nhanh khi rơi; khi hạ xuống có **đà kéo** làm người phải bước lùi giữ thăng bằng.
- Ném: kéo vật lùi lại khi lấy đà (drag) cho thấy khối lượng; lực truyền từ chân → hông → vai → tay; người khoẻ thì đoạn ném ngắn khung và spacing lớn.
- Bổ trợ nếu thiếu khung: âm thanh, rung camera, bụi (Sir Wade).

## 6. Danh sách kiểm tra khi tay chạm vật
- [ ] Origin/pivot của vật đặt đúng chỗ cầm.
- [ ] Một "chủ" duy nhất tại mỗi thời điểm (tay hoặc vật), không cả hai cùng animate tự do.
- [ ] Đổi chủ trong 1 khung, key Constant, đã Apply Visual Transform trước khi tắt.
- [ ] Bàn tay không trượt trên vật khi đang cầm (đo khoảng cách điểm cầm ↔ vật mỗi khung).
- [ ] Ngón không xuyên (`check_penetration.py`), khớp không vượt tầm (`check_joint_limits.py`).
- [ ] Khuỷu chỉnh bằng pole, cổ tay trong tầm gập 80 / duỗi 70 / nghiêng 20–30.
- [ ] Trọng lượng vật thể hiện ở tư thế và timing.

## Súng ngắn hai tay — Isosceles (học 29/11, NSSF "Handgun 101" Chris Cheng)
- Chân: hai mũi chân chạm một đường vuông góc hướng bắn, rộng hơn vai một chút; gối hơi chùng; mông đẩy ra sau, thân đổ nhẹ về trước từ hông (không ngả ra sau).
- Tay: duỗi ra phía trước, nhìn từ trên xuống hai tay + vai là tam giác cân (Weaver: chân phải lùi ~45°, người nghiêng).
- Cầm: tay phải nắm báng, ngón trỏ ngoài cò khi chưa bắn; gốc lòng bàn tay trái lấp khoảng trống bên trái báng, chạm khung súng; hai ngón cái chĩa về trước. Lực siết 70% tay trái / 30% tay phải; tay phải đẩy tới, tay trái kéo về (căng đẳng trường) — giật súng ra cả hai tay, không chỉ cổ tay.

## Súng ngắn khi di chuyển — Low ready / Compressed / Sul (học 29/11: Wilson Combat Master Class 20, Direct Action Group "Position Sul", JS Outdoors)
- Low ready: súng ~45° chúc xuống trước người, tay duỗi — đứng chờ.
- Compressed ready: thu súng sát ngực, nòng VẪN chĩa mục tiêu — sắp bắn.
- Sul (khi đang di chuyển A→B, không phải người canh): súng trước bụng trên (huyệt thượng vị), nòng chĩa XUỐNG đất trước chân, lệch khỏi thân 12–15° (không chĩa vào chân, không nghiêng sang bên); cẳng tay áp thân, khuỷu KHÔNG xòe "cánh gà", cổ tay hạ thấp thoải mái; tay trụ lòng bàn tay áp ngực, khóa nòng tựa lên MU bàn tay trụ, hai ngón cái chạm nhau; khớp ngón trỏ tay trụ chạm khớp ngón giữa tay bắn (điểm bản lề để giơ súng lên ngắm ngay). Mắt nhìn thẳng phía trước, KHÔNG cúi nhìn súng.
- Bài học: mocap "Pistol Run" của Mixamo cúi đầu nhìn súng — phải sửa cổ/đầu cho mắt ngang.

### Sul khi CHẠY: súng "ghim vào ngực" (học 29/11: Tactical Rifleman "Special Forces Gunfighting | Pistol Positions")
- Sul/high carry "pinned on my chest": súng và hai tay đi CÙNG thân trên — xoay theo vai từng bước (xoắn thân ngược hông), nghiêng theo độ đổ người, nhún theo ngực. Hai tay chạm nhau ("touch points"), từ đó "scissor" vào báng cầm khi giơ lên bắn.
- Lỗi đã gặp: đặt súng theo vị trí ngực nhưng CHỈ quay theo hướng ngang (yaw) → thân xoắn mà súng đứng im ⇒ tay trông như trôi, không dính người. Sửa: súng = khung ngực đầy đủ (vị trí + xoay) × độ lệch cố định, giảm rung bằng cách trộn ~25% về hướng chỉ-yaw, trễ 1–2 khung cho có quán tính (overlap). Quả cầu hướng khuỷu cũng theo khung ngực.

## Thay đạn súng ngắn (học 29/11: Tactical Rifleman "How to Perform Speed and Tactical Reloads")
- Speed reload (hết đạn, khóa nòng giật lùi): đưa súng về "vùng làm việc" — trước ngực, cao ngang ngực/cằm, vẫn nhìn qua súng thấy phía trước; KHÔNG để súng duỗi xa hay hạ thấp.
- Ngón cái tay bắn bấm nút nhả hộp đạn → hộp cũ RƠI tự do; CÙNG LÚC tay trụ (rảnh) đi xuống túi đạn lấy hộp mới.
- Cầm hộp mới kiểu "index grip": ngón trỏ duỗi dọc mặt trước hộp đạn để dẫn hướng vào lỗ hộp đạn; đẩy vào DỨT KHOÁT một lần (lòng bàn tay ép đáy hộp), không vỗ lại.
- Đóng khóa nòng: ngón cái bấm lẫy giữ khóa nòng, HOẶC tay trụ trùm qua đầu khóa nòng kéo về sau rồi thả ("slingshot/overhand"). K-54 (TT-33): nút nhả hộp đạn sau vòng cò bên trái (ngón cái phải bấm), lẫy giữ khóa nòng nhỏ → dùng kéo trùm.
- Tactical reload (còn đạn): lấy hộp mới trước, kẹp hộp cũ giữa các ngón rút ra, rồi lắp hộp mới; cất hộp cũ chỗ khác (không vào túi đạn chính).

## Súng ngắn MỘT TAY khi di chuyển (học 29/11, tối)
- Đi/chạy: tay vung NGƯỢC chân, ngực xoay ngược hông; cẳng tay trễ sau cánh tay trên, bàn tay trễ sau cẳng tay (Doodley "Walk Cycles").
- Tay cầm súng KHÔNG vung như tay trống khi chạy (mất kiểm soát nòng) — vung khoảng 35–45 %, nòng chúc xuống đất phía trước, ngón trỏ ngoài cò (Kinetic Clips "How To Run With A Pistol"). Tay trống vung đủ.
- Ngắm một tay: tay phụ không được lủng lẳng — nắm tay áp giữa ngực; súng vào đường giữa trước mắt; vai tay súng đưa ra trước ~20–25° (Tactical Hyve "One hand").
- Lỗi thật đã gặp: đặt hướng súng theo hướng NGỰC của mocap "Pistol Walk" (người xoay chéo 25–28°) → nòng chĩa lệch phải 27°, hai tay lệch giữa người 24–32 cm. Luôn đo hướng nòng so với HƯỚNG ĐI, không chỉ so với ngực.
- Lỗi thật đã gặp: xương xoắn cẳng tay (ForeArmTwist1/2) để 0° trong clip; NamMotionRefresh chiếm quyền (BeginAuthoredPose) nên game cũng không bù → phải bake sẵn 40/80 % vào clip.
- Gối gần duỗi thẳng: mặt phẳng gối của mocap không tin được (gối bẻ ngược/ra ngoài) → trộn về hướng hông/bàn chân theo độ gập; gối gập nhiều thì giữ nguyên mocap.
