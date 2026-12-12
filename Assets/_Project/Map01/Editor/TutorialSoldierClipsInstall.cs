using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Presets;
using UnityEngine;

namespace ShadowVale.Map01.Editor
{
    /// <summary>
    /// Giám đốc 10/12/2026: lính trong phim bị bắt của Hướng dẫn tân thủ "vẫn nhựa" → làm lại trong Blender từ mocap cầm súng
    /// (`chuyen_dong\Dich_Linh_TanThu_10-12.blend`; dựng lại = `blender_scripts\linh_tan_thu.py` →
    /// `TAKES=TT_DungLai linh_dich_cam_sung.py` → `linh_tan_thu_sung_theo_tay.py` → `export_unity_clips.py`, xuất ở
    /// `chuyen_dong\xuat_linh_tan_thu_10-12\fbx`). Chép 4 FBX vào thư mục clip lính, thiết lập nhập y như Enemy_HitReaction
    /// (Humanoid, avatar chép từ lính) rồi ghi vào TutorialCapture.asset. Không đụng AC_Enemy: chỉ phim dùng các clip này.
    /// Chạy lại được. DryRun chỉ in báo cáo.
    ///   Unity -batchmode -executeMethod ShadowVale.Map01.Editor.TutorialSoldierClipsInstall.Run -quit
    /// </summary>
    public static class TutorialSoldierClipsInstall
    {
        public const string Shove = "Enemy_TT_ButtShove", Smash = "Enemy_TT_ButtSmash", RunStop = "Enemy_TT_RunStop", Drag = "Enemy_TT_Drag", AimFire = "Enemy_TT_AimFire";
        const string Staging = @"D:\DO_AN_GAME\chuyen_dong\xuat_linh_tan_thu_10-12\fbx";
        const string Folder = "Assets/_Project/Art/Characters/Animations/Enemy/";
        const string Template = Folder + "Enemy_HitReaction.fbx";
        const string Label = "BLENDER 10-12 linh_tan_thu (Dich_Linh_TanThu_10-12.blend)";

        // clip, khung cuối, lặp, giữ độ dịch thân trong clip (lao lên / phanh lại) hay để tại chỗ (game tự dời người)
        static readonly (string clip, int last, bool loop, bool travel)[] Clips =
        {
            (Shove, 84, false, true),     // lao lên 0,64 m, súng chạm Hùng ở khung 33
            (Smash, 91, false, false),    // vung báng nhanh nhất khung 31
            (RunStop, 45, false, false),  // đang chạy phanh lại (tại chỗ: phim tự trượt người 1,2 m theo nhịp chân chậm dần)
            (Drag, 33, true, false),      // đi lùi kéo; khung 34 = khung 1
            // 11/12 (Dich_Linh_TanThu_11-12.blend, TT_NgamBan): nâng súng lên vai (1-18), ngắm (19-35), bắn ở khung 36 (giật,
            // về lại ~khung 45), giữ ngắm tới 60. Nòng chúc 5°, thẳng hướng mặt.
            (AimFire, 60, false, false),
        };

        [MenuItem("ShadowVale/Tutorial/Cài clip lính phim bị bắt (Blender 10-12)", priority = 23)]
        public static void Run() => Install(true);
        public static void DryRun() => Install(false);

        static void Install(bool write)
        {
            var log = new StringBuilder((write ? "RUN " : "DRYRUN ") + System.DateTime.Now + "\n");
            var template = (ModelImporter)AssetImporter.GetAtPath(Template);
            if (template == null) throw new FileNotFoundException(Template);
            var t = template.clipAnimations.First();
            foreach (var (name, last, loop, travel) in Clips)
            {
                string src = Path.Combine(Staging, name + ".fbx"), dst = Folder + name + ".fbx";
                if (!File.Exists(src)) throw new FileNotFoundException(src);
                bool exists = File.Exists(dst), same = exists && File.ReadAllBytes(src).SequenceEqual(File.ReadAllBytes(dst));
                log.AppendLine($"{name}: {(exists ? (same ? "da giong" : "se thay") : "moi")}, khung 1-{last}, loop={loop}, travel={travel}");
                if (!write) continue;
                if (!same) { File.Copy(src, dst, true); AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate); }
                var importer = (ModelImporter)AssetImporter.GetAtPath(dst);
                new Preset(template).ApplyTo(importer);
                importer.clipAnimations = new[] { new ModelImporterClipAnimation {
                    name = name, takeName = t.takeName, firstFrame = 1, lastFrame = last, loopTime = loop, loopPose = false,
                    // The film plays these through PosePlayer with root motion off: travel baked into the pose shows the lunge
                    // and the braking run; the drag stays in place while the film moves the soldiers along the path.
                    lockRootRotation = true, keepOriginalOrientation = true,
                    lockRootHeightY = true, keepOriginalPositionY = true,
                    lockRootPositionXZ = travel, keepOriginalPositionXZ = true,
                    heightFromFeet = false, maskType = t.maskType, mirror = false,
                } };
                importer.userData = Label;
                importer.SaveAndReimport();
                var clip = AssetDatabase.LoadAllAssetsAtPath(dst).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);
                log.AppendLine($"  -> {(clip != null ? $"{clip.length:F2}s humanMotion={clip.humanMotion}" : "KHONG THAY CLIP")}");
            }
            if (write) TutorialCaptureSetup.BuildAssets();
            File.WriteAllText(Path.Combine(Staging, "..", write ? "bao_cao_cai.txt" : "bao_cao_chay_thu.txt"), log.ToString());
            Debug.Log("[Tutorial soldiers] " + log);
        }
    }
}
