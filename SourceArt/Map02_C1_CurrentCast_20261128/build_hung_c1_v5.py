import bpy, math, json, os, re
from mathutils import Vector, Quaternion, Matrix
ROOT=r'G:\game\Capstone\ShadowVale'
OUT=os.path.join(ROOT,'SourceArt/Map02_C1_CurrentCast_20261128')
os.makedirs(OUT,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT,'Assets/_Project/Art/Characters/NPCs/Hung_Meshy/Hung_V119_model_va_clip.fbx'))
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE');rig.name='Hung_Current_Rig'
calibration=open(os.path.join(ROOT,'Assets/_Project/Map01/Resources/Characters/Map01ActorAssets.asset')).read()
number=lambda name:float(re.search(r'\b'+name+r':\s*([-\d.]+)',calibration).group(1))
runtime_scale=number('namHeight')/number('hungHeight');runtime_offset=-number('hungSole')*runtime_scale
rig.animation_data_clear();rig.scale*=.9563953*runtime_scale
bpy.context.view_layer.objects.active=rig;rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for side in ['Left','Right']:
    rig.data.edit_bones[side+'ForeArm'].tail=rig.data.edit_bones[side+'Hand'].head
    rig.data.edit_bones[side+'Arm'].tail=rig.data.edit_bones[side+'ForeArm'].head
bpy.ops.object.mode_set(mode='OBJECT')
for p in rig.pose.bones:p.matrix_basis=Matrix.Identity(4)
bpy.context.view_layer.update()
sc=bpy.context.scene;sc.render.fps=30;sc.frame_start=1;sc.frame_end=262
rest={p.name:(rig.matrix_world@p.bone.matrix_local).copy() for p in rig.pose.bones}
assert rest['Head'].translation.z-rest['Hips'].translation.z>.3
names=[p.name for p in rig.pose.bones]
def Q(q):return [q.x,q.y,q.z,q.w]
def V(v):return [float(x) for x in v]
def ctrl(name,position):
    o=bpy.data.objects.new(name,None);sc.collection.objects.link(o);o.empty_display_type='SPHERE';o.empty_display_size=.055;o.location=position;return o
def key(o,t,pos,rot=None):
    f=1+t*30;o.location=pos;o.keyframe_insert('location',frame=f)
    if rot is not None:
        o.rotation_mode='QUATERNION'
        if hasattr(o,'_last_q'):pass
        previous=o.rotation_quaternion.copy()
        if previous.dot(rot)<0:rot=-rot
        o.rotation_quaternion=rot;o.keyframe_insert('rotation_quaternion',frame=f)
hip=ctrl('CTRL_Pelvis',rest['Hips'].translation);hip.rotation_mode='QUATERNION';hip.scale=(.9563953*runtime_scale,)*3
c=rig.pose.bones['Hips'].constraints.new('COPY_TRANSFORMS');c.target=hip;c.owner_space='WORLD';c.target_space='WORLD'
ends={};poles={};constraints={}
for side in ['Left','Right']:
    for limb,lower,end in [('Foot',side+'Leg',side+'Foot'),('Hand',side+'ForeArm',side+'Hand')]:
        name=side+limb;ends[name]=ctrl('CTRL_'+name,rest[end].translation);poles[name]=ctrl('POLE_'+name,(.5 if side=='Left' else -.5,-.4,.5))
        ik=rig.pose.bones[lower].constraints.new('IK');ik.target=ends[name];ik.pole_target=poles[name];ik.chain_count=2;ik.use_stretch=False;ik.iterations=250;constraints[name]=ik
        turn=rig.pose.bones[end].constraints.new('COPY_ROTATION');turn.target=ends[name];turn.owner_space='WORLD';turn.target_space='WORLD'
def hand_q(side,direction,normal):
    h=rest[side+'Hand'];p=h.translation
    finger=(rest[side+'HandMiddle1'].translation-p).normalized()
    across=(rest[side+'HandIndex1'].translation-rest[side+'HandPinky1'].translation).normalized()
    n=finger.cross(across).normalized()
    direction=Vector(direction).normalized();normal=Vector(normal).normalized()
    align=finger.rotation_difference(direction);a=align@n
    a=(a-direction*a.dot(direction)).normalized();b=(normal-direction*normal.dot(direction)).normalized()
    angle=math.atan2(direction.dot(a.cross(b)),max(-1,min(1,a.dot(b))))
    return Quaternion(direction,angle)@align@h.to_quaternion()
def foot_q(side,pitch=0):return Quaternion((1,0,0),math.radians(pitch))@rest[side+'Foot'].to_quaternion()
# Pelvis and planted contacts are authored in the real landing frame (metres, Z up, forward -Y).
# The rear foot stays on the last lower tread while the supporting knee reaches the upper landing.
keys=[
 # time, hipY, hipZ, torso bend, left ankle Y/Z, right ankle Y/Z, left wrist position
 (0,.08,.76,6,(.22,-.050),(.25,-.050),(.31,.02,.91)),
 (.25,-.025,.78,13,(-.12,.160),(.12,.000),(.34,-.18,1.09)),
 (.55,-.13,.77,36,(-.43,.160),(.13,.100),(.33,-.48,.71)),
 (.82,-.29,.57,69,(-.72,.160),(.02,.230),(.32,-.75,.27)),
 (1.02,-.36,.415,85,(-.72,.160),(-.08,.160),(.33,-.83,.080)),
 (1.22,-.36,.415,85,(-.72,.160),(-.08,.160),(.33,-.83,.080)),
 (2.75,-.36,.415,85,(-.72,.160),(-.08,.160),(.33,-.83,.080)),
 (3.12,-.37,.49,65,(-.72,.160),(-.08,.160),(.35,-.73,.42)),
 (3.55,-.43,.65,45,(-.72,.160),(-.18,.260),(.37,-.80,.74)),
 (4.15,-.56,.85,23,(-.72,.160),(-.46,.240),(.33,-.86,1.07)),
 (4.75,-.65,.99,8,(-.72,.160),(-.50,.160),(.20,-.92,1.18)),
 (5.30,-.65,.99,5,(-.72,.160),(-.50,.160),(.16,-.92,1.16)),
 (8.70,-.65,.99,5,(-.72,.160),(-.50,.160),(.16,-.92,1.16))]
for t,y,z,bend,lf,rf,lh in keys:
    hip_pitch=max(5,bend-10)
    hipq=Quaternion((1,0,0),math.radians(hip_pitch))@rest['Hips'].to_quaternion()
    key(hip,t,(.02 if .75<t<3.2 else 0,y,z),hipq)
    up=Quaternion((1,0,0),math.radians(bend))@Vector((0,0,1))
    front=Quaternion((1,0,0),math.radians(bend))@Vector((0,-1,0))
    abdomen=Vector((0,y,z))+up*.18+front*.14+Vector((.04,0,0))
    key(ends['RightHand'],t,abdomen,hand_q('Right',(1,0,0),-front))
    plant=min(1,max(0,(t-.55)/.45))*(1-min(1,max(0,(t-2.75)/.65)))
    air=hand_q('Left',(0,0,-1),(0,-1,0)).slerp(hand_q('Left',(-.7,-.7,0),(0,0,-1)),max(0,min(1,(t-3.12)/1.63)));ground=hand_q('Left',(0,-1,0),(0,0,-1))
    key(ends['LeftHand'],t,lh,air.slerp(ground,plant))
    key(ends['LeftFoot'],t,(.105,lf[0],lf[1]),foot_q('Left',25 if .20<t<.3 else 15 if .5<t<.6 else 0))
    key(ends['RightFoot'],t,(-.105,rf[0],rf[1]),foot_q('Right',-12 if t<4.2 else 0))
    key(poles['LeftHand'],t,(.55,y-.25,max(.22,z-.10)) if t<3.2 else (.38,y-.08,z+.26))
    key(poles['RightHand'],t,(-.40,y-.06,max(.22,z-.10)))
    key(poles['LeftFoot'],t,(.17,y-.50,z+.15))
    key(poles['RightFoot'],t,(-.17,y-.48,.08 if .75<t<3.6 else z*.5))
    for b in ['Spine02','Spine01','Spine']:
        pb=rig.pose.bones[b];axis=rest[b].to_quaternion().inverted()@Vector((1,0,0))
        pb.rotation_mode='QUATERNION';pb.rotation_quaternion=Quaternion(axis,math.radians((bend-hip_pitch)/3));pb.keyframe_insert('rotation_quaternion',frame=1+t*30)
    for pb in rig.pose.bones:
        if 'Hand' in pb.name and any(d in pb.name for d in ['Thumb','Index','Middle','Ring','Pinky']):
            curl=3 if pb.name.startswith('Left') and plant>.9 else 17
            pb.rotation_mode='QUATERNION';pb.rotation_quaternion=Quaternion((1,0,0),math.radians(curl));pb.keyframe_insert('rotation_quaternion',frame=1+t*30)
def curves(obj):
    if not obj.animation_data or not obj.animation_data.action:return []
    act=obj.animation_data.action
    if hasattr(act,'fcurves'):return act.fcurves
    result=[]
    for layer in act.layers:
        for strip in layer.strips:
            bag=strip.channelbag(obj.animation_data.action_slot)
            if bag:result.extend(list(bag.fcurves))
    return result
for ob in [rig,hip]+list(ends.values())+list(poles.values()):
    for fc in curves(ob):
        for k in fc.keyframe_points:k.interpolation='BEZIER';k.handle_left_type=k.handle_right_type='AUTO_CLAMPED'
# Calibrate each pole on the bent contact pose so knees and elbows use the intended anatomical plane.
sc.frame_set(32);bpy.context.view_layer.update()
ideals={'LeftFoot':Vector((.11,-.65,.50)),'RightFoot':Vector((-.11,-.45,.08)),
        'LeftHand':Vector((.31,-.55,.30)),'RightHand':Vector((-.28,-.32,.31))}
calibration={}
for name,ik in constraints.items():
    bone=(name[:4] if name.startswith('Left') else 'Right')+('Leg' if name.endswith('Foot') else 'ForeArm')
    best=None
    for angle in [i*math.pi/12 for i in range(-12,13)]:
        ik.pole_angle=angle;bpy.context.view_layer.update();point=rig.matrix_world@rig.pose.bones[bone].head
        error=(point-ideals[name]).length
        if best is None or error<best[0]:best=(error,angle)
    ik.pole_angle=best[1];calibration[name]={'degrees':math.degrees(best[1]),'error':best[0]}
print('POLE_CALIBRATION',calibration,flush=True)
# Check skin surfaces, not only bone pivots. The game scales/lifts the cast; this scene uses that exact calibration.
body_mesh=next(o for o in bpy.data.objects if o.type=='MESH' and any(m.type=='ARMATURE' and m.object==rig for m in o.modifiers))
groups={g.name:g.index for g in body_mesh.vertex_groups}
def indices_for(names):
    wanted={groups[n] for n in names if n in groups}
    return [v.index for v in body_mesh.data.vertices if sum(g.weight for g in v.groups if g.group in wanted)>.45]
surface_indices={side:indices_for([side+'Foot',side+'ToeBase']) for side in ['Left','Right']}
surface_indices['palm']=indices_for(['LeftHand','LeftHandIndex1','LeftHandIndex2','LeftHandMiddle1','LeftHandMiddle2','LeftHandPinky1'])
def skin_min(indices):
    ev=body_mesh.evaluated_get(bpy.context.evaluated_depsgraph_get());mesh=ev.to_mesh()
    try:return min((ev.matrix_world@mesh.vertices[i].co).z for i in indices)
    finally:ev.to_mesh_clear()
surface_report=[]
for t,*unused in keys:
    f=1+t*30;sc.frame_set(int(f),subframe=f-int(f));bpy.context.view_layer.update()
    for side in ['Left','Right']:
        floor=0 if side=='Left' and t>0 else -.21
        if side=='Right':floor=-.21 if t<.75 else .07 if t<1 else .10 if 3.3<t<4.5 else 0
        if side=='Left' and .5<t<.6:floor=.045
        if side=='Right' and .2<t<.7:floor+=.12
        for repeat in range(3):
            bpy.context.view_layer.update();delta=floor+.003-skin_min(surface_indices[side]);ends[side+'Foot'].location.z+=delta
            ends[side+'Foot'].keyframe_insert('location',index=2,frame=f)
        bpy.context.view_layer.update();surface_report.append({'t':t,'part':side+'Foot','floor':floor,'min':skin_min(surface_indices[side])})
    if 1<=t<=2.8:
        for repeat in range(3):
            bpy.context.view_layer.update();delta=.003-skin_min(surface_indices['palm']);ends['LeftHand'].location.z+=delta;ends['LeftHand'].keyframe_insert('location',index=2,frame=f)
        bpy.context.view_layer.update();surface_report.append({'t':t,'part':'LeftPalm','floor':0,'min':skin_min(surface_indices['palm'])})
# Distribute the final wrist roll along the live sleeve's actual twist bones.
# These bones are not included by an arm IK constraint: leaving them at rest wrings the sleeve.
previous_roll={}
for f in range(1,263):
    sc.frame_set(f);bpy.context.view_layer.update()
    for side in ['Left','Right']:
        fore=rig.pose.bones[side+'ForeArm'];hand=rig.pose.bones[side+'Hand']
        local=fore.matrix.inverted()@hand.matrix
        rest_local=fore.bone.matrix_local.inverted()@hand.bone.matrix_local
        delta=rest_local.to_quaternion().inverted()@local.to_quaternion()
        roll=2*math.atan2(delta.y,delta.w)
        prior=previous_roll.get(side,0)
        while roll-prior>math.pi:roll-=2*math.pi
        while roll-prior< -math.pi:roll+=2*math.pi
        previous_roll[side]=roll
        for suffix,share in [('V117_25',.25),('V104',.5),('V117_75',.75)]:
            bone=rig.pose.bones[side+'ForeArmTwist_'+suffix];bone.rotation_mode='QUATERNION'
            bone.rotation_quaternion=Quaternion((0,1,0),roll*share);bone.keyframe_insert('rotation_quaternion',frame=f)

# Simple landing/stair geometry, at the same heights used by the Unity landing.
def cube(name,loc,scale,color):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=name;o.scale=scale
    m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);o.data.materials.append(m)
    bevel=o.modifiers.new('Soft board edges','BEVEL');bevel.width=.018;bevel.segments=2
cube('Upper landing',(0,-1,-.10),(3.0,2,.20),(.28,.21,.12))
for i in range(1,4):cube('Stair '+str(i),(0,.135+(i-1)*.27,-i*.21-.06),(2,.27,.12),(.34,.25,.15))
world=bpy.data.worlds.new('Daylight');sc.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.20,.24,.28,1);world.node_tree.nodes['Background'].inputs[1].default_value=.6
for name,pos,energy,size in [('Key',(2,-3,5),750,4),('Fill',(-3,-1,3),450,3)]:
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.name=name;o.data.energy=energy;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector((0,-.3,.7))-o.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(2.7,-2.9,1.65));camera=bpy.context.object;camera.rotation_euler=(Vector((0,-.3,.70))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.type='ORTHO';camera.data.ortho_scale=2.7;sc.camera=camera
sc.render.engine='CYCLES';sc.cycles.samples=16;sc.render.resolution_x=960;sc.render.resolution_y=720;sc.render.resolution_percentage=100
sc.render.image_settings.file_format='PNG'
frames=[];contacts=[];travel=[]
for f in range(1,263):
    sc.frame_set(f);bpy.context.view_layer.update();evaluated=rig.evaluated_get(bpy.context.evaluated_depsgraph_get())
    ps={b.name:rig.matrix_world@b.matrix for b in evaluated.pose.bones}
    hp=ps['Hips'].translation;motion=Vector((hp.x,hp.y-.08,0));travel.extend([motion.x,motion.y])
    root=Vector((0,.1,-.21+runtime_offset))+motion
    frames.append({'time':(f-1)/30,'positions':[v for n in names for v in V(ps[n].translation-root)],'rotations':[v for n in names for v in Q(ps[n].to_quaternion())]})
    if f in [1,9,17,25,32,38,70,88,95,107,125,144,160,262]:
        row={'frame':f,'time':(f-1)/30}
        for n in ['Hips','Head','LeftHand','RightHand','LeftLeg','RightLeg','LeftFoot','RightFoot']:row[n]=V(ps[n].translation)
        contacts.append(row)
data={'fps':30,'runtimeScale':runtime_scale,'runtimeOffset':runtime_offset,'surfaces':surface_report,'bones':[{'name':n,'parent':rig.data.bones[n].parent.name if rig.data.bones[n].parent else '',
      'position':V(rest[n].translation),'rotation':Q(rest[n].to_quaternion())} for n in names],'frames':frames,'hung':travel,'contacts':contacts,'poles':calibration}
with open(os.path.join(OUT,'Hung_C1_CurrentCast_v5.json'),'w') as f:json.dump(data,f,separators=(',',':'))
# Keep Nam's existing pack/body timing, but re-author the assisting hands against the new Hùng rig.
with bpy.data.libraries.load(os.path.join(ROOT,'SourceArt/Map02_C1_Unity_20261026/C1_Approved_v4.blend'),link=False) as (available,loaded):
    loaded.objects=['Player_Rig']
nam=loaded.objects[0];sc.collection.objects.link(nam);nam.name='Nam_Assisting_Rig'
for p in nam.pose.bones:
    for constraint in list(p.constraints):p.constraints.remove(constraint)
bpy.context.view_layer.objects.active=nam;bpy.ops.object.select_all(action='DESELECT');nam.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for side in ['Left','Right']:
    nam.data.edit_bones[side+'ForeArm'].tail=nam.data.edit_bones[side+'Hand'].head
    nam.data.edit_bones[side+'Arm'].tail=nam.data.edit_bones[side+'ForeArm'].head
bpy.ops.object.mode_set(mode='OBJECT')
nam_world_rotation=nam.matrix_world.to_quaternion();nam_inverse_rotation=nam_world_rotation.inverted()
nam_scale=Matrix.Diagonal((*nam.scale,1))
nam_rest={p.name:nam_scale@p.bone.matrix_local for p in nam.pose.bones};nam_names=[p.name for p in nam.pose.bones]
nam_ends={};nam_poles={};nam_iks={};nam_turns={}
for side in ['Left','Right']:
    end=ctrl('CTRL_Nam_'+side+'Hand',(0,0,0));pole=ctrl('POLE_Nam_'+side+'Elbow',(0,0,0))
    nam_ends[side]=end;nam_poles[side]=pole
    ik=nam.pose.bones[side+'ForeArm'].constraints.new('IK');ik.target=end;ik.pole_target=pole;ik.chain_count=2;ik.use_stretch=False;ik.iterations=250;ik.influence=0;nam_iks[side]=ik
    turn=nam.pose.bones[side+'Hand'].constraints.new('COPY_ROTATION');turn.target=end;turn.owner_space='WORLD';turn.target_space='WORLD';turn.influence=0;nam_turns[side]=turn
nam_expected={};nam_initial_hip=None
for f in range(1,263):
    for c in list(nam_iks.values())+list(nam_turns.values()):c.influence=0
    sc.frame_set(f);bpy.context.view_layer.update()
    current_nam={p.name:nam.matrix_world@p.matrix for p in nam.pose.bones}
    if nam_initial_hip is None:nam_initial_hip=current_nam['Hips'].translation.copy()
    h={p.name:rig.matrix_world@p.matrix for p in rig.pose.bones}
    t=(f-1)/30
    def ease(a,b):v=max(0,min(1,(t-a)/(b-a)));return v*v*(3-2*v)
    weight=ease(2.70,3.10)*(1-ease(4.40,4.95))
    targets={'Right':h['LeftArm'].translation.lerp(h['LeftForeArm'].translation,.68)+Vector((.035,0,.005)),
             'Left':h['LeftArm'].translation.lerp(h['LeftForeArm'].translation,.20)+Vector((.035,0,.01))}
    for side in ['Left','Right']:
        key(nam_ends[side],t,current_nam[side+'Hand'].translation.lerp(targets[side],weight),current_nam[side+'Hand'].to_quaternion())
        hint=current_nam[side+'ForeArm'].translation
        key(nam_poles[side],t,hint)
        if f==107:nam_expected[side]=hint.copy()
for ob in list(nam_ends.values())+list(nam_poles.values()):
    for fc in curves(ob):
        for k in fc.keyframe_points:k.interpolation='BEZIER';k.handle_left_type=k.handle_right_type='AUTO_CLAMPED'
for c in list(nam_iks.values())+list(nam_turns.values()):c.influence=1
sc.frame_set(107)
for side,ik in nam_iks.items():
    best=None
    for angle in [i*math.pi/12 for i in range(-12,13)]:
        ik.pole_angle=angle;bpy.context.view_layer.update()
        error=((nam.matrix_world@nam.pose.bones[side+'ForeArm'].head)-nam_expected[side]).length
        if best is None or error<best[0]:best=(error,angle)
    ik.pole_angle=best[1]
nam_frames=[];nam_travel=[];nam_contacts=[]
for f in range(1,263):
    sc.frame_set(f);bpy.context.view_layer.update();ev=nam.evaluated_get(bpy.context.evaluated_depsgraph_get())
    ps={p.name:nam.matrix_world@p.matrix for p in ev.pose.bones};hippos=ps['Hips'].translation
    motion=hippos-nam_initial_hip;motion.z=0;nam_travel.extend([motion.x,motion.y]);root=Vector((.78,-.42,0))+motion
    nam_frames.append({'time':(f-1)/30,'positions':[v for n in nam_names for v in V(nam_inverse_rotation@(ps[n].translation-root))],
        'rotations':[v for n in nam_names for v in Q(nam_inverse_rotation@ps[n].to_quaternion())]})
    if f in [88,95,107,120,127]:nam_contacts.append({'frame':f,'right':V(ps['RightHand'].translation),'left':V(ps['LeftHand'].translation)})
nam_data={'fps':30,'bones':[{'name':n,'parent':nam.data.bones[n].parent.name if nam.data.bones[n].parent else '',
        'position':V(nam_rest[n].translation),'rotation':Q(nam_rest[n].to_quaternion())} for n in nam_names],
        'frames':nam_frames,'hung':nam_travel,'contacts':nam_contacts}
with open(os.path.join(OUT,'Nam_C1_CurrentCast_v5.json'),'w') as f:json.dump(nam_data,f,separators=(',',':'))
nam.show_in_front=True
sc.frame_set(32);bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,'Hung_C1_CurrentCast_v5.blend'),compress=True)
for f in [1,17,32,88,107,144]:
    sc.frame_set(f);sc.render.filepath=os.path.join(OUT,'preview_%03d.png'%f);bpy.ops.render.render(write_still=True)
print('HUNG_C1_V5_AUTHORED',len(frames),'frames',flush=True)
