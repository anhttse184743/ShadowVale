using System;
using System.Collections.Generic;
using System.Linq;
using ShadowVale.Gameplay.Combat;
using ShadowVale.Gameplay.Player;
using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>Plays approved poses after legacy stance layers, while gameplay retains all timers and physics.</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class NamMotionRefresh : MonoBehaviour
    {
        sealed class PropPlayer
        {
            public NamMotionData.Prop data;
            public GameObject root,detached;
            public Transform[] parts;
        }
        public NamMotionData Data { get; private set; }
        public string MotionId { get; private set; }
        public float SourceFrame { get; private set; }
        public float CaptureBodyFrame { get; private set; }
        public bool ControlsPistol => Ready && !ControlsThrowable && combat.EquippedKind==WeaponKind.Pistol;
        public bool ControlsThrowable => Ready && (actions.StoneActionPlaying || inventory.ThrowableEquipped&&inventory.Count(inventory.Throwable)>0);
        public bool ControlsKnife => Ready && !ControlsThrowable && combat.EquippedKind==WeaponKind.Knife;
        public bool JumpPlaying => jumping||landing;
        public string ActiveProp { get; private set; }
        public float AppliedWeight { get; private set; }
        CharacterHudSession mission;Map01Inventory inventory;Map01NamActions actions;PlayerCombat combat;PlayerController motor;CharacterController body;Animator actor;Map01Pistol pistol;
        ForearmTwist twist;bool ownsTwist;
        Transform[] bones;bool[] upper;Transform hand;
        Dictionary<string,NamMotionData.Clip> clips;
        readonly Dictionary<string,PropPlayer> props=new();
        readonly Dictionary<Renderer,bool> knifeRenderers=new();
        readonly Dictionary<Renderer,bool> holsterRenderers=new();
        ReloadMagazineCarrier magazines;
        Transform[] pistolParts;
        Map01PistolAnimationData.Pose[] previous,last;
        float transitionAt,clock,gaitClock,aim,lastShot=-100,lastKnife=-100,heldAt,landedAt,jumpElapsed,drawAt=-100,holsterAt=-100;
        NamProneMotion proneMotion;float proneShow;
        // 29/11: the Blender throwables (nem_dung.py) carry their own grips, crouch and release; the old crouch overlays are only for the old takes.
        bool newThrows;float throwWalk,throwBusy;bool[] rightArm;int hipsAt=-1,spineAt=-1;bool stepIn;
        // 30/11: jumps on the move (nhay_di): one foot pushes off, the other lands, and the walk / the run goes on from that very step.
        NamLandingSteps steps;
        string moveJump;bool movedJump,stepSynced,animatorSynced;int[] legAt;Quaternion hipsTurn=Quaternion.identity;
        // 1/12: the same take can change its legs (the step loop <-> standing: crouched, or with a throwable or a reload in the hands). It is not a new
        // take, so nothing blended it: the legs jumped 30-55 deg in one frame. They now blend, and the feet step into the stance (NamLandingSteps).
        Map01PistolAnimationData.Pose[] legFrom;float legAtTime=-100;bool stood=true,legUpper,gunWalked;const float LegBlendSeconds=.28f;
        bool stabAgain,wasHolding,wasReloading,jumping,landing,grounded=true;
        uint jumpSequence;
        WeaponKind lastWeapon;
        // 1/12: both maps (CharacterHudSession). In Map 2 the chapter may put its own pose on Nam while he plays on; he is handed over there
        // and taken back with the same 0.2 s fade as a weapon going back to the Animator.
        bool Ready => Live&&Free;
        bool Free => !mission.HandsTaken
            // Hands busy (Map 2 carry, leading, day work) hands Nam back; a selected throwable also marks the hands busy (so the
            // guns cannot fire) but its throw IS this motion's, so that one case keeps it (29/11: F1/smoke/stone had no motion).
            && (!combat.HandsOccupied||inventory!=null&&inventory.ThrowableEquipped);
        bool Live => Data!=null&&actor!=null&&actor.isActiveAndEnabled&&mission!=null&&mission.IsInitialized
            && !mission.Cinematic&&(!mission.Stopped||mission.Paused)&&!(mission.ModernHealth?.IsDead??false)
            && actions!=null&&!actions.Busy&&!(mission.Binoculars?.Binoculars??false)&&!actions.NonThrowableUpperAction;

        public static NamMotionRefresh Install(Map01Mission owner)=>Install(CharacterHudSession.For(owner.gameObject));
        public static NamMotionRefresh Install(CharacterHudSession owner)
        {
            if(owner?.player==null)return null;
            var existing=owner.player.GetComponent<NamMotionRefresh>();if(existing!=null)return existing;
            var data=Resources.Load<NamMotionData>("Characters/NamMotionV3");
            if(data==null){Debug.LogError("Approved Nam v3 motion data is missing.");return null;}
            if(!NamMotionData.FitsSkeleton(owner.player.GetComponentInChildren<Animator>()?.transform,data.bones))return null;
            var result=owner.player.gameObject.AddComponent<NamMotionRefresh>();result.Bind(owner,data);return result;
        }
        void Bind(CharacterHudSession owner,NamMotionData data)
        {
            mission=owner;Data=data;inventory=owner.GetComponent<Map01Inventory>();actions=Map01NamActions.For(owner);combat=owner.ModernCombat;motor=owner.ModernPlayer;actor=owner.player.GetComponentInChildren<Animator>();pistol=GetComponent<Map01Pistol>();steps=new NamLandingSteps(actor,motor.transform);
            var map=actor.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
            bones=data.bones.Select(t=>map[t.name]).ToArray();upper=data.bones.Select(t=>Upper(t.name)).ToArray();hand=map["RightHand"];
            data=V29Bake(data,map.TryGetValue("Hips",out var v29Hips)?v29Hips:null);Data=data;
            if(data.Find("f1_carry")==null)v41Layer=new V41ThrowLayer(actor); // only the takes from before 29/11 use it
            previous=new Map01PistolAnimationData.Pose[bones.Length];last=new Map01PistolAnimationData.Pose[bones.Length];
            for(int i=0;i<bones.Length;i++)last[i]=Map01PistolAnimationData.Pose.Read(bones[i]);
            clips=data.clips.ToDictionary(c=>c.id);newThrows=clips.ContainsKey("f1_carry");hipsAt=Array.FindIndex(data.bones,t=>t.name=="Hips");spineAt=Array.FindIndex(data.bones,t=>t.name=="Spine");legAt=new[]{"LeftUpLeg","RightUpLeg","LeftLeg","RightLeg"}.Select(n=>Array.FindIndex(data.bones,t=>t.name==n)).ToArray();rightArm=data.bones.Select(t=>t.name.StartsWith("RightShoulder")||t.name.StartsWith("RightArm")||t.name.StartsWith("RightForeArm")||t.name.StartsWith("RightHand")).ToArray();twist=actor.GetComponent<ForearmTwist>();if(twist==null)twist=GetComponentInChildren<ForearmTwist>();
            foreach(var spec in data.props.Where(p=>p.key!="Pistol"))
            {
                var go=Instantiate(spec.prefab,hand,false);go.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);go.transform.localScale=Vector3.one;
                go.name=spec.key=="F1"?"grenade_f1 in hand":spec.key=="Smoke"?"smoke_bomb in hand":spec.key=="Stone"?"stone in hand":"Approved knife v3";
                var auxiliary=new GameObject(spec.key+" detached mechanism");auxiliary.transform.SetParent(hand,false);
                props[spec.key]=new PropPlayer{data=spec,root=go,detached=auxiliary,parts=spec.parts.Select(p=>go.transform.Find(p.track.name)).ToArray()};go.SetActive(false);auxiliary.SetActive(false);
            }
            if(pistol!=null&&pistol.GunTransform!=null)
            {
                var parts=pistol.GunTransform.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
                pistolParts=data.FindProp("Pistol").parts.Select(p=>parts.TryGetValue(p.track.name,out var t)?t:null).ToArray();
            }
            combat.Attacked+=Attacked;lastWeapon=combat.EquippedKind;jumpSequence=motor.JumpSequence;grounded=motor.IsGrounded;
        }
        // Clone and bake once in Bind; neither the resource nor capture code is modified.
        NamMotionData v29Copy;
        NamMotionData V29Bake(NamMotionData source, Transform hips)
        {
            var clip=source.Find("pistol_crouch");
            if(source.Find("f1_carry")!=null&&!(clip!=null&&clip.start==741&&clip.end==840))return source;
            if(hips==null || hips.parent==null) throw new InvalidOperationException("V29: missing Hips parent");
            // 29/11: the director-approved Blender K-54 set moved pistol_crouch (now its own approved height, 199 frames); the
            // V29 hips lowering belongs to the old 741-840 take only, so it is skipped for any other range (stone part still baked).
            bool oldCrouch=clip!=null && clip.start==741 && clip.end==840;
            float[] metres = new float[] { -0.056413f, -0.053913f, -0.051413f, -0.048913f, -0.046413f, -0.043913f, -0.041413f, -0.038913f, -0.036413f, -0.033913f, -0.031413f, -0.028913f, -0.026413f, -0.023913f, -0.021413f, -0.018913f, -0.016413f, -0.013913f, -0.011413f, -0.008913f, -0.006413f, -0.003913f, -0.001413f, 0.001087f, 0.002344f, -0.000150f, -0.002650f, -0.005150f, -0.007650f, -0.010150f, -0.012650f, -0.015150f, -0.017650f, -0.020150f, -0.022650f, -0.025150f, -0.024316f, -0.021816f, -0.019316f, -0.017242f, -0.019742f, -0.022242f, -0.024742f, -0.027242f, -0.029742f, -0.032242f, -0.034742f, -0.037242f, -0.039742f, -0.042242f, -0.044742f, -0.043919f, -0.041419f, -0.038919f, -0.036419f, -0.033919f, -0.031419f, -0.028919f, -0.026419f, -0.023919f, -0.021419f, -0.018919f, -0.016419f, -0.013919f, -0.011419f, -0.008919f, -0.006419f, -0.003919f, -0.003214f, -0.003797f, -0.001475f, 0.001025f, 0.003525f, 0.003087f, 0.001414f, -0.001086f, -0.003586f, -0.006086f, -0.008586f, -0.011086f, -0.013586f, -0.016086f, -0.018586f, -0.021086f, -0.023586f, -0.026086f, -0.023913f, -0.026413f, -0.028913f, -0.031413f, -0.033913f, -0.036413f, -0.038913f, -0.041413f, -0.043913f, -0.046413f, -0.048913f, -0.051413f, -0.053913f, -0.056413f };
            var copy=Instantiate(source); v29Copy=copy;
            copy.bones=(Map01PistolAnimationData.Track[])source.bones.Clone();
            if(oldCrouch)
            {
                int hi=Array.FindIndex(copy.bones,t=>t.name=="Hips");
                if(hi<0 || copy.bones[hi].poses.Length<clip.end) throw new InvalidOperationException("V29: missing Hips samples");
                var original=copy.bones[hi]; var track=new Map01PistolAnimationData.Track { name=original.name, poses=(Map01PistolAnimationData.Pose[])original.poses.Clone() };
                for(int f=clip.start;f<=clip.end;f++) {
                    var p=track.poses[f-1]; p.position+=hips.parent.InverseTransformVector(Vector3.up*metres[f-clip.start]); track.poses[f-1]=p;
                }
                copy.bones[hi]=track;
            }
            copy.props=(NamMotionData.Prop[])source.props.Clone();
            int si=Array.FindIndex(copy.props,p=>p.key=="Stone");
            if(si<0) throw new InvalidOperationException("V29: missing Stone");
            var old=copy.props[si]; var stone=new NamMotionData.Prop {key=old.key,prefab=old.prefab,root=old.root,parts=(NamMotionData.Part[])old.parts.Clone()};
            var ranges=source.clips.Where(c=>c.id.StartsWith("stone_crouch_",StringComparison.Ordinal)).ToArray();
            if(ranges.Length<4) throw new InvalidOperationException("V29: missing stone crouch clips");
            var samples=new HashSet<int>(); foreach(var c in ranges) for(int f=c.start;f<=c.end;f++) samples.Add(f);
            foreach(var c in source.clips.Where(c=>c.id.StartsWith("stone_",StringComparison.Ordinal) && !c.id.StartsWith("stone_crouch_",StringComparison.Ordinal)))
                if(samples.Any(f=>f>=c.start && f<=c.end)) throw new InvalidOperationException("V29: stone crouch and standing samples overlap");
            for(int i=0;i<stone.parts.Length;i++) {
                var op=stone.parts[i]; var ot=op.track;
                var nt=new Map01PistolAnimationData.Track {name=ot.name,poses=(Map01PistolAnimationData.Pose[])ot.poses.Clone()};
                foreach(int f in samples) { if(f<1 || f>nt.poses.Length) throw new InvalidOperationException("V29: missing stone pose");
                    var p=nt.poses[f-1]; p.position+=new Vector3(.049008f,-.049170f,-.000024f); nt.poses[f-1]=p; }
                stone.parts[i]=new NamMotionData.Part {track=nt,visible=op.visible};
            }
            copy.props[si]=stone;
            Debug.Log("V29 baked cloned crouch Hips and stone tracks, no capture-time adjustment");
            return copy;
        }

        // Experimental upper-arm layer: retain V29 source fingers, props, torso and legs.
        float v36Weight;
        void V36Arms(bool enable)
        {
            v36Weight=Mathf.MoveTowards(v36Weight,enable?1f:0f,Time.deltaTime/.15f);
            if(v36Weight<=0f || actor==null || motor==null) return;
            var chest=actor.GetBoneTransform(HumanBodyBones.Chest);
            if(!chest) chest=actor.GetBoneTransform(HumanBodyBones.UpperChest);
            if(!chest) return;
            Vector3 forward=Vector3.ProjectOnPlane(motor.transform.forward,Vector3.up).normalized;
            Vector3 right=Vector3.ProjectOnPlane(motor.transform.right,Vector3.up).normalized;
            foreach(bool isRight in new[]{true,false}) {
                var clav=actor.GetBoneTransform(isRight?HumanBodyBones.RightShoulder:HumanBodyBones.LeftShoulder);
                var u=actor.GetBoneTransform(isRight?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm);
                var e=actor.GetBoneTransform(isRight?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm);
                var w=actor.GetBoneTransform(isRight?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
                if(!clav||!u||!e||!w||!u.IsChildOf(clav)||!e.IsChildOf(u)||!w.IsChildOf(e)) continue;
                Quaternion clav0=clav.localRotation, u0=u.localRotation, e0=e.localRotation;
                Quaternion handWorld=w.rotation; Vector3 sourceHand=w.position;
                Vector3 clavLine=u.position-clav.position;
                if(clavLine.sqrMagnitude>1e-8f)
                    clav.rotation=Quaternion.FromToRotation(clavLine,Vector3.RotateTowards(clavLine,Vector3.down,6f*Mathf.Deg2Rad,0))*clav.rotation;
                Vector3 root=u.position;
                float a=Vector3.Distance(root,e.position), b=Vector3.Distance(e.position,w.position);
                if(a<.001f||b<.001f) {clav.localRotation=clav0;continue;}
                // Keep the source trajectory while applying the correction throughout the throw.
                Vector3 wanted=sourceHand+forward*.12f+right*(isRight?.035f:-.035f);
                Vector3 reach=wanted-root;
                if(reach.sqrMagnitude<1e-8f) {clav.localRotation=clav0;continue;}
                float d=Mathf.Clamp(reach.magnitude,Mathf.Abs(a-b)+.001f,a+b-.003f);
                Vector3 direction=reach.normalized, goal=root+direction*d;
                float along=(a*a-b*b+d*d)/(2f*d), radius=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
                Vector3 pole=chest.position+right*(isRight?.38f:-.38f)-Vector3.up*.25f+forward*.12f;
                Vector3 bend=Vector3.ProjectOnPlane(pole-root,direction);
                if(bend.sqrMagnitude<1e-8f) {clav.localRotation=clav0;continue;}
                Vector3 targetElbow=root+direction*along+bend.normalized*radius;
                u.rotation=Quaternion.FromToRotation(e.position-root,targetElbow-root)*u.rotation;
                e.rotation=Quaternion.FromToRotation(w.position-e.position,goal-e.position)*e.rotation;
                Quaternion clav1=clav.localRotation, u1=u.localRotation, e1=e.localRotation;
                clav.localRotation=Quaternion.Slerp(clav0,clav1,v36Weight);
                u.localRotation=Quaternion.Slerp(u0,u1,v36Weight);
                e.localRotation=Quaternion.Slerp(e0,e1,v36Weight);
                w.rotation=handWorld;
            }
            // Preserve the actually displayed upper-body pose at state changes.
            for(int i=0;i<bones.Length;i++) if(upper[i]) last[i]=Map01PistolAnimationData.Pose.Read(bones[i]);
        }

        // Experimental upper-arm layer: retain V29 source fingers, props, torso and legs.
        float v38Weight;
        void V38Arms(bool walking)
        {
            v38Weight=Mathf.MoveTowards(v38Weight,1f,Time.deltaTime/.15f);
            if(v38Weight<=0f || actor==null || motor==null) return;
            var chest=actor.GetBoneTransform(HumanBodyBones.Chest);
            if(!chest) chest=actor.GetBoneTransform(HumanBodyBones.UpperChest);
            if(!chest) return;
            Vector3 forward=Vector3.ProjectOnPlane(motor.transform.forward,Vector3.up).normalized;
            Vector3 right=Vector3.ProjectOnPlane(motor.transform.right,Vector3.up).normalized;
            foreach(bool isRight in new[]{true,false}) {
                var clav=actor.GetBoneTransform(isRight?HumanBodyBones.RightShoulder:HumanBodyBones.LeftShoulder);
                var u=actor.GetBoneTransform(isRight?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm);
                var e=actor.GetBoneTransform(isRight?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm);
                var w=actor.GetBoneTransform(isRight?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
                if(!clav||!u||!e||!w||!u.IsChildOf(clav)||!e.IsChildOf(u)||!w.IsChildOf(e)) continue;
                Quaternion clav0=clav.localRotation, u0=u.localRotation, e0=e.localRotation;
                Quaternion handWorld=w.rotation; Vector3 sourceHand=w.position;
                Vector3 clavLine=u.position-clav.position;
                if(clavLine.sqrMagnitude>1e-8f)
                    clav.rotation=Quaternion.FromToRotation(clavLine,Vector3.RotateTowards(clavLine,Vector3.down,6f*Mathf.Deg2Rad,0))*clav.rotation;
                Vector3 root=u.position;
                float a=Vector3.Distance(root,e.position), b=Vector3.Distance(e.position,w.position);
                if(a<.001f||b<.001f) {clav.localRotation=clav0;continue;}
                // Keep the source trajectory while applying the correction throughout the throw.
                Vector3 wanted=sourceHand+forward*.12f+right*(isRight?(walking?.041f:.035f):-.035f);
                Vector3 reach=wanted-root;
                if(reach.sqrMagnitude<1e-8f) {clav.localRotation=clav0;continue;}
                float d=Mathf.Clamp(reach.magnitude,Mathf.Abs(a-b)+.001f,a+b-.003f);
                Vector3 direction=reach.normalized, goal=root+direction*d;
                float along=(a*a-b*b+d*d)/(2f*d), radius=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
                Vector3 pole=chest.position+right*(isRight?.38f:-.38f)-Vector3.up*.25f+forward*.12f;
                Vector3 bend=Vector3.ProjectOnPlane(pole-root,direction);
                if(bend.sqrMagnitude<1e-8f) {clav.localRotation=clav0;continue;}
                Vector3 targetElbow=root+direction*along+bend.normalized*radius;
                u.rotation=Quaternion.FromToRotation(e.position-root,targetElbow-root)*u.rotation;
                e.rotation=Quaternion.FromToRotation(w.position-e.position,goal-e.position)*e.rotation;
                Quaternion clav1=clav.localRotation, u1=u.localRotation, e1=e.localRotation;
                clav.localRotation=Quaternion.Slerp(clav0,clav1,v38Weight);
                u.localRotation=Quaternion.Slerp(u0,u1,v38Weight);
                e.localRotation=Quaternion.Slerp(e0,e1,v38Weight);
                w.rotation=handWorld;
            }
            // Keep last[] as the unmodified source pose so a throw never inherits this layer.
        }

        V41ThrowLayer v41Layer;
        Action<Vector3> v41ReleaseCallback;
        public void V41QueueRelease(Action<Vector3> callback) { v41ReleaseCallback=callback; }
        public void V41CancelRelease(Action<Vector3> callback) { if(v41ReleaseCallback==callback)v41ReleaseCallback=null; }
        void V41FlushRelease(PropPlayer held)
        {
            if(v41ReleaseCallback==null)return;
            bool any=false;var bounds=new Bounds();
            foreach(var mesh in held.root.GetComponentsInChildren<MeshFilter>(true)) {
                if(mesh.sharedMesh==null || mesh.name.StartsWith("ring",StringComparison.OrdinalIgnoreCase) || mesh.name.StartsWith("lever",StringComparison.OrdinalIgnoreCase))continue;
                var b=mesh.sharedMesh.bounds;var m=mesh.transform.localToWorldMatrix;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2) {
                    var point=m.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)));
                    if(!any){bounds=new Bounds(point,Vector3.zero);any=true;}else bounds.Encapsulate(point);
                }
            }
            if(!any)return;
            var callback=v41ReleaseCallback;v41ReleaseCallback=null;callback(bounds.center);
        }

        static bool Upper(string n)=>n.StartsWith("Spine")||n.StartsWith("Neck")||n.StartsWith("Head")||new[]{"Left","Right"}.Any(s=>n.StartsWith(s+"Shoulder")||n.StartsWith(s+"Arm")||n.StartsWith(s+"ForeArm")||n.StartsWith(s+"Hand"));
        void Attacked(WeaponKind kind,Vector3 at){if(kind==WeaponKind.Pistol)lastShot=Time.time;if(kind==WeaponKind.Knife){lastKnife=Time.time;stabAgain=true;}else holsterAt=-100;}
        NamMotionData.Clip Clip(string id)=>clips[id];
        string ThrowableKey()=>actions.StoneActionPlaying?Key(mission.GetComponent<Map01StoneThrow>().Item):Key(inventory.Throwable);
        static string Key(string item)=>item=="grenade_f1"?"f1":item=="smoke_bomb"?"smoke":"stone";
        static string PropKey(string key)=>key=="f1"?"F1":key=="smoke"?"Smoke":key=="stone"?"Stone":key=="knife"?"Knife":key=="pistol"?"Pistol":null;
        void LateUpdate()
        {
            steps?.ReadAnimator(AnimatorStands&&!jumping&&!landing&&motor.PlanarSpeed<.05f&&motor.IsGrounded&&!motor.IsSneaking&&!motor.IsProne&&!combat.IsAiming?1+(int)combat.EquippedKind:0);Drive();
            if(Data==null||steps==null)return;
            if(!Ready||proneMotion!=null&&proneMotion.PoseWeight>0)steps.Cancel();
            // 1/12: the long gun's crouch (the Animator's): he stops with a step as well, the feet do not slide together through the crossfade.
            bool crouchGun=AnimatorStands&&motor.IsSneaking&&!motor.IsProne&&motor.IsGrounded&&!jumping&&!landing&&combat.EquippedIsGun;
            if(crouchGun&&gunWalked&&motor.PlanarSpeed<=.05f&&Ready&&!steps.Active)steps.Begin(-1,false);
            gunWalked=crouchGun&&motor.PlanarSpeed>.05f;
            steps.Apply(motor.MoveHeld&&motor.PlanarSpeed>.3f||jumping,AnimatorStands?(motor.IsSneaking?100:1)+(int)combat.EquippedKind:0,motor.StopTravel);
        }
        bool AnimatorStands=>!ControlsThrowable&&!ControlsPistol&&!ControlsKnife;
        // Keys let go (or walked into something): he is coming to a stop within a stride, and lands to stand. Faster than that he runs it off.
        // 30/11: from a run as well (StopTravel: up to a metre): the foot that lands holds, the other steps out to where he will stop.
        bool Stopping=>motor.PlanarSpeed<.6f||!motor.MoveHeld&&!motor.Braking&&motor.PlanarSpeed<5.2f;
        // While the legs take their stopping steps the rest of him is already coming to stand, not still walking.
        float PoseSpeed=>steps!=null&&steps.Active&&!motor.MoveHeld&&!motor.IsSneaking?0:motor.PlanarSpeed;
        const float AirBrake=14; // PlayerController's acceleration: what the speed loses each second
        void Drive()
        {
            if(Data==null)return;
            clock+=Time.deltaTime;
            if(!Ready)
            {
                if(Live&&mission.MapOne==null)FadeOut();else Release();
                // The chapter changes weapons of its own (Tâm's K-54): taken back, he already holds it and does not draw it again.
                if(mission!=null&&mission.MapOne==null&&combat!=null){lastWeapon=combat.EquippedKind;holsterAt=pistolHolsterAt=drawAt=pistolDrawAt=-100;}
                wasHolding=false;jumping=landing=false;return;
            }
            gaitClock+=Time.deltaTime*Mathf.Max(0,motor.PlanarSpeed/(motor.IsSneaking?1.2f:motor.IsSprinting?6f:2.5f));
            if(stood&&motor.IsSneaking&&PoseSpeed>.05f)gaitClock=0; // off from the standing crouch: the loop's first frame is that very stance
            bool throwable=ControlsThrowable,pistolOn=ControlsPistol,knife=ControlsKnife;
            bool holding=actions.ThrowableHeld;
            if(holding&&!wasHolding)heldAt=Time.time;wasHolding=holding;
            if(combat.EquippedKind!=lastWeapon)
            {
                if(knife)drawAt=Time.time;
                if(lastWeapon==WeaponKind.Knife&&!knife&&!throwable)holsterAt=Time.time;
                // Claude 26/11 (step 3): K-54 draw and holster, when the data carries them. One hand at a time: the knife goes
                // away before the pistol comes out, and the pistol before the knife.
                if(HasPistolDraw)
                {
                    if(lastWeapon==WeaponKind.Pistol&&!pistolOn&&!throwable)pistolHolsterAt=Time.time;
                    if(pistolOn&&lastWeapon!=WeaponKind.Pistol)pistolDrawAt=Time.time+Mathf.Max(0,1-(Time.time-holsterAt));
                    if(knife&&Time.time-pistolHolsterAt<Clip("pistol_holster").Seconds)drawAt=pistolHolsterAt+Clip("pistol_holster").Seconds;
                }
                lastWeapon=combat.EquippedKind;
            }
            // Only a running body leaves the ground. A teleport (save load, retry, a scripted placement) switches the controller off
            // for a moment; read as airborne, it played a jump and its landing on the spot.
            if(body==null)body=motor.GetComponent<CharacterController>();
            bool nowGrounded=!motor.enabled||body==null||!body.enabled||motor.IsGrounded;
            // Claude 26/11 (approved step 1): a placement a few centimetres up or a step down a kerb left the ground for a few
            // frames and played the whole jump and landing (0.55 s) on the spot. Only the jump key or a fall that lasts plays it,
            // and a teleport (further than any run moves in a frame) drops a jump that was under way.
            Vector3 root=motor.transform.position;
            if(rootKnown&&(root-lastRoot).sqrMagnitude>TeleportMetres*TeleportMetres&&motor.JumpSequence==jumpSequence){airborneFor=0;jumping=landing=false;}
            Vector3 travel=rootKnown?root-lastRoot:Vector3.zero;travel.y=0;
            lastRoot=root;rootKnown=true;
            airborneFor=nowGrounded?0:airborneFor+Time.deltaTime;
            bool fell=!jumping&&airborneFor>=FallGraceSeconds&&airborneFor-Time.deltaTime<FallGraceSeconds;
            if(motor.JumpSequence!=jumpSequence||fell)
            {
                jumping=true;landing=false;jumpElapsed=0;jumpSequence=motor.JumpSequence;stepSynced=animatorSynced=false;
                moveJump=MoveGait(travel);movedJump=moveJump!=null;
            }
            if(jumping)
            {
                jumpElapsed+=Time.deltaTime;
                // Let go of the keys high up: time to bring the legs together for a landing on both feet. Near the ground the leading foot goes on reaching.
                float left=2*Mathf.Sqrt(2*motor.JumpHeight/Mathf.Max(.01f,-motor.Gravity))-jumpElapsed;
                if(moveJump!=null&&left>.2f&&(motor.PlanarSpeed<.6f||!motor.MoveHeld&&motor.PlanarSpeed-AirBrake*left<.6f))moveJump=null;
                if(nowGrounded&&jumpElapsed>.04f)
                {
                    jumping=false;landing=true;landedAt=Time.time;
                    // He comes down at the speed he has now: stopped in the air, on both feet; off and running, on the leading one.
                    string gait=MoveGait(travel);
                    if(Stopping){if(moveJump!=null||AnimatorStands&&!motor.MoveHeld)steps.Begin(moveJump==null?-1:moveJump[^1]=='L'?0:1,true);gait=null;}
                    if(gait==null)moveJump=null;else if(moveJump==null)moveJump=gait;else if(!moveJump.StartsWith(gait,StringComparison.Ordinal))moveJump=gait+moveJump[^1];
                    movedJump|=moveJump!=null;
                    if(MotionId!=null&&SourceFrame<Clip(MotionId).start+48){Array.Copy(last,previous,last.Length);transitionAt=Time.time;blendSeconds=MinBlend;} // down early (a step up): no jump in the pose
                }
            }
            else if(landing&&moveJump!=null&&Stopping){moveJump=null;steps.Begin(-1,false);} // let go just after touching down
            if(landing&&Time.time-landedAt>=28f/60)landing=false;
            if(throwable||jumping||landing||combat.IsAiming||combat.IsReloading)holsterAt=-100;
            grounded=nowGrounded;
            // 29/11: lying down the body is NamProneMotion's (it used to be overwritten by the standing takes with the knife, the K-54 or a
            // throwable in hand); this motion keeps the thing in the hand, and takes the body back for a throw.
            if(proneMotion==null)proneMotion=GetComponent<NamProneMotion>();
            // 30/11: the throws lying down are NamProneMotion's as well (grenade_* / stone_* takes); older data still stood up to a crouch for them.
            proneShow=Mathf.MoveTowards(proneShow,(holding||actions.ThrowableReleasing)&&!(proneMotion!=null&&proneMotion.OwnsThrows)?0:1,Time.deltaTime/.25f);
            float pw=proneMotion!=null&&proneMotion.isActiveAndEnabled?proneMotion.PoseWeight*Mathf.SmoothStep(0,1,proneShow):0;
            string id=null,prop=null;float frame=0,bodyFrame=-1,bodyWeight=1;
            bool pistolHolstering=HasPistolDraw&&Time.time-pistolHolsterAt<Clip("pistol_holster").Seconds;
            bool owns=throwable||pistolOn||knife||jumping||landing||Time.time-holsterAt<1||pistolHolstering;
            bool pistolHidden=false;
            if(!owns){if(pw>.5f)Release();else FadeOut();return;}
            fadeOutAt=-1;
            if(jumping||landing)
            {
                string key=throwable?ThrowableKey():pistolOn?"pistol":knife?"knife":combat.EquippedIsGun&&clips.ContainsKey("jump_longgun")&&moveJump==null?"longgun":"unarmed";
                if(moveJump!=null&&moveJump[^1]!='L'&&moveJump[^1]!='R')moveJump+=LeadSide("jump_"+key+moveJump,landing?54:11);
                id="jump_"+key+moveJump;if(!clips.ContainsKey(id))id="jump_"+key;var c=Clip(id);
                float nominalFlight=2*Mathf.Sqrt(2*motor.JumpHeight/Mathf.Max(.01f,-motor.Gravity));
                float phase=jumping?8+45*Mathf.Clamp01(jumpElapsed/nominalFlight):54+(Time.time-landedAt)*60;
                frame=Mathf.Min(c.end,c.start+phase);prop=PropKey(key);
                if(landing&&moveJump!=null)SyncStep(id,knife&&!throwable?"knife":"pistol");
                if(combat.EquippedIsGun&&!pistolOn&&!throwable)bodyWeight=0; // Existing long-gun IK keeps its upper-body authority.
            }
            else if(Time.time-holsterAt<1)
            {
                // Blender 30/11 (director-approved): walking or running upright, the holster plays over the knife's own steps (hips to the
                // front). Over the Animator's legs (hips ~45 deg to his right) the whole chest turned away.
                bool strideHolster=PoseSpeed>.05f&&!motor.IsSneaking&&clips.ContainsKey("knife_holster_move");
                id=strideHolster?"knife_holster_move":Crouched("knife_holster");frame=Clip(id).At(Time.time-holsterAt);prop="Knife";
                if(strideHolster||id=="knife_holster_crouch")bodyFrame=MotionFrame(Locomotion("knife"));else if(PoseSpeed>.05f)bodyFrame=-2;else if(motor.IsSneaking)bodyFrame=CrouchLegs();
            }
            else if(pistolHolstering)
            {
                id=Crouched("pistol_holster");frame=Clip(id).At(Time.time-pistolHolsterAt);
                if(PoseSpeed>.05f||motor.IsSneaking)bodyFrame=MotionFrame(Locomotion("pistol"));
            }
            else if(throwable)
            {
                // Blender 30/11: crouched, the throw is built on the crouch he is in (the long gun's wide lunge, the knife's, the K-54's), so the
                // feet and the pelvis stay where they were; from the two narrow ones he steps out for it and in again after.
                bool ownLegs=newThrows&&clips.ContainsKey("f1_crouchgun_carry");
                string key=ThrowableKey(),prefix=key+(!motor.IsSneaking?"_":!ownLegs?"_crouch_":combat.EquippedKind==WeaponKind.Knife?"_crouchknife_":combat.EquippedIsGun&&combat.EquippedKind!=WeaponKind.Pistol?"_crouchgun_":"_crouch_");prop=PropKey(key);
                if(actions.ThrowableReleasing){id=prefix+"throw";frame=Clip(id).At(actions.ThrowableElapsed);}
                else if(holding)
                {
                    float t=Time.time-heldAt;var prep=Clip(prefix+"prepare");var wind=Clip(prefix+"wind");
                    if(t<prep.Seconds){id=prep.id;frame=prep.At(t);}
                    else if(t<prep.Seconds+wind.Seconds){id=wind.id;frame=wind.At(t-prep.Seconds);}
                    else{id=prefix+"aim";frame=Clip(id).At(t-prep.Seconds-wind.Seconds,true);}
                }
                else{id=prefix+"prepare";frame=newThrows?Clip(prefix+"carry").At(clock,true):Clip(id).start;}
                if(motor.IsSneaking&&!ownLegs)bodyFrame=MotionFrame(Locomotion(newThrows&&combat.EquippedKind==WeaponKind.Knife?"knife":"pistol"));
                else if(newThrows)bodyFrame=frame;
                else if(PoseSpeed>.05f)bodyFrame=-2;
            }
            else if(pistolOn)
            {
                bool levelled=combat.IsAiming||Time.time-lastShot<.6f;
                // TAM mocap 28/11: crouched and still, the levelled K-54 is fired from one knee (S6), legs and all.
                bool kneel=motor.IsSneaking&&PoseSpeed<=.05f&&clips.ContainsKey("pistol_kneel")&&clips.ContainsKey("pistol_kneel_fire");
                aim=Mathf.MoveTowards(aim,levelled?1:0,Time.deltaTime/.35f);
                // Blender 29/11 (director-approved): on the move the K-54 is a one-handed weapon. The two-handed raise / lower / aim /
                // fire belong to standing still; moving, the aim and the shot have their own one-handed takes on the same step clock.
                bool oneHand=PoseSpeed>.05f&&clips.ContainsKey("pistol_fire_walk")&&clips.ContainsKey("pistol_fire_crouch")&&clips.ContainsKey("pistol_aim_crouch");
                if(oneHand)aim=levelled?1:0; // stopping goes straight to the standing aim or the one-handed carry, never through the two-handed raise / lower
                bool drawing=HasPistolDraw&&Time.time>=pistolDrawAt&&Time.time-pistolDrawAt<Clip("pistol_draw").Seconds&&!levelled&&!combat.IsReloading;
                if(drawing){id=Crouched("pistol_draw");frame=Clip(id).At(Time.time-pistolDrawAt);pistolHidden=frame<ClipEvent(id);}
                else if(Time.time<pistolDrawAt&&!levelled){id=Locomotion("pistol");frame=MotionFrame(id);pistolHidden=true;}
                else if(combat.IsReloading){id="pistol_reload";frame=Clip(id).Normalized(combat.ReloadProgress);}
                else if(wasReloading){id="pistol_reload";frame=Clip(id).end;}
                else if(Time.time-lastShot<combat.WeaponFor(WeaponKind.Pistol).Cooldown){id=oneHand?motor.IsSneaking?"pistol_fire_crouch":"pistol_fire_walk":kneel?"pistol_kneel_fire":"pistol_fire";frame=Clip(id).At(Time.time-lastShot);}
                else if(oneHand&&levelled){id=motor.IsSneaking?"pistol_aim_crouch":"pistol_aim_walk";frame=MotionFrame(id);}
                else if(!oneHand&&aim>0&&aim<1){id=levelled?"pistol_raise":"pistol_lower";frame=Clip(id).Normalized(levelled?aim:1-aim);}
                else if(!oneHand&&aim>=1){id=kneel?"pistol_kneel":PoseSpeed>.05f&&!motor.IsSneaking?"pistol_aim_walk":"pistol_aim";frame=Clip(id).At(clock,true);}
                else{id=Locomotion("pistol");frame=MotionFrame(id);}
                wasReloading=combat.IsReloading;prop="Pistol";
                // TAM Blender 29/11: standing still, the aim / fire / raise / lower takes carry their own legs (the approved
                // Isosceles stance: feet a little wider than the shoulders, knees soft); moving or crouched, the legs stay the
                // locomotion's.
                bool standAim=!motor.IsSneaking&&PoseSpeed<=.05f&&(id=="pistol_aim"||id=="pistol_fire"||id=="pistol_raise"||id=="pistol_lower");
                bodyFrame=Kneels(id)?Clip("pistol_kneel").At(clock,true):standAim?frame:MotionFrame(Locomotion("pistol"));
            }
            else if(knife)
            {
                prop="Knife";
                // Blender knife set 29/11 (director-approved): standing still the stab is the whole body (the lunge's own legs); walking or crouched the chest and arms
                // play over the legs of the locomotion, from the take built on forward-facing hips.
                bool stabStill=!motor.IsSneaking&&PoseSpeed<=.05f;
                if(Time.time-lastKnife<Clip("knife_attack").Seconds){id=motor.IsSneaking&&clips.ContainsKey("knife_attack_crouch")?"knife_attack_crouch":!stabStill&&clips.ContainsKey("knife_attack_move")?"knife_attack_move":"knife_attack";frame=Clip(id).At(Time.time-lastKnife);}
                else if(Time.time-drawAt<1){id=!motor.IsSneaking&&PoseSpeed>.05f&&clips.ContainsKey("knife_draw_move")?"knife_draw_move":Crouched("knife_draw");frame=Clip(id).At(Time.time-drawAt);}
                else{id=Locomotion("knife");frame=MotionFrame(id);}
                bodyFrame=id=="knife_attack"&&clips.ContainsKey("knife_attack_move")?frame:MotionFrame(Locomotion("knife"));
            }
            else{id="knife_holster";frame=Clip(id).At(Time.time-holsterAt);prop="Knife";}
            if(id==null){Release();return;}
            if(MotionId!=id||stabAgain)
            {
                bool kneelWas=Kneels(MotionId);
                // prepare -> wind -> aim -> throw are cut from one take: they join by themselves, and a blend would only hold the arm back.
                bool chained=newThrows&&throwable&&MotionId!=null&&(MotionId.EndsWith("_prepare",StringComparison.Ordinal)&&id.EndsWith("_wind",StringComparison.Ordinal)
                    ||MotionId.EndsWith("_wind",StringComparison.Ordinal)&&id.EndsWith("_aim",StringComparison.Ordinal)||MotionId.EndsWith("_aim",StringComparison.Ordinal)&&id.EndsWith("_throw",StringComparison.Ordinal))
                    &&MotionId.Substring(0,MotionId.LastIndexOf('_'))==id.Substring(0,id.LastIndexOf('_'))&&Time.time-transitionAt>=blendSeconds;
                Array.Copy(last,previous,last.Length);transitionAt=Time.time;MotionId=id;
                stabAgain=false;
                blendSeconds=BlendSeconds(id,frame,bodyWeight);if(landing||jumping&&jumpElapsed>.1f&&id.StartsWith("jump_",StringComparison.Ordinal))blendSeconds=.16f;
                if(Kneels(id)!=kneelWas)blendSeconds=Mathf.Max(blendSeconds,KneelBlendSeconds);
                if(chained){blendSeconds=.01f;transitionAt=Time.time-1;}
                // A quick throw straight from the crouch: the hand goes at once, the feet take the time of a step to get into the throwing stance.
                stepIn=newThrows&&throwable&&motor.IsSneaking&&!chained&&id.EndsWith("_throw",StringComparison.Ordinal);
            }
            bool stands=PoseSpeed<=.05f;
            if(stands!=stood)
            {
                bool gaitLegs=motor.IsSneaking||throwable&&newThrows||bodyFrame>=0&&bodyFrame!=frame;
                if(MotionId==id&&transitionAt<Time.time&&gaitLegs&&!jumping&&!landing&&grounded&&bodyWeight>0&&pw<=0)
                {
                    if(stands)
                    {
                        // the feet step into the stance
                        if(legFrom==null||legFrom.Length!=last.Length)legFrom=new Map01PistolAnimationData.Pose[last.Length];
                        Array.Copy(last,legFrom,last.Length);legAtTime=Time.time;
                        legUpper=!(id.StartsWith("knife_attack",StringComparison.Ordinal)||id.StartsWith("pistol_fire",StringComparison.Ordinal)||id.EndsWith("_throw",StringComparison.Ordinal)||id=="pistol_reload");
                        if(!steps.Active)steps.Begin(-1,false);
                    }
                }
                stood=stands;
            }
            float legMix=Mathf.SmoothStep(0,1,(Time.time-legAtTime)/LegBlendSeconds);if(jumping||landing)legMix=1;
            // Walking with a throwable: the legs, the trunk and the free arm are the Blender one-handed walk's (K-54 set), the throwing arm keeps the
            // thing; on the Animator's legs the trunk leaned back. A wind-up or a throw on the move takes the whole upper body.
            bool throwPose=newThrows&&throwable&&!jumping&&!landing;
            throwWalk=Mathf.MoveTowards(throwWalk,throwPose&&PoseSpeed>.05f?1:0,Time.deltaTime/.2f);if(throwable&&landing&&moveJump!=null&&PoseSpeed>.05f)throwWalk=1; // he lands in the walk
            throwBusy=Mathf.MoveTowards(throwBusy,throwPose&&(holding||actions.ThrowableReleasing)?1:0,Time.deltaTime/.2f);
            float walkFrame=throwPose&&throwWalk>0?MotionFrame(Locomotion(motor.IsSneaking&&combat.EquippedKind==WeaponKind.Knife?"knife":"pistol")):-1,walkBody=Mathf.SmoothStep(0,1,throwWalk),walkUpper=walkBody*(1-Mathf.SmoothStep(0,1,throwBusy));
            // A throw's chest keeps its own lean whatever the hips under it do (the walk's and the crouch's hips tip differently from the throw's):
            // the first spine bone takes up the difference. Without it the trunk leaned back when winding up on the move.
            Quaternion spineFix=Quaternion.identity;bool fixSpine=throwPose&&hipsAt>=0&&spineAt>=0&&(bodyFrame>=0&&bodyFrame!=frame||walkFrame>=0);
            if(fixSpine)
            {
                var under=Data.bones[hipsAt].At(bodyFrame>=0?bodyFrame:frame).rotation;
                if(walkFrame>=0)under=Quaternion.Slerp(under,Data.bones[hipsAt].At(walkFrame).rotation,walkBody);
                spineFix=Quaternion.Inverse(under)*Data.bones[hipsAt].At(frame).rotation;
            }
            // A long gun keeps the Animator's pelvis heading under its chest and arms; the legs go where the take has them.
            bool ownHips=bodyWeight==0&&movedJump&&hipsAt>=0;
            if(ownHips)hipsTurn=Quaternion.Inverse(bones[hipsAt].localRotation)*Data.bones[hipsAt].At(frame).rotation;
            float blend=Mathf.SmoothStep(0,1,(Time.time-transitionAt)/blendSeconds);SourceFrame=frame;CaptureBodyFrame=bodyFrame;AppliedWeight=blend;
            if(bodyWeight>0&&!ownsTwist&&twist!=null){twist.BeginAuthoredPose();ownsTwist=true;}
            else if(bodyWeight==0&&ownsTwist&&twist!=null){twist.EndAuthoredPose();ownsTwist=false;}
            for(int i=0;i<bones.Length;i++)
            {
                if(bodyFrame==-2&&!upper[i]||bodyWeight==0&&upper[i]){last[i]=Map01PistolAnimationData.Pose.Read(bones[i]);continue;}
                float f=!upper[i]&&bodyFrame>=0?bodyFrame:frame;
                if(!newThrows && throwable && motor.IsSneaking && (holding || actions.ThrowableReleasing) && Data.bones[i].name.StartsWith("RightHand",StringComparison.Ordinal) && Data.bones[i].name!="RightHand") f=Clip(ThrowableKey()+"_crouch_prepare").start;
                var pose=Data.bones[i].At(f);
                if(fixSpine&&i==spineAt)pose.rotation=spineFix*pose.rotation;
                if(walkFrame>=0&&!rightArm[i]){float ww=upper[i]?walkUpper:walkBody;if(ww>0)pose=Map01PistolAnimationData.Pose.Mix(pose,Data.bones[i].At(walkFrame),ww);}
                if(ownHips){if(i==hipsAt)pose.rotation=bones[i].localRotation;else if(i==legAt[0]||i==legAt[1])pose.rotation=hipsTurn*pose.rotation;}
                // 29/11: with the knife the landing settles into the knife's own stance; settling into the Animator's turned the chest ~70 deg away.
                if(landing&&!upper[i])pose=Map01PistolAnimationData.Pose.Mix(pose,knife&&!throwable&&clips.ContainsKey("knife_attack_move")?Data.bones[i].At(MotionFrame(Locomotion("knife"))):throwable&&newThrows&&moveJump==null&&PoseSpeed<=.05f?Data.bones[i].At(Clip(ThrowableKey()+"_carry").At(clock,true)):(pistolOn&&!throwable||throwable&&moveJump!=null)&&clips.ContainsKey("jump_longgun")?Data.bones[i].At(MotionFrame(Locomotion("pistol"))):Map01PistolAnimationData.Pose.Read(bones[i]),moveJump!=null?Mathf.SmoothStep(0,1,(Time.time-landedAt-(PoseSpeed>.05f&&bodyWeight>0?.18f:.06f))/.28f):Mathf.SmoothStep(0,1,(Time.time-landedAt-.18f)/.28f));
                pose=Map01PistolAnimationData.Pose.Mix(previous[i],pose,stepIn&&!upper[i]?Mathf.SmoothStep(0,1,(Time.time-transitionAt)/.3f):blend);if(legMix<1&&(legUpper||!upper[i]))pose=Map01PistolAnimationData.Pose.Mix(legFrom[i],pose,legMix);last[i]=pose;
                if(pw>=1)continue;
                if(pw>0)pose=Map01PistolAnimationData.Pose.Mix(pose,Map01PistolAnimationData.Pose.Read(bones[i]),pw);
                pose.Apply(bones[i]);
            }
            if(newThrows)v38Weight=0f;
            else if(throwable && motor.IsSneaking && !jumping && !landing && (holding || actions.ThrowableReleasing)) {
                v38Weight=0f;float elapsed=actions.ThrowableReleasing?actions.ThrowableElapsed:0f;
                float enter=Mathf.SmoothStep(0f,1f,(Time.time-heldAt)/.35f);
                float weight=holding?enter:enter*(1f-Mathf.SmoothStep(0f,1f,(elapsed-.50f)/.15f));
                v41Layer.Apply(1f+elapsed*30f,weight);
            } else if(throwable && motor.IsSneaking && pw<.01f && !jumping && !landing) V38Arms(PoseSpeed>.05f); else v38Weight=0f;
            ActiveProp=prop;
            foreach(var entry in props)
            {
                bool on=entry.Key==prop;
                bool released=on&&throwable&&actions.ThrowableReleasing&&actions.ThrowableElapsed>=Map01NamActions.StoneReleaseDelay;
                entry.Value.root.SetActive(on&&!released);entry.Value.detached.SetActive(on);
                if(on) { float pf=!newThrows && throwable && motor.IsSneaking && (holding || actions.ThrowableReleasing)?Clip(ThrowableKey()+"_crouch_prepare").start:frame; ApplyProp(entry.Value,pf,released); if(released)V41FlushRelease(entry.Value); }
            }
            SetKnifeHidden(prop=="Knife");
            bool pistolAway=id.StartsWith("pistol_holster",StringComparison.Ordinal),holstering=pistolAway||id.StartsWith("knife_holster",StringComparison.Ordinal);
            SetHolsterHidden(holstering||pistolHidden);
            if(holstering||id.StartsWith("pistol_draw",StringComparison.Ordinal)||pistolHidden)combat.GunPresentationReady=false;
            ShowPistolVisual(pistolAway&&frame<ClipEvent(id),frame);
            if(prop=="Pistol")ApplyPistol(frame);
        }
        // Crouched, a throw or the knife's holster is the upper body's: the legs keep the crouch they are in, the refreshed
        // knife or pistol crouch or the Animator's (long guns). The takes' own legs stood Nam up for the holster's second
        // after a knife-to-rifle switch, and the crouched throw sits 6 cm above the rifle crouch (2026-10-23).
        const float KneelBlendSeconds=.35f;
        static bool Kneels(string id)=>id=="pistol_kneel"||id=="pistol_kneel_fire";
        float CrouchLegs()=>combat.EquippedKind==WeaponKind.Knife?MotionFrame(Locomotion("knife"))
            :combat.EquippedKind==WeaponKind.Pistol?MotionFrame(Locomotion("pistol")):-2;
        // Blender 30/11 (director-approved): crouched, the draws and holsters have their own takes on the crouch's trunk; the standing ones straightened him up.
        string Crouched(string id)=>motor.IsSneaking&&clips.ContainsKey(id+"_crouch")?id+"_crouch":id;
        string Locomotion(string kind)=>motor.IsSneaking?kind+"_crouch":PoseSpeed>.05f?kind+(motor.IsSprinting?"_run":"_walk"):kind+(kind=="knife"?"_idle":"_carry");
        float MotionSeconds()=>gaitClock;
        string MoveGait(Vector3 travel)=>clips.ContainsKey("jump_unarmed_walkL")&&motor.PlanarSpeed>.6f&&Vector3.Dot(travel.normalized,motor.transform.forward)>.7f?motor.PlanarSpeed>4?"_run":"_walk":null;
        // The knee that drives up (and the foot that will land): the take whose legs are nearer to the ones he has now, so neither leg swings through.
        string LeadSide(string id,int at)
        {
            if(!clips.ContainsKey(id+"L")||!clips.ContainsKey(id+"R"))return "L";
            float Far(string side){float sum=0,f=Clip(id+side).start+at;foreach(int i in legAt)if(i>=0)sum+=Quaternion.Angle(MotionId!=null?last[i].rotation:bones[i].localRotation,Data.bones[i].At(f).rotation);return sum;}
            return Far("L")<=Far("R")?"L":"R";
        }
        // Touch-down is a step of the gait ("|event=" = that frame of the walk / run the take was built on): the step clock goes there, and the
        // Animator's locomotion (long gun, bare hands) is entered at the same foot.
        void SyncStep(string id,string kind)
        {
            float at=ClipEvent(id);
            if(!stepSynced&&at<float.MaxValue&&motor.PlanarSpeed>.05f&&!motor.IsSneaking)
            {
                stepSynced=true;var from=Clip(kind+moveJump.Substring(0,moveJump.Length-1));var to=Clip(Locomotion(kind));
                gaitClock=(at+1)/(from.end-from.start)*(to.end-to.start)/60;
            }
            if(animatorSynced||Time.time-landedAt>.2f||!actor.IsInTransition(0))return;
            var next=actor.GetNextAnimatorStateInfo(0);if(!next.loop)return;
            animatorSynced=true;actor.CrossFadeInFixedTime(next.fullPathHash,.08f,0,((moveJump.StartsWith("_run",StringComparison.Ordinal)?moveJump[^1]=='L'?.355f:.84f:moveJump[^1]=='L'?.39f:.9f)+(Time.time-landedAt)/Mathf.Max(.1f,next.length))*next.length);
        }
        float MotionFrame(string id)=>Clip(id).At(PoseSpeed>.05f?MotionSeconds():id.EndsWith("_crouch")?0:clock,true);
        void ApplyProp(PropPlayer prop,float frame,bool released)
        {
            for(int i=0;i<prop.parts.Length;i++)
            {
                // The pin stays with the left hand. Map01StoneThrow owns the one airborne F1 lever.
                var t=prop.parts[i];bool detached=released&&t.name.StartsWith("ring",StringComparison.Ordinal);
                var parent=detached?prop.detached.transform:prop.root.transform;
                if(t.parent!=parent)t.SetParent(parent,false);
                prop.data.parts[i].track.At(frame).Apply(t);t.gameObject.SetActive(prop.data.parts[i].Visible(frame));
            }
        }
        void ApplyPistol(float frame)
        {
            if(pistol==null||pistol.GunTransform==null||pistolParts==null)return;
            var gun=pistol.GunTransform;
            // Gameplay restore may return the gun to the generic weapon anchor. The take is right-hand local.
            if(gun.parent!=hand)gun.SetParent(hand,false);
            var prop=Data.FindProp("Pistol");prop.root.At(frame).Apply(gun);
            for(int i=0;i<pistolParts.Length;i++)
            {
                var t=pistolParts[i];if(t==null)continue;
                var world=hand.localToWorldMatrix*NamMotionData.Matrix(prop.parts[i].track.At(frame));
                var local=t.parent.worldToLocalMatrix*world;
                new Map01PistolAnimationData.Pose{position=local.GetColumn(3),rotation=local.rotation,scale=local.lossyScale}.Apply(t);
                t.gameObject.SetActive(prop.parts[i].Visible(frame));
            }
        }
        void SetKnifeHidden(bool hidden)
        {
            var weapon=combat.WeaponFor(WeaponKind.Knife);
            if(hidden&&weapon!=null)
                foreach(var r in weapon.GetComponentsInChildren<Renderer>(true)){if(!knifeRenderers.ContainsKey(r))knifeRenderers[r]=r.enabled;r.enabled=false;}
            if(!hidden){foreach(var pair in knifeRenderers)if(pair.Key!=null)pair.Key.enabled=pair.Value;knifeRenderers.Clear();}
        }
        void SetHolsterHidden(bool hidden)
        {
            var weapon=combat.WeaponFor(combat.EquippedKind);
            // The carrier runs later and shows the rifle's magazine every frame; without this it floated beside the holstering hand.
            if(magazines==null&&actor!=null)magazines=actor.GetComponentInChildren<ReloadMagazineCarrier>(true);
            if(magazines!=null)magazines.Hidden=hidden;
            if(hidden&&weapon!=null)
                foreach(var r in weapon.GetComponentsInChildren<Renderer>(true)){if(!holsterRenderers.ContainsKey(r))holsterRenderers[r]=r.enabled;r.enabled=false;}
            if(!hidden){foreach(var pair in holsterRenderers)if(pair.Key!=null)pair.Key.enabled=pair.Value;holsterRenderers.Clear();}
        }
        void Release()
        {
            ReleaseState();fadeOutAt=-1;
            if(bones!=null)for(int i=0;i<bones.Length;i++)last[i]=Map01PistolAnimationData.Pose.Read(bones[i]);
        }
        // Claude 26/11 (step 3). The K-54 draw/holster takes appended by T049NamArmFix (clip label "...|event=<frame>": the frame the
        // gun leaves the hand, or is in it). Equip switches the real pistol off before its holster plays, so a render-only copy
        // made inside an inactive holder (no Weapon script ever wakes on it) shows the gun going back into the holster.
        float pistolDrawAt=-100,pistolHolsterAt=-100;GameObject pistolVisual,pistolVisualHolder;
        bool HasPistolDraw=>clips!=null&&clips.ContainsKey("pistol_draw")&&clips.ContainsKey("pistol_holster");
        float ClipEvent(string id)
        {
            if(clips==null||!clips.TryGetValue(id,out var c)||c.label==null)return float.MaxValue;
            int at=c.label.IndexOf("|event=",StringComparison.Ordinal);
            return at>=0&&float.TryParse(c.label.Substring(at+7),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var f)?f:float.MaxValue;
        }
        /// <summary>How long the K-54 is still in the hand after another weapon is called for (lying down, the hand keeps its pistol grip that long).</summary>
        public float PistolShowsSeconds=>HasPistolDraw&&ClipEvent("pistol_holster")<float.MaxValue?Clip("pistol_holster").Seconds*Mathf.InverseLerp(Clip("pistol_holster").start,Clip("pistol_holster").end,ClipEvent("pistol_holster")):0;
        void ShowPistolVisual(bool show,float frame)
        {
            if(!show){if(pistolVisual!=null)pistolVisual.SetActive(false);return;}
            if(pistolVisual==null)
            {
                if(pistol==null||pistol.GunTransform==null)return;
                pistolVisualHolder=new GameObject("K54 holster visual holder");pistolVisualHolder.SetActive(false);pistolVisualHolder.transform.SetParent(hand,false);
                pistolVisual=Instantiate(pistol.GunTransform.gameObject,pistolVisualHolder.transform,false);pistolVisual.name="K54 holster visual";
                foreach(var b in pistolVisual.GetComponentsInChildren<MonoBehaviour>(true))DestroyImmediate(b);
                foreach(var b in pistolVisual.GetComponentsInChildren<Behaviour>(true))b.enabled=false; // lights, audio: off (URP light data depends on the Light)
                foreach(var c in pistolVisual.GetComponentsInChildren<Collider>(true))DestroyImmediate(c);
                // Only the gun's meshes, each as the real gun has it: no muzzle flame, tracer or particles.
                var real=pistol.GunTransform.GetComponentsInChildren<Renderer>(true);var copy=pistolVisual.GetComponentsInChildren<Renderer>(true);
                for(int i=0;i<copy.Length;i++)
                    copy[i].enabled=(copy[i] is MeshRenderer||copy[i] is SkinnedMeshRenderer)&&i<real.Length&&real[i].enabled;
                pistolVisual.SetActive(true);pistolVisual.transform.SetParent(hand,false);pistolVisualHolder.SetActive(true);
                Destroy(pistolVisualHolder);
            }
            pistolVisual.SetActive(true);
            Data.FindProp("Pistol").root.At(frame).Apply(pistolVisual.transform);
        }
        void ReleaseState()
        {
            if(pistolVisual!=null)pistolVisual.SetActive(false);
            AppliedWeight=0;MotionId=null;ActiveProp=null;
            foreach(var p in props.Values){p.root.SetActive(false);p.detached.SetActive(false);}
            SetKnifeHidden(false);
            SetHolsterHidden(false);
            if(ownsTwist&&twist!=null)twist.EndAuthoredPose();ownsTwist=false;
        }

        // Claude 26/11 (approved step 1). Every take used to blend in over 0.1 s however far the hands had to go: a reload from
        // the low carry moved the wrist 20 cm a frame (about 12 m/s). The blend now lasts as long as the hands need at about
        // 3 m/s at its fastest, 0.1-0.4 s. Reactions (a stab, a shot, a throw, a jump) keep their snap.
        const float TeleportMetres=1.5f,FallGraceSeconds=.15f,FadeOutSeconds=.2f,MinBlend=.1f,MaxBlend=.4f,BlendSecondsPerMetre=.5f;
        float blendSeconds=MinBlend,fadeOutAt=-1,airborneFor;
        Vector3 lastRoot;bool rootKnown;
        Map01PistolAnimationData.Pose[] fadeFrom,measureHold;
        float BlendSeconds(string id,float frame,float bodyWeight)
        {
            if(bodyWeight==0||id.StartsWith("jump_",StringComparison.Ordinal)||id.StartsWith("knife_attack",StringComparison.Ordinal)||id.StartsWith("pistol_fire",StringComparison.Ordinal)||id=="pistol_kneel_fire"||id.EndsWith("_throw",StringComparison.Ordinal))return MinBlend;
            var hips=actor.GetBoneTransform(HumanBodyBones.Hips);var left=actor.GetBoneTransform(HumanBodyBones.LeftHand);var right=actor.GetBoneTransform(HumanBodyBones.RightHand);
            if(hips==null||left==null||right==null)return MinBlend;
            if(measureHold==null||measureHold.Length!=bones.Length)measureHold=new Map01PistolAnimationData.Pose[bones.Length];
            for(int i=0;i<bones.Length;i++)if(upper[i])measureHold[i]=Map01PistolAnimationData.Pose.Read(bones[i]);
            for(int i=0;i<bones.Length;i++)if(upper[i])previous[i].Apply(bones[i]);
            Vector3 l0=hips.InverseTransformPoint(left.position),r0=hips.InverseTransformPoint(right.position);
            for(int i=0;i<bones.Length;i++)if(upper[i])Data.bones[i].At(frame).Apply(bones[i]);
            Vector3 l1=hips.InverseTransformPoint(left.position),r1=hips.InverseTransformPoint(right.position);
            for(int i=0;i<bones.Length;i++)if(upper[i])measureHold[i].Apply(bones[i]);
            float metres=Mathf.Max(hips.TransformVector(l1-l0).magnitude,hips.TransformVector(r1-r0).magnitude);
            return Mathf.Clamp(metres*BlendSecondsPerMetre,MinBlend,MaxBlend);
        }

        // Claude 26/11 (approved step 1). Handing the arms back to the Animator (to the rifle, or empty hands) cut over in one frame
        // (wrists 25-29 cm). The last pose is now held and faded out over the Animator's in 0.2 s. A cinematic, a story action or
        // death still takes the arms at once through Release().
        void FadeOut()
        {
            if(MotionId!=null)
            {
                if(fadeFrom==null||fadeFrom.Length!=last.Length)fadeFrom=new Map01PistolAnimationData.Pose[last.Length];
                Array.Copy(last,fadeFrom,last.Length);fadeOutAt=Time.time;ReleaseState();
            }
            if(fadeOutAt<0){Release();return;}
            float weight=1f-Mathf.SmoothStep(0,1,(Time.time-fadeOutAt)/FadeOutSeconds);
            if(weight<=0){Release();return;}
            for(int i=0;i<bones.Length;i++)
            {
                var pose=Map01PistolAnimationData.Pose.Mix(Map01PistolAnimationData.Pose.Read(bones[i]),fadeFrom[i],weight);
                pose.Apply(bones[i]);last[i]=pose;
            }
        }
        void OnDisable(){if(Data!=null)Release();}
        void OnDestroy()
        {
            if(combat!=null)combat.Attacked-=Attacked;
            if(v29Copy!=null)Destroy(v29Copy);
            if(pistolVisual!=null)Destroy(pistolVisual);
            foreach(var p in props.Values){if(p.root!=null)Destroy(p.root);if(p.detached!=null)Destroy(p.detached);}
        }
    }
}
