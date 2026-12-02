# Duyệt và chấm điểm animation

## A. Đo được bằng script (Blender) — làm trước
Ngưỡng là điểm xuất phát; ghi rõ fps và đơn vị trong báo cáo.
| Kiểm tra | Cách đo | Ngưỡng gợi ý |
|---|---|---|
| Trượt chân | khi chân "chạm đất" (độ cao gót/mũi < mặt đất + 2 cm), vận tốc ngang thế giới của xương chân | < 0,3 cm/khung (in-place: so với tốc độ lùi đều mong muốn) |
| Xuyên đất | độ cao thấp nhất của mũi/gót/gối | ≥ mặt đất − 0,5 cm |
| Pop khớp | gia tốc góc (sai phân bậc 2 của góc xoay) mỗi xương | gai > 3× trung vị lân cận = nghi pop |
| Lật khuỷu/gối | dấu của tích có hướng (cross) mặt phẳng chi giữa các khung | không đổi dấu đột ngột |
| Giới hạn khớp | góc gập cổ tay, xoay cẳng tay, gối | cổ tay < ~70–80°, gối không gập ngược |
| Vòng lặp | chênh lệch pose & vận tốc giữa khung đầu và cuối | xoay < 0,5°, vị trí < 2 mm |
| Arc | motion path cổ tay/đầu/mũi chân: đổi hướng gắt | không có góc gãy không chủ đích |
| Cân bằng | chiếu trọng tâm (gần Hips/Spine) xuống sàn khi đứng yên | nằm trong vùng giữa hai bàn chân |
| Xuyên đồ/đạo cụ | khoảng cách tối thiểu tay–thân, báng súng–mặt, ba lô–tay | > 0 (không âm) |
| Tốc độ in-place | độ dài bước × 2 ÷ thời gian chu kỳ | = tốc độ di chuyển trong code |
| Đối xứng (twinning) | so góc xoay tương ứng trái/phải theo thời gian | không trùng khớp hoàn toàn |
| Cày đất (mũi/gót) | bàn chân đang di chuyển mà đáy giày chìm dưới mức đứng của clip | không chìm quá 1 cm |
| Kéo lê | pha nhấc chân đi ngang > 10 cm mà điểm cao nhất của đế quá thấp | ≥ 3% chiều cao người |
| Khựng ở chỗ nối | gia tốc góc ở chỗ nối so với gia tốc lớn nhất bên trong clip | ≤ 1,6× (và bỏ qua dưới 1°/khung²) |

### Script nào đo mục nào (thư mục `scripts/`, chạy trên BẢN SAO bằng `blender -b`)
| Script | Đo |
|---|---|
| `check_clip_integrity.py` | **chạy đầu tiên**: key NaN/vô cực, key scale ≠ 1, xương giãn/co sau ràng buộc, quaternion lật dấu, Euler nhảy > 180°, khoảng khung so với gốc (`--source-action`), skin > 4 xương / tổng ≠ 1 / đỉnh không trọng lượng (`--mesh`). Cách đọc: file 20 |
| `check_joint_limits.py` | giới hạn khớp, khớp bản lề gập ngang/gập ngược, xoắn, pop từng xương; `--source` so với bản gốc |
| `check_penetration.py` | tay/ngón xuyên vật cầm (súng, băng đạn…) |
| `check_loop.py` | vòng lặp: lệch tư thế khung cuối–đầu (xoay cục bộ từng xương °, vị trí xương chính mm), khựng tốc độ ở chỗ nối |
| `check_foot_slide.py` | trượt chân khi trụ, mũi/gót cày đất, xuyên đất toàn thân (cả gối khi quỳ), kéo lê, tốc độ băng chuyền của clip tại chỗ (`--speed` để so với game) |

Đọc kết quả `check_foot_slide.py`:
- `muc_dung_cua_clip_cm` khác 0 nhiều mà `de_giay_tu_the_goc_cm` ≈ 0 → cả clip lún/hổng đều (do clip, không do model). Unity import với *Root Transform Position (Y) → Based Upon: Feet* (`heightFromFeet: 1`) sẽ tự bù phần lún đều này, nhưng KHÔNG bù cày đất hay trượt.
- `loai: truot` → khoá IK bàn chân/chỉnh hông; `loai: cay_dat` → sửa gập cổ chân/mũi chân ở pha đặt/nhấc (file 14 mục B).
- Một chân vung thấp sát đất (trong khoảng `--tol-cham`) cũng bị tính là "chạm" → lỗi sẽ hiện dạng cày đất/trượt chứ không phải kéo lê; luôn mở khung đó ra nhìn.

Đọc kết quả `check_penetration.py` (bài học T001, 2026-11-06, Codex phát hiện, Claude kiểm lại):
- Lưới súng/vật thường HỞ (AK47_Player ~13.000 cạnh biên), nên phép đếm chẵn lẻ có thể báo nhầm. Từ 2026-11-06 tia mặc
  định bắn theo trục của vật (`--he-tia vat`): khi tay và vật cứng đi cùng nhau, kết luận không đổi theo hướng của cả cụm.
  Số cũ đo bằng trục thế giới (`--he-tia the-gioi`) không so được với số mới.
- Thấy "xuyên tăng" sau khi sửa: trước khi sửa tiếp, lấy ID đỉnh sâu nhất, trọng số của nó và vị trí trong hệ toạ độ
  của vật ở bản trước/sau. Đỉnh 100% gắn xương mà vật cũng gắn (súng con của RightHand) và đứng yên so với vật
  (< 0,001 mm) thì không thể xuyên sâu thêm. Xác nhận bằng ảnh cận cảnh 4 góc (ẩn thân/áo nếu che).
- Báo cáo tách riêng: đạt vòng lặp / hồi quy khớp theo từng xương / số xuyên thô / chẩn đoán hình học / nhìn bằng
  mắt. Không ghi "đạt hết" khi một mục còn cờ. Số đo cục bộ của script sửa (ví dụ "ngón ≤ 1 mm") ghi rõ là đo cách
  nào, đừng trộn với JSON của checker.
- Tư thế cầm phải ĐỌC được là đang nắm: số xuyên/hở đạt mà ngón dựng thẳng qua mép ốp = tay mở đẩy súng → hỏng
  (T001: tay trái RifleRun cố định theo khung ngón thẳng nhất). Chọn tư thế cầm phải xét cả độ cong ngón, và nhìn
  từ phía ĐỐI DIỆN lòng bàn tay. Trước khi kết luận "ngón nhô quá mép vật", nhìn thêm DỌC TRỤC vật (dọc nòng): T002
  chê ngón "nhô 3 cm qua mép ốp" nhưng nhìn dọc nòng thì ngón đang áp vào ốp trên phía sau — chê quá nặng, tốn 4 lượt sửa.
  Muốn đổi kiểu cầm (tay đỡ → nắm chữ C) thì phải đặt lại vị trí bàn tay trước; chỉ chỉnh ngón không đủ (file 14 luật 5).

Ví dụ thật (2026-11-05, master Nam, bản sao): `Player_AK47_RifleRun_Mixamo` — hông khớp tuyệt đối ở chỗ nối nhưng tay trái nhảy 14,8 cm và ngón lệch tới 48° (Loop Pose đang tắt trong Unity nên cú nhảy này hiện mỗi vòng); `RifleWalkF` — mũi chân trái cày 3,2 cm dưới mức đứng ở khung 22–30 khi nhấc chân; cả loạt clip súng đứng thấp hơn đất 5–8 cm.

## B. Nhìn bằng mắt — dùng contact sheet và video
1. **Ý đồ**: xem một lần không dừng, nói được nhân vật đang làm gì, cảm thấy gì?
2. **Timing**: chỗ nào quá đều, quá nhanh không đọc kịp, quá chậm lê thê?
3. **Tư thế chính**: line of action, silhouette từ camera thật, cân bằng, tránh đối xứng.
4. **Trọng lượng**: hông có lên xuống theo lực không; tiếp đất có nén không; vật nặng có làm cơ thể "gánh" không.
5. **Arc & spacing**: có trôi lơ lửng (floaty), giật, tuyến tính không?
6. **Overlap & settle**: đầu, tay, đồ đeo có trễ và lắng lại không; có chỗ nào dừng "chết" không?
7. **Chi tiết**: ngón tay, bàn chân lăn, mắt/chớp, thở.
8. **Ngữ cảnh game**: nối với clip trước/sau; thời gian phản hồi; hiển thị ở khoảng cách và góc gameplay.

## C. Mẫu báo cáo duyệt
```
Clip: <tên>  | fps: 30 | khung: 1–120 | dùng: <gameplay/cắt cảnh, lặp?>
Tóm tắt: <1–2 câu: đạt/chưa đạt ý đồ>
Lỗi đo được:
- Khung 34–41: chân phải trượt 1,2 cm/khung khi đang trụ → khoá IK chân phải 34–41.
Lỗi nhìn:
- Khung 55: tư thế quỳ thiếu line of action, lưng thẳng đứng → cúi ngực 10°, đầu nhìn xuống xác.
Ưu tiên sửa: 1) … 2) … 3) …
Ảnh/video: <đường dẫn contact sheet trước/sau>
```

## D. Thang điểm nhanh (mỗi mục 1–5)
Ý đồ rõ · Timing · Tư thế · Trọng lượng · Arc/spacing · Overlap/settle · Chi tiết · Hợp ngữ cảnh game. Dưới 3 ở mục nào thì sửa mục đó trước khi polish thêm.
