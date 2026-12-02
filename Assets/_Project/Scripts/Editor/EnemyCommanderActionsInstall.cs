using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Presets;
using UnityEngine;
using ShadowVale.Map01;

namespace ShadowVale.Editor
{
    /// <summary>
    /// Giám đốc 02/12/2026 ("Làm cả 5"): năm động tác riêng của chỉ huy địch dựng trong Blender
    /// (`chuyen_dong\Dich_ChiHuy_DongTac_02-12.blend`, script `blender_scripts\chi_huy_dong_tac.py`, xuất ở
    /// `chuyen_dong\xuat_linh_02-12\fbx_chihuy_dongtac`): ném lựu đạn, chỉ tay xông lên, gọi quân, ngồi nấp, vùng thoát.
    /// Chép 5 FBX vào thư mục clip lính (thiết lập nhập y như Enemy_HitReaction: Humanoid, avatar chép từ lính), thêm vào
    /// AC_Enemy 5 tham số + 5 state + chuyển tiếp (gỡ bản cũ của chính nó trước, không đụng state khác, không chạy bộ dựng
    /// toàn cục). Code chạy chúng: Map01CommanderActions, Map01EnemyGrip (tag LeftCarry / FreeLeft / Cover).
    /// Chạy lại được (idempotent). DryRun chỉ in báo cáo, không ghi gì.
    ///   Unity -batchmode -executeMethod ShadowVale.Editor.EnemyCommanderActionsInstall.DryRun -quit
    ///   Unity -batchmode -executeMethod ShadowVale.Editor.EnemyCommanderActionsInstall.Run -quit
    /// </summary>
    public static class EnemyCommanderActionsInstall
    {
        const string Staging = @"D:\DO_AN_GAME\chuyen_dong\xuat_linh_02-12";
        const string Folder = "Assets/_Project/Art/Characters/Animations/Enemy/";
        const string Template = Folder + "Enemy_HitReaction.fbx";
        const string Label = "BLENDER 02-12 chi_huy_dong_tac (Dich_ChiHuy_DongTac_02-12.blend)";

        // clip, khung cuối, lặp, state, tag
        static readonly (string clip, int last, bool loop, string state, string tag)[] Clips =
        {
            ("Enemy_Cmd_Throw", 64, false, Map01CommanderActions.ThrowState, "LeftCarry"),
            ("Enemy_Cmd_Order", 98, false, Map01CommanderActions.OrderState, "LeftCarry"),
            ("Enemy_Cmd_Call", 120, false, Map01CommanderActions.CallState, "LeftCarry"),
            ("Enemy_Cmd_Cover", 63, true, Map01CommanderActions.CoverState, "Cover"),      // 64 khung, khung 64 = khung 1
            ("Enemy_Cmd_BreakFree", 170, false, Map01CommanderActions.BreakFreeState, "FreeLeft"),
        };

        public static void DryRun() => Install(false);
        public static void Run() => Install(true);

        static void Install(bool write)
        {
            var log = new StringBuilder((write ? "RUN " : "DRYRUN ") + System.DateTime.Now + "\n");
            var template = (ModelImporter)AssetImporter.GetAtPath(Template);
            if (template == null) throw new FileNotFoundException(Template);
            var templateClip = template.clipAnimations.First();
            foreach (var (name, last, loop, _, _) in Clips)
            {
                string src = Path.Combine(Staging, "fbx_chihuy_dongtac", name + ".fbx"), dst = Folder + name + ".fbx";
                if (!File.Exists(src)) throw new FileNotFoundException(src);
                bool exists = File.Exists(dst), same = exists && File.ReadAllBytes(src).SequenceEqual(File.ReadAllBytes(dst));
                log.AppendLine($"{name}: {(exists ? (same ? "da giong" : "se thay") : "moi")}, khung 1-{last}, loop={loop}");
                if (!write) continue;
                if (!same) { File.Copy(src, dst, true); AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate); }
                var importer = (ModelImporter)AssetImporter.GetAtPath(dst);
                new Preset(template).ApplyTo(importer);          // Humanoid, avatar chép từ lính, nén, gốc như clip lính
                var clip = new ModelImporterClipAnimation
                {
                    name = name, takeName = templateClip.takeName, firstFrame = 1, lastFrame = last,
                    loopTime = loop, loopPose = false, lockRootRotation = templateClip.lockRootRotation,
                    lockRootHeightY = templateClip.lockRootHeightY, lockRootPositionXZ = templateClip.lockRootPositionXZ,
                    keepOriginalOrientation = templateClip.keepOriginalOrientation, keepOriginalPositionY = templateClip.keepOriginalPositionY,
                    keepOriginalPositionXZ = templateClip.keepOriginalPositionXZ, heightFromFeet = templateClip.heightFromFeet,
                    maskType = templateClip.maskType, mirror = false,
                };
                importer.clipAnimations = new[] { clip };
                importer.userData = Label;
                importer.SaveAndReimport();
                var imported = AssetDatabase.LoadAllAssetsAtPath(dst).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);
                log.AppendLine($"  -> {(imported != null ? $"{imported.length:F2}s humanMotion={imported.humanMotion}" : "KHONG THAY CLIP")}");
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(EnemyAnimatorBuilder.ControllerPath);
            var root = controller.layers[0].stateMachine;
            AnimatorState Find(string n) => root.states.Select(s => s.state).FirstOrDefault(s => s.name == n);
            var locomotion = Find("Locomotion"); var aim = Find("Aim"); var search = Find("Search"); var fire = Find("Fire");
            if (locomotion == null || aim == null || search == null || fire == null) throw new System.Exception("AC_Enemy thieu state Locomotion/Aim/Search/Fire");
            var mine = Clips.Select(c => c.state).ToArray();
            log.AppendLine("AC_Enemy state cu cua bo cai: " + string.Join(",", root.states.Select(s => s.state.name).Where(mine.Contains)));
            log.AppendLine("AC_Enemy se co: tham so CmdThrow/CmdOrder/CmdCall/CmdBreakFree (trigger), CmdCover (bool); state " + string.Join(",", mine));
            if (!write) { Finish(log, write); return; }

            // gỡ bản cũ của chính bộ cài (state, chuyển tiếp tới chúng, AnyState → chúng)
            foreach (var t in root.anyStateTransitions.Where(t => t.destinationState != null && mine.Contains(t.destinationState.name)).ToArray())
                root.RemoveAnyStateTransition(t);
            foreach (var cs in root.states)
                foreach (var t in cs.state.transitions.Where(t => t.destinationState != null && mine.Contains(t.destinationState.name)).ToArray())
                    cs.state.RemoveTransition(t);
            foreach (var cs in root.states.Where(s => mine.Contains(s.state.name)).ToArray()) root.RemoveState(cs.state);

            void Param(string n, AnimatorControllerParameterType type)
            {
                if (controller.parameters.All(p => p.name != n)) controller.AddParameter(n, type);
            }
            Param(Map01CommanderActions.ThrowParam, AnimatorControllerParameterType.Trigger);
            Param(Map01CommanderActions.OrderParam, AnimatorControllerParameterType.Trigger);
            Param(Map01CommanderActions.CallParam, AnimatorControllerParameterType.Trigger);
            Param(Map01CommanderActions.BreakFreeParam, AnimatorControllerParameterType.Trigger);
            Param(Map01CommanderActions.CoverParam, AnimatorControllerParameterType.Bool);

            AnimatorState Add(int i, Vector3 at)
            {
                var c = Clips[i];
                var s = root.AddState(c.state, at);
                s.motion = AssetDatabase.LoadAllAssetsAtPath(Folder + c.clip + ".fbx").OfType<AnimationClip>().First(x => x.name == c.clip);
                s.writeDefaultValues = false; s.tag = c.tag;
                return s;
            }
            var throwS = Add(0, new Vector3(560, 420)); var order = Add(1, new Vector3(560, 480)); var call = Add(2, new Vector3(560, 540));
            var cover = Add(3, new Vector3(300, 480)); var breakFree = Add(4, new Vector3(300, 560));

            // ném / chỉ tay / gọi: từ các state thường (cả lúc đang nấp); hết clip (đúng dáng ngắm) về Aim
            foreach (var (to, param) in new[] { (throwS, Map01CommanderActions.ThrowParam), (order, Map01CommanderActions.OrderParam), (call, Map01CommanderActions.CallParam) })
            {
                foreach (var from in new[] { locomotion, aim, search, fire, cover })
                {
                    var t = from.AddTransition(to); t.hasExitTime = false; t.hasFixedDuration = true; t.duration = from == cover ? .3f : .12f;
                    t.AddCondition(AnimatorConditionMode.If, 0, param);
                }
                var back = to.AddTransition(aim); back.hasExitTime = true; back.exitTime = .985f; back.hasFixedDuration = true; back.duration = .05f;
            }
            // nấp: đứng yên + CmdCover; đứng dậy khi hết nấp hoặc bắt đầu đi
            string Spd = PlayerAnimatorBuilder.Params.Speed;
            foreach (var from in new[] { locomotion, aim })
            {
                // quỳ một gối: 0,5 s (0,3 s thì hông tụt 53 cm trong 8 khung — ngồi phịch)
                var t = from.AddTransition(cover); t.hasExitTime = false; t.hasFixedDuration = true; t.duration = .5f;
                t.AddCondition(AnimatorConditionMode.If, 0, Map01CommanderActions.CoverParam);
                t.AddCondition(AnimatorConditionMode.Less, .3f, Spd);
            }
            var up = cover.AddTransition(aim); up.hasExitTime = false; up.hasFixedDuration = true; up.duration = .45f;
            up.AddCondition(AnimatorConditionMode.IfNot, 0, Map01CommanderActions.CoverParam); up.AddCondition(AnimatorConditionMode.If, 0, "Engaged");
            var upCalm = cover.AddTransition(locomotion); upCalm.hasExitTime = false; upCalm.hasFixedDuration = true; upCalm.duration = .45f;
            upCalm.AddCondition(AnimatorConditionMode.IfNot, 0, Map01CommanderActions.CoverParam);
            var go = cover.AddTransition(locomotion); go.hasExitTime = false; go.hasFixedDuration = true; go.duration = .2f;
            go.AddCondition(AnimatorConditionMode.Greater, .3f, Spd);
            // trúng đạn lúc đang nấp: như các state thường
            var hit = Find("Hit");
            if (hit != null) { var th = cover.AddTransition(hit); th.hasExitTime = false; th.duration = .06f; th.AddCondition(AnimatorConditionMode.If, 0, "Hit"); }
            // vùng thoát: từ bất cứ đâu (AnyState xét trước chuyển tiếp của state → thắng trigger Hit cùng khung); hết clip về Aim
            // NGAY (0 s): Map01CommanderActions dời transform theo hông + quay 180° đúng khung đó
            // 0,2 s: bị chộp từ sau vẫn là một cú giật, không phải nháy hình (0,05 s: tay phải + súng nhảy 26 cm trong 1 khung)
            var any = root.AddAnyStateTransition(breakFree); any.hasExitTime = false; any.hasFixedDuration = true; any.duration = .2f; any.canTransitionToSelf = false;
            any.AddCondition(AnimatorConditionMode.If, 0, Map01CommanderActions.BreakFreeParam);
            var done = breakFree.AddTransition(aim); done.hasExitTime = true; done.exitTime = 1f; done.hasFixedDuration = true; done.duration = 0f;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Map01EnemyGrip.ResetPatrolCalibration();
            log.AppendLine("AC_Enemy: da them " + string.Join(",", mine) + "; AnyState: " + string.Join(",", root.anyStateTransitions.Select(t => t.destinationState.name)));
            Finish(log, write);
        }

        static void Finish(StringBuilder log, bool write)
        {
            File.WriteAllText(Path.Combine(Staging, write ? "bao_cao_cai_dongtac.txt" : "bao_cao_chay_thu_dongtac.txt"), log.ToString());
            Debug.Log(log.ToString());
        }
    }
}
