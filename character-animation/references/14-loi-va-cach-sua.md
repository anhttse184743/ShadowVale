# Sửa animation có sẵn: lỗi bất hợp lý và lỗi kỹ thuật

Dùng file này khi người dùng muốn **fix animation hiện có** (clip Mixamo, mocap, clip đã key tay, clip đã vào Unity). Nguồn tổng hợp: Animation Mentor blog (gimbal lock), Cascadeur help (polishing, chân trượt), MocapOnline (dọn mocap trong Blender, debug animation), Reallusion mocap training (jitter, chân trượt), Unity Issue Tracker & diễn đàn (Foot IK, retarget Humanoid), Blender Nation/Polycount (IK pop, pole, quaternion), Epic docs (velocity planting chống trượt). Phần lớn là hướng dẫn cộng đồng: luôn kiểm tra lại trên clip thật.

## 0. Quy trình sửa (triage) — làm theo thứ tự
1. **Giữ bản gốc.** Sao chép action/file, sửa trên bản sao hoặc lớp NLA riêng.
2. **Xem và ghi lỗi** theo dạng `khung – bộ phận – triệu chứng`. Xem ở tốc độ thật, chậm ½, và từng khung; ở góc camera gameplay.
3. **Đo** (file 10): trượt chân, xuyên đất, pop, vòng lặp. Con số giúp xác nhận và so trước–sau.
4. **Phân loại**: (A) lỗi kỹ thuật/rig → (B) lỗi cơ học cơ thể → (C) lỗi timing/tư thế → (D) chi tiết/polish. **Sửa theo đúng thứ tự A→D**: polish trên một clip còn trượt chân là phí công.
5. **Tìm nguồn gốc**, không vá triệu chứng: bật motion path / xem từng curve để biết xương nào gây lỗi (lỗi đầu có thể do hông, lỗi bàn tay có thể do vai).
6. Sửa → đo lại → contact sheet trước/sau → báo cáo.

## A. Lỗi kỹ thuật (rig, xoay, IK, dữ liệu)

| Triệu chứng | Nguyên nhân hay gặp | Cách sửa |
|---|---|---|
| Khớp "giật" 1 khung (pop) | Euler nhảy ±180°; quaternion đổi dấu giữa hai key; tay cầm Bezier vượt; IK/FK chuyển đột ngột | Euler: Discontinuity (Euler) Filter. Quaternion: chuẩn hoá dấu (nếu `q[i].dot(q[i-1]) < 0` thì đảo dấu q[i]). Bezier: đổi handle Auto Clamped. IK/FK: blend switch qua 2–4 khung, snap trước khi đổi |
| Gimbal lock (xoay một trục làm hai trục kia trùng nhau, xoay kỳ quặc) | Euler, nhất là vai, hông, cổ tay | Đổi thứ tự xoay phù hợp (trục xoay nhiều nhất đặt ở cuối/giữa tuỳ rig), hoặc dùng quaternion; kiểm tra bằng chế độ Gimbal của gizmo |
| Gối/khuỷu bật (IK pop) khi chân/tay gần duỗi thẳng | IK không có độ cong sẵn để biết hướng gập; chân bị kéo dài quá chiều dài | Rest pose có độ cong nhẹ ở gối/khuỷu; hạ hông vài cm hoặc kéo chân gần lại; dùng IK stretch nhẹ hoặc soft IK nếu rig có |
| Gối/khuỷu lật hướng (flip) | Pole target quá gần khớp, hoặc đi qua mặt phẳng chi | Đặt pole xa khớp, đúng phía trước gối/sau khuỷu; key pole theo chuyển động; kiểm tra pole angle. Thân lật (nằm sấp, lăn, ngã ngửa): pole làm con của hông/ngực trong đoạn đó, không để theo thế giới/root (GameFactory-3A `pole_frame: body`, file 20) |
| Cẳng tay xoắn như giấy kẹo (candy wrapper) | Xoay cổ tay dồn hết vào một xương, không có twist bone | Chia xoay cho twist bone, hoặc giới hạn xoay cẳng tay; tư thế cổ tay bớt vặn |
| Chân trượt khi đang trụ | Bezier tạo arc giữa các key của chân; retarget sai chiều dài chân; tốc độ in-place không khớp code; root motion có nhưng code không dùng | Ghim chân: key thêm/khoá IK trong khoảng tiếp đất (nội suy Constant hoặc key giống nhau với handle phẳng); tìm khung tiếp đất bằng vận tốc chân thấp; Unity: bật Foot IK; khớp tốc độ code |
| Chân duỗi thẳng/kéo về phía đất khi đang nhảy, lộn | Đích IK chân vẫn ở hệ thế giới trong đoạn bay | Trong đoạn bay key đích chân theo thân (con của hông, co lên ~0,5 chiều dài chân); hết đoạn bay đổi lại thế giới trong 1 khung (file 20, file 17) |
| Chân/gối xuyên đất | Chiều cao hông sai sau retarget; rest pose khác (A-pose vs T-pose) | Bù độ cao root/hông theo tỉ lệ chân; sửa offset một lần rồi kiểm tra cả clip |
| Nhân vật lơ lửng | Như trên, hoặc Unity Y không Bake Into Pose / Based Upon sai | Unity: Based Upon Feet; Blender: hạ root |
| Tay không bám vũ khí/vật | Retarget khác tỉ lệ tay; vật gắn sai xương | IK tay về điểm bám trên vật (Two Bone IK / Child Of), hoặc tay cầm là cha của vật trong khoảng cần |
| Xương bị kéo dài/méo dần | Gán ma trận có scale/skew tích luỹ qua nhiều khung | Đặt lại scale = 1 mỗi khung; không key scale khi không cần |
| Rung/nhiễu nhỏ (jitter) | Dữ liệu mocap, nén keyframe | Smooth Keys / F-curve modifier Smooth; hoặc bake thưa (mỗi 2–4 khung) rồi cho Bezier nội suy |
| Đồ đeo/tay xuyên thân | Tư thế không tính đến vật; retarget tỉ lệ khác | Đẩy tay/vai ra; xoay ngực; nếu nhiều clip cùng lỗi → sửa thiết kế (vật nhỏ lại, đổi vị trí) |
| Ngón tay cứng/thẳng hoặc gập ngược | Mixamo thiếu ngón; retarget trục sai | Dùng pose tay từ thư viện; kiểm tra trục cong ngón; giới hạn xoay |
| Hở vòng lặp ở tay/thân dù hông–chân khép (đo bằng `check_loop.py`) | Làm mượt theo thời gian KẸP ở hai đầu clip (`min/max` chỉ số) thay vì vòng tròn; bộ giải IK nhớ khung trước | Clip lặp phải làm mượt với chỉ số modulo chu kỳ. Sửa clip đã dựng: hoà đoạn đuôi về tư thế khung đầu bằng độ lệch cục bộ `q·slerp(1, q_cuối⁻¹q_đầu, smootherstep)` (Nam 2026-11-05: `chuyen_dong/blender_scripts/dong_vong_lap_tay_sung.py`) |
| Tay khoá vào vật (IK) vẫn khựng ở chỗ nối | Lỗi vận tốc nằm ở NGUỒN (thân, tay chính cầm vật, mặt phẳng khuỷu); tay khoá chỉ chép lại | Làm mượt quaternion theo chỉ số modulo chu kỳ ở thân/vai/tay chính + pole, rồi giải lại tay khoá; chỉ làm mượt tay khoá thì lỗi dời sang cẳng tay/bàn tay (T001, Codex) |
| Xương vai/cánh tay vượt giới hạn xoắn sau khi giải IK | IK xoay tối thiểu kế thừa xoắn của tư thế cũ đang sát ngưỡng | Tách swing/twist rồi chặn twist dưới ngưỡng, hoặc xoay pole một góc nhỏ cố định cả chu kỳ quanh trục vai–cổ tay; giữ cổ tay trên vật, không bẻ ngang khuỷu hay ép ngón để bù (T001: WalkFL vai 19 → 0 khung lỗi, WalkBL cánh tay 18 → 11) |
| Làm mượt hông ở chỗ nối làm chân lún thêm | Làm mượt cả clip đổi độ cao/hướng hông ở những khung không cần | Chỉ làm mượt trong vài khung sát chỗ nối, trọng số giảm về 0 (T001: lượt mượt cả clip làm đế giày sâu thêm ~0,8 mm) |
| Ngón tay trụ "gõ" trên súng/vật (co duỗi 40–60° trong một vòng) | Cuộn từng ngón tới khi chạm ở MỖI khung trong khi bàn tay còn trượt trên vật | Khoá bàn tay vào vật theo quan hệ của một khung tốt (IK hai xương, giữ mặt phẳng khuỷu, xoay tối thiểu), dùng MỘT tư thế ngón của khung đó, nới từng ngón (slerp về rest) tới khi xuyên ≤ 1 mm. Chỉ khoá ngón mà không khoá tay thì ngón xuyên tới ~1 cm |

## B. Lỗi cơ học cơ thể (bất hợp lý về vật lý)

| Triệu chứng | Vì sao trông sai | Cách sửa |
|---|---|---|
| Không có trọng lượng (weightless) | Hông không nén khi tiếp đất; không có anticipation trước gắng sức | Thêm khung down (gối khuỵu, hông hạ) sau tiếp đất; anticipation tỉ lệ với độ nặng |
| Mất cân bằng khi đứng yên | Trọng tâm nằm ngoài vùng chân đế | Dời hông về trên chân trụ; hoặc biến nó thành ý đồ (đang ngã, bước cứu) |
| Đứng dậy như bị kéo dây | Trọng tâm còn sau gót khi đẩy lên | Đẩy ngực/hông về trước tới khi trên bàn chân trước, rồi mới lên |
| Vật nặng mà nhẹ tênh | Thân không "gánh", timing nhanh | Hạ trọng tâm, nghiêng thân ngược phía vật, chậm hơn, run nhẹ khi gắng |
| Hông không dẫn | Thân, tay chuyển động trước hông | Dời curve hông sớm hơn 1–3 khung, hoặc dời phần trên trễ lại |
| Tiếp đất quá mềm/quá cứng | Ease sai ở khung chạm | Tăng tốc tới khung chạm (không ease-in), nén nhanh, hồi chậm |
| Trúng đạn mà phản ứng "lịch sự" | Toàn thân phản ứng cùng lúc, hướng sai | Bộ phận trúng đẩy trước theo hướng đạn; phần còn lại trễ; mất cân bằng → bước cứu |
| Đi khập khiễng không thuyết phục | Thời gian trụ hai chân bằng nhau | Rút ngắn thời gian trụ chân đau; hông nhấc phía chân đau; thân nghiêng tránh đau |
| Mũi/gót cày qua sàn khi nhấc/đặt chân (`check_foot_slide.py` báo `cay_dat`) | Bàn chân model dài hơn bàn chân nguồn Mixamo nên cùng góc gập cổ chân thì mũi xuống sâu hơn; lấy cả pitch bàn chân của nguồn | Theo thứ tự của skill rig-it: (1) nâng hông từng khung cho đỉnh thấp nhất nằm đúng mặt đất (*ground clamp*, làm mượt bằng max để không chỗ nào lún), (2) ghim chân trụ bằng IK theo "băng chuyền" đều (*plant/lock feet*), (3) rồi mới sửa gập mũi chân ở pha đẩy; đo lại cho tới khi hết `cay_dat` |
| Cả clip đứng thấp hơn mặt đất vài cm (`muc_dung_cua_clip_cm` < 0) | Retarget lấy pitch bàn chân của nguồn; hông nguồn thấp hơn | Nếu Unity import *Based Upon: Feet* thì phần lún đều được bù trong game — chỉ cần sửa nếu cắt cảnh/Generic; sửa bằng ground clamp ở trên |

## C. Lỗi timing và tư thế

| Triệu chứng | Nguyên nhân | Cách sửa |
|---|---|---|
| Lơ lửng (floaty) | Ease đều mọi nơi; key cách đều; quá nhiều inbetween | Tăng tương phản spacing; rút ngắn đoạn di chuyển, kéo dài đoạn giữ; ease gắt vào va chạm |
| Cứng như robot | Mọi xương đạt cực trị cùng khung; không overlap; nội suy tuyến tính | Dời curve xương con trễ 1–4 khung; thêm overshoot & settle; Bezier |
| Đối xứng (twinning) | Hai tay/chân cùng góc, cùng lúc | Lệch thời gian 1–3 khung và lệch biên độ; xoay hông/vai nhẹ |
| Đứng hình chết (dead hold) | Hai key giống hệt nhau | Moving hold: trôi 1–3%, thở, chớp, đổi trọng tâm |
| Không đọc được hành động | Silhouette rối; tư thế không rõ line of action; quá nhanh | Đổi góc/tư thế cho silhouette rõ; giữ tư thế chính lâu hơn 4–8 khung; cường điệu |
| Nhịp đều đều (mocap) | Mocap không có điểm nhấn | Retime: nhanh hơn ở hành động, giữ lâu ở khoảnh khắc chính; đẩy 2–3 tư thế then chốt |
| Mọi thứ chuyển động liên tục, rối | Thiếu chỗ nghỉ | Thêm hold ngắn trước/sau hành động chính |
| Đường đi không cong (arc gãy) | Nội suy tuyến tính trong không gian thế giới; IK đổi hướng | Thêm breakdown đặt điểm giữa trên arc; xem motion path |

## D. Lỗi khi vào Unity

| Triệu chứng | Nguyên nhân | Cách sửa |
|---|---|---|
| Chân trượt / lệch sau retarget Humanoid | Muscle retarget không đặt chân chính xác | Bật **Foot IK** trên state (theo Unity Issue Tracker); kiểm tra trước đó chân có thẳng mặt đất ở rest pose |
| Nhân vật trôi dần trong idle | XZ không Bake Into Pose | Idle: Bake Into Pose XZ & Rotation |
| Nhân vật xoay dần sau mỗi vòng | Rotation không bake, đầu–cuối lệch hướng | Bake Rotation; sửa hướng cuối clip = đầu |
| Giật ở điểm nối vòng lặp | Khung đầu/cuối lệch; cắt clip lệch một khung; lớp sửa tay/súng không key lại khung cuối | Đo bằng `scripts/check_loop.py` (chỉ ra đúng xương lệch); đèn loop match phải xanh; sửa pose cuối = đầu; bật Loop Pose nếu lệch nhỏ |
| Giật khi chuyển clip | Pose đầu/cuối khác nhau xa; transition quá ngắn; Exit Time sai | Pose chung; transition 0,1–0,25 s; kiểm tra Has Exit Time và Interruption |
| Chân "trượt băng" trong blend tree | Clip lệch pha chân; ngưỡng tốc độ sai | Đồng bộ pha (chân trái chạm ở cùng normalized time); đặt ngưỡng = tốc độ thật của clip |
| Tay không bám súng trong game dù Blender đúng | Humanoid retarget làm lệch tay; vũ khí gắn sai xương | Two Bone IK (Animation Rigging) cho tay trước bám ốp lót tay; hoặc Generic cho nhân vật đó |
| Gối/khuỷu/vai khác Blender | Giới hạn muscle Humanoid cắt góc, twist không giữ | Chỉnh muscle limits trong Avatar; giảm tư thế cực đoan |
| Clip chạy nhanh/chậm khác Blender | fps nhập khác; cắt khung sai | Kiểm tra fps xuất/nhập và khung bắt đầu–kết thúc |

## E. Sửa nhanh bằng script (Blender) — ý tưởng
- **Ghim chân**: tìm các đoạn tiếp đất (độ cao chân thấp + vận tốc thấp), đặt vị trí IK chân = vị trí lúc bắt đầu đoạn, key Constant hoặc handle phẳng trong đoạn, blend 2 khung ở hai đầu.
- **Chuẩn hoá dấu quaternion** cho mọi xương trước khi sửa curve.
- **Overlap tự động**: dời curve đầu/tay/ngón 1–3 khung, rồi kiểm tra không phá tư thế quan trọng.
- **Đóng vòng lặp**: thay vài khung cuối bằng blend dần về pose khung đầu (rig-it dùng 6 khung: `--loop-blend 6`; làm SAU bước ghim chân vì ghim chân có thể mở lại chỗ nối). Clip có lớp sửa (NLA additive) thì lớp sửa cũng phải có key khung cuối = khung đầu — `check_loop.py` báo lệch ở tay/ngón mà hông khớp là dấu hiệu lớp sửa chưa đóng vòng.
- **Giảm nhiễu**: bake mỗi 2 khung + Bezier, hoặc modifier Smooth trên curve nhiễu.
- Luôn chạy trên bản sao bằng `blender --background`, đo trước/sau, xuất contact sheet.

## Khoá học/tài liệu về lỗi và sửa animation
- Animation Mentor blog — gimbal lock và cách tránh: https://animationmentor.com/?p=39005
- Cascadeur — polishing, sửa chân trượt: https://cascadeur.com/help/animation/polishing
- MocapOnline — dọn mocap trong Blender (chân trượt, nhiễu): https://mocaponline.com/blogs/mocap-news/mocap-data-cleanup-workflow ; debug animation: https://mocaponline.com/blogs/mocap-news/animation-debugging-troubleshooting
- Reallusion — mocap animation training (jitter, ổn định bước chân, chống trượt): https://www.reallusion.com/iclone/maya-motionbuilder-alternative/mocap-animation-courses.html
- Unity Issue Tracker — Foot IK cho chân trượt khi retarget: https://issuetracker.unity3d.com/issues/feet-slide-and-misalign-when-playing-retargeted-animations
- Epic — chống trượt chân bằng IK Retargeter (velocity planting, tham khảo cách nghĩ): https://dev.epicgames.com/documentation/unreal-engine/fix-foot-sliding-with-ik-retargeter-in-unreal-engine
- Blender Nation — tránh pop trong chuỗi IK: https://www.blendernation.com/2017/11/27/avoiding-bone-poping-ik-chains/
- Wayline — lỗi animation thường gặp trong game: https://www.wayline.io/blog/animation-bugs-fixes
- theorcdev/skills — skill `rig-it` (bảng cổng kiểm tra trên bản FBX import lại, thứ tự polish: posture-relax → ground-clamp → plant-feet → lock-feet → hand-guard → loop-blend): https://github.com/theorcdev/skills/tree/main/game-dev/rig-it (script viết cho Blender 4.5, dùng `action.fcurves` — không chạy thẳng trên 5.x)
- EL4CTEO/blender-skills — skill `blender-animation`: `loop_check.py` (pop/hitch ở chỗ nối), `retarget.py`, `bake_action.py`, viết cho Blender 5.2: https://github.com/EL4CTEO/blender-skills/tree/main/skills/blender-animation

## Mép nối bàn tay–ống tay áo bị hở/lởm chởm (C1, 26/10/2026)
- Kiểm lưới sau Mask/Armature, không chỉ lưới gốc: Mask ẩn nắm tay có thể để nhiều biên hở dù mesh gốc kín.
- Chỉ sửa mép sau khi có phép sửa mesh. Dọn biên ở cổ tay, giữ vòng liên tục, nối mặt bằng Bridge Edge Loops khi phù hợp; áo và da có thể chồng kín ở mép, không cần hàn toàn nhân vật.
- Giữ rig/rest pose và trọng số đỉnh ngoài vùng sửa; đỉnh mới kế thừa nhóm xương lân cận. Kiểm đưa tay, gập cổ tay và buông ở nhiều góc. Không dùng smoothing để che lỗi biên thiếu mặt.
- Nguồn đã đọc qua lập chỉ mục: Blender Manual Bridge Edge Loops (5.0): https://docs.blender.org/manual/id/5.0/modeling/meshes/editing/edge/bridge_edge_loops.html ; Editing Normals (4.5): https://docs.blender.org/manual/id/4.5/modeling/meshes/editing/mesh/normals.html . Mở trực tiếp bản 5.1 báo 402, không tuyên bố đã đọc trực tiếp.
- Hình video đã đối chiếu tại 0:10: Blender Secrets, Hand Topology Animation: https://www.youtube.com/watch?v=2knh1quR_OE . Chỉ dùng minh họa vòng lưới, chưa xem hết/chưa học skinning từ video.

## Khuỷu "ngược khớp" dù góc gập đúng (29/11, giám đốc bắt lỗi trong Blender)
- Triệu chứng: tay IK trông như bẻ ngược, vồng lên; số đo góc gập (30°/20°, không dấu) và trục gập vẫn "đúng".
- Nguyên nhân: pole_angle đặt theo thói quen (−90°) → cánh tay trên cuộn sai, MỎM KHUỶU CHĨA LÊN/VÀO TRONG (đo: lên 0,93) thay vì xuống/ra ngoài.
- Cách sửa: đừng đoán pole_angle; quét −180..180 (bước 15°) và chọn giá trị cho (1) gập đúng chiều — dấu góc quanh trục bản lề lúc nghỉ; (2) mỏm khuỷu chĩa về pole (cos ≥ 0,99). Sau sửa: xuống 0,68 / ra ngoài 0,65.
- Luôn báo cáo HƯỚNG mỏm khuỷu (lên/ra ngoài) cùng góc gập; một con số góc không đủ để nói khuỷu đúng.
