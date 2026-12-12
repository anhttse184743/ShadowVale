using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ShadowVale.Map01.Editor
{
    /// <summary>
    /// Giám đốc 11/12/2026: Hùng trúng đạn trong phim bị bắt "xuyên vật thể"; lượt 3 "dựng trong Blender trước, kiểm xương".
    /// Hai clip dựng trong Blender trên đúng model game (Hùng V119, 62 xương), giám đốc duyệt 11/12 ("ngon rồi"):
    ///   Hung_TT_TrungDan  (HT_TrungDan, 30 khung) mocap Mixamo Hit Reaction phải + tay phải co bụng, tay trái vòng lên ôm bắp tay
    ///   Hung_TT_ChayOmTay (HT_ChayOmTay, 44 khung lặp, tại chỗ) Standard Run + hai tay giữ vết thương
    /// Nguồn: chuyen_dong\Hung_TrungDan_11-12.blend (scripts hung_trung_dan_11-12\scripts\dung.py, xuất bằng xuat.py).
    /// Humanoid, avatar CHÉP từ Hung_V119_model_va_clip.fbx (cùng khung xương, cùng globalScale) như Map02MocapImport.
    /// Chạy lại được. Không đụng controller nào: chỉ phim dùng.
    ///   Unity -batchmode -executeMethod ShadowVale.Map01.Editor.TutorialHungHitClipsInstall.Run -quit
    /// </summary>
    public static class TutorialHungHitClipsInstall
    {
        public const string Hit = "Hung_TT_TrungDan", HitRun = "Hung_TT_ChayOmTay";
        /// <summary>Lượt 2 (Mixamo cài thẳng): chỉ còn để TutorialCaptureSetup dự phòng khi chưa cài lượt 3.</summary>
        public const string HitRight = "Hung_TT_HitRight";
        public const string Folder = "Assets/_Project/Art/Characters/NPCs/Animations/";
        const string Staging = @"D:\DO_AN_GAME\chuyen_dong\hung_trung_dan_11-12\fbx";
        const string V119 = "Assets/_Project/Art/Characters/NPCs/Hung_Meshy/Hung_V119_model_va_clip.fbx";
        const string Label = "BLENDER 11-12 hung_trung_dan (Hung_TrungDan_11-12.blend, Claude)";

        // clip, khung cuối (xuất từ khung 0), lặp
        static readonly (string clip, int last, bool loop)[] Clips =
        {
            (Hit, 29, false),      // tay trái chạm bắp tay khung 16, ngón khép xong khung 19
            (HitRun, 43, true),    // khung 43 = khung 0
        };

        [MenuItem("ShadowVale/Tutorial/Cài clip Hùng trúng đạn (Blender 11-12)", priority = 24)]
        public static void Run()
        {
            var log = new StringBuilder("RUN " + System.DateTime.Now + "\n");
            var avatar = AssetDatabase.LoadAllAssetsAtPath(V119).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isHuman) throw new System.Exception("V119 has no Humanoid avatar: " + V119);
            float scale = ((ModelImporter)AssetImporter.GetAtPath(V119)).globalScale;
            foreach (var (name, last, loop) in Clips)
            {
                string src = Path.Combine(Staging, name + ".fbx"), dst = Folder + name + ".fbx";
                if (!File.Exists(src)) throw new FileNotFoundException(src);
                bool same = File.Exists(dst) && File.ReadAllBytes(src).SequenceEqual(File.ReadAllBytes(dst));
                if (!same) { File.Copy(src, dst, true); AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate); }
                var importer = (ModelImporter)AssetImporter.GetAtPath(dst);
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; importer.sourceAvatar = avatar;
                importer.globalScale = scale; importer.importAnimation = true;
                var take = importer.defaultClipAnimations.FirstOrDefault();
                importer.clipAnimations = new[] { new ModelImporterClipAnimation {
                    name = name, takeName = take != null ? take.takeName : name, firstFrame = 0, lastFrame = last,
                    loopTime = loop, loopPose = false, mirror = false,
                    // The film moves Hùng itself (PosePlayer, no root motion): the flinch keeps its dip and sway in the pose,
                    // the run is in place.
                    lockRootRotation = true, keepOriginalOrientation = true,
                    lockRootHeightY = true, keepOriginalPositionY = true,
                    lockRootPositionXZ = true, keepOriginalPositionXZ = true, heightFromFeet = false,
                } };
                importer.userData = Label;
                importer.SaveAndReimport();
                var clip = AssetDatabase.LoadAllAssetsAtPath(dst).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);
                log.AppendLine($"{name}: {(same ? "da giong" : "chep moi")} -> {(clip != null ? $"{clip.length:F2}s humanMotion={clip.humanMotion}" : "KHONG THAY CLIP")}");
            }
            TutorialCaptureSetup.BuildAssets();
            File.WriteAllText(Path.Combine(Staging, "bao_cao_cai.txt"), log.ToString());
            Debug.Log("[Tutorial Hùng hit] " + log);
        }
    }
}
