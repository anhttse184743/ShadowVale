using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace ShadowVale.Map01
{
    public sealed partial class Map02ChapterDirector
    {
        NightTake nightTake;

        // The reviewed take stores mat-space joint targets and a baked cloth mesh together.
        // Targets let each live Humanoid keep its own limb lengths and current avatar.
        sealed class NightTake
        {
            const int ActorPoints = 24;
            const int PosePoints = ActorPoints * 2;
            const int SampleRate = 30;
            const int Frames = 450;
            internal const int Rows = 33;
            internal const int Columns = 21;
            const int Stride = PosePoints + Rows * Columns;
            internal const float MatOffset = .025f;
            static readonly float[] SceneTimes = { 0, .5f, 1.53f, 3.8f, 4.65f, 6.9f, 9.2f, 12f };
            static readonly float[] TakeTimes = { 0, .93f, 2.43f, 5.45f, 6.6f, 11f, 13.5f, 14.967f };
            readonly Vector3[] samples;

            NightTake(Vector3[] samples) => this.samples = samples;

            internal static NightTake Load()
            {
                var data = Resources.Load<TextAsset>("NightRest/N2_05_Bedside");
                if (data == null) return null;
                try
                {
                    using var stream = new MemoryStream(data.bytes);
                    using var gzip = new GZipStream(stream, CompressionMode.Decompress);
                    using var input = new BinaryReader(gzip);
                    if (input.ReadUInt32() != 0x3230524e || input.ReadUInt16() != SampleRate ||
                        input.ReadUInt16() != Frames || input.ReadUInt16() != Rows || input.ReadUInt16() != Columns)
                        throw new InvalidDataException("Unexpected bedside take header.");
                    var points = new Vector3[Frames * Stride];
                    for (int index = 0; index < points.Length; index++)
                        points[index] = new Vector3(input.ReadInt16(), input.ReadInt16(), input.ReadInt16()) * .001f;
                    if (gzip.ReadByte() != -1)
                        throw new InvalidDataException("Unexpected data after the bedside take.");
                    return new NightTake(points);
                }
                catch (IOException exception)
                {
                    Debug.LogWarning($"Không thể đọc hoạt ảnh Đêm 2. {exception.Message}");
                    return null;
                }
            }

            internal static float FrameAt(float seconds)
            {
                for (int i = 1; i < SceneTimes.Length; i++)
                {
                    if (seconds <= SceneTimes[i])
                        return Mathf.Lerp(TakeTimes[i - 1], TakeTimes[i], Mathf.InverseLerp(SceneTimes[i - 1], SceneTimes[i], seconds)) * SampleRate;
                }
                return Frames - 1;
            }

            Vector3 Sample(float frame, int index)
            {
                frame = Mathf.Clamp(frame, 0, Frames - 1);
                int a = (int)frame;
                int b = Mathf.Min(a + 1, Frames - 1);
                return Vector3.LerpUnclamped(samples[a * Stride + index], samples[b * Stride + index], frame - a);
            }

            internal float PillowDistance => Sample(Frames - 1, 5).z + .02f;

            internal void ShapeBlanket(float frame, Vector3[] output)
            {
                for (int i = 0; i < output.Length; i++)
                    output[i] = Sample(frame, PosePoints + i) + Vector3.up * MatOffset;
            }

            internal void Pose(float frame, bool isNam, PerformanceActor performer, Transform mat, float weight)
            {
                var animator = performer.actor;
                int offset = isNam ? ActorPoints : 0;
                Vector3 Local(int i) => Sample(frame, offset + i);
                Vector3 Position(int i) => mat.TransformPoint(Local(i) + Vector3.up * MatOffset);
                Vector3 Direction(int a, int b) => mat.TransformDirection(Local(b) - Local(a));
                var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                var rootRotation = Quaternion.LookRotation(mat.TransformDirection(Local(1)), mat.TransformDirection(Local(2)));
                performer.PlaceHips(Vector3.Lerp(hips.position, Position(0), weight),
                    Quaternion.Slerp(animator.transform.rotation, rootRotation, weight));

                var spine = animator.GetBoneTransform(HumanBodyBones.Spine);
                var chest = animator.GetBoneTransform(HumanBodyBones.UpperChest) ??
                    animator.GetBoneTransform(HumanBodyBones.Chest);
                Aim(spine, chest, Direction(0, 3), weight);
                var neck = animator.GetBoneTransform(HumanBodyBones.Neck);
                var head = animator.GetBoneTransform(HumanBodyBones.Head);
                Aim(neck, head, Direction(4, 5), weight);
                if (head != null)
                {
                    var direction = Quaternion.LookRotation(mat.TransformDirection(Local(6)), mat.TransformDirection(Local(7)));
                    var relativeLook = direction * Quaternion.Inverse(rootRotation);
                    head.rotation = Quaternion.Slerp(Quaternion.identity, relativeLook, weight * .65f) * head.rotation;
                }

                for (int side = 0; side < 2; side++)
                {
                    bool left = side == 0;
                    int part = 8 + side * 8;
                    var arm = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                    var elbow = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                    var wrist = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                    Reach(animator, arm, elbow, wrist, Position(part + 2), Position(part + 1), weight);
                    var finger = animator.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
                    Aim(wrist, finger, Direction(part + 2, part + 3), weight);

                    var thigh = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                    var knee = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                    var foot = animator.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                    Reach(animator, thigh, knee, foot, Position(part + 6), Position(part + 5), weight);
                    var toe = animator.GetBoneTransform(left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
                    Aim(foot, toe, Direction(part + 6, part + 7), weight);
                }
            }

            static void Aim(Transform bone, Transform child, Vector3 direction, float weight)
            {
                if (bone == null || child == null || direction.sqrMagnitude < .00001f) return;
                var delta = Quaternion.FromToRotation(child.position - bone.position, direction);
                bone.rotation = Quaternion.Slerp(Quaternion.identity, delta, weight) * bone.rotation;
            }

            static void Reach(Animator animator, Transform upper, Transform lower, Transform end, Vector3 target,
                Vector3 bend, float weight)
            {
                if (upper == null || lower == null || end == null || weight <= 0) return;
                Map01ArmContact.ReachLimb(upper, lower, end, target, bend,
                    animator.transform.forward, -animator.transform.up, weight);
            }
        }

        void SampleNightTake(float outro)
        {
            float frame = NightTake.FrameAt(outro);
            float weight = Mathf.SmoothStep(0, 1, outro / .52f);
            nightTake.Pose(frame, false, performanceHung, nightRestProps, weight);
            nightTake.Pose(frame, true, performanceNam, nightRestProps, weight);
            SetNightTakeBlanket(frame);
            PlayNightBlanketSound(outro);
        }

        void SetNightTakeBlanket(float frame)
        {
            nightTake.ShapeBlanket(frame, blanketDraped);
            jacketMesh.vertices = blanketDraped;
            jacketMesh.RecalculateNormals();
            jacketMesh.RecalculateBounds();
        }
    }
}
