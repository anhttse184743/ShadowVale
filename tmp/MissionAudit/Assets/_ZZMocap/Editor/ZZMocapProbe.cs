using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ShadowVale.Editor
{
    // TAM (Claude 28/11): import the picked Mixamo clips as Humanoid and measure their speed on Nam. Delete after use.
    public static class ZZMocapProbe
    {
        const string Src = "Assets/_ZZMocap/src";
        public static void Run()
        {
            var log = new StringBuilder();
            foreach (var p in Directory.GetFiles(Src, "*.fbx").Select(f => f.Replace('\\', '/')))
            {
                var mi = (ModelImporter)AssetImporter.GetAtPath(p);
                if (mi.animationType != ModelImporterAnimationType.Human)
                {
                    mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    mi.importAnimation = true; mi.SaveAndReimport();
                    var c = mi.defaultClipAnimations; foreach (var k in c) { k.loopTime = true; k.keepOriginalPositionY = true; k.keepOriginalOrientation = true; k.keepOriginalPositionXZ = true; }
                    mi.clipAnimations = c; mi.SaveAndReimport();
                }
            }
            var nam = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab"));
            float hs = nam.GetComponentInChildren<Animator>().humanScale; Object.DestroyImmediate(nam);
            log.AppendLine($"Nam humanScale {hs:F4}");
            foreach (var p in Directory.GetFiles(Src, "*.fbx").Select(f => f.Replace('\\', '/')))
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
                var b = AnimationUtility.GetCurveBindings(clip).Where(x => x.type == typeof(Animator)).ToDictionary(x => x.propertyName);
                AnimationCurve C(string n) => b.TryGetValue(n, out var x) ? AnimationUtility.GetEditorCurve(clip, x) : null;
                var rx = C("RootT.x"); var rz = C("RootT.z"); var ry = C("RootT.y");
                var lz = C("LeftFootT.z"); var lyy = C("LeftFootT.y");
                float L = clip.length;
                Vector2 d = new Vector2(rx.Evaluate(L) - rx.Evaluate(0), rz.Evaluate(L) - rz.Evaluate(0));
                // steps: local minima of left foot height
                int contacts = 0; float prev = 0, prev2 = 0; int n = Mathf.RoundToInt(L * 60);
                for (int i = 0; i <= n; i++) { float y = lyy != null ? lyy.Evaluate(i / 60f) : 0; if (i >= 2 && prev < prev2 && prev <= y) contacts++; prev2 = prev; prev = y; }
                log.AppendLine($"{Path.GetFileName(p)}: {L:F3}s {clip.frameRate}fps, root travel {d.magnitude * hs:F3} m ({d.x * hs:F2},{d.y * hs:F2}) -> {d.magnitude * hs / L:F2} m/s, hips y {ry.Evaluate(0) * hs:F3}..{ry.keys.Max(k => k.value) * hs:F3}, left foot lows {contacts}");
            }
            Directory.CreateDirectory("Logs/ZZMocap"); File.WriteAllText("Logs/ZZMocap/probe.txt", log.ToString());
            EditorApplication.Exit(0);
        }
    }
}
