using System.Linq;
using System.Collections;
using ShadowVale.Gameplay.Combat;
using ShadowVale.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShadowVale.Map01
{
    /// <summary>
    /// 11/12 step 2, mission 0: Hùng starts deep in the shelter and walks to the allied commander at the briefing table
    /// (Map01Mission.alliedCommanderPost, the spot Map 1's opening uses), presses E and gets the scouting order as
    /// subtitles. The commander is Map 1's AlliedCommanderVisual, stripped to a pose puppet like Map01OpeningCutscene does.
    /// </summary>
    public sealed partial class TutorialDirector
    {
        public const string CommanderName = "Chỉ huy (hướng dẫn)";
        /// <summary>How close Hùng must stand to the commander for E to start the briefing.</summary>
        public const float TalkRange = 2.4f;
        /// <summary>Hùng's start: 7.6 m in front of the commander, down the shelter towards the door (measured clear 11/12).</summary>
        private const float SpawnAhead = 7.6f, SpotAhead = 1.6f;
        public static readonly (string line, float seconds)[] BriefingLines = {
            ("Chỉ huy: Hùng, trinh sát báo địch đang bốc hàng ở bến cầu gỗ phía Bắc.", 3.6f),
            ("Chỉ huy: Đi theo đường mòn ra bến, đếm số hàng rồi về báo tôi. Tránh đụng độ nếu được.", 4.4f),
            ("Hùng: Rõ. Tôi đi ngay.", 2.2f),
        };
        public Animator Commander { get; private set; }
        public bool BriefingStarted { get; private set; }
        public bool Briefed { get; private set; }
        private Transform briefingSpot;
        private Map01Extraction.PosePlayer commanderPose;
        private TutorialCaptureAssets briefingClips;
        private Coroutine briefing;
        // Hùng at ease while he listens (11/12, Nam_Rifle_AtEase): the rifle lowered across the body, muzzle down-left,
        // instead of the ready carry that pointed the barrel at the commander's belly.
        private Map01Extraction.PosePlayer hungPose;
        private Animator hungActor;
        private Quaternion hungFace;
        private float hungTurn;

        /// <summary>Spawns the commander at his post and moves Hùng into the shelter. No post (old scene): mission 0 is skipped.</summary>
        private bool SetUpBriefing()
        {
            var post = mission.alliedCommanderPost;
            var model = Resources.Load<GameObject>("Characters/AlliedCommanderVisual");
            if (post == null || model == null) return false;
            briefingClips = TutorialCaptureAssets.Load();
            var visual = Instantiate(model, post.position, post.rotation);
            visual.name = CommanderName;
            foreach (var behaviour in visual.GetComponentsInChildren<MonoBehaviour>()) if (!(behaviour is Weapon)) Destroy(behaviour);
            foreach (var collider in visual.GetComponentsInChildren<Collider>()) Destroy(collider);
            foreach (var weapon in visual.GetComponentsInChildren<Weapon>(true)) weapon.gameObject.SetActive(false);
            var body = visual.AddComponent<CapsuleCollider>(); body.center = Vector3.up * .9f; body.height = 1.8f; body.radius = .3f;
            Commander = visual.GetComponent<Animator>();
            if (Commander != null) {
                Commander.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                commanderPose = new Map01Extraction.PosePlayer(Commander);
                commanderPose.Play(briefingClips != null ? briefingClips.commanderIdle : null);
            }
            var forward = Vector3.ProjectOnPlane(post.forward, Vector3.up).normalized;
            briefingSpot = new GameObject("Briefing spot").transform;
            briefingSpot.SetParent(transform, false);
            briefingSpot.position = Ground(post.position + forward * SpotAhead);
            var start = Ground(post.position + forward * SpawnAhead);
            var controller = mission.player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            mission.player.SetPositionAndRotation(start, Quaternion.LookRotation(-forward));
            if (controller != null) controller.enabled = true;
            mission.gameCamera.GetComponent<ThirdPersonCamera>()?.RestoreLook(Quaternion.LookRotation(-forward));
            return true;
        }
        private static Vector3 Ground(Vector3 p) =>
            Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : p;

        public float CommanderDistance => Commander == null ? float.PositiveInfinity
            : Vector3.ProjectOnPlane(mission.player.position - Commander.transform.position, Vector3.up).magnitude;

        /// <summary>E beside the commander. Public so tests can talk without routed keyboard input.</summary>
        public bool TalkToCommander()
        {
            if (Step != TutorialStep.Briefing || BriefingStarted || Failed || CommanderDistance > TalkRange) return false;
            BriefingStarted = true;
            briefing = StartCoroutine(Brief());
            return true;
        }
        private IEnumerator Brief()
        {
            // He turns to Hùng, talks, then points the way out (north) on the order line.
            if (Commander != null) {
                var toHung = Vector3.ProjectOnPlane(mission.player.position - Commander.transform.position, Vector3.up);
                if (toHung.sqrMagnitude > .01f) Commander.transform.rotation = Quaternion.LookRotation(toHung);
            }
            AtEase(true);
            for (int i = 0; i < BriefingLines.Length; i++) {
                var (line, seconds) = BriefingLines[i];
                commanderPose?.Play(i == 1 ? briefingClips?.commanderPoint : i == 0 ? briefingClips?.commanderTalk : briefingClips?.commanderIdle);
                if (i == BriefingLines.Length - 1) hungPose?.Play(briefingClips?.hungNod);   // "Rõ." with a nod; it ends on the at-ease pose
                mission.Say(line, seconds);
                Progress = (i + .5f) / BriefingLines.Length;
                yield return new WaitForSeconds(seconds);
            }
            commanderPose?.Play(briefingClips?.commanderIdle);
            // Back to the carry: blend into Nam's rifle idle first so handing the Animator back does not pop.
            if (hungPose != null && hungActor != null) {
                var idle = carryIdle;
                if (idle != null) { hungPose.Play(idle); yield return new WaitForSeconds(.22f); }
            }
            AtEase(false);
            Briefed = true; briefing = null;
        }
        private AnimationClip carryIdle;
        /// <summary>Starts or ends the at-ease pose. Movement is held while it plays (he stands and listens).</summary>
        private void AtEase(bool on)
        {
            if (on) {
                var clip = briefingClips != null ? briefingClips.hungAtEase : null;
                // Hùng's live Animator is the child named "Model" (as HungPlayerGrip finds it); PlayerHung also carries Nam's inactive one.
                hungActor = mission.player.GetComponentsInChildren<Animator>(true).FirstOrDefault(a => a.name == "Model" && a.isActiveAndEnabled && a.runtimeAnimatorController != null)
                    ?? mission.player.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.isHuman && a.runtimeAnimatorController != null);
                if (clip == null || hungActor == null || hungPose != null) return;
                carryIdle = hungActor.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name == "Nam_Rifle_Idle");
                if (mission.ModernPlayer != null) mission.ModernPlayer.enabled = false;
                if (Commander != null) {
                    var toCommander = Vector3.ProjectOnPlane(Commander.transform.position - mission.player.position, Vector3.up);
                    hungFace = toCommander.sqrMagnitude > .01f ? Quaternion.LookRotation(toCommander) : mission.player.rotation;
                } else hungFace = mission.player.rotation;
                hungTurn = 0;
                hungPose = new Map01Extraction.PosePlayer(hungActor);
                hungPose.Play(clip);
            } else {
                if (hungPose == null) return;   // only undo what AtEase(true) did
                hungPose?.Dispose(); hungPose = null;
                if (mission.ModernPlayer != null) mission.ModernPlayer.enabled = true;
                // Handing the controller back resets every Animator parameter (Weapon = 0 = unarmed): without this Hùng ran
                // missions 1–2 on the unarmed locomotion, AK dangling from his right hand, until a weapon switch (12/12).
                // Every other cutscene that lends the Animator out restores it the same way.
                mission.ModernCombat?.RestoreAfterCinematic();
            }
        }
        // The pose player takes Hùng's Animator controller away, so HungPlayerGrip stands down (it skips cinematic
        // playables). The rifle still rides his right hand (WeaponAnchor); his left palm is put on its handguard here,
        // at the same gun-local point HungPlayerGrip uses for the carry, because Nam's clip was authored with the Blender
        // AK (1.19× the game rifle) and would leave the hand ahead of the real handguard.
        static readonly Vector3 HandguardPoint = new(-.08f, -.026f, .331f);
        private Weapon heldRifle;
        private void LateUpdate()
        {
            if (hungPose == null || hungActor == null) return;
            if (heldRifle == null || !heldRifle.gameObject.activeInHierarchy)
                heldRifle = mission.player.GetComponentsInChildren<Weapon>().FirstOrDefault(w => w.Kind == WeaponKind.Rifle);
            var left = hungActor.GetBoneTransform(HumanBodyBones.LeftHand);
            if (heldRifle == null || left == null) return;
            for (int i = 0; i < 2; i++)
                TutorialCapturePoses.Arm(hungActor, false, heldRifle.transform.TransformPoint(HandguardPoint) - (LeftPalm(left) - left.position));
        }
        private static Vector3 LeftPalm(Transform hand)
        {
            foreach (Transform child in hand)
                if (child.name.EndsWith("End", System.StringComparison.OrdinalIgnoreCase)) return Vector3.Lerp(hand.position, child.position, .45f);
            return hand.position;
        }
        /// <summary>True while Hùng plays the at-ease pose (tests).</summary>
        public bool HungAtEase => hungPose != null;
        /// <summary>Which clip Hùng's at-ease pose player is on (tests).</summary>
        public AnimationClip HungPoseClip => hungPose?.Current;
        private void TickBriefing()
        {
            if (hungPose != null) {
                hungTurn = Mathf.Min(1, hungTurn + Time.deltaTime / .35f);
                mission.player.rotation = Quaternion.Slerp(mission.player.rotation, hungFace, hungTurn);
                hungPose.Tick(Time.deltaTime);
            }
            if (commanderPose == null) return;
            commanderPose.Tick(Time.deltaTime);
        }
        private bool BriefingUpdate()
        {
            bool near = CommanderDistance <= TalkRange;
            if (!BriefingStarted && near && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) TalkToCommander();
            if (BriefingStarted) { KeyLabel = "E"; Instruction = "Nghe chỉ huy giao nhiệm vụ"; CuePending = false; clock.SetSlow(false); }
            else if (near) Cue("E", "Nhấn E để nói chuyện với chỉ huy", false, slow: false);
            else Cue("W A S D", "Giữ W/A/S/D đi tới gặp chỉ huy ở bàn nhiệm vụ", false, slow: false);
            if (!BriefingStarted) Progress = 0;
            return Briefed;
        }
        private void ResetBriefing()
        {
            if (briefing != null) StopCoroutine(briefing);
            briefing = null; BriefingStarted = Briefed = false;
            AtEase(false);
            commanderPose?.Play(briefingClips?.commanderIdle);
        }
        private void DisposeBriefing() { AtEase(false); commanderPose?.Dispose(); commanderPose = null; }
    }
}
