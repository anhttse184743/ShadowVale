using ShadowVale.Gameplay.Combat;
using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>
    /// Keeps a guard where he stands while the knife takedown starts. Both takes were baked from Nam's spot, so
    /// <see cref="Map01NamActions.PlayTakedown"/> moves the guard's root back onto it and his dying take holds his body
    /// 1.04 m ahead. Until that take is fully blended in, the body would follow the root into Nam and then spring back
    /// (0.4 s of it when a look-around had just begun, 12/12/2026). Here the take starts at once, whatever he was doing,
    /// and his model is held back to the old spot by exactly the share of the blend still to come.
    /// </summary>
    [DefaultExecutionOrder(170)]
    [DisallowMultipleComponent]
    public sealed class Map01TakedownVictim : MonoBehaviour
    {
        public const float BlendSeconds = .12f;
        private static readonly int State = Animator.StringToHash("TakedownVictim");

        private Animator actor;
        private Vector3 stoodAt, localPosition;
        private Quaternion stoodFacing, localRotation;
        private float giveUpAt;

        /// <summary>The dying take from now; <paramref name="position"/> and <paramref name="rotation"/>: his root before it was moved.</summary>
        public static void Begin(Map01EnemyController guard, Animator animator, Vector3 position, Quaternion rotation)
        {
            if (animator == null || animator.runtimeAnimatorController == null || !animator.HasState(0, State)) return;
            animator.ResetTrigger(PlayerCombat.AnimatorParams.Die);   // started here, not by the Any State transition
            animator.CrossFadeInFixedTime(State, BlendSeconds, 0, 0f);
            if (animator.transform == guard.transform) return;
            if (!guard.TryGetComponent(out Map01TakedownVictim hold)) hold = guard.gameObject.AddComponent<Map01TakedownVictim>();
            hold.enabled = false;                                     // puts back what an earlier hold left
            hold.actor = animator; hold.stoodAt = position; hold.stoodFacing = rotation;
            hold.localPosition = animator.transform.localPosition; hold.localRotation = animator.transform.localRotation;
            hold.giveUpAt = Time.time + 1f;
            hold.enabled = true;
        }

        private void LateUpdate()
        {
            if (actor == null) { enabled = false; return; }
            bool dying = actor.GetCurrentAnimatorStateInfo(0).shortNameHash == State;
            if (dying || Time.time > giveUpAt) { enabled = false; return; }
            float left = actor.IsInTransition(0) && actor.GetNextAnimatorStateInfo(0).shortNameHash == State
                ? 1f - Mathf.Clamp01(actor.GetAnimatorTransitionInfo(0).normalizedTime) : 1f;
            actor.transform.SetPositionAndRotation(
                Vector3.Lerp(transform.TransformPoint(localPosition), stoodAt + stoodFacing * localPosition, left),
                Quaternion.Slerp(transform.rotation * localRotation, stoodFacing * localRotation, left));
        }

        private void OnDisable()
        {
            if (actor != null) actor.transform.SetLocalPositionAndRotation(localPosition, localRotation);
            actor = null;
        }
    }
}
