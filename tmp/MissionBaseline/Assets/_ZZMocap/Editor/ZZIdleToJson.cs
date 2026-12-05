using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace ShadowVale.Editor
{
    // TAM (Claude 29/11): the Mixamo "Breathing Idle" (Humanoid) sampled on Nam's new-proportion rig and written in the JSON
    // form blender_scripts/clip_from_unity_khop.py reads, as the body of the one-handed K-54 standing idle. Delete after use.
    public static class ZZIdleToJson
    {
        const string Rest = @"D:\DO_AN_GAME\chuyen_dong\xuat_ty_le_29-11\clip_humanoid\rest_unity.json";
        const string Out = @"D:\DO_AN_GAME\chuyen_dong\xuat_ty_le_29-11\mocap_k54\json";
        const string Clip = "Assets/_Project/Art/Characters/Animations/Clips/Breathing Idle.fbx";
        static string MuscleAttr(string m)
        {
            var x = Regex.Match(m, @"^(Left|Right) (Thumb|Index|Middle|Ring|Little) (.+)$");
            return x.Success ? $"{x.Groups[1].Value}Hand.{x.Groups[2].Value}.{x.Groups[3].Value}" : m;
        }
        public static void Run()
        {
            var names = Regex.Matches(File.ReadAllText(Rest), "\"([A-Za-z0-9_:.]+)\":\\[").Cast<Match>().Select(m => m.Groups[1].Value).Where(n => n != "rest").ToArray();
            var clip = AssetDatabase.LoadAllAssetsAtPath(Clip).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
            var all = AnimationUtility.GetCurveBindings(clip).Where(b => b.type == typeof(Animator)).ToDictionary(b => b.propertyName, b => b);
            AnimationCurve G(string n) => all.TryGetValue(n, out var b) ? AnimationUtility.GetEditorCurve(clip, b) : null;
            var mus = HumanTrait.MuscleName.Select(MuscleAttr).Select(G).ToArray();
            var t = "xyz".Select(c => G("RootT." + c)).ToArray(); var q = "xyzw".Select(c => G("RootQ." + c)).ToArray();
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Characters/Player/Player.fbx"));
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var an = go.GetComponentInChildren<Animator>(); var h = new HumanPoseHandler(an.avatar, an.transform);
            var map = go.GetComponentsInChildren<Transform>(true).GroupBy(x => x.name).ToDictionary(g => g.Key, g => g.First());
            var armature = map["Armature"]; var ci = CultureInfo.InvariantCulture;
            int n = Mathf.RoundToInt(clip.length * 60f) + 1;
            var sb = new StringBuilder("{\"clip\":\"k54_idle_body.fbx\",\"take\":\"Scene\",\"fps\":60,\"first\":1,\"frames\":[");
            for (int f = 0; f < n; f++)
            {
                float tm = f / 60f;
                var p = new HumanPose { muscles = mus.Select(c => c != null ? c.Evaluate(tm) : 0f).ToArray(),
                    bodyPosition = new Vector3(t[0].Evaluate(tm), t[1].Evaluate(tm), t[2].Evaluate(tm)),
                    bodyRotation = new Quaternion(q[0].Evaluate(tm), q[1].Evaluate(tm), q[2].Evaluate(tm), q[3].Evaluate(tm)).normalized };
                h.SetHumanPose(ref p);
                if (f > 0) sb.Append(',');
                sb.Append('['); bool first = true;
                foreach (var nm in names)
                {
                    if (!map.TryGetValue(nm, out var tr)) continue;
                    var m = armature.worldToLocalMatrix * tr.localToWorldMatrix; Vector3 pp = m.GetColumn(3); var r = m.rotation;
                    if (!first) sb.Append(','); first = false;
                    sb.Append('"').Append(nm).Append("\",").Append(string.Join(",", new[] { pp.x, pp.y, pp.z, r.x, r.y, r.z, r.w }.Select(v => v.ToString("0.######", ci))));
                }
                sb.Append(']');
            }
            sb.Append("]}");
            Directory.CreateDirectory(Out);
            File.WriteAllText(Path.Combine(Out, "k54_idle_body.fbx.json"), sb.ToString());
            File.WriteAllText(Path.Combine(Out, "..", "idle_export.txt"), $"{clip.name}: {n} frames, {clip.length:0.00} s, loop {clip.isLooping}");
            h.Dispose(); Object.DestroyImmediate(go);
            EditorApplication.Exit(0);
        }
    }
}
