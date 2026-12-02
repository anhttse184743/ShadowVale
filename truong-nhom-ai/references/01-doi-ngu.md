# 01 — Đội AI: lệnh, giới hạn, bài học

## Meshy AI (xưởng model)
- Gọi: `python -I D:\DO_AN_GAME\chuyen_dong\Meshy\meshy.py <lệnh>`; lệnh: `so-du`, `thu-vien-dong-tac [--tim]`, `text`, `anh`,
  `nhieu-anh`, `remesh`, `retexture`, `rig`, `animate`, `trang-thai <loai> <id> [--tai]`. Thêm `--uoc-tinh` = chỉ in credit.
- Tham số hay dùng: `--model meshy-t2.5 --model-type smart-topology --poly N` (lưới game sạch, 100–30000 mặt), `--texture-model
  meshy-n1` (game, 2K, không PBR) hoặc `meshy-7 --pbr`, `--pose a-pose`, `--auto-size --origin-at bottom` (đạo cụ),
  `--chi-luoi` (không tô màu, rẻ), `--dinh-dang glb,fbx`.
- Kết quả về `Meshy\ket_qua\<giờ>_<tên>\` ngay (Meshy giữ file 3 ngày). Việc lỗi được hoàn credit; lỗi 4xx không tính tiền.
- Giới hạn đã gặp: `nhieu-anh` **không nhận** `meshy-t2.5` (400 "AIModel must be one of meshy-5/6/6-lite/7/7.1/latest") →
  smart topology chỉ đi với `text` hoặc `anh` (1 ảnh). Lưới smart topology ra **không theo mét** (Nam thử: cao 0,95) → đặt
  chiều cao khi rig (`--cao`), hoặc `--auto-size`, hoặc Codex chỉnh cỡ.
- Gắn xương: người hai chân, có texture, mặt hướng +Z (glTF), ≤ 300k mặt; ra `rig.fbx/.glb` + clip `walking`/`running`
  (chỉ giữ base color). 24 xương, không ngón, không xương xoắn (đo 2026-11-06, xem file 03).
- Động tác: thư viện 678 cái (biped) `animate <rig_task_id> --dong-tac id,…` 3 credit/cái; text-to-motion chưa nối.
- Bài thử 2026-11-06: Nam từ ảnh render 3/4 → 31.230 tam giác, 66 giây, 15 credit; rig 5 credit, < 1 phút — **bám rất sát
  ảnh** (mũ lưới, phên đạn, ba lô đều đúng).
- **Tạo từ chữ không theo được chi tiết trang bị** (cùng ngày, 2 prompt nhân vật rất cụ thể): bỏ mũ sắt / mũ cối, bỏ phên đạn,
  ba lô, võng; thêm bao súng ngắn, giày da; một bản ra mặt kiểu hoạt hình. → Nhân vật luôn đi **đường ảnh** (file 02);
  chữ chỉ dùng cho đạo cụ hình đơn giản hoặc phác dáng.
- `refine` với `meshy-n1` cần ảnh tham chiếu (`--anh-mau`); lưới tạo từ chữ thì tô bằng `refine <preview_id>` mặc định
  `meshy-7` (10 credit, có `--pbr`).

## Codex — `gpt-6.1-sol` và `gpt-6.1-terra`
- Giao: `powershell -ExecutionPolicy Bypass -File D:\DO_AN_GAME\chuyen_dong\GiaoViec_Codex\giao_viec.ps1 -Task T###_<Ten>
  [-AddDir D:\DO_AN_GAME\ShadowVale]`. BRIEF có dòng `Loại việc: hình ảnh` → terra; không có → sol. Kiểm trước: `-ChiChon`.
- Codex chỉ ghi được trong `chuyen_dong` (thêm `-AddDir` mới ghi vào game). **Không chạy được Unity** (Licensing Client) →
  Codex chuẩn bị FBX + script Editor + test, Claude chạy Unity.
- Một lượt ~1 phút trở lên; hết hạn mức báo "usage limit … try again at <giờ>" trong `log\su_kien.jsonl` → giao lại sau giờ đó.
- terra hay dừng sớm ở việc khó → việc rig / trọng lượng / retarget luôn giao sol.
- Luật trong mọi brief: lặp ≥ 3 vòng "sửa → đo bằng script → nhìn ảnh" trước khi báo chưa đạt; không sửa master / Unity / skill;
  không mở Blender giao diện; nộp `BAOCAO.md` + `do\` (số) + `anh\` (ảnh, video).
- Codex mạng có thể bị chặn trong sandbox → **Meshy do Claude gọi**, Codex nhận file đã tải về.
- Không đụng việc riêng của Codex ngoài brief (stash, nhánh, worktree của nó).

## Gemini 4 Argon
- Chỉ qua gemini.google.com trong trình duyệt tích hợp của app (skill `gemini-delegate`), tài khoản Pro thinh111190@gmail.com.
  Antigravity / khóa API: giám đốc đã bỏ (Pro "Trial" không có Argon ở đó).
- Chỉ gửi **chữ** (số đo, bảng, mô tả, prompt); không tải ảnh/video lên được. Soi hình thì giám đốc tự dán vào app.
- Dùng cho: tra cứu trang bị/quân phục đúng thời kỳ, viết lại prompt Meshy khó, phản biện số đo / thông số rig.
- Có thể nhờ Gemini **vẽ ảnh concept** nhân vật (toàn thân, A-pose, nền trơn) làm đầu vào cho Meshy — chưa thử tải ảnh về qua
  trình duyệt tích hợp; nếu không tải được thì giám đốc tự lưu ảnh vào thư mục thiết kế.
- Bài thử G001 (Flash, 2026-11-06): bắt lỗi tốt nhưng có lúc nói chắc điều không thấy → câu hỏi phải bắt tách "thấy" /
  "không đánh giá được"; mọi kết luận của Gemini vẫn qua Claude kiểm số.

## Claude (trưởng nhóm)
- Viết phiếu thiết kế + brief; gọi Meshy; giao Codex; duyệt; ghi `DUYET.md`; cập nhật README văn phòng (Sổ việc) và nhắn phiên
  văn phòng làm mới trang; chạy Unity khi giám đốc duyệt.
- Lệnh của Claude ghi vào `%LOCALAPPDATA%` bị chuyển vào `AppData\Local\Packages\Claude_pzs8sxrjxfjjc\LocalCache` → cài đặt chạy
  qua tab Terminal (`run_in_terminal`).
