using UnityEngine;
using UnityEngine.AI;

namespace ShadowVale.Map01
{
    /// <summary>
    /// The approved paired interrogation (Blender review v2.1, 02/12): the guard walks up, grabs Hùng's collar and
    /// demands an answer, slaps him, lets go, steps aside, holds his shoulder and punches his belly, then steps back and
    /// warns the others. Hùng's reactions (head snap, doubling over, coughs, looking up) are part of the clip.
    /// Both clips were authored in one frame at the in-game sizes: Hùng on his root, the guard facing him along
    /// Hùng's forward axis. Contacts are compared with the approved hand-to-bone distances at the slap and the punch.
    /// Without the clips, or when the guard's stance is off the NavMesh, the procedural punches are used instead.
    /// </summary>
    public sealed partial class Map01RescueCinematic
    {
        public const string PairedHungClip = "Hung_TraTan_v2", PairedGuardClip = "Enemy_TraTan_v2";
        // Clip seconds of the authored beats.
        public const float PairedAskAt = 2.3f, PairedSlapAt = 112f / 30, PairedPunchAt = 201f / 30, PairedWatchAt = 7.7f,
                    PairedReturnAt = 10.6f;
        // Guard hips at the first frame, relative to Hùng's root: metres along his forward axis and to his left.
        public const float PairedGuardForward = 1.189f, PairedGuardLeft = .02f;
        // Approved hand-to-bone distances at the contacts: mid palm-Head (slap), knuckles-Spine (punch), left hand-
        // right upper arm (holding the shoulder at the punch).
        public const float PairedFaceDistance = .1299f, PairedBellyDistance = .2146f, PairedHoldDistance = .148f;
        AnimationClip pairedHung, pairedGuard;
        bool paired, slapMeasured, punchMeasured;
        Vector3 pairedRoot;
        Quaternion pairedRotation;

        /// <summary>The intro plays the approved paired performance (not the procedural punches).</summary>
        public bool PairedInterrogation => CurrentMode == Mode.Intro && paired;
        /// <summary>Seconds into the paired clips (negative before they start).</summary>
        public float PairedTime => Elapsed - IntroStrikeAt;

        /// <summary>Choose the paired performance and the guard's stance in front of Hùng.</summary>
        bool PreparePairedInterrogation()
        {
            paired = slapMeasured = punchMeasured = false;
            pairedHung = Map01CinematicPose.Clip(PairedHungClip);
            pairedGuard = Map01CinematicPose.Clip(PairedGuardClip);
            if (pairedHung == null || pairedGuard == null || captiveVisual == null) return false;
            var hung = captiveVisual.actor.transform;
            var forward = Vector3.ProjectOnPlane(hung.forward, Vector3.up).normalized;
            var left = Vector3.Cross(forward, Vector3.up).normalized;      // Hùng's left
            var hips = hung.position + forward * PairedGuardForward + left * PairedGuardLeft;
            // Everywhere the guard stands during the clip must be walkable: start, collar grab, side-step, retreat.
            foreach (var (along, side) in new[] { (1.19f, .02f), (.45f, .03f), (.40f, -.23f), (.88f, .02f) })
            {
                var point = hung.position + forward * along + left * side;
                if (!NavMesh.SamplePosition(point, out var hit, .3f, NavMesh.AllAreas)) return false;
                if (Mathf.Abs(hit.position.y - mission.hung.position.y) > .35f) return false;
            }
            if (!NavMesh.SamplePosition(hips, out var stance, .3f, NavMesh.AllAreas)) return false;
            if (NavMesh.Raycast(interrogatorStart, stance.position, out _, NavMesh.AllAreas)) return false;
            // The clip keeps the guard's body where it was keyed relative to his root (the shared frame), so the root
            // that puts his hips on the first stance lies near Hùng. Walk him in to the stance (under his hips), then
            // hold the root at that calibrated point while the clip plays.
            var actor = enemy.GetComponentInChildren<Animator>();
            var start = enemy.transform.position; var rotation = enemy.transform.rotation;
            pairedRotation = Quaternion.LookRotation(-forward);
            enemy.transform.SetPositionAndRotation(new Vector3(hips.x, stance.position.y, hips.z), pairedRotation);
            for (int pass = 0; pass < 3; pass++)
            {
                interrogatorPose.Sample(pairedGuard, 0);
                var delta = Vector3.ProjectOnPlane(hips - actor.GetBoneTransform(HumanBodyBones.Hips).position, Vector3.up);
                enemy.transform.position += delta;
            }
            pairedRoot = enemy.transform.position;
            interrogatorClose = new Vector3(hips.x, stance.position.y, hips.z);      // end of the walk from the post
            enemy.transform.SetPositionAndRotation(start, rotation);
            canApproach = true; paired = true;
            return true;
        }

        void UpdatePairedStory()
        {
            float t = PairedTime;
            int due = (t >= PairedSlapAt ? 1 : 0) + (t >= PairedPunchAt ? 1 : 0);
            if (due > bodyHits)
            {
                bodyHits = due; introImpact = true; introImpactAt = Elapsed;
                introRightImpact = bodyHits >= 2; introRightImpactAt = Elapsed;
                PlayContactThud();
            }
        }

        /// <summary>Walk in from the post (legacy walk), then play both clips; hold the last frame afterwards.</summary>
        void RenderPairedInterrogation()
        {
            float t = PairedTime;
            var actor = enemy.GetComponentInChildren<Animator>();
            float sling = 1;
            if (t < 0)
            {
                // Before the clips: the existing stow + walk from the post to the clip's first stance.
                captivePose.Sample(pairedHung, 0);
                RenderInterrogation();
                return;
            }
            enemy.transform.SetPositionAndRotation(pairedRoot, pairedRotation);
            captivePose.Sample(pairedHung, t);
            interrogatorPose.Sample(pairedGuard, t);
            var victim = captiveVisual.actor;
            SettlePunch(actor, victim, t);
            interrogationSling?.Sample(sling);
            if (!slapMeasured && t >= PairedSlapAt)
            {
                slapMeasured = true;
                FaceContactError = ContactError(HandPoint(actor, false, .07f), victim, HumanBodyBones.Head, PairedFaceDistance);
                InterrogationContactError = FaceContactError;
            }
            if (!punchMeasured && t >= PairedPunchAt)
            {
                punchMeasured = true;
                rightContactError = ContactError(HandPoint(actor, false, .09f), victim, HumanBodyBones.Spine, PairedBellyDistance);
                leftContactError = ContactError(actor.GetBoneTransform(HumanBodyBones.LeftHand).position, victim, HumanBodyBones.RightUpperArm, PairedHoldDistance);
                ShoulderContactError = leftContactError;
                InterrogationContactError = rightContactError;
            }
        }

        /// <summary>
        /// The in-game guard keeps his original rig (shoulders / elbows a few cm from the rig the pair was authored
        /// on), which left the fist 7.5 cm off the approved belly contact. Around the punch the right arm is nudged
        /// (two-bone reach, existing elbow plane) so the knuckles meet Hùng at the approved distance.
        /// </summary>
        public static void SettlePunch(Animator guard, Animator victim, float t)
        {
            float w = Mathf.Clamp01(1 - Mathf.Abs(t - PairedPunchAt) / .25f);
            w = w * w * (3 - 2 * w);
            if (w <= 0) return;
            var spine = victim.GetBoneTransform(HumanBodyBones.Spine).position;
            var knuckle = HandPoint(guard, false, .09f);
            var want = spine + (knuckle - spine).normalized * PairedBellyDistance;
            var hand = guard.GetBoneTransform(HumanBodyBones.RightHand).position;
            var shoulder = guard.GetBoneTransform(HumanBodyBones.RightUpperArm).position;
            var elbow = guard.GetBoneTransform(HumanBodyBones.RightLowerArm).position;
            var hint = elbow + (elbow - (shoulder + hand) * .5f).normalized * .3f;
            Map01ArmContact.Reach(guard, false, hand + (want - knuckle), hint, w);
        }

        public static Vector3 HandPoint(Animator actor, bool left, float along)
        {
            var hand = actor.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand).position;
            var elbow = actor.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm).position;
            return hand + (hand - elbow).normalized * along;
        }

        /// <summary>
        /// How far a contact is from the approved one: |hand-to-bone distance - the distance in the approved Blender
        /// scene|. Bone based, so it does not depend on skin baking (output/.../scripts/contact_reference.py).
        /// </summary>
        public static float ContactError(Vector3 hand, Animator victim, HumanBodyBones bone, float authored)
            => Mathf.Abs(Vector3.Distance(hand, victim.GetBoneTransform(bone).position) - authored);

        void DisposePaired()
        {
            paired = false;
        }
    }
}
