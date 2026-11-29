import bpy,json
from pathlib import Path
from mathutils import Vector
rows=[]
for f in [49,88,114,125]:
 bpy.context.scene.frame_set(f);bpy.context.view_layer.update();n=bpy.data.objects['Player_Rig'];h=bpy.data.objects['Hung_Rig']
 row={'frame':f,'Nam':{b.name:list(n.matrix_world@b.head) for b in n.pose.bones if 'RightHand' in b.name},'Hung':{name:list(h.matrix_world@h.pose.bones[name].head) for name in ['LeftArm','LeftForeArm','LeftHand','RightLeg','RightFoot']}}
 rows.append(row)
Path('Docs/Reviews/C1_Unity_20261026/contact-probe.json').write_text(json.dumps(rows,indent=2))
