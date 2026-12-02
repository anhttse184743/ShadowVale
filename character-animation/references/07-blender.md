# Blender (5.x) cho animation

## Công cụ chính
- **Dope Sheet / Action Editor**: dời, scale timing hàng loạt; đổi loại key (keyframe/breakdown/extreme) để đánh dấu ý đồ.
- **Graph Editor**: chỉnh spacing; handle types (Auto Clamped mặc định, Vector cho gãy góc, Free/Aligned cho overshoot); Normalize để so nhiều curve; modifier Cycles cho vòng lặp; Channel ▸ Discontinuity (Euler) Filter để dọn pop do Euler.
- **NLA Editor**: xếp chồng action (strip), scale/repeat, lớp Additive để sửa mocap mà không phá clip gốc, blend in/out.
- **Timeline**: Only Keyframes from Selected Channels; Playback "Every frame" vs real-time.
- **Motion Paths** (Pose ▸ Motion Paths): kiểm tra arc và spacing.
- **Pose Library / Asset Browser**: lưu tư thế tay, mặt, tư thế chung để tái dùng.
- **Breakdowner** (Pose ▸ In-Betweens ▸ Breakdowner, phím Shift+E; Push/Relax ở cùng menu): tạo breakdown nghiêng về key trước/sau (favoring).
- **IK/FK**: Rigify và Auto-Rig Pro có switch IK/FK + snap. Chân khi tiếp đất dùng IK; tay vung tự do FK; tay bám vật IK + Child Of/Armature constraint.
- **Interpolation**: T trong Graph/Dope Sheet. Blocking: Constant. Spline: Bezier.

## Quaternion vs Euler
- Mixamo/FBX nhập vào thường xoay quaternion. Quaternion không bị gimbal nhưng curve W/X/Y/Z khó đọc tay.
- Euler dễ chỉnh trong graph nhưng có gimbal và nhảy ±180° (dọn bằng Euler filter).
- Khi trộn hai quaternion bằng script: nếu `q1.dot(q2) < 0` thì đổi dấu q2 trước khi slerp, nếu không sẽ xoay vòng dài.

## API bpy ở Blender 5.x — F-curve nằm trong channelbag
Từ Blender 4.4 action có **slot**; Blender 5.0 **bỏ** `Action.fcurves` / `Action.groups`. F-curve nằm trong channelbag theo slot (tài liệu: docs.blender.org/api/5.0 — `ActionChannelbag`, change log 5.0).

```python
import bpy
from bpy_extras import anim_utils

obj = bpy.data.objects["Player_Rig"]
ad = obj.animation_data or obj.animation_data_create()
act = ad.action
if act.slots and ad.action_slot is None:
    ad.action_slot = act.slots[0]          # gán slot, nếu không action không có tác dụng

# Lấy channelbag (kiểm tra hàm có tồn tại ở bản cài: hasattr(anim_utils, ...))
cb = anim_utils.action_get_channelbag_for_slot(act, ad.action_slot)
for fc in cb.fcurves:
    print(fc.data_path, fc.array_index, len(fc.keyframe_points))

# Cách khác: act.layers[0].strips[0].channelbag(ad.action_slot)
# Thêm F-curve: cb.fcurves.new(data_path, index=0, group_name="Hips")  (5.0 có group_name)
# keyframe_insert trên pose bone vẫn dùng được và tự tạo channelbag.
```
Luôn thử nhanh trên bản cài trước khi viết script lớn (in `dir(anim_utils)`, `bpy.app.version`).

## Thao tác script hữu ích
- **Dời overlap**: với mọi `keyframe_points` của curve xương con, `kp.co.x += n; kp.handle_left.x += n; kp.handle_right.x += n`.
- **Đổi nội suy**: `kp.interpolation = 'CONSTANT' | 'BEZIER' | 'LINEAR'`; `kp.handle_left_type = 'AUTO_CLAMPED'`.
- **Bake** (giảm key mocap): `bpy.ops.nla.bake(frame_start, frame_end, step=2, only_selected=False, visual_keying=True, clear_constraints=..., bake_types={'POSE'})`, rồi xoá key thừa.
- **Đo vị trí thế giới của xương**: `obj.matrix_world @ pbone.head` (sau khi `scene.frame_set(f)`), dùng cho kiểm tra trượt chân, arc.
- **Chạy nền**: `blender --background --factory-startup file.blend --python script.py -- tham_so` (tham số sau `--` lấy qua `sys.argv[sys.argv.index("--")+1:]`).

## Kết xuất để duyệt
- Contact sheet: render ảnh nhỏ mỗi N khung (Workbench, nền phẳng, camera cố định) rồi ghép lưới bằng PIL; ghi số khung lên ảnh.
- Nhiều góc: chính diện, nghiêng, 3/4, góc camera gameplay.
- Viewport playblast (View ▸ Viewport Render Animation) cho video nhanh.

## Xuất FBX cho Unity
- Scale: Apply Scalings "FBX Units Scale"; Forward −Z, Up Y (mặc định thường ổn cho Unity); Armature: bỏ "Add Leaf Bones"; Bake Animation bật; "NLA Strips"/"All Actions" tuỳ cách tổ chức (mỗi action thành một clip).
- Tắt "Only Deform Bones" nếu cần xương điều khiển; với Humanoid chỉ cần xương deform.
- Kiểm tra lại trong Unity: tỉ lệ, hướng, tên clip.
