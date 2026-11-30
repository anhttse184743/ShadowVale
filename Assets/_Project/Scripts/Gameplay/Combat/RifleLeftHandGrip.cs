using System;
using System.Linq;
using ShadowVale.Gameplay.Player;
using UnityEngine;

namespace ShadowVale.Gameplay.Combat
{
    /// <summary>
    /// A calibrated support grip for the W_AK47 on Nam's original skeleton. The weapon remains
    /// owned by the right hand. Calibration is saved on the sandbox prefab, not in animation clips.
    /// </summary>
    [DefaultExecutionOrder(8000)]
    [DisallowMultipleComponent]
    public sealed class RifleLeftHandGrip : MonoBehaviour
    {
        public static readonly string[] FingerNames = {
            "LeftHandIndex1", "LeftHandIndex2", "LeftHandIndex3",
            "LeftHandMiddle1", "LeftHandMiddle2", "LeftHandMiddle3",
            "LeftHandRing1", "LeftHandRing2", "LeftHandRing3",
            "LeftHandPinky1", "LeftHandPinky2", "LeftHandPinky3",
            "LeftHandThumb1", "LeftHandThumb2", "LeftHandThumb3"
        };

        [SerializeField] private Animator animator;
        [SerializeField] private Vector3 wristInRifle;
        [SerializeField] private Quaternion[] fingerLocalRotations = Array.Empty<Quaternion>();
        [SerializeField, Range(.6f, .8f)] private float weight = .75f;
        [SerializeField, Range(1f, 10f)] private float maxJointCorrection = 10f;

        private PlayerCombat combat;
        private Transform upper, lower, hand;
        private Transform[] fingers;
        private Transform[] affected;
        private Quaternion[] original, written;
        private bool wrote;
        private Weapon rifle;

        /// <summary>Called once by the calibration tool; rotations are absolute local poses.</summary>
        public void Configure(Animator target, Vector3 wrist, Quaternion[] rotations)
        {
            if (target == null || rotations == null || rotations.Length != FingerNames.Length)
                throw new ArgumentException("T043 needs the animator and exactly 15 calibrated finger rotations.");
            animator = target;
            wristInRifle = wrist;
            fingerLocalRotations = (Quaternion[])rotations.Clone();
            fingers = null;
        }

        private bool Bind()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            if (animator == null || !animator.isHuman || fingerLocalRotations.Length != FingerNames.Length) return false;
            if (fingers != null && hand != null) return true;
            combat = GetComponentInParent<PlayerCombat>();
            upper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            lower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Transform[] all = animator.GetComponentsInChildren<Transform>(true);
            fingers = FingerNames.Select(n => all.FirstOrDefault(t => t.name == n)).ToArray();
            if (upper == null || lower == null || hand == null || fingers.Any(t => t == null))
            { fingers = null; return false; }
            affected = new[] { upper, lower, hand }.Concat(fingers).ToArray();
            original = new Quaternion[affected.Length]; written = new Quaternion[affected.Length];
            return true;
        }

        private void LateUpdate()
        {
            UndoIfUnanimated();
            if (!Bind() || combat == null || !combat.isActiveAndEnabled || combat.HandsOccupied ||
                !combat.GunPresentationReady || combat.EquippedKind != WeaponKind.Rifle || combat.IsReloading ||
                !AnimationAllowsGrip()) return;
            // Use the combat loadout as the authority: a hand anchor can also be outside the
            // animator hierarchy, and a cached object may no longer be the equipped rifle.
            rifle = combat.WeaponFor(WeaponKind.Rifle);
            if (rifle != null && rifle.gameObject.activeInHierarchy &&
                rifle.name.StartsWith("W_AK47", StringComparison.OrdinalIgnoreCase)) Apply(rifle.transform);
        }

        private bool AnimationAllowsGrip()
        {
            if (animator.runtimeAnimatorController == null) return false;
            int action = animator.GetLayerIndex("ActionsUpper");
            if (action >= 0 && animator.GetLayerWeight(action) > .001f &&
                (!animator.GetCurrentAnimatorStateInfo(action).IsName("None") ||
                 (animator.IsInTransition(action) && !animator.GetNextAnimatorStateInfo(action).IsName("None")))) return false;
            int baseLayer = 0;
            string[] baseActions = { "Die", "Act_Takedown", "Act_PickUp", "Act_OpenChest", "Act_Bandage", "Act_Untie" };
            string[] reloads = { "Reload_Rifle", "ReloadEmpty_Rifle", "ReloadCrouch_Rifle" };
            if (InAnyState(baseLayer, baseActions)) return false;
            int upperLayer = animator.GetLayerIndex("UpperBody");
            return upperLayer < 0 || animator.GetLayerWeight(upperLayer) <= .001f || !InAnyState(upperLayer, reloads);
        }

        private bool InAnyState(int layer, string[] names)
        {
            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(layer);
            bool transitioning = animator.IsInTransition(layer);
            AnimatorStateInfo next = transitioning ? animator.GetNextAnimatorStateInfo(layer) : default;
            return names.Any(n => current.IsName(n) || (transitioning && next.IsName(n)));
        }

        /// <summary>Deterministic entry used by the editor measurement at a sampled pose.</summary>
        public void ApplyForReview(Transform ak)
        {
            UndoIfUnanimated();
            if (!Bind() || ak == null) throw new InvalidOperationException("T043 grip is not calibrated/bound.");
            Apply(ak);
        }

        private void Apply(Transform ak)
        {
            for (int i = 0; i < affected.Length; i++) original[i] = affected[i].localRotation;
            Vector3 a = upper.position, b = lower.position, c = hand.position;
            float l1 = Vector3.Distance(a, b), l2 = Vector3.Distance(b, c);
            Vector3 target = Vector3.Lerp(c, ak.TransformPoint(wristInRifle), Mathf.Clamp(weight, .6f, .8f));
            Vector3 line = target - a;
            if (l1 > .001f && l2 > .001f && line.sqrMagnitude > 1e-8f)
            {
                float distance = Mathf.Clamp(line.magnitude, Mathf.Abs(l1 - l2) + .0001f, l1 + l2 - .0001f);
                Vector3 dir = line.normalized;
                Vector3 pole = Vector3.ProjectOnPlane(b - a, dir);
                if (pole.sqrMagnitude > 1e-8f)
                {
                    pole.Normalize();
                    float along = (l1 * l1 + distance * distance - l2 * l2) / (2f * distance);
                    Vector3 desiredElbow = a + dir * along + pole * Mathf.Sqrt(Mathf.Max(0, l1 * l1 - along * along));
                    Quaternion handWorld = hand.rotation;
                    RotateLimited(upper, b - a, desiredElbow - a);
                    RotateLimited(lower, hand.position - lower.position, target - lower.position);
                    // Preserve the animated world orientation; do not aim by twisting the wrist.
                    hand.rotation = handWorld;
                }
            }
            for (int i = 0; i < fingers.Length; i++) fingers[i].localRotation = fingerLocalRotations[i];
            for (int i = 0; i < affected.Length; i++) written[i] = affected[i].localRotation;
            wrote = true;
        }

        private void RotateLimited(Transform bone, Vector3 from, Vector3 to)
        {
            if (from.sqrMagnitude < 1e-8f || to.sqrMagnitude < 1e-8f) return;
            Quaternion turn = Quaternion.FromToRotation(from, to);
            bone.rotation = Quaternion.RotateTowards(Quaternion.identity, turn, Mathf.Clamp(maxJointCorrection, 1f, 10f)) * bone.rotation;
        }

        private void UndoIfUnanimated()
        {
            if (!wrote || affected == null) return;
            for (int i = 0; i < affected.Length; i++)
                if (affected[i] != null && Quaternion.Angle(affected[i].localRotation, written[i]) < .001f)
                    affected[i].localRotation = original[i];
            wrote = false;
        }

        private void OnDisable() => UndoIfUnanimated();
    }
}
