using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ShadowVale.Editor
{
    /// <summary>
    /// Giám đốc 12/12/2026: "Duyệt, cài hết". Các dáng chạy / đi phát qua AC_Player (AK, tay không, dao) làm lại trong Blender
    /// vì trông điệu: Nam_Rifle_Run thay ruột tại chỗ (giữ guid); thêm Nam_Unarmed_Run, Nam_Unarmed_Walk, Nam_Knife_Run_New
    /// và trỏ lại đúng các nhánh của "Locomotion" và "Knife carry walk". Walk_Tuned.anim, Nam_Knife_Run.anim giữ nguyên vì
    /// AC_Hung và Map02Civilian còn dùng. Nguồn: chuyen_dong\Nam_Chay_K54_TayKhong_AK_12-12.blend (blender_scripts\chay_ba_dung.py).
    /// Chạy lại được:  Unity -batchmode -executeMethod ShadowVale.Editor.NamRunWalkInstall.Run -quit
    /// </summary>
    public static class NamRunWalkInstall
    {
        const string Staging = @"D:\DO_AN_GAME\chuyen_dong\xuat_dao_12-12\fbx\";
        const string Controller = "Assets/_Project/Art/Characters/Animations/Controllers/AC_Player.controller";
        const string Label = "BLENDER 12-12 chay_ba_dung (Nam_Chay_K54_TayKhong_AK_12-12.blend, Claude)";

        [MenuItem("ShadowVale/Characters/Install Nam Runs And Walk (Blender 12-12)")]
        public static void Run()
        {
            var rifleRun = Import("Nam_Rifle_Run", "Nam_Rifle_Run");
            var run = Import("Nam_Unarmed_Run", "Nam_Unarmed_Run");
            var walk = Import("Nam_Unarmed_Walk", "Nam_Unarmed_Walk");
            var knifeRun = Import("Nam_Knife_Run", "Nam_Knife_Run_New");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
            Point(controller, "Locomotion", "Walk_Tuned", walk, 2);
            Point(controller, "Locomotion", "Nam_Knife_Run", run, 1);
            Point(controller, "Knife carry walk", "Nam_Knife_Run", knifeRun, 1);
            if (!controller.animationClips.Contains(rifleRun)) throw new InvalidOperationException("AC_Player lost Nam_Rifle_Run");
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        // Swaps the motion only: thresholds and time scales stay, the new clips were built for them.
        static void Point(AnimatorController controller, string treeName, string old, AnimationClip clip, int expected)
        {
            var tree = AssetDatabase.LoadAllAssetsAtPath(Controller).OfType<BlendTree>().Single(t => t.name == treeName);
            var children = tree.children; int hits = 0;
            for (int i = 0; i < children.Length; i++)
                if (children[i].motion != null && (children[i].motion.name == old || children[i].motion == clip)) { children[i].motion = clip; hits++; }
            if (hits != expected) throw new InvalidOperationException($"{treeName}: {hits} x {old}, expected {expected}");
            tree.children = children; EditorUtility.SetDirty(tree);
        }

        static AnimationClip Import(string source, string name)
        {
            string from = Staging + source + ".fbx", path = StoryAnimationSetup.NamFolder + name + ".fbx";
            if (!File.Exists(from)) throw new FileNotFoundException("Approved clip missing", from);
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(from)))
            {
                File.Copy(from, path, true);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }
            var avatar = AssetDatabase.LoadAllAssetsAtPath(NamModelSetup.ModelPath).OfType<Avatar>().First();
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(StoryAnimationSetup.NamFingerMaskPath);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; importer.sourceAvatar = avatar;
            importer.importCameras = false; importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = true; importer.resampleCurves = true;
            importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            var take = importer.defaultClipAnimations[0];
            take.name = name; take.loopTime = true; take.loopPose = false;
            take.lockRootRotation = true; take.keepOriginalOrientation = true;
            take.lockRootHeightY = true; take.keepOriginalPositionY = false; take.heightFromFeet = true;
            take.lockRootPositionXZ = true; take.keepOriginalPositionXZ = true;
            take.maskType = ClipAnimationMaskType.CopyFromOther; take.maskSource = mask; take.ConfigureClipFromMask(mask);
            importer.clipAnimations = new[] { take }; importer.userData = Label;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(c => c.name == name && c.isHumanMotion);
        }
    }
}
