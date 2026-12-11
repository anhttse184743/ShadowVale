using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace ShadowVale.Map01
{
    /// <summary>Avatar-specific rifle mount measured once in the existing aim reference pose.</summary>
    [DefaultExecutionOrder(145),DisallowMultipleComponent]
    public sealed class Map01EnemyGrip:MonoBehaviour
    {
        // carryPos/carryRot: the rifle in the LEFT hand's frame in the aim pose (the commander's one-hand carry, 02/12/2026)
        struct Mount{public Quaternion gun,leftWrist,carryRot;public Vector3 rightPalm,leftPalm,carryPos;}
        static readonly Dictionary<Avatar,Mount> mounts=new();
        static readonly Dictionary<Avatar,Mount> patrolMounts=new();
        static readonly Dictionary<Avatar,Mount> coverMounts=new();
        Mount patrolMount; bool hasPatrol;
        Mount coverMount; bool hasCover;
        public static void ResetPatrolCalibration() { patrolMounts.Clear(); coverMounts.Clear(); }
        Animator actor;Map01Rifle rifle;Map01EnemyController owner;Mount mount;Vector3 grip;
        IMapTwoGuard chapterOwner;
        bool standalone, useVisibleSupportPalm;
        MeshFilter supportWood;
        public bool Calibrated{get;private set;}
        public float PalmError{get;private set;}
        public float WristBend{get;private set;}
        public static Map01EnemyGrip BindPreview(Animator actor)
        {
            var result=actor.gameObject.AddComponent<Map01EnemyGrip>();
            result.actor=actor;result.rifle=Map01Rifle.Attach(actor);result.Calibrate();return result;
        }
        /// <summary>The engaged grip for someone who is not a guard (Night 3's comrades on Map 2, on the guards' controller).</summary>
        public static Map01EnemyGrip BindStandalone(Animator actor, bool useVisibleSupportPalm = false)
        {
            if(actor==null||!actor.isHuman)return null;
            var result=actor.GetComponent<Map01EnemyGrip>();if(result==null)result=actor.gameObject.AddComponent<Map01EnemyGrip>();
            result.standalone=true;result.useVisibleSupportPalm=useVisibleSupportPalm;result.actor=actor;result.rifle=Map01Rifle.Attach(actor);result.Calibrate();return result;
        }
        public static Map01EnemyGrip Bind(Map01EnemyController guard)
        {
            var actor=guard.GetComponentInChildren<Animator>();if(actor==null||!actor.isHuman)return null;
            var result=actor.GetComponent<Map01EnemyGrip>()??actor.gameObject.AddComponent<Map01EnemyGrip>();
            result.owner=guard;result.actor=actor;result.rifle=Map01Rifle.Attach(actor);result.Calibrate();return result;
        }
        public static Map01EnemyGrip Bind(IMapTwoGuard guard)
        {
            var actor=guard.gameObject.GetComponentInChildren<Animator>();if(actor==null||!actor.isHuman)return null;
            var result=actor.GetComponent<Map01EnemyGrip>()??actor.gameObject.AddComponent<Map01EnemyGrip>();
            result.chapterOwner=guard;result.actor=actor;result.rifle=Map01Rifle.Attach(actor);result.Calibrate();return result;
        }
        static Vector3 Palm(Transform hand)
        {
            var tip=hand.Cast<Transform>().FirstOrDefault(t=>t.name.ToLowerInvariant().Contains("end"));
            return tip!=null?hand.InverseTransformPoint(tip.position)*.43f:Vector3.zero;
        }
        void Calibrate()
        {
            if(Calibrated||rifle==null||rifle.weapon==null)return;
            if (useVisibleSupportPalm)
                supportWood = rifle.weapon.GetComponentsInChildren<MeshFilter>()
                    .FirstOrDefault(filter => filter.name == "r_woodLower_low" && filter.sharedMesh != null);
            var handle=rifle.weapon.GetComponentsInChildren<Renderer>().FirstOrDefault(r=>r.name.StartsWith("bl_grip_low"));
            grip=handle!=null?rifle.weapon.transform.InverseTransformPoint(handle.bounds.center):Vector3.zero;
            if(!mounts.TryGetValue(actor.avatar,out mount)){
                var clip=actor.runtimeAnimatorController!=null?actor.runtimeAnimatorController.animationClips.FirstOrDefault(c=>c.name.StartsWith("Nam_Rifle_AimIdle")||c.name.StartsWith("Enemy_Rifle_AimIdle")):null;
                if(clip==null)return;
                using(var pose=new Map01CinematicPose(actor)){
                    pose.Sample(clip,0);var right=actor.GetBoneTransform(HumanBodyBones.RightHand);
                    var left=actor.GetBoneTransform(HumanBodyBones.LeftHand);var lower=actor.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                    mount=new Mount{gun=Quaternion.Inverse(right.rotation)*actor.transform.rotation*Quaternion.Euler(0,0,-90),
                        rightPalm=Palm(right),leftPalm=Palm(left),leftWrist=Quaternion.Inverse(lower.rotation)*left.rotation};
                    // The commander's free-right-hand takes (throw, order, call) were built in Blender with the rifle following
                    // the left hand from this very pose (Dich_Ngam frame 1 = AimIdle frame 0): the same offset here.
                    var gunRotation=right.rotation*mount.gun;
                    var gunPosition=right.TransformPoint(mount.rightPalm-mount.gun*Vector3.Scale(grip,rifle.weapon.transform.localScale));
                    mount.carryRot=Quaternion.Inverse(left.rotation)*gunRotation;
                    mount.carryPos=Quaternion.Inverse(left.rotation)*(gunPosition-left.position);
                }
                mounts[actor.avatar]=mount;
            }
            var patrol=actor.runtimeAnimatorController!=null?actor.runtimeAnimatorController.animationClips.FirstOrDefault(c=>c.name.StartsWith("Enemy_Patrol_Walk")):null;
            if (actor.runtimeAnimatorController is AnimatorOverrideController commander &&
                commander.name == "EnemyCommander_NamRifle")
                patrol = commander.animationClips.FirstOrDefault(c => c.name == "Nam_Rifle_Walk_F") ?? patrol;
            if(patrol!=null)
            {
                if(!patrolMounts.TryGetValue(actor.avatar,out patrolMount))
                {
                    patrolMount=LineMount(patrol);
                    patrolMounts[actor.avatar]=patrolMount;
                }
                hasPatrol=true;
            }
            // The commander's crouch behind cover (Enemy_Cmd_Cover): the rifle along his two hands, as in Blender.
            var cover=actor.runtimeAnimatorController!=null?actor.runtimeAnimatorController.animationClips.FirstOrDefault(c=>c.name==CoverClip):null;
            if(cover!=null)
            {
                if(!coverMounts.TryGetValue(actor.avatar,out coverMount)){coverMount=LineMount(cover);coverMounts[actor.avatar]=coverMount;}
                hasCover=true;
            }
            Calibrated=true;
        }
        /// <summary>A mount for a two-handed hold where the rifle lies along the line from the right palm to the left one.</summary>
        Mount LineMount(AnimationClip clip)
        {
            using(var pose=new Map01CinematicPose(actor,skinGrounding:false))
            {
                pose.Sample(clip,0);
                var right=actor.GetBoneTransform(HumanBodyBones.RightHand);var left=actor.GetBoneTransform(HumanBodyBones.LeftHand);var lower=actor.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                var rightPalm=Palm(right);var leftPalm=Palm(left);
                var handDirection=left.TransformPoint(leftPalm)-right.TransformPoint(rightPalm);
                var localDirection=new Vector3(-.025f,.01f,.32f)-grip;
                var gunRotation=Quaternion.LookRotation(handDirection,actor.transform.up)*Quaternion.Inverse(Quaternion.LookRotation(localDirection,Vector3.left));
                return new Mount{gun=Quaternion.Inverse(right.rotation)*gunRotation,rightPalm=rightPalm,leftPalm=leftPalm,leftWrist=Quaternion.Inverse(lower.rotation)*left.rotation};
            }
        }
        void LateUpdate()
        {
            if(standalone){if(Calibrated&&rifle!=null&&rifle.weapon!=null&&rifle.weapon.gameObject.activeInHierarchy)Apply();return;}
            if(!MapTwoBridge.Gone(chapterOwner))
            {
                if(chapterOwner.Dead){HoldDeathMount();return;}
                deathMounted=false;
                if(Calibrated&&rifle!=null&&rifle.weapon!=null&&rifle.weapon.gameObject.activeInHierarchy)
                    Apply(!chapterOwner.Alerted&&actor.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"));
                return;
            }
            if(owner!=null&&!owner.Alive){HoldDeathMount();return;}
            deathMounted=false;
            if(!Calibrated||owner==null||!owner.WeaponPoseAvailable||rifle==null||rifle.weapon==null||!rifle.weapon.gameObject.activeInHierarchy)return;
            if(ApplyCommanderTake())return;
            Apply(!owner.Engaged && actor.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"));
        }

        // ---- the commander's own takes (Map01CommanderActions; Blender Dich_ChiHuy_DongTac_02-12.blend) ----
        public const string CoverClip="Enemy_Cmd_Cover";
        static readonly int LeftCarryTag=Animator.StringToHash("LeftCarry"),FreeLeftTag=Animator.StringToHash("FreeLeft"),CoverTag=Animator.StringToHash("Cover");
        /// <summary>Seconds over which the rifle passes from the right hand's aim mount to the left hand (and back at the end).</summary>
        public const float CarryBlendSeconds=.25f;
        /// <summary>Break-free (170 frames): the left hand is his own until frame 96, back on the foregrip by frame 110.</summary>
        public const int FreeLeftFrom=96,FreeLeftTo=110,FreeLeftFrames=170;
        /// <summary>Break-free: the rifle passes from the patrol hold to the aim mount over these frames.</summary>
        public const int FreeAimFrom=100,FreeAimTo=150;
        static Mount Blend(Mount a,Mount b,float t)=>new Mount{gun=Quaternion.Slerp(a.gun,b.gun,t),leftWrist=Quaternion.Slerp(a.leftWrist,b.leftWrist,t),
            rightPalm=Vector3.Lerp(a.rightPalm,b.rightPalm,t),leftPalm=Vector3.Lerp(a.leftPalm,b.leftPalm,t),carryRot=b.carryRot,carryPos=b.carryPos};
        /// <summary>Which hold was applied last: aim, patrol, carry (rifle in the left hand), free (left hand off it), cover.</summary>
        public string Mode{get;private set;}="aim";
        /// <summary>How much of the rifle followed the left hand at the last carry frame (0 = the aim mount, 1 = all in the left hand).</summary>
        public float CarryWeight{get;private set;}

        /// <summary>
        /// Throw / order / call (tag LeftCarry): the right hand is busy, the rifle goes with the left hand at its aim-pose offset
        /// (both ends of the clips are the exact aim pose, so it leaves and rejoins the aim mount without a jump).
        /// Break-free (FreeLeft): the left hand grabs at Nam's arm, then comes back to the foregrip. Cover: along both hands.
        /// </summary>
        bool ApplyCommanderTake()
        {
            var st=actor.GetCurrentAnimatorStateInfo(0);
            if(actor.IsInTransition(0)&&actor.GetAnimatorTransitionInfo(0).normalizedTime>.5f)st=actor.GetNextAnimatorStateInfo(0);
            if(st.tagHash==CoverTag&&hasCover){Mode="cover";CarryWeight=0;Place(coverMount,true,1f,0f);return true;}
            if(st.tagHash==LeftCarryTag)
            {
                float t=Mathf.Clamp01(st.normalizedTime),len=st.length>0?st.length:1f;
                CarryWeight=Mathf.Clamp01(Mathf.Min(t,1-t)*len/CarryBlendSeconds);
                Mode="carry";Place(mount,false,1-CarryWeight,CarryWeight);return true;
            }
            if(st.tagHash==FreeLeftTag)
            {
                float frame=Mathf.Clamp01(st.normalizedTime)*(FreeLeftFrames-1)+1;
                // He is caught off guard (never engaged when Nam's knife comes): the rifle starts in the patrol hold he had, and
                // goes over to the aim mount as he turns on Nam (frames 100-150) - no jump on either side.
                var m=hasPatrol?Blend(patrolMount,mount,Mathf.SmoothStep(0,1,Mathf.InverseLerp(FreeAimFrom,FreeAimTo,frame))):mount;
                Mode="free";CarryWeight=0;Place(m,false,Mathf.SmoothStep(0,1,Mathf.InverseLerp(FreeLeftFrom,FreeLeftTo,frame)),0f);return true;
            }
            return false;
        }
        bool deathMounted;
        /// <summary>
        /// The death clips (Enemy_Death_*, Blender 02/12) lay the rifle on the ground in the AIM mount. Without this the
        /// rifle kept whichever mount was applied last, so a guard shot while patrolling fell with it 51° off.
        /// </summary>
        void HoldDeathMount()
        {
            if(deathMounted||!Calibrated||rifle==null||rifle.weapon==null)return;
            var gun=rifle.weapon.transform;
            gun.localRotation=mount.gun;gun.localPosition=mount.rightPalm-mount.gun*Vector3.Scale(grip,gun.localScale);
            deathMounted=true;
        }
        /// <summary>
        /// The tutorial film's rifle-butt shove and smash (Blender `linh_tan_thu_sung_theo_tay.py`, 10/12): the rifle lies along
        /// the line from the right palm to the left one, magazine down, grip in the right palm. The clips carry the left arm
        /// already on the foregrip, so only the rifle is placed (the aim mount would point it forward like a spear).
        /// </summary>
        public void ApplyAlongHands()
        {
            if(!Calibrated||rifle==null||rifle.weapon==null)return;
            var right=actor.GetBoneTransform(HumanBodyBones.RightHand);var left=actor.GetBoneTransform(HumanBodyBones.LeftHand);
            var along=left.TransformPoint(mount.leftPalm)-right.TransformPoint(mount.rightPalm);
            if(along.sqrMagnitude<1e-6f)return;
            var gun=rifle.weapon.transform;
            var localDirection=new Vector3(-.025f,.01f,.32f)-grip;
            var world=Quaternion.LookRotation(along,actor.transform.up)*Quaternion.Inverse(Quaternion.LookRotation(localDirection,Vector3.left));
            gun.localRotation=Quaternion.Inverse(right.rotation)*world;
            gun.localPosition=mount.rightPalm-gun.localRotation*Vector3.Scale(grip,gun.localScale);
            Mode="along";CarryWeight=0;
        }
        public void Apply(bool patrol=false)
        {
            if(!Calibrated)return;
            Mode=patrol?"patrol":"aim";CarryWeight=0;
            Place(patrol&&hasPatrol?patrolMount:mount,patrol,1f,0f);
        }
        /// <summary>
        /// The rifle on <paramref name="m"/>; <paramref name="carry"/> of the way to the left hand's carry offset; the left hand
        /// <paramref name="leftWeight"/> of the way from where the clip has it to the foregrip (1 = on it, as before 02/12).
        /// <paramref name="patrol"/>: the support point and elbow of a two-hand line mount (patrol, cover) rather than the aim's.
        /// </summary>
        void Place(Mount m,bool patrol,float leftWeight,float carry)
        {
            var gun=rifle.weapon.transform;
            gun.localRotation=m.gun;gun.localPosition=m.rightPalm-m.gun*Vector3.Scale(grip,gun.localScale);
            var left=actor.GetBoneTransform(HumanBodyBones.LeftHand);
            if(carry>0f)
                gun.SetPositionAndRotation(Vector3.Lerp(gun.position,left.position+left.rotation*m.carryPos,carry),
                    Quaternion.Slerp(gun.rotation,left.rotation*m.carryRot,carry));
            if(leftWeight<=0f)return;
            left.localRotation=leftWeight>=1f?m.leftWrist:Quaternion.Slerp(left.localRotation,m.leftWrist,leftWeight);
            var elbow=actor.GetBoneTransform(HumanBodyBones.Chest).position-actor.transform.right*(patrol?.27f:.4f)-actor.transform.up*(patrol?.26f:.3f);
            // Recalculate the palm offset as the forearm rotates, so the visible palm
            // reaches the foregrip rather than only placing the wrist at that point.
            var support = patrol ? gun.TransformPoint(new Vector3(-.025f, .01f, .32f)) : rifle.support.position;
            if (supportWood != null && !patrol)
                support = UnderForegrip(support);
            var leftPalm = m.leftPalm;
            if (useVisibleSupportPalm)
            {
                // The commander's hand has finger roots instead of the legacy end marker.
                var middle = actor.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
                if (middle != null)
                    leftPalm = left.InverseTransformPoint(Vector3.Lerp(left.position, middle.position, .55f));
            }
            // Part way (the break-free's hand coming back): to a point between where the clip has the palm and the foregrip.
            var animatedPalm = left.TransformPoint(leftPalm);
            for (int i = 0; i < 3; i++)
                Map01ArmContact.Reach(actor, true, (leftWeight >= 1f ? support : Vector3.Lerp(animatedPalm, support, leftWeight)) - left.TransformVector(leftPalm), elbow, 1);
            PalmError = Vector3.Distance(left.TransformPoint(leftPalm), support);
            WristBend=Quaternion.Angle(m.leftWrist,left.localRotation);
        }

        Vector3 UnderForegrip(Vector3 fallback)
        {
            var wood = supportWood.transform;
            var bounds = supportWood.sharedMesh.bounds;
            var middle = wood.TransformPoint(bounds.center);
            var barrel = rifle.weapon.Muzzle.position - middle;
            var down = Vector3.ProjectOnPlane(Vector3.down, barrel).normalized;
            if (down.sqrMagnitude < .001f) return fallback;

            var localDown = wood.InverseTransformVector(down);
            float thickness = float.PositiveInfinity;
            for (int axis = 0; axis < 3; axis++)
            {
                float rate = Mathf.Abs(localDown[axis]);
                if (rate > .0001f) thickness = Mathf.Min(thickness, bounds.extents[axis] / rate);
            }
            return float.IsInfinity(thickness) ? fallback : middle + down * (thickness + .01f);
        }
    }
}
