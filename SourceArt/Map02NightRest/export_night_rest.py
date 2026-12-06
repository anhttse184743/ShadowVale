"""Run with Blender 5.3: blender -b --python this_file -- REVIEW.blend OUT.bytes."""

import gzip
from pathlib import Path
import struct
import sys

import bpy
import numpy as np
from mathutils import Vector


def actor_points(rig, spine, neck):
    def point(name):
        return rig.matrix_world @ rig.pose.bones[name].head

    def axes(name):
        bone = rig.pose.bones[name]
        rest = (rig.matrix_world @ bone.bone.matrix_local).to_quaternion()
        offset = (rig.matrix_world @ bone.matrix).to_quaternion() @ rest.inverted()
        return offset @ Vector((0, -1, 0)), offset @ Vector((0, 0, 1))

    head_forward, head_up = axes('Head')
    forward, up = axes('Hips')
    result = [point('Hips'), forward, up, point(spine), point(neck), point('Head'), head_forward, head_up]
    for side in ('Left', 'Right'):
        result.extend(point(side + name) for name in (
            'Arm', 'ForeArm', 'Hand', 'Hand_end', 'UpLeg', 'Leg', 'Foot', 'ToeBase'
        ))
    return result


def quantize(vectors):
    # The mat is +X beside Hùng, +Y up, +Z toward his head in Unity.
    values = np.rint(np.asarray(vectors)[:, (0, 2, 1)] * 1000)
    if not np.isfinite(values).all() or abs(values).max() > 32767:
        raise ValueError('A sample is out of range')
    return values.astype('<i2').tobytes()


source, output = (Path(arg).absolute() for arg in sys.argv[sys.argv.index('--') + 1:])
bpy.ops.wm.open_mainfile(filepath=str(source), load_ui=False, use_scripts=False)
scene = bpy.context.scene
assert scene.frame_start == 1 and scene.frame_end == 450 and scene.render.fps == 30
hung, nam, blanket = [bpy.data.objects[name] for name in ('Hung_Rig', 'Nam_Rig', 'Chan_Nam_dap_cho_Hung')]
for modifier in blanket.modifiers:
    modifier.show_viewport = False
columns = len({round(vertex.co.x, 5) for vertex in blanket.data.vertices})
rows = len(blanket.data.vertices) // columns
assert columns == 21 and rows == 33
values = np.empty(rows * columns * 3, dtype=np.float32)
payload = bytearray(struct.pack('<4sHHHH', b'NR02', 30, scene.frame_end, rows, columns))
for frame in range(1, scene.frame_end + 1):
    scene.frame_set(frame)
    payload.extend(quantize(actor_points(hung, 'Spine', 'neck')))
    payload.extend(quantize(actor_points(nam, 'Spine2', 'Neck')))
    evaluated = blanket.evaluated_get(bpy.context.evaluated_depsgraph_get())
    mesh = evaluated.to_mesh()
    mesh.vertices.foreach_get('co', values)
    evaluated.to_mesh_clear()
    # Rows run from the foot end to the held edge in Unity.
    payload.extend(quantize(values.reshape(rows, columns, 3)[::-1].reshape(-1, 3)))
output.parent.mkdir(parents=True, exist_ok=True)
output.write_bytes(gzip.compress(payload, compresslevel=9, mtime=0))
