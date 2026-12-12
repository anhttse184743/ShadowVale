using System.IO;
using System.Linq;
using ShadowVale.Editor;
using UnityEditor;
using UnityEngine;

namespace ShadowVale.Map01.Editor
{
    /// <summary>
    /// Giám đốc 11/12/2026: "Làm clip nghỉ súng", duyệt "Duyệt, đưa vào game". Lúc nghe chỉ huy giao lệnh (nhiệm vụ 0),
    /// Hùng cầm AK tư thế sẵn sàng nên nòng chĩa vào bụng chỉ huy. Clip mới dựng trên NAM (Hùng dùng chung bộ chuyển động
    /// Humanoid của Nam): Mixamo "Rifle Idle – Two Hand Lowered Gun Rifle Idle" → Nam áo bà ba, súng theo đúng chỗ tay phải
    /// của game, tay trái đỡ ốp lót; nòng chúc 17–28°, chĩa ngang sang trái người. 232 khung lặp.
    /// Nguồn: chuyen_dong\Nam_NghiSung_11-12.blend (blender_scripts\nam_nghi_sung.py, xuất nam_xuat_clip_game.py).
    /// Thiết lập import giống StoryAnimationSetup.ImportClip / NamPubgRifleWalkLowSetup (Humanoid, avatar Nam, mặt nạ ngón).
    /// Không đụng AC_Player: chỉ màn hướng dẫn phát clip qua PosePlayer. Chạy lại được.
    ///   Unity -batchmode -executeMethod ShadowVale.Map01.Editor.TutorialAtEaseClipInstall.Run -quit
    /// </summary>
    public static class TutorialAtEaseClipInstall
    {
        public const string Name = "Nam_Rifle_AtEase";
        public const string Path = StoryAnimationSetup.NamFolder + Name + ".fbx";
        const string Staging = @"D:\DO_AN_GAME\chuyen_dong\nghi_sung_11-12\fbx\Nam_Rifle_AtEase.fbx";
        const string Label = "BLENDER 11-12 nghi_sung (Nam_NghiSung_11-12.blend, Claude)";
        // 12/12: "Rõ." — cùng tư thế nghỉ súng, rướn thẳng người và gật một cái (mocap Thoughtful Head Nod, khung 34–70).
        public const string NodName = "Nam_Rifle_AtEase_Nod";
        public const string NodPath = StoryAnimationSetup.NamFolder + NodName + ".fbx";
        const string NodStaging = @"D:\DO_AN_GAME\chuyen_dong\huong_dan_tron_12-12\fbx\Nam_Rifle_AtEase_Nod.fbx";
        const string NodLabel = "BLENDER 12-12 nghi_sung_gat (Nam_NghiSung_Gat_12-12.blend, Claude)";

        [MenuItem("ShadowVale/Tutorial/Cài clip nghỉ cầm súng (Blender 11-12)", priority = 25)]
        public static void Run()
        {
            Install(Name, Path, Staging, Label, true);
            Install(NodName, NodPath, NodStaging, NodLabel, false);
            TutorialCaptureSetup.BuildAssets();
        }
        static void Install(string Name, string Path, string Staging, string Label, bool loop)
        {
            if (!File.Exists(Staging)) throw new FileNotFoundException(Staging);
            bool same = File.Exists(Path) && File.ReadAllBytes(Staging).SequenceEqual(File.ReadAllBytes(Path));
            if (!same) { File.Copy(Staging, Path, true); AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceUpdate); }
            var avatar = AssetDatabase.LoadAllAssetsAtPath(NamModelSetup.ModelPath).OfType<Avatar>().FirstOrDefault();
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(StoryAnimationSetup.NamFingerMaskPath);
            if (avatar == null || !avatar.isHuman || mask == null) throw new System.Exception("Needs Nam's Humanoid avatar and finger mask.");
            var importer = (ModelImporter)AssetImporter.GetAtPath(Path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; importer.sourceAvatar = avatar;
            importer.importCameras = false; importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = true; importer.resampleCurves = true;
            importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            var take = importer.defaultClipAnimations[0];
            take.name = Name; take.loopTime = loop; take.loopPose = false;
            take.lockRootRotation = true; take.keepOriginalOrientation = true;
            take.lockRootHeightY = true; take.keepOriginalPositionY = false; take.heightFromFeet = true;
            take.lockRootPositionXZ = true; take.keepOriginalPositionXZ = true;
            take.maskType = ClipAnimationMaskType.CopyFromOther; take.maskSource = mask;
            take.ConfigureClipFromMask(mask);
            importer.clipAnimations = new[] { take };
            importer.userData = Label;
            importer.SaveAndReimport();
            var clip = AssetDatabase.LoadAllAssetsAtPath(Path).OfType<AnimationClip>().FirstOrDefault(c => c.name == Name);
            if (clip == null) throw new System.Exception("Import produced no clip " + Name);
            string report = $"{Name}: {(same ? "da giong" : "chep moi")} -> {clip.length:F2}s loop={clip.isLooping} humanMotion={clip.humanMotion}";
            File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Staging), "bao_cao_cai.txt"), report);
            Debug.Log("[Tutorial at-ease] " + report);
        }
    }
}
