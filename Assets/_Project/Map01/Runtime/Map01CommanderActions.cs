using System;
using ShadowVale.AI.Agents;
using ShadowVale.AI.Boss;
using ShadowVale.AI.Contracts;
using ShadowVale.Core.Events;
using ShadowVale.Core.Services;
using ShadowVale.Gameplay.Enemies.Boss;
using ShadowVale.Gameplay.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace ShadowVale.Map01
{
    /// <summary>
    /// The C3 commander's own takes (giám đốc 02/12/2026: "Làm cả 5"; Blender Dich_ChiHuy_DongTac_02-12.blend, AC_Enemy states
    /// from EnemyCommanderActionsInstall): the grenade leaves his right hand at the release of a real throw, he points his men in
    /// when they push, waves and shouts when he calls for help, crouches when he ducks behind cover, and breaks free when Nam's
    /// knife finds him from behind. While a take plays he stands his ground: no rounds (<see cref="Map01EnemyController.HoldsFire"/>)
    /// and the brain's moves wait (<see cref="Map01ConfinedBody.Held"/>). The rifle goes with his left hand meanwhile
    /// (Map01EnemyGrip, tag LeftCarry). Only acts from the guards' ordinary states; a take not begun in time is dropped.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Map01CommanderActions : MonoBehaviour
    {
        public const string ThrowState = "Cmd_Throw", OrderState = "Cmd_Order", CallState = "Cmd_Call", CoverState = "Cmd_Cover", BreakFreeState = "Cmd_BreakFree";
        public const string ThrowParam = "CmdThrow", OrderParam = "CmdOrder", CallParam = "CmdCall", BreakFreeParam = "CmdBreakFree", CoverParam = "CmdCover";
        /// <summary>The clips' frames (1..N at 30 fps, du_lieu/chi_huy_dong_tac_02-12.json): the grenade leaves the hand at frame 30
        /// of 64 (fastest forward swing after the top); Nam's hold is broken at frame 46 of 170.</summary>
        public const int ThrowFrames = 64, ThrowReleaseFrame = 30, BreakFreeFrames = 170, BreakLooseFrame = 46;
        /// <summary>A take the Animator has not entered within this much (unpaused) time is dropped.</summary>
        public const float StartSeconds = .6f;
        /// <summary>He turns to his target this fast during the first part of a throw or an order.</summary>
        public const float TurnDegreesPerSecond = 300f;

        public enum Take { None, Throw, Order, Call, BreakFree }

        public Take Current { get; private set; }
        public bool Crouched { get; private set; }
        public int Throws { get; private set; }
        public int Orders { get; private set; }
        public int Calls { get; private set; }
        public int BreakFrees { get; private set; }
        /// <summary>Where the last grenade left his hand.</summary>
        public Vector3 LastRelease { get; private set; }

        private Map01EnemyController owner;
        private BossBehaviour boss;
        private Animator actor;
        private string bossId;
        private Action<BossOrderEvent> onOrder;
        private Action<BossReinforcementsEvent> onCall;
        private bool entered, released, loose, turning, hipsSeen;
        private float waited;
        private Vector3 throwTarget, faceTarget, lastHips, entryHipsLocal, entryHipsForward;
        private Map01NamActions nam;
        private Vector3 bodyHome; // the model's own local position under him (x, z eased back after a re-base)
        /// <summary>A re-base the NavMesh could not take where the body was (lunged off it) is eased out this fast, m/s.</summary>
        public const float BodySettleSpeed = .8f;

        public static float AtFrame(int frame, int frames) => (frame - 1f) / (frames - 1f);

        /// <summary>Hooks the takes up when the commander's controller has them (null otherwise: he fights as before).</summary>
        public static Map01CommanderActions Attach(Map01EnemyController commander, BossBehaviour behaviour)
        {
            var actor = commander.GetComponentInChildren<Animator>();
            var clips = actor != null && actor.runtimeAnimatorController != null ? actor.runtimeAnimatorController.animationClips : null;
            if (clips == null || Array.FindIndex(clips, c => c != null && c.name == "Enemy_Cmd_Throw") < 0) return null;
            var a = commander.GetComponent<Map01CommanderActions>();
            if (a == null) a = commander.gameObject.AddComponent<Map01CommanderActions>();
            a.owner = commander; a.boss = behaviour; a.actor = actor; a.bossId = ((IEnemyAgent)commander).Id;
            a.bodyHome = actor.transform.localPosition;
            if (behaviour != null) behaviour.GrenadeWindup = a.BeginThrow;
            commander.HoldsFire = () => a.Current != Take.None || a.Crouched;
            commander.BrainBody.Held = () => a.Current != Take.None;
            return a;
        }

        private void OnEnable()
        {
            onOrder = e => { if (e.BossId == bossId && e.Order == "push" && Begin(Take.Order, OrderParam)) { Orders++; FaceThePlayer(); } };
            onCall = e => { if (e.BossId == bossId && Begin(Take.Call, CallParam)) Calls++; };
            EventBus.Subscribe(onOrder);
            EventBus.Subscribe(onCall);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe(onOrder);
            EventBus.Unsubscribe(onCall);
            if (Current != Take.None) End();
        }

        /// <summary>BossBehaviour's grenade: true = the throw plays and the grenade leaves at the release.</summary>
        public bool BeginThrow(Vector3 target)
        {
            if (!Begin(Take.Throw, ThrowParam)) return false;
            throwTarget = target; faceTarget = target; turning = true; Throws++;
            return true;
        }

        /// <summary>Nam's knife from behind (C3 ambush): he breaks Nam's hold, lunges clear and turns on him.</summary>
        public bool BeginBreakFree(Map01NamActions knife)
        {
            if (owner == null || !owner.Alive || actor == null) return false;
            if (Current != Take.None) End();
            nam = knife; loose = false; hipsSeen = false;
            if (!Begin(Take.BreakFree, BreakFreeParam, ordinaryOnly: false)) { nam = null; return false; }
            var hips = actor.GetBoneTransform(HumanBodyBones.Hips);
            entryHipsLocal = transform.InverseTransformPoint(hips.position);
            entryHipsForward = Flat(hips.forward);
            BreakFrees++;
            return true;
        }

        private bool Begin(Take take, string trigger, bool ordinaryOnly = true)
        {
            if (owner == null || actor == null || !actor.isActiveAndEnabled || !owner.Alive) return false;
            // (Nam's knife move may count as a cinematic: the break-free is asked for by it, so it does not wait.)
            if (ordinaryOnly && (Current != Take.None || !owner.WeaponPoseAvailable || !Ordinary())) return false;
            Current = take; entered = released = turning = false; waited = 0f;
            Crouched = false; actor.SetBool(CoverParam, false);
            owner.BrainBody.BeginHold();
            actor.SetTrigger(trigger);
            return true;
        }

        /// <summary>In the guards' ordinary states (not hit, startled, dying, nor already in a take of his own).</summary>
        private bool Ordinary()
        {
            if (!Ordinary(actor.GetCurrentAnimatorStateInfo(0))) return false;
            return !actor.IsInTransition(0) || Ordinary(actor.GetNextAnimatorStateInfo(0));
        }

        private static bool Ordinary(AnimatorStateInfo s) =>
            s.IsName("Locomotion") || s.IsName("Aim") || s.IsName("Search") || s.IsName("Fire") || s.IsName(CoverState);

        private void FaceThePlayer()
        {
            if (!ServiceLocator.TryResolve<IPlayerObservable>(out var player)) return;
            faceTarget = player.Position; turning = true;
        }

        private void Update()
        {
            if (owner == null || actor == null) return;
            var local = actor.transform.localPosition;
            if (Mathf.Abs(local.x - bodyHome.x) > 1e-4f || Mathf.Abs(local.z - bodyHome.z) > 1e-4f)
            {
                var home = new Vector3(bodyHome.x, local.y, bodyHome.z);
                actor.transform.localPosition = Vector3.MoveTowards(local, home, BodySettleSpeed * Time.deltaTime);
            }
            if (!owner.Alive) { Crouched = false; return; }
            // Behind his cover between bursts: down on one knee (the peek cycle's "duck" position, reached).
            bool crouch = Current == Take.None && owner.Engaged && owner.AssignedRole == "duck" && owner.ReachedAssignment;
            if (crouch != Crouched) { Crouched = crouch; actor.SetBool(CoverParam, crouch); }
            if (turning && actor.speed > 0f)
            {
                var to = Flat(faceTarget - transform.position);
                if (to.sqrMagnitude > 1e-4f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), TurnDegreesPerSecond * Time.deltaTime);
            }
        }

        private void LateUpdate()
        {
            if (Current == Take.None || actor == null) return;
            int want = Animator.StringToHash(StateOf(Current));
            var st = actor.GetCurrentAnimatorStateInfo(0);
            if (st.shortNameHash == want)
            {
                entered = true;
                // A hit, start or shot queued meanwhile would play the moment the take ends.
                actor.ResetTrigger("Hit"); actor.ResetTrigger("Startled"); actor.ResetTrigger(PlayerCombat.AnimatorParams.Attack);
                float t = st.normalizedTime;
                if (turning && t > .4f) turning = false;
                if (Current == Take.Throw && !released && t >= AtFrame(ThrowReleaseFrame, ThrowFrames)) Release();
                if (Current == Take.BreakFree)
                {
                    lastHips = actor.GetBoneTransform(HumanBodyBones.Hips).position; hipsSeen = true;
                    if (!loose && t >= AtFrame(BreakLooseFrame, BreakFreeFrames)) BreakLoose();
                }
                return;
            }
            if (!entered)
            {
                if (actor.IsInTransition(0) && actor.GetNextAnimatorStateInfo(0).shortNameHash == want) return;
                waited += Time.deltaTime * actor.speed;
                if (waited > StartSeconds || !owner.Alive) End();
                return;
            }
            if (Current == Take.BreakFree)
            {
                if (!loose) BreakLoose();
                Rebase(owner.Alive);
            }
            End();
        }

        private void Release()
        {
            released = true; turning = false;
            var hand = actor.GetBoneTransform(HumanBodyBones.RightHand);
            LastRelease = hand.position + transform.forward * .08f;
            boss?.ThrowGrenade(throwTarget, LastRelease);
        }

        /// <summary>Nam's hold is broken: his knife move and its hand IK end, he has his controls back.</summary>
        private void BreakLoose()
        {
            loose = true;
            if (nam == null) return;
            var ik = nam.GetComponentInChildren<Map01TakedownIK>();
            if (ik != null) ik.End();
            nam.CancelAction();
            nam = null;
        }

        /// <summary>
        /// The break-free carries his body 1.2 m off and round (baked into the pose): his transform goes to where his body is,
        /// turned 180°, so the aim pose that follows stands exactly where the take left him. Cut short by death: as far as the
        /// body had turned.
        /// </summary>
        private void Rebase(bool finished)
        {
            if (!hipsSeen) return;
            var hips = actor.GetBoneTransform(HumanBodyBones.Hips);
            Quaternion turn;
            Vector3 hipsLocal;
            if (finished) { turn = Quaternion.Euler(0, 180, 0); hipsLocal = transform.InverseTransformPoint(hips.position); }
            else
            {
                var now = Flat(hips.forward);
                turn = now.sqrMagnitude > 1e-4f && entryHipsForward.sqrMagnitude > 1e-4f
                    ? Quaternion.Euler(0, Vector3.SignedAngle(entryHipsForward, now, Vector3.up), 0) : Quaternion.identity;
                hipsLocal = entryHipsLocal;
            }
            var rotation = transform.rotation * turn;
            var flatLocal = new Vector3(hipsLocal.x, 0, hipsLocal.z);
            var position = lastHips - rotation * flatLocal; position.y = transform.position.y;
            var agent = owner.GetComponent<NavMeshAgent>();
            transform.rotation = rotation;
            if (agent != null && agent.isOnNavMesh && NavMesh.SamplePosition(position, out var hit, 1.5f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
                // Lunged past the NavMesh's edge (a wall, the fence): his feet go to the nearest spot he can stand, his body
                // stays where it is this frame and steps over to them (Update), instead of jumping.
                var gap = position - hit.position; gap.y = 0;
                actor.transform.position += gap;
            }
            else transform.position = position;
        }

        private void End()
        {
            Current = Take.None; turning = false; nam = null;
            if (owner != null) owner.BrainBody.ReleaseHold();
        }

        private static string StateOf(Take t) => t switch
        {
            Take.Throw => ThrowState, Take.Order => OrderState, Take.Call => CallState, Take.BreakFree => BreakFreeState, _ => "",
        };

        private static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}
