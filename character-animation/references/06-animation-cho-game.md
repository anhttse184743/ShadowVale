# Animation cho game

Nguồn chính: Jonathan Cooper, *Game Anim: Video Game Animation Explained* (CRC Press, bản 2 năm 2021) — chương "The Five Fundamentals of Game Animation" gồm **Feel, Fluidity, Readability, Context, Elegance**; GDC Animation Bootcamp (Mariel Cartwright – Skullgirls "Fluid and Powerful" 2014; David Rosen – "An Indie Approach to Procedural Animation" 2014); phỏng vấn Arthur Muñoz trên 80.lv.

## 5 nền tảng (theo Cooper)
1. **Feel (cảm giác điều khiển)**: game khác phim ở chỗ người chơi điều khiển. Phản hồi nhanh là mục tiêu cốt lõi; độ trễ của animation cộng với độ trễ hiển thị làm game "nặng tay".
2. **Fluidity (mượt mà)**: game là chuỗi nhiều clip ngắn nối nhau; blend, transition, hệ vật lý quyết định nhân vật có mượt không.
3. **Readability (dễ đọc)**: tư thế cho camera game, silhouette, cân bằng trọng tâm và va chạm. Người chơi phải hiểu hành động trong tích tắc, ở khoảng cách xa.
4. **Context (ngữ cảnh)**: trong phim, cảnh quay cho ý nghĩa hành động; trong game, cùng một clip chạy ở nhiều tình huống → phải đúng ở mọi ngữ cảnh có thể xảy ra.
5. **Elegance (gọn gàng)**: hệ thống ít clip mà làm được nhiều việc; tái sử dụng, ít trường hợp đặc biệt.

## Độ nhạy và ngân sách khung
- **Hành động người chơi**: phản hồi ngay (0–3 khung đầu đã thấy chuyển động). Anticipation rất ngắn hoặc giấu trong khung đầu; dồn "lực" vào follow-through và recovery. Mariel Cartwright: dù chỉ **1 khung anticipation** cũng giúp đòn đọc rõ hơn rất nhiều.
- **Hành động kẻ địch**: telegraph (báo trước) dài và rõ để công bằng — người chơi cần thời gian phản ứng.
- **Cancel window (cửa sổ huỷ)**: khoảng khung trong recovery mà input mới được phép ngắt clip. Đánh dấu bằng animation event/curve, để thiết kế chỉnh mà không cần sửa clip.
- **Hit stop**: dừng vài khung (thường 2–6 khung, ~50–150 ms) ở khoảnh khắc va chạm để tạo cảm giác lực. Làm trong code (dừng animator/ timeScale cục bộ), không nướng vào clip.
- **Smear / trail**: khung kéo giãn hoặc vệt chém để nối hai tư thế cách xa nhau trong ít khung.

## Vòng lặp (loops)
- Khung đầu = khung cuối (tư thế và vận tốc). Kiểm tra cả độ dốc curve tại điểm nối, không chỉ giá trị.
- Không nhân bản khung nối khi xem trước trong Blender (phát 0…N−1), nhưng giữ pose cuối = pose đầu khi xuất cho Unity (Unity lấy mẫu liên tục, thời điểm cuối ≡ thời điểm đầu).
- Idle dài 3–8 giây với nhiều chu kỳ con lệch pha (thở 3 s, đổi chân 6 s) để không lộ lặp.

## Chuyển tiếp và blend
- Tư thế đầu/cuối của các clip hay nối nhau nên giống nhau ("pose chung": đứng cầm súng sẵn sàng). Bắt đầu và kết thúc clip ở pose chung giúp blend ngắn (0,1–0,25 s) vẫn đẹp.
- Clip locomotion trong blend tree phải **đồng bộ pha chân**: chân trái chạm đất ở cùng normalized time (ví dụ 0% và 50%) ở đi, chạy, đi ngang (theo tài liệu Unity về Blend Tree).
- Start/stop/turn: clip ngắn chuyển từ đứng sang chạy giúp tránh "trượt băng".
- Cấu trúc tầng: thân dưới (locomotion) + thân trên (nạp đạn, ngắm) qua avatar mask/layer → ít clip hơn (Elegance).

## Root motion vs in-place
- **In-place**: clip đứng yên tại chỗ, code di chuyển nhân vật. Dễ điều khiển, nhưng phải **khớp tốc độ**: tốc độ code = độ dài bước × số bước / thời gian chu kỳ, nếu không chân trượt.
- **Root motion**: clip quyết định quãng đường. Khớp hoàn hảo chân–đất, kém linh hoạt. Hợp clip hành động đặc biệt (lăn, leo, hạ gục, vấp ngã).
- Thường trộn: locomotion in-place + hành động đặc biệt root motion.

## Kỹ thuật thủ tục (procedural) — phù hợp đội nhỏ
- David Rosen (Overgrowth): ít keyframe, code nội suy và thêm chuyển động (lò xo–giảm chấn, IK), để code gánh việc lặp lại; key tay giữ tính cách.
- Ví dụ: IK chân bám địa hình, look-at đầu/mắt, thở cộng dồn (additive), lắc vũ khí theo quán tính, ragdoll trộn với hit react.

## Quy trình theo kiểu studio (Arthur Muñoz)
- Gameplay trước: đơn giản, rõ ràng, luôn thử với tay cầm trong game.
- Rig trước để biết giới hạn engine; thống nhất với thiết kế/art director.
- Block bản thô rõ ý đồ, đưa vào game sớm, nhận góp ý rồi mới polish.
- Quy tắc 80/20: polish những clip người chơi thấy nhiều nhất (idle, chạy, bắn, nạp đạn).
- Tự động hoá phần phụ (đuôi, dây, vệt) bằng rig/script.

## Đặt tên và tổ chức
`<NhânVật>_<VũKhí/TrạngThái>_<HànhĐộng>_<Biến thể>` — ví dụ `Player_AK47_Reload_Empty`. Một clip = một hành động; ghi rõ lặp hay không, khung sự kiện (tiếng bước, nổ súng, cửa sổ huỷ).
