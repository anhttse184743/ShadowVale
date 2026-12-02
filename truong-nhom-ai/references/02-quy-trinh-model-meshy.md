# 02 — Làm / làm lại model bằng Meshy

## Bảng chọn đường theo loại model
| Loại | Đường Meshy | Tham số `meshy.py` | Mặt (tam giác) | Credit |
|---|---|---|---|---|
| Nhân vật chính (Nam) | `anh` từ ảnh 3/4 (render bản cũ hoặc concept) hoặc `text` | `--model meshy-t2.5 --model-type smart-topology --poly 30000 --texture-model meshy-n1 --pose a-pose` → `rig --cao 1.7` | ≤ 30k | 15 + 5 |
| Lính / NPC | như trên | `--poly 15000`–`20000` | 15–20k | 15 + 5 |
| Đạo cụ cầm tay (lựu đạn, bi đông, đèn) | `text` hoặc `anh` | `--model meshy-t2.5 --model-type smart-topology --poly 1500 --auto-size --origin-at bottom` | 0,5–3k | 15 |
| Đạo cụ lớn / xe / công sự | `text`/`anh` | `--poly 8000`–`30000 --auto-size --origin-at bottom` (cần PBR: `--texture-model meshy-7 --pbr`) | 5–30k | 15 |
| Cần giống bản gốc nhất (nhiều góc) | `nhieu-anh` (1–4 ảnh, ảnh đầu = mặt trước) | `--model meshy-7.1 --poly 30000 --pose a-pose` (không nhận t2.5) | ≤ 30k | 30 |
| Vũ khí thật (AK, K-54, Mosin) | chỉ khi giám đốc yêu cầu; ảnh nhiều góc đúng tỉ lệ; Codex chỉnh kích thước theo số thật | | 5–15k | 15–30 |

Phương án nháp rẻ: `text … --chi-luoi` (chỉ lưới, smart t2.5 = 5 credit) để so dáng trước, rồi mới tô màu bản được chọn
(`refine <preview_id>`, meshy-7, 10 credit).

**Nhân vật — đường CHẤT LƯỢNG CAO (bắt buộc cho bản chốt; giám đốc chê bản t2.5/n1 "phèn", 2026-11-07):**
1. Gemini vẽ concept 3/4 (A-pose, nền xám trơn) → giám đốc chọn → Gemini vẽ **bảng xoay vòng** cùng nhân vật (trước / nghiêng / sau
   trong một ảnh ngang 16:9) → tải về (nút "Tải hình ảnh có kích thước đầy đủ xuống" — rê chuột lên ảnh trước; file về
   `C:\Users\Admin\Downloads\Gemini_Generated_Image_*.png`, có logo ngôi sao góc phải dưới).
2. Tách góc: `blender -b --factory-startup -P Meshy\tach_turnaround.py -- <sheet.png> <thư mục> 3 1_truoc 2_nghieng 3_sau`.
3. `nhieu-anh 1_truoc.png 2_nghieng.png 3_sau.png --model meshy-7.1 --texture-model meshy-7 --pbr --tex 4k --pose a-pose`
   (30 credit, ~4,5 phút; KHÔNG `--poly` để giữ lưới dày ~1,3 triệu tam giác làm bản cao).
4. `remesh <task_id> --poly 30000 --topology quad` (5) → `rig <remesh_id> --cao <m>` (5).
5. Codex sol: nướng cao → thấp + nâng 62 xương + thử (mẫu: `GiaoViec_Codex\T017_NamDacCong_Rig62\BRIEF.md`).
Đường nhanh (`anh … --model meshy-t2.5 --model-type smart-topology --texture-model meshy-n1`, 15 credit) chỉ để phác dáng.

**Nhân vật = đường ảnh, không phải đường chữ** (thử 2026-11-06: tạo từ chữ làm mất mũ, phên đạn, ba lô; tạo từ ảnh giữ đủ).
Nguồn ảnh concept, theo thứ tự ưu tiên:
1. Ảnh / phác thảo giám đốc gửi.
2. **Sửa bản cũ**: Codex chỉnh tỉ lệ / trang bị trên BẢN SAO model cũ (cổ dài hơn, mũ nhỏ lại, đổi đồ) → render 3/4 bằng
   `nam_tham_chieu.py` → Meshy `anh`. Giữ nhận diện tốt nhất.
3. Gemini vẽ concept (toàn thân, A-pose, nền trơn, góc 3/4) → giám đốc chọn → Meshy `anh`.
So sánh các bản: `blender -b --factory-startup -P Meshy\so_sanh_nhan_vat.py -- <thư mục> 1.7 "Nhãn=file" …` (cùng chiều cao,
4 góc).

## Quy trình
1. **Phiếu thiết kế** (ghi vào `Meshy\thiet_ke_<ten>\PHIEU.md`): là gì / dùng ở đâu / thời kỳ & nhận diện giữ / điều đổi /
   ngân sách mặt + credit. Với nhân vật: chiều cao thật (lính Việt Nam ~1,65–1,70 m), tỉ lệ 7–7,5 đầu, cổ đủ dài để báng súng
   và mũ không chạm cằm, khớp vai/khuỷu/háng/gối đơn giản để skin đẹp (skill `character-animation` file 09).
2. **Tham chiếu**: bản cũ → `blender -b <master.blend> -P Meshy\nam_tham_chieu.py -- <thư mục>` (4 góc, không lưu master).
   Ảnh giám đốc gửi → đặt vào thư mục thiết kế. Tra chi tiết lịch sử → Gemini (một câu hỏi).
3. **Prompt** (tiếng Anh, ≤ 800 ký tự, mẫu ở file 05): một nhân vật, toàn thân, A-pose, nền trơn; nói rõ trang phục, mũ, đồ đeo,
   chất liệu, độ cũ; "no weapon in hands" cho nhân vật sẽ cầm súng bằng khung xương. Tránh áo choàng / váy dài che chân, tư thế
   ngồi/khom, nhiều người, cắt ở gối (làm hỏng gắn xương).
4. **Phương án**: 2–3 bản nháp → `kiem_tra_blender.py` mỗi bản + ghép ảnh so sánh cạnh bản hiện tại (Codex terra nếu cần sheet
   đẹp) → giám đốc chọn.
5. **Bản chốt**: tô màu / remesh đúng ngân sách; nhân vật: `rig <task_id> --cao <m>` (5 credit) để có 24 khớp thân + clip
   đi/chạy thử biến dạng.
6. **Giao Codex sol** (BRIEF mẫu file 05): dọn + chuẩn hoá + **nâng khung xương 62 xương** (file 03) + thử ROM + retarget clip mẫu
   + xuất FBX. Đạo cụ: dọn, cỡ thật (m), gốc ở đáy, mặt trước hướng −Y Blender, đặt tên, xuất FBX.
7. **Duyệt** (file 04) → bắt sửa tới khi đạt → trình giám đốc (ảnh turnaround + video).
8. **Vào game** sau khi giám đốc duyệt: Claude chạy Unity; Nam/nhân vật dùng chung clip → xuất lại clip (file 03).

## Ghi chú
- Lưu bản chốt vào `Meshy\chot\<ten>\` (Codex chép khi dọn), giữ `ket_qua\` nguyên làm bằng chứng.
- `nhat_ky.jsonl` ghi mọi việc Meshy (trang Văn phòng đọc); báo giám đốc tổng credit đã tiêu khi trình.
- Nhân vật thời chiến: tránh rằn ri hiện đại (digital/woodland) nếu thời kỳ không có; đồ vải cũ, bạc màu, bùn ở gấu.
