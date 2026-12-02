# 05 — Mẫu prompt và brief

## Prompt Meshy — nhân vật (tiếng Anh, ≤ 800 ký tự)
```
Full-body 3D game character, <who: young Vietnamese infantry soldier, 1968>, realistic proportions (7.5 heads, <build>,
<height> m), standing in A-pose, neutral face, <hair>. <Headgear, fitted, sits above the brows, visible neck>. <Uniform: cut,
pockets, sleeves, trousers, footwear>. <Gear: chest rig / belt / canteen / pack, materials>. Worn, sun-faded fabric with
natural folds, mud at the hems, simple shapes at shoulders, elbows and knees for rigging. One character, whole figure,
plain background, no weapon in hands.
```
## Prompt Meshy — đạo cụ
```
Game-ready 3D prop, <object> from <era/place>, real-world size about <W x D x H> cm, <materials and wear>, <markings>,
clean readable silhouette, single object, plain background.
```

## BRIEF Codex — nâng khung xương (đặt ở `GiaoViec_Codex\T###_<Ten>\BRIEF.md`)
```
# T### — <Nhân vật>: nâng rig Meshy lên chuẩn ShadowVale 62 xương (bản xem thử)
Người giao: Claude. Người làm: Codex (gpt-6.1-sol). Ngày <…>.
Đọc: ..\README.md; skill truong-nhom-ai file 03 (bảng đổi tên + các bước); skill character-animation file 15–18;
blender_scripts\README.md.
Vào: <Meshy\ket_qua\…\rig.fbx>, <model.glb>; mẫu xương: append Player_Rig từ BẢN SAO master.
Việc: các bước 1–6 file 03; ngân sách <…> mặt; chiều cao <…> m.
Nộp: chuyen_dong\<Ten>_Rig62_<ngày>.blend, blender_scripts\<ten>_rig62.py (docstring), FBX, do\ (JSON 4 script + bảng xương),
anh\ (ROM + cận khớp + video), BAOCAO.md. Lặp ≥ 3 vòng.
Không được: sửa master/Unity/skill; mở Blender giao diện; gọi Meshy (Claude gọi).
```
## BRIEF Codex terra — sheet / video
```
# T### — <tên>: turnaround + video
Loại việc: hình ảnh
Vào: <file> (+ bản cũ để so). Ra: anh\turnaround_<ten>.png (trước, 3/4, nghiêng, sau; cùng chiều cao; đường kẻ mắt/vai/hông/
gối), anh\<ten>_ROM.mp4 (≥ 2 góc). Không sửa model.
```
## Câu hỏi Gemini (một lần, chữ)
```
Bối cảnh: <1–2 câu>. Số liệu: <bảng>. Câu hỏi: <một việc cụ thể>.
Trả lời: (1) kết luận, (2) lý do, (3) điều KHÔNG đánh giá được từ dữ liệu này. Không đoán khi thiếu dữ liệu.
```
