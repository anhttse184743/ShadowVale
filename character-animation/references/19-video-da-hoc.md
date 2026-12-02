# Các video đã học (đọc toàn bộ lời thoại/phụ đề) — ý chính

Ngày học: 2026-10-23. Phần quảng cáo/tài trợ trong video đã bỏ qua. Link để người dùng xem lại.

## Bàn tay, ngón tay
- **Alessandro Camporota — 3 tips to immediately improve hands animation** — https://www.youtube.com/watch?v=jknQultfZGg — khép khe ngón; nắm đấm: đốt đầu đứng yên tới cuối rồi chốt; lệch ngón ≤ 1 khung; tay ấn mặt phẳng: xoè ngón, đốt đầu gập ngược.
- **Filip Animation — How to animate fingers in 3D** — https://www.youtube.com/watch?v=o3CzJGYlKEQ — chuẩn bị tư thế nền; chọn tất cả cùng xoay; chỉ xoay đúng trục; không dùng thanh trượt chung; cung chữ C; silhouette; thư viện tư thế tay.
- **CGDive — RIGGING L3-4: Easy Hand Rig** — https://www.youtube.com/watch?v=_6eyk1vembQ — xương điều khiển ngón: xoay = xoay ngón, scale = cuộn (Transformation constraint); xương bàn tay tự động; root hierarchy.
- **MK Graphics — Blender 3.4 Hand & Finger Rig** — https://www.youtube.com/watch?v=wBfSA1mDATY — driver Location Y → xoay X; Copy Rotation local; Limit Location giới hạn.
- **TrueYouProductions — fix missing finger rig mixamo** — https://www.youtube.com/watch?v=hP-2TEQ-2-I — ngón dính nhau làm Mixamo mất xương ngón; tách ngón.

## Cầm nắm, vật thể, súng
- **MK Graphics — Holding Objects in Blender 4.2** — https://www.youtube.com/watch?v=lmKXGQpneSU — rest position, đặt vật, Parent to Bone.
- **MK Graphics — How to Pick up and Throw objects** — https://www.youtube.com/watch?v=UdQhwOaxnZA — Child Of, Set Inverse, bật/tắt theo khung, key vị trí sau khi thả.
- **Level Pixel Level — Child Of Constraint Shot Example** — https://www.youtube.com/watch?v=jXCq8CncEeA — key influence; Apply Visual Transform trước khi tắt; Set Inverse chỉ một lần.
- **My CG Tutor (Maya) — Character Picking Up an Object** — https://www.youtube.com/watch?v=F1vgl929muU — parent constraint, blend parent 0/1 đổi trong 1 khung.
- **MBC (Maya) — pick up objects (Parent/Constraint)** — https://www.youtube.com/watch?v=sRETjE5smyo — chọn đúng khung chạm/thả, key blend.
- **GarageFarm — prop interaction** — https://www.youtube.com/watch?v=Nrc6RR_zyWA — mẹo hai bản sao bật/tắt hiển thị.
- **MK Graphics — Hold a Rifle with Both Hands** — https://www.youtube.com/watch?v=y2iPJBHZkvM — origin ở tay cầm; Empty theo tay phải; tay trái Copy Loc/Rot về Empty gắn súng; pole cho khuỷu.
- **Colby Weaver — How to Rig 2-Handed Weapons** — https://www.youtube.com/watch?v=1ZHczXh6lfU — như trên, xoay súng khớp bàn tay, influence 0 để buông một tay.
- **Kridaran Art — Comfortable two-handed weapon rig** — https://www.youtube.com/watch?v=PnM_owhbhb0 — root/deformer/anchor/slot, trượt dọc cán, gắn/tháo tay mượt.
- **Haydn Cooper — How to Rig a Gun in Blender** — https://www.youtube.com/watch?v=lSGkAgDbim0 — vertex group + xương cho từng bộ phận súng, băng đạn Child Of.

## Rig, trục xương, giới hạn
- **Grant Abbitt — Understanding & Fixing BONE ROLL** — https://www.youtube.com/watch?v=lS-nAxG33vU — roll khiến ngón cong sai; đồng nhất trục gập.
- **Pierrick Picaut — Perfect bone orientation and positioning** — https://www.youtube.com/watch?v=ws8oWmBbo_s — đặt khớp theo edge loop; Shift+N ▸ 3D Cursor; trục X chĩa pole.
- **CGDive — Rigify fingers bend the wrong way** — https://www.youtube.com/watch?v=Lw32kq4Q7Ag — chuỗi phải hơi cong; thẳng khi nhìn từ trên; trục gập thủ công.
- **Everything about Limit rotation bone constraint** — https://www.youtube.com/watch?v=y6ECmeANUSw — local space; −180…180; góc phần tư.
- **CG Hitchhiker — Ultimate Rotation Control** — https://www.youtube.com/watch?v=R9wVa6yff_8 — MCH + Copy Rotation + Limit Rotation; DEF/MCH/CTRL collections.

## IK/FK, cánh tay
- **Doodley — Animating ARMS (FK vs IK)** — https://www.youtube.com/watch?v=JnkAlwMjalc — FK cho xoay/cung, IK cho vị trí/bám; IK theo thân trên; space switching; vai phản ứng trước; cẳng tay không xoắn.
- **CGDive — IK/FK switching in Animation** — https://www.youtube.com/watch?v=98E9H6fjaV8 — snap rồi key switch Constant; reference trong Video Sequencer; marker cho key pose.

## Trọng lượng, cơ học cơ thể
- **Sir Wade Neistadt — Animating HEAVY Weight** — https://www.youtube.com/watch?v=ZYKAMCZq2UI — cho thấy vật nặng trước rồi mới đến sức mạnh; drag khi ném; lực từ lõi ra.
- **AnimSchool — How to Animate Weight** — https://www.youtube.com/watch?v=0x9f21vFqcE — effort vs effect; trọng tâm vật sát người; tay thẳng = nặng; đà kéo phải bước giữ thăng bằng; spacing không đều.
- **Alessandro Camporota — effective weight shift** — https://www.youtube.com/watch?v=nOWjId6CgZM — chuyển trọng lượng: hông dịch & xoay, chân nhấc khi hết tải, gót chạm trước, cung lên–xuống, ease để tránh tuyến tính.

## Vẽ gesture (khoá Hampton – Proko)
- **The 16 Line Gesture Method** — https://www.youtube.com/watch?v=tSyGOZjTs5A — một nét = một bộ phận, khoảng hở = khớp; cung lệch đỉnh (bất đối xứng) tạo nhịp; thứ tự: đầu → 4 nét cột sống (cổ, ngực, nét kéo căng phía trước, thắt lưng) → hông bên chịu lực → chân trụ (2–3 nét) → chân phụ → tay (cẳng tay + bàn tay một nét); không nét dọc/ngang tuyệt đối; dây dọi từ hõm cổ tới mắt cá chân trụ = cân bằng; nét quấn (wrapping) cho phối cảnh.
- **Can't Draw Gestures? Try This** — https://www.youtube.com/watch?v=n8a_-Y2GrQo — cách 2: bộ phận → gesture của bộ phận (nghiêng, co–giãn) → phối cảnh; chồng lấp khối (overlap) để tạo chiều sâu; chân thẳng nhìn trước như chữ B, nghiêng như chữ S; tay duỗi = S, gập = tam giác.
- **Combining Gesture and Anatomy** — https://www.youtube.com/watch?v=bzOUe6LbUUs — mặt sau vẽ như mặt trước + xương bả vai; tỉ lệ 8 đầu: đầu→hông = nửa người; thu ngắn nét khi phối cảnh; nét đậm đánh dấu nơi phát triển giải phẫu; dời dây dọi để tạo cảm giác sắp ngã.
- **CGDive — Rigging L3-10: Improve Deformations with Shapekeys** — https://www.youtube.com/watch?v=7fHpWhM4rtc — corrective shape khuỷu/gối/vai, driver theo xoay cục bộ trục X của cẳng tay, chỉnh đường cong driver; vai lái bằng twist bone.
- **Danny Mac 3D — Corrective Shape Keys (Blender 2.8)** — https://www.youtube.com/watch?v=1WmFaBlDBHs — khuỷu quá mềm, không có nếp trong; shape + driver local space, chỉnh keyframe driver.
- **NSSF – How to Stand When Firing a Pistol (Chris Cheng)** — https://www.youtube.com/watch?v=T4lxDIisTgo — Isosceles vs Weaver: chân, gối, hông, tam giác tay.
- **NSSF – How To Properly Grip A Semi-Auto Pistol (Chris Cheng)** — https://www.youtube.com/watch?v=ylh4DyMADRU — tay trái lấp khoảng trống báng, ngón cái chĩa trước, 70/30, đẩy-kéo.
- **Wilson Combat – Which Ready Position is Right? (Master Class 20, Ken Hackathorn)** — https://www.youtube.com/watch?v=Y7wCUjGirzA — low gun 45°, high gun, Sul (nguồn gốc, dùng khi đi qua đám đông/đội hình).
- **Direct Action Group – Position Sul** — https://www.youtube.com/watch?v=Cq-amA56Ge4 — chi tiết Sul: lệch 12–15°, cẳng tay áp người, khóa nòng trên mu tay trụ, khớp ngón chạm nhau; dùng khi di chuyển.
- **JS Outdoors – Low Ready, Compressed Ready and Sul** — https://www.youtube.com/watch?v=KP23wxGrkkY — so ba thế sẵn sàng.
- **Tactical Rifleman – How to Perform Speed and Tactical Reloads** — https://www.youtube.com/watch?v=H2CjwfwAYmY — vùng làm việc trước ngực, bấm nhả hộp + tay trụ lấy hộp cùng lúc, index grip, đẩy dứt khoát, bấm lẫy hoặc kéo khóa nòng; tactical reload.
- **Tactical Rifleman – Special Forces Gunfighting | Pistol Positions** — https://www.youtube.com/watch?v=lEYXUU6HQkk — Sul "ghim vào ngực", high carry ngang mặt, temple index; điểm chạm hai tay và "scissor" vào báng.
- **Kinetic Clips – How To Run With A Pistol** — https://www.youtube.com/watch?v=1Czc7Oxbfcw — chạy cầm súng: không vung tay súng, một tay được, nòng không chĩa vào người.
- **Tactical Hyve – How To Shoot A Pistol With One Hand** — https://www.youtube.com/watch?v=uflDoW9aujg — tay phụ áp giữa ngực.
- **Doodley – 3D Tutorial: Walk Cycles** — https://www.youtube.com/watch?v=wgzQ2OmE2Ow — cẳng tay, bàn tay trễ (drag); thân trên ngược chân.
