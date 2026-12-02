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
    /// Giám đốc 02/12/2026 ("Duyệt, làm chỉ huy" + chọn "Bộ lính vừa duyệt"): chỉ huy địch bỏ các clip Nam ghi đè (khác họ
    /// điểm gắn súng với clip lính nên súng dựng ngược lên trời khi giật mình / trúng đạn / chạy) và dùng nguyên bộ lính.
    /// Ba clip lính cũ còn lấy từ mocap tay không được dựng lại trong Blender (nguồn `chuyen_dong\Dich_Linh_LamLai_ChiHuy_02-12.blend`,
    /// xuất ở `chuyen_dong\xuat_linh_02-12\fbx_chihuy`): chạy, trúng đạn, nhìn quanh. Thay đúng 3 FBX (giữ .meta/GUID, chỉ đổi
    /// khung cuối), chạy ở 4,34 m/s (take tự nhiên 3,77 m/s), xoá mọi ghi đè trong EnemyCommander_NamRifle (giữ asset vì
    /// Map01EnemyCommanderRig nạp theo tên). Chạy lại được (idempotent). DryRun chỉ in báo cáo, không ghi gì.
    ///   Unity -batchmode -executeMethod ShadowVale.Editor.EnemyCommanderClipsInstall.DryRun -quit
    ///   Unity -batchmode -executeMethod ShadowVale.Editor.EnemyCommanderClipsInstall.Run -quit
    /// </summary>
    public static class EnemyCommanderClipsInstall
    {
        const string Staging = @"D:\DO_AN_GAME\chuyen_dong\xuat_linh_02-12";
        const string Folder = "Assets/_Project/Art/Characters/Animations/Enemy/";
        const string CommanderOverride = "Assets/_Project/Map01/Resources/Characters/EnemyCommander_NamRifle.overrideController";
        const string Label = "BLENDER 02-12 linh_dich (Dich_Linh_LamLai_ChiHuy_02-12.blend)";
        public const float RunSpeed = 4.34f, RunTakeSpeed = 3.77f;

        // clip → khung cuối (khung đầu = 1). Clip lặp bỏ khung cuối trùng khung đầu.
        static readonly (string name, int last)[] Clips =
        {
            ("Enemy_Rifle_Run", 20), ("Enemy_HitReaction", 70), ("Enemy_Search_LookAround", 319),
        };

        public static void DryRun() => Install(false);
        public static void Run() => Install(true);

        static void Install(bool write)
        {
            var log = new StringBuilder((write ? "RUN " : "DRYRUN ") + System.DateTime.Now + "\n");
            foreach (var (name, last) in Clips)
            {
                string src = Path.Combine(Staging, "fbx_chihuy", name + ".fbx"), dst = Folder + name + ".fbx";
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

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(EnemyAnimatorBuilder.ControllerPath);
            foreach (var layer in controller.layers)
                foreach (var tree in Trees(layer.stateMachine))
                {
                    var children = tree.children; bool changed = false;
                    for (int i = 0; i < children.Length; i++)
                    {
                        if (!(children[i].motion is AnimationClip c) || c.name != "Enemy_Rifle_Run") continue;
                        log.AppendLine($"Locomotion '{tree.name}': Enemy_Rifle_Run @ {children[i].threshold} x{children[i].timeScale} -> @ {RunSpeed} x{RunSpeed / RunTakeSpeed:F3}");
                        children[i].threshold = RunSpeed; children[i].timeScale = RunSpeed / RunTakeSpeed; changed = true;
                    }
                    if (write && changed) { tree.children = children; EditorUtility.SetDirty(tree); }
                }

            var over = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(CommanderOverride);
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(); over.GetOverrides(overrides);
            foreach (var p in overrides.Where(p => p.Value != null))
                log.AppendLine($"Chi huy ghi de: {p.Key.name} <- {p.Value.name}  -> xoa (dung clip linh)");
            if (write)
            {
                EditorUtility.SetDirty(controller);
                over.ApplyOverrides(overrides.Select(p => new KeyValuePair<AnimationClip, AnimationClip>(p.Key, null)).ToList());
                // m_Clips còn giữ cặp của clip đã rời AC_Enemy (Enemy_Patrol_Walk_LowReady <- Nam_Rifle_Walk_F) mà GetOverrides
                // không trả về; mọi ghi đè đều rỗng nên xoá hẳn danh sách.
                var so = new SerializedObject(over); so.FindProperty("m_Clips").ClearArray(); so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(over);
                AssetDatabase.SaveAssets();
                Map01EnemyGrip.ResetPatrolCalibration();
            }
            File.WriteAllText(Path.Combine(Staging, write ? "bao_cao_cai_chihuy.txt" : "bao_cao_chay_thu_chihuy.txt"), log.ToString());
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
