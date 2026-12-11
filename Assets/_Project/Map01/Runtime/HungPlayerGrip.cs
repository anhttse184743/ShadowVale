using System.Collections.Generic;
using System.Linq;
using ShadowVale.Gameplay.Combat;
using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>
    /// Fits the playable Hùng's rifle to his own hands after humanoid retargeting. Hùng plays Nam's clips (AC_Player);
    /// this is the one Hùng-only correction. Carrying, the rifle rides the WeaponAnchor exactly as Nam's clip and grip
    /// config put it (HungPlayerSetup calibrated the anchor to Nam's) and only the left hand is pulled onto the handguard,
    /// because Hùng's arms are shorter. Aiming or firing blends into the levelled pose of <see cref="TutorialCapturePoses.Rifle"/>.
    /// </summary>
    [DefaultExecutionOrder(1300)] // after NamMotionRefresh (1000) and T005fApprovedPose (1200), which re-pose the hand the rifle hangs from
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerCombat))]
    public sealed class HungPlayerGrip : MonoBehaviour
    {
        // Where Nam's left palm holds the handguard while carrying, in the rifle's own space (measured in game 11/12).
        static readonly Vector3 Support = new(-.08f, -.026f, .331f);
        // Nam's left palm in the rifle's space through each reload take, 21 samples over the state's normalized time
        // (measured in game 11/12 on Nam, ZzSongSongVideoTests). Hùng's shorter, differently-rested arms leave his
        // retargeted left hand in the air; following Nam's path relative to the gun puts it on the magazine and pouch.
        static readonly Dictionary<string, Vector3[]> ReloadPalm = new() {
            { "Reload_Rifle", new Vector3[] { new(-0.0491f, 0.0135f, 0.3095f), new(-0.0491f, 0.0135f, 0.3095f), new(-0.0131f, 0.0162f, 0.3114f), new(0.0524f, -0.0217f, 0.2244f), new(0.0425f, -0.0258f, 0.1876f), new(0.0599f, -0.0219f, 0.2011f), new(0.2859f, -0.0332f, 0.2224f), new(0.4569f, -0.1984f, 0.1639f), new(0.4046f, -0.2735f, 0.0915f), new(0.3013f, -0.3065f, 0.0554f), new(0.3019f, -0.2698f, 0.0507f), new(0.2609f, -0.0563f, 0.1191f), new(0.0653f, -0.0223f, 0.1901f), new(0.0399f, -0.0227f, 0.1882f), new(0.0514f, -0.0231f, 0.2697f), new(-0.0341f, -0.0131f, 0.3211f), new(-0.0493f, 0.0054f, 0.3106f), new(-0.0492f, 0.0110f, 0.3119f), new(-0.0526f, 0.0139f, 0.3105f), new(-0.0561f, 0.0030f, 0.3117f), new(-0.0795f, -0.0262f, 0.3313f) } },
            { "ReloadEmpty_Rifle", new Vector3[] { new(-0.0473f, 0.0118f, 0.3109f), new(-0.0473f, 0.0118f, 0.3109f), new(0.0437f, 0.0013f, 0.2786f), new(0.0433f, -0.0251f, 0.1881f), new(0.0771f, -0.0181f, 0.2082f), new(0.4020f, -0.1053f, 0.1943f), new(0.4323f, -0.2586f, 0.1139f), new(0.3016f, -0.3063f, 0.0553f), new(0.3154f, -0.2252f, 0.0541f), new(0.1262f, -0.0139f, 0.1816f), new(0.0417f, -0.0245f, 0.1874f), new(0.0171f, -0.0325f, 0.2395f), new(-0.1384f, -0.0295f, 0.2026f), new(-0.1799f, -0.0497f, 0.1101f), new(-0.1449f, -0.0344f, 0.2249f), new(-0.0395f, 0.0035f, 0.3209f), new(-0.0488f, 0.0063f, 0.3122f), new(-0.0469f, 0.0024f, 0.3135f), new(-0.0516f, 0.0156f, 0.3089f), new(-0.0583f, 0.0022f, 0.3124f), new(-0.0795f, -0.0262f, 0.3313f) } },
            { "ReloadCrouch_Rifle", new Vector3[] { new(-0.0099f, 0.0383f, 0.2912f), new(-0.0099f, 0.0383f, 0.2912f), new(0.0614f, 0.0035f, 0.2159f), new(0.0428f, -0.0170f, 0.1891f), new(-0.1263f, -0.1105f, 0.2920f), new(-0.0144f, -0.3141f, 0.2643f), new(-0.1542f, -0.3773f, 0.3096f), new(-0.0949f, -0.1632f, 0.2189f), new(0.0494f, -0.0211f, 0.1854f), new(0.0441f, -0.0252f, 0.1883f), new(0.0487f, -0.0155f, 0.1963f), new(-0.1119f, 0.1228f, 0.2923f), new(-0.1335f, 0.1194f, 0.2162f), new(-0.1498f, 0.0945f, 0.1725f), new(-0.1188f, 0.0689f, 0.1900f), new(-0.0739f, 0.1049f, 0.2730f), new(-0.0465f, 0.0037f, 0.3129f), new(-0.0490f, 0.0028f, 0.3136f), new(-0.0459f, 0.0043f, 0.3127f), new(-0.0354f, -0.0007f, 0.3141f), new(0.0075f, -0.0382f, 0.3183f) } },
        };
        static readonly HumanBodyBones[] ArmBones = {
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand };

        private PlayerCombat combat;
        private Animator actor;
        private Weapon rifle;
        private Map01NamActions actions;
        private Health health;
        private int actionLayer;
        private float raised, firedUntil;
        private Transform[] arms;
        private readonly Quaternion[] carried = new Quaternion[6];

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            health = GetComponent<Health>();
            actor = GetComponentsInChildren<Animator>(true).First(a => a.name == "Model");
            actionLayer = actor.GetLayerIndex(Map01NamActions.UpperLayer);
            combat.Attacked += OnAttack;
            // PlayerHung is built from Nam's prefab, which carries Nam's calibrated support grip (wrist point and
            // finger rotations measured on Nam's bones). On Hùng's skeleton it drags the left hand and bends the
            // fingers wrongly, and it runs after this component — Hùng's left hand is handled here instead.
            foreach (var namGrip in GetComponentsInChildren<RifleLeftHandGrip>(true)) namGrip.enabled = false;
        }
        private void OnAttack(WeaponKind kind, Vector3 origin) { if (kind == WeaponKind.Rifle) firedUntil = Time.time + .35f; }
        private void LateUpdate()
        {
            // Full-body actions, reloads and cinematic playables own the hands themselves.
            if (!combat.enabled || combat.EquippedKind != WeaponKind.Rifle || actor.runtimeAnimatorController == null) { raised = 0; return; }
            if (combat.IsReloading) { raised = 0; Reload(); return; }
            if (actions == null) actions = GetComponent<Map01NamActions>();
            if ((actions != null && actions.Busy) || (actionLayer > 0 && actor.GetLayerWeight(actionLayer) > .01f)) return;
            if (health != null && health.IsDead) return;
            // The AK slung on the back is a second, inactive rifle Weapon: always take the one in the hands.
            if (rifle == null || !rifle.gameObject.activeInHierarchy) rifle = GetComponentsInChildren<Weapon>().FirstOrDefault(w => w.Kind == WeaponKind.Rifle);
            if (rifle == null) return;
            if (arms == null) arms = ArmBones.Select(b => actor.GetBoneTransform(b)).ToArray();
            if (arms.Any(b => b == null)) return;
            raised = Mathf.MoveTowards(raised, combat.IsAiming || Time.time < firedUntil ? 1 : 0, Time.deltaTime / .16f);

            // Carry: Nam's clip and the anchor place the rifle; Hùng's left palm reaches its handguard.
            var left = arms[5];
            for (int i = 0; i < 2; i++) TutorialCapturePoses.Arm(actor, false, rifle.transform.TransformPoint(Support) - (LeftPalm(left) - left.position));
            if (raised <= .001f) return;

            // Levelled: solve the aimed pose, then blend the arms and the rifle from the carry by `raised`.
            for (int i = 0; i < 6; i++) carried[i] = arms[i].localRotation;
            Vector3 gunPosition = rifle.transform.position; Quaternion gunRotation = rifle.transform.rotation;
            var camera = Camera.main;
            var direction = camera != null ? camera.transform.forward : transform.forward;
            var shoulder = arms[0].position;
            TutorialCapturePoses.Rifle(actor, rifle, shoulder + direction * 100, raised: 1);
            if (raised >= .999f) return;
            Vector3 aimedPosition = rifle.transform.position; Quaternion aimedRotation = rifle.transform.rotation;
            for (int i = 0; i < 6; i++) arms[i].localRotation = Quaternion.Slerp(carried[i], arms[i].localRotation, raised);
            rifle.transform.SetPositionAndRotation(Vector3.Lerp(gunPosition, aimedPosition, raised), Quaternion.Slerp(gunRotation, aimedRotation, raised));
        }
        private void Reload()
        {
            if (rifle == null || !rifle.gameObject.activeInHierarchy) rifle = GetComponentsInChildren<Weapon>().FirstOrDefault(w => w.Kind == WeaponKind.Rifle);
            int layer = actor.GetLayerIndex("UpperBody");
            if (rifle == null || layer < 0) return;
            var state = actor.IsInTransition(layer) ? actor.GetNextAnimatorStateInfo(layer) : actor.GetCurrentAnimatorStateInfo(layer);
            Vector3[] path = null;
            foreach (var pair in ReloadPalm) if (state.IsName(pair.Key)) { path = pair.Value; break; }
            if (path == null) return; // prone reloads and pose players own the hands
            float t = Mathf.Clamp01(state.normalizedTime) * (path.Length - 1); int i = Mathf.Min((int)t, path.Length - 2);
            var target = rifle.transform.TransformPoint(Vector3.Lerp(path[i], path[i + 1], t - i));
            var left = actor.GetBoneTransform(HumanBodyBones.LeftHand);
            for (int k = 0; k < 2; k++) TutorialCapturePoses.Arm(actor, false, target - (LeftPalm(left) - left.position));
        }
        private static Vector3 LeftPalm(Transform hand)
        {
            foreach (Transform child in hand)
                if (child.name.EndsWith("End", System.StringComparison.OrdinalIgnoreCase)) return Vector3.Lerp(hand.position, child.position, .45f);
            return hand.position;
        }
        private void OnDestroy() { if (combat != null) combat.Attacked -= OnAttack; }
    }
}
