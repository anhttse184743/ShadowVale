---
name: gemini-delegate
description: Give a task to Anty (Antigravity / Gemini 4 Argon) in the ShadowVale office. PAUSED since 2026-11-13 (out of models) - check GiaoViec_Codex/nhan_su.json first; when active, dispatch only through the mailbox _hop_thu/to_anty. Use when the user asks to involve Gemini / Argon / Anty.
---

# Giao việc cho Anty (Antigravity / Gemini 4 Argon)

1. Đọc `D:/DO_AN_GAME/chuyen_dong/GiaoViec_Codex/nhan_su.json`: nếu Anty "Tạm ngưng" thì KHÔNG giao; chuyển việc cho Codex
   (`giao_viec.ps1`) và nói giám đốc một câu. Chỉ bật lại khi giám đốc bảo (sửa `nhan_su.json`).
2. Khi hoạt động: viết thư mục việc `G###_<Tên>/BRIEF.md` (theo `NOI_QUY.md`), thả thư vào `_hop_thu/to_anty/`
   (`YYYYMMDD_HHMM_<chủ đề>.md`, `Reply needed: yes`). Anty chạy trong Antigravity IDE với đủ quyền shell/Blender, trả lời ở
   `_hop_thu/to_claude/`. Không dùng `giao_viec_gemini.ps1` / `agy -p` (chạy ngầm bị chặn lệnh, không vẽ ảnh, dễ 429).
3. Duyệt như mọi việc (BAOCAO rồi DUYET.md); Argon có thể nói chắc điều không thấy: đối chiếu số. Không gửi bí mật.
Ảnh concept: giao Codex (vẽ được), không giao Anty.
