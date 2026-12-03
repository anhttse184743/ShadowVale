using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShadowVale.Map01.Editor
{
    /// <summary>
    /// 02/12 (approved Blender review v2.1, output/hung_tra_tan_20261202): the interrogation in the rescue intro is a
    /// paired, hand-checked performance — the guard grabs Hùng's collar, slaps him, steps aside, holds his shoulder and
    /// punches his belly; Hùng's reactions are spring-simulated. Two Humanoid clips carry it:
    ///  - RescueStory/TraTan_v2/Hung_TraTan_v2.fbx  -> Resources/Rescue/Story/Hung_TraTan_v2.anim
    ///  - RescueStory/TraTan_v2/Linh_TraTan_v2.fbx  -> Resources/Rescue/Story/Enemy_TraTan_v2.anim
    /// Hùng's model was re-exported on the anatomical rig (joints moved: skull base, elbows, hips, knees, ankles; stray
    /// end bones trimmed; skin weights, mesh, materials and the "Scene" take unchanged). Its stored avatar skeleton is
    /// refreshed from the new file so the avatar matches the new joint centres.
    /// Each clip builds its own avatar from its own file with the bone mapping of the model it plays on.
    /// </summary>
    public static class InterrogationV2Install
    {
        const string HungModel = "Assets/_Project/Art/Characters/NPCs/Hung_Meshy/Hung_V119_model_va_clip.fbx";
        const string GuardModel = "Assets/_Project/Art/Characters/Enemies/lính rig.fbx";
        const string Folder = "Assets/_Project/Art/Characters/Animations/RescueStory/TraTan_v2";
        const string Story = "Assets/Resources/Rescue/Story";
        public const string HungClip = "Hung_TraTan_v2", GuardClip = "Enemy_TraTan_v2";

        [MenuItem("ShadowVale/Rescue/Install interrogation v2 (Blender review 02-12)")]
        public static void Install() => Run();
        public static void InstallBatch() => EditorApplication.Exit(Run() ? 0 : 1);

        static bool Run()
        {
            try
            {
                RefreshSkeleton(HungModel);
                ConfigureClip(Folder + "/Hung_TraTan_v2.fbx", HungModel, HungClip, true);
                ConfigureClip(Folder + "/Linh_TraTan_v2.fbx", GuardModel, GuardClip, false);
                Directory.CreateDirectory(Story);
                Extract(Folder + "/Hung_TraTan_v2.fbx", HungClip);
                Extract(Folder + "/Linh_TraTan_v2.fbx", GuardClip);
                AssetDatabase.SaveAssets();
                return Validate();
            }
            catch (Exception e) { Debug.LogException(e); return false; }
        }

        /// <summary>The model's avatar keeps the bind pose it was configured with; take it from the current file.</summary>
        static void RefreshSkeleton(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            // The model FBX node defaults are posed by its "Scene" take: read the rest pose from its rest-pose twin.
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Hung_V119_model_va_clip_rest.fbx")
                ?? throw new InvalidOperationException("Missing Hung_V119_model_va_clip_rest.fbx");
            var bones = model.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());

            var description = importer.humanDescription;
            var skeleton = description.skeleton;
            int changed = 0;
            for (int i = 1; i < skeleton.Length; i++)
            {
                if (!bones.TryGetValue(skeleton[i].name, out var t)) continue;
                if ((skeleton[i].position - t.localPosition).sqrMagnitude > 1e-10f || Quaternion.Angle(skeleton[i].rotation, t.localRotation) > .01f) changed++;
                skeleton[i].position = t.localPosition; skeleton[i].rotation = t.localRotation; skeleton[i].scale = t.localScale;
            }
            description.skeleton = ArmsTPose(AssetDatabase.LoadAssetAtPath<GameObject>(path), skeleton, description.human);
            importer.humanDescription = description;
            importer.SaveAndReimport();
            Debug.Log($"[InterrogationV2] {path}: avatar skeleton refreshed, {changed} bones changed");
        }

        /// <summary>
        /// 03/12: the Blender rest pose is an A-pose (upper arms ~60° down, elbows bent ~11°). A Humanoid avatar takes its
        /// stored skeleton as the T-pose, so every clip authored on a T-posed avatar (kneeling bound, stand-up, limp) came out
        /// with the arms rotated ~60° (twisted arm in the limp, broken stand-up). Raise both arms to the horizontal, straight,
        /// in the avatar root frame (the same as Unity's Enforce T-Pose). Applied identically to the model and to Hùng's
        /// interrogation clip, so that pair still retargets one to one.
        /// </summary>
        public static SkeletonBone[] ArmsTPose(GameObject asset, SkeletonBone[] skeleton, HumanBone[] human)
        {
            var go = UnityEngine.Object.Instantiate(asset); go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var byName = go.GetComponentsInChildren<Transform>(true).Where(t => t != go.transform).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                foreach (var s in skeleton.Skip(1))
                    if (byName.TryGetValue(s.name, out var t)) { t.localPosition = s.position; t.localRotation = s.rotation; t.localScale = s.scale; }
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); go.transform.localScale = Vector3.one;
                Transform B(string name) { var n = human.FirstOrDefault(h => h.humanName == name).boneName; return n != null && byName.TryGetValue(n, out var t) ? t : null; }
                var touched = new List<Transform>();
                foreach (var (side, sign) in new[] { ("Left", -1f), ("Right", 1f) })
                {
                    var target = new Vector3(sign, 0, 0);
                    foreach (var (bone, child) in new[] { ("UpperArm", "LowerArm"), ("LowerArm", "Hand") })
                    {
                        var a = B(side + bone); var c = B(side + child);
                        if (a == null || c == null) throw new InvalidOperationException($"T-pose: missing {side}{bone}/{child}");
                        a.rotation = Quaternion.FromToRotation(c.position - a.position, target) * a.rotation;
                        touched.Add(a);
                    }
                }
                var result = skeleton.ToArray();
                for (int i = 1; i < result.Length; i++)
                    if (byName.TryGetValue(result[i].name, out var t) && touched.Contains(t)) result[i].rotation = t.localRotation;
                return result;
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        static void ConfigureClip(string path, string mappingFrom, string clipName, bool originalXZ)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer.animationType != ModelImporterAnimationType.Generic && importer.animationType != ModelImporterAnimationType.Human)
            { importer.animationType = ModelImporterAnimationType.Generic; importer.SaveAndReimport(); }
            var source = ((ModelImporter)AssetImporter.GetAtPath(mappingFrom)).humanDescription;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var names = new HashSet<string>(model.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            var description = source;
            description.human = source.human.Where(h => names.Contains(h.boneName)).ToArray();
            // Reference pose from the rest-pose twin (<clip>_rest.fbx): the animated file's node defaults are posed.
            var rest = AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace(".fbx", "_rest.fbx"));
            if (rest == null) throw new InvalidOperationException("Missing rest-pose twin for " + path);
            var restBones = rest.GetComponentsInChildren<Transform>(true).Where(t => t != rest.transform).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            description.skeleton = model.GetComponentsInChildren<Transform>(true).Select(t => {
                var r = t != model.transform && restBones.TryGetValue(t.name, out var found) ? found : t;
                return new SkeletonBone { name = t == model.transform ? model.name : t.name, position = r.localPosition, rotation = r.localRotation, scale = r.localScale }; }).ToArray();
            // Hùng's clip uses the same T-pose correction as his model (see ArmsTPose), so the pair stays one to one.
            if (mappingFrom == HungModel) description.skeleton = ArmsTPose(model, description.skeleton, description.human);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.humanDescription = description;
            importer.importAnimation = true;
            var take = importer.importedTakeInfos.First();
            importer.clipAnimations = new[] { new ModelImporterClipAnimation {
                name = clipName, takeName = take.name,
                firstFrame = Mathf.Round(take.startTime * take.sampleRate), lastFrame = Mathf.Round(take.stopTime * take.sampleRate),
                loopTime = false,
                // The pair is authored in one shared frame: keep the body where it was keyed.
                lockRootRotation = true, keepOriginalOrientation = true,
                lockRootHeightY = true, keepOriginalPositionY = true,
                // Hùng stays on his root; the guard root starts under his hips (centre of mass) so the game can
                // stand him in front of Hùng and walk him there from his post.
                lockRootPositionXZ = true, keepOriginalPositionXZ = originalXZ } };
            importer.SaveAndReimport();
            Debug.Log($"[InterrogationV2] {path}: Humanoid, {description.human.Length} mapped bones, take '{take.name}' {take.startTime:F3}-{take.stopTime:F3}s");
        }

        static void Extract(string path, string clipName)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => c.name == clipName);
            string output = Story + "/" + clipName + ".anim";
            var copy = UnityEngine.Object.Instantiate(clip); copy.name = clipName;
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(output) != null) AssetDatabase.DeleteAsset(output);
            AssetDatabase.CreateAsset(copy, output);
        }

        static bool Validate()
        {
            bool ok = true;
            foreach (var path in new[] { HungModel, Folder + "/Hung_TraTan_v2.fbx", Folder + "/Linh_TraTan_v2.fbx" })
            {
                var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                bool good = avatar != null && avatar.isValid && avatar.isHuman;
                ok &= good; Debug.Log($"[InterrogationV2] avatar {path}: valid={avatar?.isValid} human={avatar?.isHuman}");
            }
            var scene = AssetDatabase.LoadAllAssetsAtPath(HungModel).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            ok &= scene != null; Debug.Log($"[InterrogationV2] Hùng model take kept: {scene?.name} {scene?.length:F2}s");
            foreach (var name in new[] { HungClip, GuardClip })
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Story + "/" + name + ".anim");
                bool good = clip != null && clip.humanMotion && clip.length > 10.9f;
                ok &= good; Debug.Log($"[InterrogationV2] {name}: humanMotion={clip?.humanMotion} length={clip?.length:F3}");
            }
            Debug.Log("[InterrogationV2] " + (ok ? "OK" : "FAILED"));
            return ok;
        }

        /// <summary>
        /// Fast check without Play Mode: in Map 1, Hùng (scaled as Map01HungVisual.Attach does) at his jetty post and
        /// the overseer patrol_0 at the paired stance. Both clips are sampled on the in-game avatars; contacts are
        /// compared with the approved hand-to-bone distances. Exit 0 = all checks pass.
        /// </summary>
        public static void VerifyBatch()
        {
            bool ok = true;
            void Check(bool pass, string what) { ok &= pass; Debug.Log($"[InterrogationV2] {(pass ? "PASS" : "FAIL")} {what}"); }
            try
            {
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
                var mission = UnityEngine.Object.FindFirstObjectByType<Map01Mission>();
                var hungRoot = mission.hung;
                var visual = UnityEngine.Object.Instantiate(Resources.Load<Map01HungVisual>("Characters/HungVisual"), hungRoot, false);
                var calibration = Map01ActorAssets.Load();
                visual.transform.localScale = Vector3.one;
                float scale = calibration.namHeight / calibration.hungHeight;
                visual.actor.transform.localScale = Vector3.one * scale;
                visual.actor.transform.localPosition = Vector3.up * (-calibration.hungSole * scale);
                foreach (var r in hungRoot.GetComponentsInChildren<Renderer>()) if (!r.transform.IsChildOf(visual.transform)) r.enabled = false;
                var guardGo = GameObject.Find("patrol_0");
                var guard = guardGo.GetComponentInChildren<Animator>();
                var hungClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Story + "/" + HungClip + ".anim");
                var guardClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Story + "/" + GuardClip + ".anim");
                // Outside Play Mode the Playables graph does not drive the Animator: sample the clips directly.
                AnimationMode.StartAnimationMode();
                void Sample(Animator a, AnimationClip c, float s) { c.SampleAnimation(a.gameObject, s); }
                var hung = visual.actor.transform;
                // Regression for Hùng's moved joints: every clip of his gameplay controller on the new avatar.
                var hungClips = visual.actor.runtimeAnimatorController != null ? visual.actor.runtimeAnimatorController.animationClips.Distinct().ToArray() : new AnimationClip[0];
                foreach (var a in new[] { visual.actor, guard }) { a.runtimeAnimatorController = null; a.Rebind(); }
                float floorY = hungRoot.position.y;
                foreach (var clip in hungClips)
                {
                    bool falls = clip.name.Contains("Dying") || clip.name.Contains("Death") || clip.name.Contains("Dead") || clip.name.Contains("TrungDan");
                    float lowHips = 9, highHips = -9, worstFoot = 0, handAboveHead = -9;
                    for (int k = 0; k <= 6; k++)
                    {
                        clip.SampleAnimation(visual.actor.gameObject, clip.length * k / 6f);
                        float hipsY = visual.actor.GetBoneTransform(HumanBodyBones.Hips).position.y - floorY;
                        lowHips = Mathf.Min(lowHips, hipsY); highHips = Mathf.Max(highHips, hipsY);
                        float foot = Mathf.Min(visual.actor.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, visual.actor.GetBoneTransform(HumanBodyBones.RightFoot).position.y) - floorY;
                        worstFoot = Mathf.Max(worstFoot, Mathf.Abs(foot - .1f));
                        float head = visual.actor.GetBoneTransform(HumanBodyBones.Head).position.y;
                        handAboveHead = Mathf.Max(handAboveHead, Mathf.Max(visual.actor.GetBoneTransform(HumanBodyBones.LeftHand).position.y, visual.actor.GetBoneTransform(HumanBodyBones.RightHand).position.y) - head);
                    }
                    bool kneels = clip.name.Contains("BiTroi");      // bound, kneeling at the jetty
                    Debug.Log($"[InterrogationV2] Hùng clip {clip.name}: hips {lowHips:F2}-{highHips:F2} m, lowest foot off by {worstFoot:F2} m, hand above head {handAboveHead:F2} m");
                    // The untie / stand-up grounding bakes the skin: its lowest point must sit near the lowest leg bone.
                    // 03/12: the V119 body mesh node is scaled 100x; an unscaled bake put it metres off and Hùng vanished.
                    var scratch = new Mesh(); float worstSole = 0;
                    for (int k = 0; k <= 4; k++)
                    {
                        clip.SampleAnimation(visual.actor.gameObject, clip.length * k / 4f);
                        float bone = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg }
                            .Select(visual.actor.GetBoneTransform).Where(b => b != null).Min(b => b.position.y);
                        worstSole = Mathf.Max(worstSole, Mathf.Abs(Map01HungVisual.BakedSoleY(visual.actor, scratch) - bone));
                    }
                    UnityEngine.Object.DestroyImmediate(scratch);
                    // Lying after a fall the back is lowest, not the legs (and a downed Hùng is not re-grounded).
                    if (!falls) Check(worstSole < .2f, $"Hùng '{clip.name}' baked skin sole within {worstSole:F3} m of the lowest leg bone");
                    if (kneels) Check(lowHips > .4f && highHips < .65f, $"Hùng '{clip.name}' kneels on the new rig");
                    else if (!falls) Check(lowHips > .55f && highHips < 1.25f && worstFoot < .25f, $"Hùng '{clip.name}' keeps a standing body on the new rig");
                    // Arms: the same clip on the model it was made for (its own file / source avatar). 03/12: an A-pose
                    // reference twisted the limp's arm by ~60° and passed the body-only checks above.
                    var source = SourceActor(clip);
                    if (source == null) continue;
                    float worstElbow = 0, worstHand = 0;
                    for (int k = 0; k <= 6; k++)
                    {
                        float t = clip.length * k / 6f;
                        clip.SampleAnimation(visual.actor.gameObject, t); clip.SampleAnimation(source.gameObject, t);
                        var (el, er, hl, hr) = ArmPose(visual.actor); var (sl, sr, ql, qr) = ArmPose(source);
                        worstElbow = Mathf.Max(worstElbow, Mathf.Max(Mathf.Abs(el - sl), Mathf.Abs(er - sr)));
                        worstHand = Mathf.Max(worstHand, Mathf.Max(Vector3.Distance(hl, ql), Vector3.Distance(hr, qr)));
                    }
                    UnityEngine.Object.DestroyImmediate(source.gameObject);
                    Check(worstElbow < 20 && worstHand < .3f, $"Hùng '{clip.name}' arms match the source: elbow off by {worstElbow:F0}°, hand off by {worstHand:F2} arm lengths");
                }
                visual.actor.Rebind();
                var forward = Vector3.ProjectOnPlane(hung.forward, Vector3.up).normalized;
                var left = Vector3.Cross(forward, Vector3.up).normalized;
                foreach (var (along, side) in new[] { (1.19f, .02f), (.45f, .03f), (.40f, -.23f), (.88f, .02f) })
                {
                    var point = hung.position + forward * along + left * side;
                    bool walk = UnityEngine.AI.NavMesh.SamplePosition(point, out var hit, .3f, UnityEngine.AI.NavMesh.AllAreas);
                    Check(walk && Mathf.Abs(hit.position.y - hungRoot.position.y) < .35f, $"stance {along:F2} m ahead / {side:F2} m left is walkable (dy {(walk ? hit.position.y - hungRoot.position.y : 99):F2})");
                }
                var hips = hung.position + forward * Map01RescueCinematic.PairedGuardForward + left * Map01RescueCinematic.PairedGuardLeft;
                guardGo.transform.SetPositionAndRotation(new Vector3(hips.x, hungRoot.position.y, hips.z), Quaternion.LookRotation(-forward));
                for (int pass = 0; pass < 3; pass++)
                {
                    Sample(guard, guardClip, 0);
                    guardGo.transform.position += Vector3.ProjectOnPlane(hips - guard.GetBoneTransform(HumanBodyBones.Hips).position, Vector3.up);
                }
                // Skinned meshes are not re-skinned in batch mode, so contacts are bone based (as at runtime).
                void At(float t) { Sample(visual.actor, hungClip, t); Sample(guard, guardClip, t); Map01RescueCinematic.SettlePunch(guard, visual.actor, t); }
                At(Map01RescueCinematic.PairedSlapAt);
                float slap = Map01RescueCinematic.ContactError(Map01RescueCinematic.HandPoint(guard, false, .07f), visual.actor, HumanBodyBones.Head, Map01RescueCinematic.PairedFaceDistance);
                Check(slap < .06f, $"slap: mid palm to Hùng's head within {slap:F3} m of the approved contact");
                At(Map01RescueCinematic.PairedPunchAt);
                float punch = Map01RescueCinematic.ContactError(Map01RescueCinematic.HandPoint(guard, false, .09f), visual.actor, HumanBodyBones.Spine, Map01RescueCinematic.PairedBellyDistance);
                float hold = Map01RescueCinematic.ContactError(guard.GetBoneTransform(HumanBodyBones.LeftHand).position, visual.actor, HumanBodyBones.RightUpperArm, Map01RescueCinematic.PairedHoldDistance);
                Check(punch < .06f, $"punch: knuckles to Hùng's belly within {punch:F3} m of the approved contact");
                Check(hold < .06f, $"punch: holding hand on Hùng's shoulder within {hold:F3} m of the approved contact");
                float minHead = 9, minHips = 9, maxSpan = 0, minSpan = 9;
                for (float t = 0; t <= hungClip.length; t += 1f / 30)
                {
                    At(t);
                    float heads = Vector3.Distance(visual.actor.GetBoneTransform(HumanBodyBones.Head).position, guard.GetBoneTransform(HumanBodyBones.Head).position);
                    minHead = Mathf.Min(minHead, heads);
                    minHips = Mathf.Min(minHips, guard.GetBoneTransform(HumanBodyBones.Hips).position.y - guardGo.transform.position.y);
                    float span = Vector3.Distance(visual.actor.GetBoneTransform(HumanBodyBones.LeftHand).position, visual.actor.GetBoneTransform(HumanBodyBones.RightHand).position);
                    maxSpan = Mathf.Max(maxSpan, span); minSpan = Mathf.Min(minSpan, span);
                }
                Check(minHead > .2f, $"heads never meet: closest {minHead:F3} m");
                Check(minHips > .45f, $"guard squats but never sits: lowest hips {minHips:F3} m");
                Check(minSpan > .025f && maxSpan < .13f, $"bound wrists stay together: {minSpan:F3}-{maxSpan:F3} m");
                AnimationMode.StopAnimationMode();
            }
            catch (Exception e) { Debug.LogException(e); ok = false; }
            Debug.Log("[InterrogationV2] VERIFY " + (ok ? "OK" : "FAILED"));
            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>The clip's own model with the avatar it was imported with (null for clips not from a Humanoid FBX).</summary>
        static Animator SourceActor(AnimationClip clip)
        {
            var path = AssetDatabase.GetAssetPath(clip);
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer) || importer.animationType != ModelImporterAnimationType.Human) return null;
            var avatar = importer.sourceAvatar != null ? importer.sourceAvatar : AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isHuman) return null;
            var go = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            go.hideFlags = HideFlags.HideAndDontSave; go.transform.position = Vector3.up * -500;
            var a = go.GetComponent<Animator>(); if (a == null) a = go.AddComponent<Animator>();
            a.avatar = avatar; a.runtimeAnimatorController = null; a.Rebind();
            if (a.GetBoneTransform(HumanBodyBones.LeftHand) == null) { UnityEngine.Object.DestroyImmediate(go); return null; }
            return a;
        }

        /// <summary>Elbow angles and each hand's place relative to its shoulder, in the body frame, in arm lengths.</summary>
        static (float, float, Vector3, Vector3) ArmPose(Animator a)
        {
            Vector3 P(HumanBodyBones b) => a.GetBoneTransform(b).position;
            var across = (P(HumanBodyBones.RightUpperLeg) - P(HumanBodyBones.LeftUpperLeg)).normalized;
            var up = (P(HumanBodyBones.Chest) - P(HumanBodyBones.Hips)).normalized;
            var forward = Vector3.Cross(across, up).normalized; across = Vector3.Cross(up, forward);
            float arm = Vector3.Distance(P(HumanBodyBones.LeftUpperArm), P(HumanBodyBones.LeftLowerArm)) + Vector3.Distance(P(HumanBodyBones.LeftLowerArm), P(HumanBodyBones.LeftHand));
            Vector3 Local(Vector3 v) => new Vector3(Vector3.Dot(v, across), Vector3.Dot(v, up), Vector3.Dot(v, forward)) / arm;
            float Elbow(HumanBodyBones u, HumanBodyBones l, HumanBodyBones h) => Vector3.Angle(P(u) - P(l), P(h) - P(l));
            // From the shoulder joint of the same side: where the chest bone sits differs between rigs.
            return (Elbow(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand),
                    Elbow(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand),
                    Local(P(HumanBodyBones.LeftHand) - P(HumanBodyBones.LeftUpperArm)), Local(P(HumanBodyBones.RightHand) - P(HumanBodyBones.RightUpperArm)));
        }

        /// <summary>Sizes the cinematic actors really have in Map 1 (the Blender pair must be authored at these).</summary>
        public static void MeasureBatch()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            foreach (var name in new[] { "patrol_0", "patrol_1" })
            {
                var go = GameObject.Find(name);
                if (go == null) { Debug.Log($"[InterrogationV2] {name} not found"); continue; }
                var animator = go.GetComponentInChildren<Animator>();
                var bounds = go.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                Debug.Log($"[InterrogationV2] {name}: animator={animator?.name} lossy={animator?.transform.lossyScale.x:F4} model={PrefabUtility.GetCorrespondingObjectFromOriginalSource(animator?.gameObject)?.name} height={bounds.size.y:F3} hips={animator?.GetBoneTransform(HumanBodyBones.Hips).position.y - go.transform.position.y:F3}");
            }
            var assets = Resources.Load<ScriptableObject>("Characters/Map01ActorAssets");
            Debug.Log("[InterrogationV2] actor assets: " + (assets != null ? EditorJsonUtility.ToJson(assets) : "none"));
            EditorApplication.Exit(0);
        }
    }
}
