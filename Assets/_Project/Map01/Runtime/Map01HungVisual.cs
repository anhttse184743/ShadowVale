using UnityEngine;
using UnityEngine.AI;

namespace ShadowVale.Map01
{
    /// <summary>
    /// Visual-only replacement. Existing rescue, navigation and save identity stay on Hung.
    /// Follows the quest: held captive at the jetty (kneeling, wrists roped behind his back), stands
    /// up when Nam frees him, limps home during the escort, then rests on a cot while talking at base.
    /// A shot that brings him down plays the hit-and-fall from whatever he was doing.
    /// </summary>
    public sealed class Map01HungVisual : MonoBehaviour
    {
        public const string CaptiveState = "BiTroi", StandUpState = "DungDay", WoundedState = "Wounded",
            LocomotionState = "Locomotion", TalkingState = "Talking", DieState = "Die";

        public Animator actor;
        [Tooltip("Hemp rope wound round his wrists while he is held captive.")]
        public Material ropeMaterial;
        private Map01Mission mission;
        private Map01Rescue rescue;
        private Map01Quest quest;
        private NavMeshAgent agent;
        private Renderer[] placeholder;
        private bool down;
        private Map01HungRest resting;
        private RuntimeAnimatorController stageController;
        private bool captivePresentation,boundDead;
        private Map01CinematicPose corpsePose;
        public void BeginCaptivePresentation(){captivePresentation=true;talkUntil=0;if(rope==null&&ropeMaterial!=null)rope=TieRope();if(rope!=null)rope.SetActive(true);}
        public void SampleCaptiveContacts(){if(rope==null&&ropeMaterial!=null)rope=TieRope();if(rope!=null){rope.SetActive(true);BindWrists();}}
        private bool boundWristRestReady;
        private Quaternion leftBoundWristRest,rightBoundWristRest;
        public float BoundWristSideOffset { get; private set; }
        public float BoundWristSpan { get; private set; }
        public float BoundWristReachError { get; private set; }
        /// <summary>Keep the paired wrists behind the pelvis after a cinematic recoil.</summary>
        public void StabilizeBoundHands(){
            if(actor==null||!actor.isHuman)return;
            var hips=actor.GetBoneTransform(HumanBodyBones.Hips);
            var left=actor.GetBoneTransform(HumanBodyBones.LeftHand);
            var right=actor.GetBoneTransform(HumanBodyBones.RightHand);
            var leftLeg=actor.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            var rightLeg=actor.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            if(hips==null||left==null||right==null||leftLeg==null||rightLeg==null)return;
            if(!boundWristRestReady){
                leftBoundWristRest=left.localRotation;rightBoundWristRest=right.localRotation;
                if(actor.avatar!=null)foreach(var bone in actor.avatar.humanDescription.skeleton){
                    if(bone.name==left.name)leftBoundWristRest=bone.rotation;
                    if(bone.name==right.name)rightBoundWristRest=bone.rotation;
                }
                boundWristRestReady=true;
            }
            // Pelvis orientation stays independent of the chest's punch reaction.
            var across=Vector3.ProjectOnPlane(rightLeg.position-leftLeg.position,Vector3.up).normalized;
            if(across.sqrMagnitude<.01f)across=transform.right;
            var forward=Vector3.Cross(across,Vector3.up).normalized;
            var centre=hips.position-forward*.24f+Vector3.up*.06f;
            var leftTarget=centre-across*.045f+Vector3.up*.012f;
            var rightTarget=centre+across*.045f-Vector3.up*.012f;
            Map01ArmContact.Reach(actor,true,leftTarget,hips.position-across*.36f-forward*.10f+Vector3.up*.22f,1);
            Map01ArmContact.Reach(actor,false,rightTarget,hips.position+across*.36f-forward*.10f+Vector3.up*.22f,1);
            left.localRotation=leftBoundWristRest;right.localRotation=rightBoundWristRest;
            BoundWristSideOffset=Mathf.Abs(Vector3.Dot((left.position+right.position)*.5f-centre,across));
            BoundWristSpan=Vector3.Distance(left.position,right.position);
            BoundWristReachError=Mathf.Max(Vector3.Distance(left.position,leftTarget),Vector3.Distance(right.position,rightTarget));
        }
        /// <summary>Report the bound-wrist placement of an authored pose (the paired interrogation) without moving it.</summary>
        public void MeasureBoundHands(){
            if(actor==null||!actor.isHuman)return;
            var hips=actor.GetBoneTransform(HumanBodyBones.Hips);
            var left=actor.GetBoneTransform(HumanBodyBones.LeftHand);
            var right=actor.GetBoneTransform(HumanBodyBones.RightHand);
            var leftLeg=actor.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            var rightLeg=actor.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            if(hips==null||left==null||right==null||leftLeg==null||rightLeg==null)return;
            var across=Vector3.ProjectOnPlane(rightLeg.position-leftLeg.position,Vector3.up).normalized;
            if(across.sqrMagnitude<.01f)across=transform.right;
            BoundWristSideOffset=Mathf.Abs(Vector3.Dot((left.position+right.position)*.5f-hips.position,across));
            BoundWristSpan=Vector3.Distance(left.position,right.position);
            BoundWristReachError=0;
        }
        public void EndCaptivePresentation(bool executed){
            captivePresentation=false;boundDead=executed;
            if(executed){down=true;corpsePose?.Dispose();corpsePose=new Map01CinematicPose(actor);corpsePose.Sample(Map01CinematicPose.Clip("Hung_Bound_Execution"),3);corpsePose.Ground(mission.hung.position.y);SampleCaptiveContacts();}
            else RestoreAfterCinematic();
        }

        private float talkUntil;
        private int lastStage = -1;
        private bool standingUp;
        private float untieUntil;
        private float riseStarted;
        private bool sawRise;
        /// <summary>Ground speed (m/s) at which the Hung_DiKhapKhieng cycle plants its feet.</summary>
        public const float LimpSpeed = 1.8f;
        /// <summary>Escort pace (m/s). 26/11: 1.8 m/s read as a brisk walk, too fast for a wounded man.</summary>
        public const float EscortSpeed = 1.1f;
        /// <summary>
        /// Speed at which AC_Hung's wounded blend reaches the full limp. It equals the escort pace: blending toward
        /// the (much longer) idle clip stretches the cycle and the planted foot slides.
        /// </summary>
        public const float LimpBlendSpeed = EscortSpeed;
        private GameObject rope;
        private Mesh soleMesh;
        private Map01SkinContact skinContact;
        private AnimatorCullingMode rescueCulling;
        private bool rescueContactActive;
        private readonly System.Collections.Generic.List<Vector3> soleVertices = new System.Collections.Generic.List<Vector3>();

        /// <summary>True while the rope is shown on his wrists (held at the jetty).</summary>
        public bool RopeVisible => rope != null && rope.activeSelf;
        public void Speak(float seconds = 6) { if (!down) talkUntil = Time.time + seconds; }

        private void ResetPose()
        {
            talkUntil = 0;
            actor.SetBool("Dead", false); actor.SetBool("Talking", false); actor.SetFloat("Speed", 0);
        }

        public static void Attach(Map01Mission owner)
        {
            if (owner.hung == null || owner.hung.GetComponentInChildren<Map01HungVisual>() != null) return;
            var prefab = Resources.Load<Map01HungVisual>("Characters/HungVisual");
            if (prefab == null) return;
            var old = owner.hung.GetComponentsInChildren<Renderer>();
            var visual = Instantiate(prefab, owner.hung, false);
            if (visual.actor == null || !visual.actor.isHuman || !visual.actor.avatar.isValid) {
                Debug.LogError("Hung requires a valid Humanoid avatar.", visual);
                Destroy(visual.gameObject); return;
            }
            var calibration=Map01ActorAssets.Load();
            if(calibration!=null) {
                visual.transform.localScale=Vector3.one;
                float scale=calibration.namHeight/calibration.hungHeight;
                visual.actor.transform.localScale=Vector3.one*scale;
                visual.actor.transform.localPosition=Vector3.up*(-calibration.hungSole*scale);
            }
            visual.mission = owner;
            visual.rescue = owner.GetComponent<Map01Rescue>();
            visual.quest = owner.GetComponent<Map01Quest>();
            visual.agent = owner.hung.GetComponent<NavMeshAgent>();
            visual.placeholder = old;
            foreach (var renderer in old) if (renderer != null && renderer.enabled) renderer.forceRenderingOff = true;
            visual.stageController=visual.actor.runtimeAnimatorController;
            visual.actor.applyRootMotion = false;
            visual.ResetPose();
            visual.SnapToStage();
            visual.resting=visual.gameObject.AddComponent<Map01HungRest>();visual.resting.Initialize(owner,visual);
        }

        private void LateUpdate()
        {
            if (mission == null || (resting!=null&&resting.IsResting)) return;
            if(boundDead){corpsePose?.Sample(Map01CinematicPose.Clip("Hung_Bound_Execution"),3);corpsePose?.Ground(mission.hung.position.y);SampleCaptiveContacts();return;}
            if(captivePresentation){SampleCaptiveContacts();return;}

            bool rescueContact=rescue!=null&&(rescue.CurrentPhase==Map01Rescue.Phase.Untying||rescue.CurrentPhase==Map01Rescue.Phase.Rising);
            if (!down && (!mission.Cinematic||rescueContact)) AnchorToGround();
            // The rope is tied once the kneeling pose has been evaluated (and grounded), so it sits on his real wrists.
            if (rope == null && Captive && ropeMaterial != null
                && actor.GetCurrentAnimatorStateInfo(0).IsName(CaptiveState))
                rope = TieRope();
            if (rope != null && rope.activeSelf) BindWrists();
        }

        /// <summary>Lowest point of the baked skin, as the rescue grounding measures it (for the editor check).</summary>
        public static float BakedSoleY(Animator actor,Mesh scratch)
            =>Map01CinematicPose.LowestVisibleY(actor.GetComponentsInChildren<SkinnedMeshRenderer>(),scratch,new System.Collections.Generic.List<Vector3>(),true);

        public void BeginRescueContacts()
        {
            if(mission==null||down)return;
            if(!rescueContactActive){rescueCulling=actor.cullingMode;rescueContactActive=true;}
            actor.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            actor.Update(0);AnchorToGround();
        }
        private void RestoreContactCulling(){if(rescueContactActive&&actor!=null)actor.cullingMode=rescueCulling;rescueContactActive=false;}
        private void OnDisable(){RestoreContactCulling();}

        private void AnchorToGround()
        {
            // Anchor the calibrated sole plane to actual terrain or the raised base floor.
            float ground=float.NegativeInfinity;
            int hits=Map01Probe.Raycast(mission.hung.position+Vector3.up*2,Vector3.down,5);
            for(int i=0;i<hits;i++){
                var hit=Map01Probe.Hits[i];
                if(!hit.transform.IsChildOf(mission.hung) && !hit.transform.IsChildOf(mission.player)
                    && hit.normal.y>.65f && hit.point.y<=mission.hung.position.y+.5f)
                    ground=Mathf.Max(ground,hit.point.y);
            }
            if(float.IsNegativeInfinity(ground)) ground=mission.hung.position.y;
            transform.position=new Vector3(mission.hung.position.x,ground,mission.hung.position.z);
            // Humanoid retargeting changes the foot plane after the neutral scale calibration.
            // Measure the evaluated skin, without changing the skeleton or standing scale.
            // The stand-up puts weight on the knees before the feet. Measure the rendered contact
            // during the rescue, where the cheap skin estimate can miss the lowest bent surface.
            float sole=rescueContactActive?float.PositiveInfinity:(skinContact??=new Map01SkinContact(actor)).LowestY();
            if(float.IsInfinity(sole)){
                if (soleMesh == null) soleMesh = new Mesh();
                // Bake with the renderer's scale: the anatomical V119 export (02/12) carries its body mesh on a node scaled
                // 100x, and an unscaled bake put the sole metres off (-1.9 m kneeling, +2..4 m standing up), so Hùng sank
                // out of sight at the untie and shot up from below. With a unit-scaled skin both bakes agree.
                sole=Map01CinematicPose.LowestVisibleY(actor.GetComponentsInChildren<SkinnedMeshRenderer>(),soleMesh,soleVertices,true);
            }
            // The calibrated sole plane is already under him: a correction is centimetres, never metres.
            if (!float.IsInfinity(sole)) transform.position += Vector3.up * Mathf.Clamp(ground - sole, -.4f, .4f);
        }

        private int Stage => quest != null ? quest.Stage : Map01Quest.BriefingStage;
        private bool Captive => !down && Stage == Map01Quest.RescueStage && (rescue == null || rescue.HoldCaptive);
        public bool IsRising => standingUp;
        public void BeginRescueRise()
        {
            if(rope!=null)rope.SetActive(false);
            standingUp=true;sawRise=false;riseStarted=Time.time;untieUntil=0;actor.SetBool("Captive",false);
            actor.CrossFadeInFixedTime(StandUpState,.18f,0);
        }
        public void FinishRescueRise()
        {
            RestoreContactCulling();
            RestoreAfterCinematic();
        }
        /// <summary>Restore this quest stage immediately; Rebind alone falls back to the captive kneeling state.</summary>
        public void RestoreAfterCinematic()
        {
            if(boundDead||actor==null)return;
            ReleaseHold(); SnapToStage(); AnchorToGround();
        }
        /// <summary>Discard transient cinematic/death ownership before applying a saved stage.</summary>
        public void RestoreCheckpointPose()
        {
            corpsePose?.Dispose();corpsePose=null;boundDead=false;captivePresentation=false;
            down=rescue!=null&&rescue.HungDown;RestoreContactCulling();
            var extraction=mission!=null?mission.GetComponentInChildren<Map01Extraction>():null;
            if(extraction!=null&&extraction.RestoreSeatedPassenger()){if(rope!=null)rope.SetActive(false);return;}
            RestoreAfterCinematic();
        }
        private bool Wounded => !down && Stage == Map01Quest.EscortStage;

        /// <summary>
        /// Jumps straight to the pose the current stage calls for, without playing the way there.
        /// Used at start-up, after a checkpoint restore and after a retry; only the real
        /// rescue (captive -> escort) is allowed to play the stand-up.
        /// </summary>
        private void SnapToStage()
        {
            if(actor==null)return;
            // A cinematic Playable temporarily detaches the controller. Checkpoint
            // restoration first cancels its owner, then reattaches this stage controller.
            stageController??=Resources.Load<Map01HungVisual>("Characters/HungVisual")?.actor?.runtimeAnimatorController;
            if(actor.runtimeAnimatorController==null)actor.runtimeAnimatorController=stageController;
            if(actor.runtimeAnimatorController==null)return;
            lastStage = Stage;
            // A jump must not inherit the body offset of the pose it leaves: played straight from the
            // kneeling captive pose, the standing idle keeps his hips 0.7 m low until rebound.
            var culling=actor.cullingMode;
            actor.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            actor.Rebind(); ResetPose();
            actor.SetBool("Captive", Captive); actor.SetBool("Wounded", Wounded);
            actor.Play(Captive ? CaptiveState : Wounded ? WoundedState : LocomotionState, 0, 0);
            actor.Update(0);
            actor.cullingMode=culling;
            if (rope != null) rope.SetActive(Captive);
        }

        private void Update()
        {
            if (mission == null || actor == null || actor.runtimeAnimatorController==null || captivePresentation || boundDead || (resting!=null&&resting.IsResting)) return;
            bool fallen = rescue != null && rescue.HungDown;
            if (fallen != down) {
                down = fallen;
                if (down) { ReleaseHold(); talkUntil = 0; actor.SetBool("Dead", true); if (rope != null) rope.SetActive(false); }
                else {
                    actor.Rebind(); actor.Update(0);
                    ResetPose(); SnapToStage();
                }
            }
            if (!down && Stage != lastStage) {
                bool freed = lastStage == Map01Quest.RescueStage && Stage == Map01Quest.EscortStage && (rescue == null || rescue.CurrentPhase != Map01Rescue.Phase.Rising);
                if (freed) {
                    lastStage = Stage; standingUp = true;
                    // If Nam is kneeling at his back working the knot (Map01NamActions), he stays tied
                    // until the rope comes off, then gets up.
                    var nam = mission.player != null ? mission.player.GetComponent<Map01NamActions>() : null;
                    untieUntil = nam != null && nam.Busy ? Time.time + Map01NamActions.UntieSeconds * .85f : 0;
                    if (untieUntil <= 0 && rope != null) rope.SetActive(false);
                }
                else { ReleaseHold(); SnapToStage(); }
            }
            if (untieUntil > 0 && (Time.time >= untieUntil || down)) { untieUntil = 0; if (rope != null) rope.SetActive(false); }
            actor.SetBool("Captive", Captive || untieUntil > 0);
            actor.SetBool("Wounded", Wounded);
            HoldWhileStandingUp();
            float speed = !down && !Captive && agent != null && agent.isOnNavMesh && !agent.isStopped
                ? agent.velocity.magnitude : 0;
            actor.SetFloat("Speed", speed, .12f, Time.deltaTime);
            // The limp is authored at LimpSpeed; at the slower escort pace it plays slower so the planted foot stays put.
            actor.SetFloat("LimpRate", Mathf.Max(speed, LimpBlendSpeed) / LimpSpeed);
            if (speed > .15f) talkUntil = 0;
            actor.SetBool("Talking", !down && !Captive && Time.time < talkUntil);
        }

        /// <summary>
        /// He cannot follow Nam while still getting off his knees: keep the agent parked until the
        /// stand-up has handed over to the limp, then let the escort take him.
        /// </summary>
        private void HoldWhileStandingUp()
        {
            if (!standingUp || agent == null || !agent.isOnNavMesh) return;
            var now = actor.GetCurrentAnimatorStateInfo(0);
            if(now.IsName(StandUpState))sawRise=true;
            // A crossfade is not evaluated until the next animation update. Do not mistake
            // that initial captive/idle pose for a completed stand-up.
            if(!sawRise || Time.time-riseStarted<.5f){agent.isStopped=true;return;}
            bool rising = now.IsName(CaptiveState) || now.IsName(StandUpState) || actor.IsInTransition(0);
            if (rising && !down) { agent.isStopped = true; return; }
            ReleaseHold();
        }

        /// <summary>Hands the agent back however the stand-up ended (finished, shot, or the quest moved on).</summary>
        private void ReleaseHold()
        {
            if (standingUp && agent != null && agent.isOnNavMesh) agent.isStopped = false;
            standingUp = false;
        }

        private GameObject TieRope()
        {
            if (actor.GetBoneTransform(HumanBodyBones.LeftHand) == null || actor.GetBoneTransform(HumanBodyBones.RightHand) == null) return null;
            var go = new GameObject("Hung rope");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = BuildRopeMesh();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ropeMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rope = go; BindWrists();
            return go;
        }

        /// <summary>Keeps the coils on his crossed wrists, wound along the line from one wrist to the other.</summary>
        private void BindWrists()
        {
            Vector3 left = actor.GetBoneTransform(HumanBodyBones.LeftHand).position;
            Vector3 right = actor.GetBoneTransform(HumanBodyBones.RightHand).position;
            Vector3 across = left - right;
            if (across.sqrMagnitude < 1e-6f) across = transform.right;
            Vector3 forward = Vector3.Cross(across.normalized, Vector3.up);
            if (forward.sqrMagnitude < 1e-4f) forward = transform.forward;
            rope.transform.SetPositionAndRotation((left + right) * .5f,
                Quaternion.LookRotation(forward, Vector3.Cross(forward, across).normalized));
            rope.transform.localScale = Vector3.one / Mathf.Max(.01f, transform.lossyScale.x);   // mesh is in metres
        }

        /// <summary>Four coils round both wrists (axis = his left-right), a cinch between them and a loose end.</summary>
        private static Mesh BuildRopeMesh()
        {
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            void Torus(Vector3 centre, float major, float minor, Quaternion axis, int segs = 16, int ring = 6)
            {
                int start = verts.Count;
                for (int i = 0; i < segs; i++) {
                    float a = i * Mathf.PI * 2 / segs;
                    var c = new Vector3(Mathf.Cos(a) * major, Mathf.Sin(a) * major, 0);
                    var outward = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    for (int k = 0; k < ring; k++) {
                        float b = k * Mathf.PI * 2 / ring;
                        verts.Add(centre + axis * (c + outward * Mathf.Cos(b) * minor + Vector3.forward * Mathf.Sin(b) * minor));
                    }
                }
                for (int i = 0; i < segs; i++)
                    for (int k = 0; k < ring; k++) {
                        int a0 = start + i * ring + k, a1 = start + i * ring + (k + 1) % ring;
                        int b0 = start + (i + 1) % segs * ring + k, b1 = start + (i + 1) % segs * ring + (k + 1) % ring;
                        tris.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                    }
            }
            var acrossBody = Quaternion.LookRotation(Vector3.right, Vector3.up);      // coils wrap the forearms
            foreach (float dx in new[] { -.03f, -.01f, .01f, .03f })
                Torus(new Vector3(dx, 0, 0), .05f, .0065f, acrossBody);
            Torus(Vector3.zero, .032f, .006f, Quaternion.LookRotation(Vector3.up, Vector3.forward));   // cinch
            for (int i = 0; i < 6; i++)                                                                 // loose end
                Torus(new Vector3(.03f, -.04f - i * .022f, -.012f), .006f, .006f, Quaternion.LookRotation(Vector3.up, Vector3.forward), 6, 5);
            var mesh = new Mesh { name = "Hung rope" };
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            corpsePose?.Dispose();
            if (soleMesh != null) Destroy(soleMesh);
            if (placeholder == null) return;
            foreach (var renderer in placeholder) if (renderer != null) renderer.forceRenderingOff = false;
        }
    }
}
