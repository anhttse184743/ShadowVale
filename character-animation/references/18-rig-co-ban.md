# Rig cơ bản cho animator — tạo xương đúng để chuyển động đúng

Nguồn (đã đọc lời thoại): Pierrick Picaut "Perfect bone orientation and positioning in Blender"; Grant Abbitt "Understanding & Fixing BONE ROLL"; CGDive "RIGGING L3-4: Easy Hand Rig", "Rigify – Fingers bend the wrong way"; MK Graphics "Hand & Finger Rig"; "Everything about Limit rotation bone constraint"; CG Hitchhiker "Ultimate Rotation Control"; Haydn Cooper (rig súng).

## 1. Đặt xương
- Mesh và armature ở gốc toạ độ, scale đã apply.
- Đặt khớp ở **tâm xoay thật**: dùng vòng cạnh (edge loop) quanh khớp để đặt 3D cursor (Shift+S), không dùng hai đỉnh đối diện (mesh không tròn đều) (Picaut). Với nhân vật hữu cơ: snap theo thể tích (Volume snapping, bật "Snap Peel Object" khi có nhiều mesh chồng) (CGDive).
- Đầu gối, khuỷu tay, ngón tay: chuỗi phải **hơi cong về hướng gập** trong rest/edit pose; nhìn từ trên xuống thì thẳng tuyệt đối (CGDive).
- Đặt xong → skin → có thể dịch khớp chút ít sau khi xem biến dạng (Picaut).
- Kiểm skin rig mới: `scripts/check_clip_integrity.py --mesh` (≤ 4 xương/đỉnh cho Unity, tổng = 1, không đỉnh trống) + thử uốn ngẫu nhiên từng xương 30–60° rồi tìm vùng cạnh lưới giãn/co mạnh nhất (file 20 mục 5). Mảnh cứng rời (cúc, khoá, túi) gắn một xương.

## 2. Bone roll (xoay quanh trục dài) — quan trọng nhất cho chuyển động "đúng"
- Hai xương cùng hướng nhưng roll khác nhau thì xoay cùng một trục sẽ ra kết quả khác nhau. Roll sai khiến ngón cong vào trong hoặc nghiêng ngang, khuỷu trôi trái–phải (Grant Abbitt; Picaut).
- Bật Viewport Display ▸ Axes; chỉnh roll bằng Ctrl+R hoặc ô Roll; Shift+N để tính lại: Global ±X/±Z nếu xương thẳng hàng trục thế giới; **Active Bone** để copy roll; **3D Cursor** để trục Z chĩa vào con trỏ (đặt con trỏ ở mặt trước khuỷu hoặc gối).
- Quy ước: mọi ngón và ngón cái gập theo **cùng trục và cùng chiều** (CGDive xoay roll ngón cái 90°, nếu ngược thì thêm 180°). Với chuỗi IK: trục X của xương gốc chĩa về phía pole thì không phải chỉnh pole angle (Picaut).
- Khi di chuyển xương trong Edit Mode theo trục của chính xương: dùng Transform Orientation **Normal** (Local trong Edit Mode là trục của armature) (Picaut).

## 3. Xương deform và xương điều khiển
- Xương deform (kéo mesh) tách khỏi xương điều khiển (control, tắt Deform) và xương cơ chế (MCH) (MK Graphics; CG Hitchhiker). Gom vào Bone Collections: CTRL / DEF / MCH, ẩn DEF và MCH khi animate.
- **Root** ở đáy, mọi thứ là con của root: di chuyển, xoay, scale root thì cả rig đi theo. Lỗi hay gặp: xương IK target hoặc pole không thuộc cây root (CGDive).
- Copy Rotation / Copy Location giữa control và deform: dùng **Local Space ↔ Local Space**, Mix **Add** nếu vẫn muốn chỉnh tay (CGDive).

## 4. Giới hạn chuyển động bằng ràng buộc
- **Limit Rotation** (local space, Min/Max theo file 15, "Affect Transform"): góc trong Blender là −180…180, chọn đúng góc phần tư (video "Limit rotation").
- **Transform Locks**: khoá trục không dùng (đốt ngón chỉ mở trục gập).
- **IK limits** trên từng xương của chuỗi IK.
- Cơ chế xoay phức tạp (lắc theo góc, xoay quanh cạnh): chuỗi xương MCH + Copy Rotation + Limit Rotation (CG Hitchhiker).

## 5. Twist bones (chống xoắn kẹo)
Xoắn cẳng tay chia cho 1–2 xương twist (ảnh hưởng 0.5…0.25), không dồn hết vào cổ tay. Unity Humanoid không giữ twist riêng → chia bằng trọng số skin hoặc dùng muscle settings.

## 6. Mixamo và rig riêng
- Mixamo auto-rig thiếu xương ngón khi ngón trên mesh dính nhau: tách ngón trên mesh rồi upload lại, chọn bản 65 xương.
- Đưa Mixamo vào rig riêng: rest pose phải tương đồng (T/A-pose), map tên xương, so roll; mọi bù xoay do roll khác nhau phải tính **một lần** trên rest pose, không bù từng khung.

## Khuỷu/gối "ống cao su" (học 28/11 — CGDive L3-10, Danny Mac)
- Dấu hiệu: gập khuỷu thì mặt sau bo tròn không ra mỏm, mặt trong lõm/chồng thịt. Đo: vùng chuyển trọng lượng cánh tay trên → cẳng tay rộng 8–10 cm, ngay mỏm 50/50.
- Thứ tự sửa: (1) trọng lượng trước, (2) **corrective shape key** nặn ở tư thế gập cực (mỏm nhô, nếp gấp trong, hết chồng thịt), (3) driver: giá trị shape = đường cong theo góc gập của cẳng tay (khớp bản lề 1 trục, ổn định), phẳng lúc đầu rồi lên nhanh khi gập sâu; vai thì lái bằng xương twist không xoắn theo.
- Bẫy đã gặp (Nam áo bà ba): chỉ làm trọng lượng mặt sau gắt (~3 cm) khi khớp nằm sâu trong tay áo rộng (7,5 cm tới mặt sau) → vải bên cánh tay trên đâm qua vải cẳng tay = vệt tối/z-fight. Tay áo rộng ⇒ bắt buộc shape nặn tay, không chỉ trọng lượng.
- Unity: shape key → blend shape; một script LateUpdate đọc góc khuỷu đặt `SetBlendShapeWeight`. Ghi trọng lượng bằng `SetBoneWeights(bonesPerVertex, BoneWeight1[])` — API 4 ảnh hưởng `mesh.boneWeights` cắt bớt đỉnh có >4 xương.
