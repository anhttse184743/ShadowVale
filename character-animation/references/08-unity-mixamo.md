# Unity (6.x) & Mixamo

## Import clip
- **Rig**: Humanoid (retarget giữa nhân vật, dùng IK có sẵn, muscle) hoặc Generic (giữ nguyên xương, cần cho xương phụ/đạo cụ). Humanoid không giữ twist bone riêng và xương ngoài avatar → cần Generic hoặc xử lý riêng nếu vật đạo cụ có animation.
- Avatar: tạo từ model, hoặc "Copy From Other Avatar" để mọi clip dùng chung avatar của nhân vật.
- **Animation tab**: cắt clip theo khung; Loop Time; Loop Pose; đèn xanh "loop match" báo đầu–cuối khớp.
- **Root Transform** (theo tài liệu Unity 6 về Root Motion):
  - Rotation – Bake Into Pose: khi hướng đầu/cuối giống nhau (đi/chạy thẳng). Based Upon: Body Orientation (mặc định, hợp mocap) hoặc Original (hợp clip key tay).
  - Position Y – Bake Into Pose: hầu hết clip; tắt cho nhảy. Based Upon Feet giảm "lơ lửng" khi blend.
  - Position XZ – Bake Into Pose: idle và clip in-place để không trôi.
- Animation Events: tiếng bước, nổ súng, cửa sổ huỷ, bật/tắt hitbox.
- Curves: thêm curve tuỳ ý (ví dụ trọng số IK tay trái) đọc bằng `Animator.GetFloat`.

## Animator Controller
- **State machine**: mỗi state một clip/blend tree. Transition: Has Exit Time (chờ clip xong) cho hành động một lần; bỏ Exit Time cho chuyển theo input. Transition Duration 0,1–0,25 s là điểm xuất phát. Interruption Source cho phép ngắt giữa chừng.
- **Blend Tree**: 1D (tốc độ: idle–đi–chạy) hoặc 2D Freeform Directional (8 hướng). Các clip phải đồng pha chân theo normalized time.
- **Layers + Avatar Mask**: layer thân trên (nạp đạn, ngắm) override lên locomotion; Additive cho thở/giật.
- **Animation Rigging package**: Two Bone IK (tay bám súng), Multi-Aim (đầu/ngực nhìn mục tiêu), Damped Transform (overlap thủ tục). Humanoid còn có `OnAnimatorIK` + `SetIKPosition`.
- **Khớp tốc độ in-place**: tốc độ code (m/s) = quãng đường chân trụ lùi so với hông trong một chu kỳ ÷ thời gian chu kỳ. Lệch → trượt chân.

## Điều khiển Animator bằng code — bẫy hay gặp
Mỗi bẫy dưới đây đều làm clip đúng trong Blender mà sai trong game, và thường không báo lỗi gì.
- **IK không chạy**:
  - `SetIKPosition`/`SetIKRotation`/`SetLookAt*` chỉ có tác dụng bên trong `OnAnimatorIK(int layer)`.
  - Avatar phải là Humanoid.
  - Layer đó phải bật **IK Pass**. Trong file `.controller` là `m_IKPass: 1`; kiểm bằng grep trước khi viết code IK.
  - Trọng số IK không tự về 0: lerp nó về 0 khi thả, nếu không tay sẽ bị kẹt ở đích cũ.
- **`CrossFade` và `CrossFadeInFixedTime` khác đơn vị**:
  - `CrossFade(state, 0.2f)` là 20% độ dài state, không phải 0,2 s. Clip càng dài thì chuyển càng chậm.
  - Muốn tính bằng giây thì dùng `CrossFadeInFixedTime`. Cả hai hàm đều nhận thêm tham số thời điểm bắt đầu: `CrossFade` theo tỉ lệ, `CrossFadeInFixedTime` theo giây. Dùng tham số này để vào giữa một clip, ví dụ vào clip chết đúng khung đã quỳ.
- **Trigger "dính"**:
  - Trigger được bật cho tới khi một transition dùng nó. Nếu lúc đó không có transition nào thỏa, nó nằm chờ rồi nổ muộn ở chỗ không ngờ.
  - Gọi `ResetTrigger` khi huỷ hành động.
  - Trạng thái kéo dài (đang quỳ, đang ngắm) thì dùng Bool, không dùng Trigger.
- **Đọc state giữa lúc chuyển tiếp**:
  - Trong lúc chuyển, `GetCurrentAnimatorStateInfo` vẫn trả state đang rời đi. Kiểm `IsInTransition(layer)` rồi đọc `GetNextAnimatorStateInfo`.
  - Muốn biết clip đã xong thì đọc `normalizedTime` mỗi khung, đừng chờ `WaitForSeconds(info.length)`: độ dài thay đổi theo tốc độ state và blend tree, và chờ theo giờ là bẫy khi chạy test batch.
- **Root motion và code cùng di chuyển một transform**:
  - Bật Apply Root Motion trong khi NavMeshAgent hay code cũng dời transform → trượt hoặc đứng ì. Chọn một bên.
  - Khi code/agent di chuyển (như lính của dự án), clip phải Bake Into Pose cả ba trục. Lúc đó độ dời của hông nằm trong tư thế, nên chân không trượt khi quỳ hay bước tại chỗ.
- **Layer Additive lệch cả người**:
  - Additive lấy **khung đầu của clip** làm tư thế gốc, trừ khi bật *Additive Reference Pose* (chọn khung) trong tab Animation của clip.
  - Khung đầu không trung tính (đang nghiêng, đang giơ tay) thì phần lệch đó cộng vào mọi tư thế bên dưới.
- **Tên tham số sai thì không báo lỗi**:
  - Gõ sai tên trong `SetBool("Kneling", …)` thì không có gì xảy ra. Cache `Animator.StringToHash` thành hằng số, hoặc kiểm tham số có trong `animator.parameters` trước khi đặt.
  - Tham số liên tục (tốc độ) đặt kèm `SetFloat(hash, value, dampTime, Time.deltaTime)` để blend tree không giật theo từng khung input.

## Mixamo
- Cài đặt tải (theo quy ước dự án): FBX Binary, Without Skin, 30 fps, Keyframe Reduction none, "In Place" với locomotion.
- Lỗi điển hình cần sửa: chân trượt nhẹ, vai nhún cao, tay thiếu ngón/ngón cứng, không bám vũ khí, khuỷu vặn, xuyên đồ đeo, timing đều đều thiếu điểm nhấn, tư thế "trung tính" thiếu tính cách.
- Retarget sang rig riêng: map xương (mixamorig:Hips → Hips ...), so sánh rest pose (T-pose vs A-pose) và bù xoay; kiểm tra tỉ lệ chân để tránh trượt (stride theo chiều dài chân).
- Cách tính không phụ thuộc bone roll: `dich_thegioi = (tu_the_nguon @ rest_nguon⁻¹) @ rest_dich` rồi đổi về xoay cục bộ qua cha đã tạo dáng; sau đó kiểm đủ 5 chuỗi, khoảng khung và fps giữ nguyên (file 20 mục 2, `check_clip_integrity.py --source-action`).
- Xem Mixamo là **reference/nền** rồi sửa lớp trên (file 04).
