using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using ShadowVale.Map01;

namespace ShadowVale.Editor
{
    /// <summary>
    /// Giám đốc 02/12/2026 ("làm lại animation của lính địch"): cài 8 clip lính dựng lại trong Blender từ mocap cầm súng hai
    /// tay (nguồn `chuyen_dong\Dich_Linh_LamLai_02-12.blend`, xuất ở `chuyen_dong\xuat_linh_02-12\fbx`), thay đúng 8 FBX cũ
    /// (giữ .meta/GUID, chỉ đổi khung cuối), đưa đi tuần về clip FBX mới (thay Enemy_Patrol_Walk_LowReady.anim có tay/thân
    /// đứng cứng) ở 1,35 m/s (take tự nhiên 1,08 m/s, phát ×1,25), chỉnh tốc độ đi tuần của layout giải cứu về 1,35 m/s.
    /// Chạy lại được (idempotent). DryRun chỉ in báo cáo, không ghi gì.
    ///   Unity -batchmode -executeMethod ShadowVale.Editor.EnemySoldierClipsInstall.DryRun -quit
    ///   Unity -batchmode -executeMethod ShadowVale.Editor.EnemySoldierClipsInstall.Run -quit
    /// </summary>
    public static class EnemySoldierClipsInstall
    {
        const string Staging = @"D:\DO_AN_GAME\chuyen_dong\xuat_linh_02-12";
        const string Folder = "Assets/_Project/Art/Characters/Animations/Enemy/";
        const string RescueLayout = "Assets/Resources/Rescue/Map01RescueLayout.prefab";
        const string CommanderOverride = "Assets/_Project/Map01/Resources/Characters/EnemyCommander_NamRifle.overrideController";
        const string Label = "BLENDER 02-12 linh_dich (Dich_Linh_LamLai_02-12.blend)";
        public const float WalkSpeed = 1.35f, WalkTakeSpeed = 1.08f;

        // clip → khung cuối (khung đầu = 1). Hai clip lặp bỏ khung cuối trùng khung đầu.
        static readonly (string name, int last)[] Clips =
        {
            ("Enemy_Patrol_Walk", 39), ("Enemy_Guard_Idle", 231), ("Enemy_Startled", 27),
            ("Enemy_Death_Backward", 104), ("Enemy_Death_Forward", 90), ("Enemy_Death_Knees", 115),
            ("Enemy_Death_Shot", 86), ("Enemy_Death_Stomach", 100),
        };

        public static void DryRun() => Install(false);
        public static void Run() => Install(true);

        static void Install(bool write)
        {
            var log = new StringBuilder((write ? "RUN " : "DRYRUN ") + System.DateTime.Now + "\n");
            foreach (var (name, last) in Clips)
            {
                string src = Path.Combine(Staging, "fbx", name + ".fbx"), dst = Folder + name + ".fbx";
                if (!File.Exists(src)) throw new FileNotFoundException(src);
                var importer = (ModelImporter)AssetImporter.GetAtPath(dst);
                var clip = importer.clipAnimations.First(c => c.name == name);
                bool same = File.ReadAllBytes(src).SequenceEqual(File.ReadAllBytes(dst));
                log.AppendLine($"{name}: file {(same ? "da giong" : "se thay")}, khung {clip.firstFrame}-{clip.lastFrame} -> 1-{last}, loop={clip.loopTime}, nhan='{importer.userData}'");
                if (!write) continue;
                if (!same) File.Copy(src, dst, true);
                AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
                importer = (ModelImporter)AssetImporter.GetAtPath(dst);
                var clips = importer.clipAnimations;
                foreach (var c in clips) if (c.name == name) { c.firstFrame = 1; c.lastFrame = last; }
                importer.clipAnimations = clips; importer.userData = Label;
                importer.SaveAndReimport();
            }

            var walkClip = AssetDatabase.LoadAllAssetsAtPath(Folder + "Enemy_Patrol_Walk.fbx").OfType<AnimationClip>().First(c => c.name == "Enemy_Patrol_Walk");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(EnemyAnimatorBuilder.ControllerPath);
            var over = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(CommanderOverride);
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(); over.GetOverrides(overrides);
            AnimationClip commanderWalk = null;
            foreach (var layer in controller.layers)
                foreach (var tree in Trees(layer.stateMachine))
                {
                    var children = tree.children;
                    for (int i = 0; i < children.Length; i++)
                    {
                        if (!(children[i].motion is AnimationClip c) || !c.name.StartsWith("Enemy_Patrol_Walk")) continue;
                        var old = overrides.FirstOrDefault(p => p.Key == c).Value;
                        if (old != null) commanderWalk = old;
                        log.AppendLine($"Locomotion '{tree.name}': {AssetDatabase.GetAssetPath(c)} @ {children[i].threshold} x{children[i].timeScale} -> {AssetDatabase.GetAssetPath(walkClip)} @ {WalkSpeed} x{WalkSpeed / WalkTakeSpeed:F3}; chi huy ghi de = {(old != null ? old.name : "-")}");
                        children[i].motion = walkClip; children[i].threshold = WalkSpeed; children[i].timeScale = WalkSpeed / WalkTakeSpeed;
                    }
                    if (write) { tree.children = children; EditorUtility.SetDirty(tree); }
                }
            if (write)
            {
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssets();
                if (commanderWalk != null)
                {
                    overrides.Clear(); over.GetOverrides(overrides);
                    for (int i = 0; i < overrides.Count; i++)
                        if (overrides[i].Key == walkClip) overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(walkClip, commanderWalk);
                    over.ApplyOverrides(overrides); EditorUtility.SetDirty(over);
                }
            }

            var prefab = PrefabUtility.LoadPrefabContents(RescueLayout);
            try
            {
                var layout = prefab.GetComponentInChildren<Map01RescueLayout>(true);
                log.AppendLine($"Map01RescueLayout.patrolSpeed: {layout.patrolSpeed} -> {WalkSpeed}");
                if (write && !Mathf.Approximately(layout.patrolSpeed, WalkSpeed))
                {
                    layout.patrolSpeed = WalkSpeed; PrefabUtility.SaveAsPrefabAsset(prefab, RescueLayout);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }

            if (write) { AssetDatabase.SaveAssets(); Map01EnemyGrip.ResetPatrolCalibration(); }
            File.WriteAllText(Path.Combine(Staging, write ? "bao_cao_cai.txt" : "bao_cao_chay_thu.txt"), log.ToString());
            Debug.Log(log.ToString());
        }

        static IEnumerable<BlendTree> Trees(AnimatorStateMachine sm)
        {
            foreach (var s in sm.states)
                if (s.state.motion is BlendTree t) foreach (var x in Nested(t)) yield return x;
            foreach (var child in sm.stateMachines) foreach (var x in Trees(child.stateMachine)) yield return x;
        }
        static IEnumerable<BlendTree> Nested(BlendTree t)
        {
            yield return t;
            foreach (var c in t.children) if (c.motion is BlendTree n) foreach (var x in Nested(n)) yield return x;
        }
    }
}
