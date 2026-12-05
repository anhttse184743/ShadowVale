using System;
using ShadowVale.Gameplay.Combat;
using UnityEngine;

namespace ShadowVale.Gameplay.Player
{
    // T013: the approved takes contain their own 90 degree pose rotation. The
    // motor rotates at a constant rate; the Model is counter-rotated while
    // the take plays and is returned during the transition back to idle.
    public sealed class T013CrouchTurnRuntime
    {
        public const float Duration = .9f;
        public const float BlendSeconds = .12f;
        const string Left = "T013_CrouchTurnLeft", Right = "T013_CrouchTurnRight";
        const string Idle = "Sneak_Rifle", AimLayer = "T013_TurnAim";
        const string AimState = "T013_Aim";
        readonly Transform root, model;
        readonly Animator animator;
        readonly PlayerCombat combat;
        readonly Quaternion modelHome;
        readonly TurnPlan plan = new TurnPlan();
        readonly int leftHash = Animator.StringToHash(Left), rightHash = Animator.StringToHash(Right);
        readonly int idleHash = Animator.StringToHash(Idle);
        int aimLayer = -1;
        float remainingBlend, blendStartOffset;
        bool recovering;

        public sealed class TurnPlan
        {
            public bool Active { get; private set; }
            public int Direction { get; private set; }
            public float Progress { get; private set; }
            public float StartYaw { get; private set; }
            public string Step(bool eligible, bool moving, float currentYaw, float targetYaw, float dt)
            {
                if (float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0 || float.IsNaN(currentYaw) || float.IsInfinity(currentYaw) || float.IsNaN(targetYaw) || float.IsInfinity(targetYaw))
                    throw new ArgumentOutOfRangeException("T013 requires finite yaw and nonnegative time");
                if (Active)
                {
                    if (!eligible || moving) { Active = false; return "cancelled"; }
                    Progress = Math.Min(1f, Progress + dt / Duration);
                    if (Progress >= .999999f) { Progress = 1f; Active = false; return "completed"; }
                    return "running";
                }
                if (!eligible || moving) return "idle";
                float difference = Mathf.DeltaAngle(currentYaw, targetYaw);
                if (Math.Abs(difference) < 60f) return "idle";
                Direction = difference < 0 ? -1 : 1; StartYaw = currentYaw; Progress = 0f; Active = true;
                return "started";
            }
            public void Reset() { Active = false; Progress = 0f; }
        }

        public T013CrouchTurnRuntime(Transform root, Animator animator, PlayerCombat combat)
        {
            this.root = root; this.animator = animator; this.combat = combat;
            model = animator != null && animator.transform != root && animator.transform.parent == root ? animator.transform : null;
            modelHome = model != null ? model.localRotation : Quaternion.identity;
        }

        bool HasTurnState()
        {
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null || model == null) return false;
            aimLayer = animator.GetLayerIndex(AimLayer);
            return aimLayer > 0 && animator.HasState(0, leftHash) && animator.HasState(0, rightHash) && animator.HasState(0, idleHash);
        }
        bool IsTurn(int hash) => hash == leftHash || hash == rightHash;
        bool IsCurrentOrNextTurn()
        {
            if (!HasTurnState()) return false;
            return IsTurn(animator.GetCurrentAnimatorStateInfo(0).shortNameHash) ||
                (animator.IsInTransition(0) && IsTurn(animator.GetNextAnimatorStateInfo(0).shortNameHash));
        }
        void Pose(float offset, float layerWeight)
        {
            if (model != null) model.localRotation = Quaternion.Euler(0f, offset, 0f) * modelHome;
            if (animator != null && aimLayer > 0 && aimLayer < animator.layerCount) animator.SetLayerWeight(aimLayer, Mathf.Clamp01(layerWeight));
        }
        void BeginRecovery(bool goIdle)
        {
            blendStartOffset = -plan.Direction * 90f * plan.Progress;
            remainingBlend = BlendSeconds; recovering = true;
            if (goIdle && IsCurrentOrNextTurn()) animator.CrossFadeInFixedTime(Idle, BlendSeconds, 0);
        }
        void Recover(float dt)
        {
            if (!recovering) return;
            remainingBlend = Mathf.Max(0f, remainingBlend - dt);
            float weight = remainingBlend / BlendSeconds;
            Pose(blendStartOffset * weight, weight);
            if (remainingBlend <= 0f) { recovering = false; Pose(0f, 0f); }
        }
        public void ResetImmediately()
        {
            bool back = IsCurrentOrNextTurn(); plan.Reset(); recovering = false;
            if (back) animator.CrossFadeInFixedTime(Idle, BlendSeconds, 0);
            Pose(0f, 0f);
        }

        // Called before PlayerController's ordinary rotation. Returns true when
        // T013 owns facing, including the sub-60 degree stationary dead zone.
        public bool Handle(bool crouched, bool faceCamera, Vector3 move, float speed, Transform camera, float yawOffset, float dt)
        {
            bool valid = HasTurnState();
            var gun = combat != null ? combat.WeaponFor(WeaponKind.Rifle) : null;
            bool eligible = valid && crouched && faceCamera && camera != null && combat != null && combat.IsAiming &&
                combat.EquippedKind == WeaponKind.Rifle && gun != null && !gun.UsesM16Handling && !combat.IsReloading && combat.GunPresentationReady;
            bool moving = move.sqrMagnitude > .01f || speed > .1f;
            if (!valid) { if (plan.Active || recovering) ResetImmediately(); return false; }
            if (plan.Active && !IsCurrentOrNextTurn()) { BeginRecovery(false); plan.Reset(); }
            if (recovering)
            {
                Recover(dt);
                return eligible && !moving;
            }
            Vector3 facing = camera != null ? Vector3.ProjectOnPlane(camera.forward, Vector3.up) : Vector3.zero;
            if (facing.sqrMagnitude < .0001f) eligible = false;
            if (eligible && !plan.Active)
            {
                var current = animator.GetCurrentAnimatorStateInfo(0);
                eligible = !animator.IsInTransition(0) && current.shortNameHash == idleHash;
            }
            float targetYaw = facing.sqrMagnitude > .0001f ? Quaternion.LookRotation(facing).eulerAngles.y + yawOffset : root.eulerAngles.y;
            string result = plan.Step(eligible, moving, root.eulerAngles.y, targetYaw, dt);
            if (result == "started")
            {
                // The V38 reference starts the T007 overlay at its first
                // frame. Fade it in with the base transition to avoid a pop.
                animator.Play(AimState, aimLayer, 0f);
                animator.CrossFadeInFixedTime(plan.Direction < 0 ? Left : Right, .1f, 0, 0f);
                Pose(0f, 0f);
            }
            else if (result == "running" || result == "completed")
            {
                float yaw = plan.Direction * 90f * plan.Progress;
                root.rotation = Quaternion.Euler(0f, plan.StartYaw + yaw, 0f);
                Pose(-yaw, Mathf.Clamp01(plan.Progress * Duration / .1f));
                if (result == "completed") BeginRecovery(true);
            }
            else if (result == "cancelled") BeginRecovery(true);
            return eligible && !moving;
        }
    }
}
