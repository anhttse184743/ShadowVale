---
name: character-animation
description: Bộ kỹ năng làm và sửa lỗi animation nhân vật và thiết kế/vẽ nhân vật — nguyên lý hoạt hình (12 principles, timing & spacing), tư thế và cơ học cơ thể (body mechanics, walk/run cycle, nhảy, quỳ, trúng đạn), diễn xuất, quy trình reference → blocking → spline → polish, animation cho game (phản hồi, vòng lặp, chuyển tiếp, root motion), Blender 5.x (graph editor, NLA, bpy action slots), Unity (Humanoid, Animator, blend tree, avatar mask) và Mixamo retarget. Dùng skill này bất cứ khi nào người dùng nhắc tới animation, hoạt họa, chuyển động, động tác, clip, keyframe, tư thế/pose, rig, retarget, Mixamo, Blender animation, Unity Animator, vẽ nhân vật, thiết kế nhân vật, model sheet, turnaround, hoặc muốn duyệt/sửa/chấm điểm một animation — kể cả khi họ không nói chữ "animation" (ví dụ "Nam quỳ trông cứng quá", "làm cảnh lính trúng đạn", "đi khập khiễng cho Hùng", "nhân vật bị trượt chân").
---

# Animation nhân vật & thiết kế nhân vật

Skill này gom kiến thức từ các khoá học animation phổ biến (Udemy, YouTube, sách kinh điển — danh sách ở `references/11-lo-trinh-hoc-va-nguon.md`) thành cách làm việc cụ thể. Mục tiêu: animation **có trọng lượng, có ý đồ, đọc được rõ ràng và chạy tốt trong game**, không chỉ "đúng kỹ thuật".

Lý do skill tồn tại: một agent có thể dựng clip đúng về toán học (tay bám súng, chân không xuyên đất) mà vẫn trông máy móc — vì thiếu timing, spacing, arc, overlap, weight và diễn xuất. Những thứ đó có quy tắc học được và **kiểm tra được bằng số** trên đường cong animation. Hãy dùng chúng.

## Bản đồ tài liệu — đọc file nào khi nào

| Khi cần | Đọc |
|---|---|
| Hiểu/áp dụng 12 nguyên lý, cách thấy chúng trên đồ thị | `references/01-nguyen-ly-12.md` |
| Chọn số khung, ease, giữ (hold), đọc Graph Editor | `references/02-timing-spacing.md` |
| Tạo tư thế mạnh; đi, chạy, nhảy, quỳ, đứng dậy, nâng vật nặng, trúng đạn, ngã | `references/03-tu-the-co-hoc-co-the.md` |
| Làm một clip từ đầu (các bước, việc của từng lượt) | `references/04-quy-trinh-lam-clip.md` |
| Nhân vật cần "sống", có suy nghĩ, cảm xúc | `references/05-dien-xuat.md` |
| Clip dùng trong game: độ nhạy, vòng lặp, chuyển tiếp, combat feel | `references/06-animation-cho-game.md` |
| Thao tác/script trong Blender 5.x | `references/07-blender.md` |
| Đưa vào Unity, Animator, Mixamo; điều khiển Animator bằng code (IK Pass, CrossFade, trigger dính, root motion với NavMeshAgent) | `references/08-unity-mixamo.md` |
| Vẽ / thiết kế nhân vật, tỉ lệ, model sheet | `references/09-thiet-ke-ve-nhan-vat.md` |
| Duyệt / chấm điểm / tìm lỗi một animation | `references/10-kiem-tra-chat-luong.md` |
| Lộ trình tự học + nguồn khoá học | `references/11-lo-trinh-hoc-va-nguon.md` |
| Làm việc trong dự án ShadowVale | `references/12-du-an-shadowvale.md` |
| **Sửa animation có sẵn**: lỗi bất hợp lý (lơ lửng, cứng, mất cân bằng) và lỗi kỹ thuật (pop, gimbal, IK lật, chân trượt, lỗi Unity) | `references/14-loi-va-cach-sua.md` |
| Học / áp dụng theo 2 khoá chính (vẽ hành động người – Hampton; làm chuyển động – Canimando) | `references/13-hai-khoa-chinh.md` |
| **Khớp xoay bao nhiêu, theo trục nào** (bảng tầm vận động, khớp bản lề, bone roll, Limit Rotation) | `references/15-giai-phau-khop.md` |
| **Bàn tay & ngón tay**: khi nào animate ngón, tư thế thả lỏng, nắm, chạm mặt phẳng, tạo tư thế cầm không xuyên, rig ngón | `references/16-ban-tay-ngon-tay.md` |
| **Cầm nắm & tương tác vật**: gắn vật vào tay, súng hai tay, cầm lên/đặt xuống/ném (Child Of), IK/FK & space, trọng lượng vật | `references/17-cam-nam-tuong-tac-vat.md` |
| Tạo/sửa xương: đặt khớp, bone roll, deform/control/MCH, giới hạn, twist | `references/18-rig-co-ban.md` |
| Danh sách 28 video đã học (lời thoại) + ý chính + link | `references/19-video-da-hoc.md` |
| **Kiểm dữ liệu clip hỏng** (NaN, xương giãn, quaternion lật dấu, retarget hụt khung, skin > 4 xương), retarget theo delta thế giới, ghi timing bằng sự kiện, IK khi thân lật/chân trên không, thử uốn skin — học từ GameFactory-3A | `references/20-gamefactory-3a.md` |

Không cần đọc hết: chọn 1–3 file khớp việc đang làm. Mọi việc có **tay, ngón, khớp hoặc vật cầm** → luôn đọc 15, 16, 17.

## Luật cứng chống chuyển động phi vật lý (áp dụng cho mọi clip, nhất là khi sửa bằng script)

Bài học thực tế: clip Mixamo gốc có khớp tự nhiên; sau khi script "bám súng" chỉnh lại, khuỷu tay bị bẻ ngang ~45°, cổ tay xoắn quá, ngón cái xuyên súng 15 mm. Nguyên nhân là ép bàn tay tới đích mà không tôn trọng cách khớp được phép xoay. Vì vậy:

1. **Sửa ít nhất có thể trên nền Mixamo/mocap.** Giữ xoay gốc; chỉ cộng thêm hiệu chỉnh nhỏ (lớp NLA additive hoặc delta), ưu tiên dịch **hông/vai/cổ tay qua IK + pole** thay vì đặt ma trận cho từng xương mỗi khung.
2. **Khớp bản lề chỉ gập trên một trục** (khuỷu, gối, đốt 2–3 ngón, đốt cuối ngón cái). Không gập ngang, không xoắn. Hướng khuỷu/gối điều khiển bằng **pole target**, không xoay cẳng tay.
3. **Xoắn đi đúng chỗ**: xoắn cẳng tay chia cho cẳng tay/twist bone; cổ tay không tự xoắn; cột sống chia đều các đốt.
4. **Không vượt tầm vận động** (bảng file 15). Bình thường ở trong ~70–80% tầm.
5. **Bàn tay đặt trước, ngón sau.** Sai vị trí cổ tay thì sửa cổ tay, không bẻ ngón để bù. Ngón dùng **tư thế cầm từ thư viện** (đã kiểm tra không xuyên), không "cuộn từng ngón đến khi chạm" mỗi khung.
6. **Một chủ tại một thời điểm**: vật theo tay hoặc tay theo vật; đổi chủ trong 1 khung, key Constant, Apply Visual Transform trước khi tắt ràng buộc.
7. **Đo trước khi giao**: chạy `scripts/check_clip_integrity.py` trước tiên (dữ liệu sạch: mọi mục `dat` phải đúng — file 20), rồi `scripts/check_joint_limits.py` (có `--source` để so với bản gốc) và `scripts/check_penetration.py` cho mọi clip có tay chạm vật; thêm `scripts/check_foot_slide.py` cho mọi clip có chân chạm đất và `scripts/check_loop.py` cho mọi clip lặp. Clip mới không được có **nhiều lỗi hơn bản gốc**. Nếu không sửa hết, báo rõ khung và độ lớn lỗi.

## Quy trình bắt buộc: kiểm từng động tác → sửa → nếu chưa học thì đi học, không suy diễn

Người dùng yêu cầu rõ: **kiểm tra kỹ từng động tác**; thấy lỗi (xuyên vật, cổ tay/khuỷu/ngón xoay không tự nhiên, trượt chân, giật...) thì **sửa**; nếu lỗi đó **chưa có cách sửa trong skill thì phải tìm video hướng dẫn liên quan, học rồi mới sửa**. Không được tự đoán cách sửa.

1. **Kiểm từng động tác**: chia clip theo từng hành động (ví dụ nạp đạn: rút băng → cầm băng mới → lắp → kéo khoá nòng). Với mỗi đoạn chạy cả hai script (khớp, xuyên) cho đúng khoảng khung đó, rồi render contact sheet + cận cảnh tay ở khung tệ nhất và **nhìn ảnh**. Ghi lỗi dạng `khung – bộ phận – lỗi – số đo`.
2. **Tra trong skill trước**: lỗi có trong file 14 (lỗi & cách sửa), 15 (khớp), 16 (bàn tay), 17 (cầm nắm), 18 (rig) không? Có → sửa đúng theo cách đã ghi, ghi rõ đang áp dụng mục nào.
3. **Chưa có → đi học trước khi sửa**:
   - Tìm video: `python -m yt_dlp --flat-playlist --print "%(id)s | %(duration_string)s | %(view_count)s | %(channel)s | %(title)s" "ytsearch10:<mô tả lỗi bằng tiếng Anh> blender animation"`. Chọn 2–5 video cụ thể, nhiều lượt xem, đúng phần mềm/tình huống. Ưu tiên kênh giảng dạy: CGDive, Pierrick Picaut, Sir Wade Neistadt, AnimSchool, Alessandro Camporota, Proko…
   - Lấy phụ đề (chỉ tải chữ, không tải video): `python -m yt_dlp --skip-download --write-subs --write-auto-subs --sub-langs "en,en-orig" --sub-format vtt -o "%(id)s.%(ext)s" <id...>` vào một thư mục tạm, chuyển thành văn bản rồi **đọc hết**. Bỏ qua đoạn quảng cáo/tài trợ.
   - Nếu không có video phù hợp: tìm tài liệu chữ đáng tin (Blender Manual, Unity Manual, bài của trường/nhà nghề). Vẫn không có → **dừng, báo người dùng** lỗi gì, ở khung nào, đã tìm những gì; không tự chế cách sửa.
   - **Ghi bài học vào skill** trước khi sửa: thêm cách sửa vào file 14–18 phù hợp (kèm tên video + link), thêm video vào file 19. Lần sau gặp lại thì đã có sẵn.
4. **Sửa trên bản sao** theo đúng cách đã học; tuân thủ 7 luật cứng ở trên.
5. **Đo lại** từng động tác: lỗi phải giảm, không sinh lỗi mới, không nhiều lỗi hơn bản gốc. Gửi ảnh trước/sau + bảng số đo.
6. Báo cáo cho người dùng: lỗi nào đã sửa (theo nguồn nào), lỗi nào còn lại và vì sao.

### Script kiểm tra (chạy trên bản sao file)
```
blender -b ban_sao.blend --python scripts/check_clip_integrity.py -- --armature Armature --action TEN_CLIP [--source-action TEN_GOC] [--mesh Character_Game] --out suc_khoe.json
blender -b ban_sao.blend --python scripts/check_joint_limits.py -- --armature Player_Rig --action TEN_CLIP --source Mixamo_Source --source-action TEN_GOC --out khop.json
blender -b ban_sao.blend --python scripts/check_penetration.py -- --body Player_LeftHand,Player_RightHand --props AK47_Player,AK47_Magazine --armature Player_Rig --action TEN_CLIP --out xuyen.json
blender -b ban_sao.blend --python scripts/check_loop.py -- --armature Player_Rig --action TEN_CLIP [--kieu trung|lien] [--root-motion root] --out loop.json
blender -b ban_sao.blend --python scripts/check_foot_slide.py -- --armature Player_Rig --action TEN_CLIP [--speed 1.6] [--ground 0|auto] --out chan.json
```
Đọc kết quả: `so_voi_ban_goc` = xương có lỗi nhiều hơn bản gốc (do khâu chỉnh sửa gây ra); `sau_nhat_theo_xuong` = độ xuyên sâu nhất (mm) và khung. Lưu ý: mesh vật không kín có thể gây báo nhầm, nên mở khung đó ra xem bằng mắt.
`check_loop.py`: `lech_xoay` chỉ đúng xương gây lệch ở chỗ nối (xoay cục bộ), `giat_o_cho_noi` = khựng tốc độ. `check_foot_slide.py`: đo trên đỉnh lưới thật của đế giày; `loai` = `truot` (khoá IK chân) hay `cay_dat` (sửa gập mũi/cổ chân); cách đọc chi tiết ở file 10. Cả hai chỉ đọc, không sửa action, không lưu file.

## Quy trình mặc định cho mọi yêu cầu animation

1. **Hiểu ý đồ trước khi đụng keyframe.** Trả lời ngắn: ai làm, làm gì, vì sao, cảm xúc gì, nặng/nhẹ thế nào, clip dùng ở đâu (cắt cảnh hay gameplay, lặp hay một lần, có bị ngắt giữa chừng không). Một câu "intent" (ý đồ) rõ ràng quyết định mọi lựa chọn sau đó.
2. **Tìm tham chiếu (reference).** Video người thật, clip Mixamo, phim/game. Ghi lại các khung quan trọng (tiếp đất, điểm cao nhất, đổi hướng) và thời lượng tính bằng giây → đổi ra khung hình theo fps của dự án.
3. **Lên kế hoạch tư thế chính (key poses) + timing.** Liệt kê 3–7 tư thế kể được câu chuyện (storytelling poses), mỗi tư thế đặt ở khung nào. Viết thành bảng trước khi dựng.
4. **Blocking (stepped/Constant).** Chỉ tư thế chính + breakdown, nội suy dạng bậc thang. Duyệt silhouette và timing ở bước này — sửa ở đây rẻ nhất.
5. **Blocking+ (thêm breakdown, chi tiết tay chân, mặt).** Vẫn stepped. Khoảng 1 key mỗi 2–4 khung ở đoạn chuyển động nhanh.
6. **Spline (Bezier).** Chuyển sang nội suy cong, dọn "pops", kiểm tra arc bằng motion path, chỉnh ease trong Graph Editor.
7. **Polish.** Overlap/follow-through, settle, moving hold, ngón tay, mắt/chớp, chi tiết phụ (secondary action). Rồi kiểm tra bằng checklist ở file 10.
8. **Kiểm tra trong ngữ cảnh thật.** Với game: xem trong engine, ở góc camera gameplay, nối với clip trước/sau.

Khi người dùng chỉ đưa clip Mixamo/mocap: bỏ bước 4–5, đi thẳng vào "sửa lớp trên" (fix layer): giữ phần tốt, sửa chân trượt, tay xuyên vật, tư thế yếu, rồi polish (xem file 04 mục "Làm từ mocap/Mixamo").

## Những quy tắc ngón cái quan trọng nhất

- **Timing là ý nghĩa, spacing là cảm giác.** Số khung quyết định nặng/nhẹ, nhanh/chậm. Khoảng cách giữa các khung quyết định ease (tăng tốc/giảm tốc). Hai clip cùng 20 khung có thể cho cảm giác rất khác nhau nếu spacing khác.
- **Hông dẫn dắt.** Trọng tâm (COG/hips) di chuyển trước, phần còn lại theo sau. Làm hông và chân trước, thân, đầu, tay sau cùng ("làm từ gốc ra ngọn").
- **Không gì dừng cùng lúc.** Bộ phận xa gốc (đầu, tay, ngón, vũ khí đeo, dây) dừng muộn hơn 1–4 khung → overlap. Dời curve của bộ phận đó lùi vài khung là cách nhanh nhất.
- **Mọi chuyển động tự nhiên đi theo đường cong (arc).** Kiểm tra bằng motion path của cổ tay, đầu, mũi chân. Đường zigzag hoặc gãy = lỗi.
- **Tránh đối xứng (twinning).** Hai tay/hai chân làm giống hệt nhau cùng lúc trông như robot. Lệch thời gian 1–3 khung và lệch biên độ.
- **Silhouette phải đọc được.** Nếu tô đen nhân vật mà không hiểu hành động → đổi góc hoặc tư thế.
- **Giữ yên là chết.** Khi nhân vật "đứng yên", dùng moving hold (trôi nhẹ 1–3% biên độ, thở, đổi trọng tâm) thay vì đóng băng.
- **Trong game, cảm giác điều khiển > hiện thực.** Hành động của người chơi phải phản hồi gần như ngay (anticipation rất ngắn, follow-through dài hơn). Hành động của kẻ địch thì ngược lại: anticipation dài và rõ để người chơi kịp phản ứng.

## Những gì Claude làm được cụ thể

- Lập bảng kế hoạch clip (key poses, khung, cảm xúc, ghi chú body mechanics).
- Viết/sửa script Blender (bpy) để dựng key, chỉnh F-curve, dời overlap, thêm ease, tạo vòng lặp, kết xuất contact sheet/ảnh duyệt. Luôn chạy thử trên bản sao nền (`blender --background`) trước khi sửa file thật của người dùng.
- Đo đạc để duyệt khách quan: trượt chân, xuyên đất, giật khớp (pop), arc, độ khớp vòng lặp, tốc độ bước so với tốc độ di chuyển trong game (xem file 10).
- Thiết lập import Unity, Animator Controller, blend tree, avatar mask, event.
- Phê bình animation/tư thế theo checklist, chỉ rõ khung nào sai và sửa thế nào.
- Hỗ trợ thiết kế nhân vật bằng lời, sơ đồ tỉ lệ, ảnh ghép tham khảo, mô tả tư thế hoặc prompt cho công cụ tạo ảnh. Claude không vẽ tay được, nên phần vẽ là hướng dẫn và phê bình.

## Cách trình bày khi làm việc với người dùng

- Người dùng đọc tiếng Việt: dùng tiếng Việt, thuật ngữ tiếng Anh để trong ngoặc lần đầu.
- Khi duyệt animation: nói **khung nào**, **bộ phận nào**, **sai gì**, **sửa ra sao**, kèm ảnh/contact sheet nếu có.
- Khi đưa con số (khung, độ, cm), ghi rõ fps và đơn vị. Con số trong skill là **điểm xuất phát**, luôn ưu tiên tham chiếu thật và cảm nhận khi xem.
- Không sửa file gốc/master của người dùng khi chưa được đồng ý; làm trên bản sao và để người dùng duyệt.
