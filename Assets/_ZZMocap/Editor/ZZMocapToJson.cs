using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using ShadowVale.Map01;
using UnityEditor;
using UnityEngine;

namespace ShadowVale.Editor
{
    // TAM (Claude 29/11): the mocap K-54 locomotion takes (NamMotionMocap.asset, new arm proportions) written in the JSON form
    // blender_scripts/clip_from_unity_khop.py reads (each bone's pose relative to the "Armature" node, every frame), so they can
    // be brought into the Blender Isosceles work file as body motion. Bones = the keys of rest_unity.json. Delete after use.
    public static class ZZMocapToJson
    {
        const string Rest = @"D:\DO_AN_GAME\chuyen_dong\xuat_ty_le_29-11\clip_humanoid\rest_unity.json";
        const string Out = @"D:\DO_AN_GAME\chuyen_dong\xuat_ty_le_29-11\mocap_k54\json";
        static readonly string[] Ids = { "pistol_aim_walk", "pistol_walk", "pistol_run", "pistol_crouch", "pistol_kneel", "pistol_carry" };
        public static void Run()
        {
            var names = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(Rest), "\"([A-Za-z0-9_:.]+)\":\\[").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).Where(n => n != "rest").ToArray();
            var d = AssetDatabase.LoadAssetAtPath<NamMotionData>("Assets/_ZZMocap/NamMotionMocap.asset");
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab"));
            foreach (var mb in go.GetComponentsInChildren<Behaviour>(true)) if (!(mb is Animator)) mb.enabled = false;
            go.GetComponentInChildren<Animator>().enabled = false;
            var map = go.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            var armature = map["Armature"]; var ci = CultureInfo.InvariantCulture; var log = new StringBuilder();
            Directory.CreateDirectory(Out);
            foreach (var id in Ids)
            {
                var c = d.Find(id); var sb = new StringBuilder();
                sb.Append("{\"clip\":\"").Append(id).Append(".fbx\",\"take\":\"Scene\",\"fps\":60,\"first\":1,\"frames\":[");
                for (int f = c.start; f <= c.end; f++)
                {
                    foreach (var tr in d.bones) if (map.TryGetValue(tr.name, out var t)) tr.At(f).Apply(t);
                    if (f > c.start) sb.Append(',');
                    sb.Append('[');
                    bool first = true;
                    foreach (var n in names)
                    {
                        if (!map.TryGetValue(n, out var t)) continue;
                        var m = armature.worldToLocalMatrix * t.localToWorldMatrix; Vector3 p = m.GetColumn(3); var q = m.rotation;
                        if (!first) sb.Append(','); first = false;
                        sb.Append('"').Append(n).Append("\",").Append(string.Join(",", new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w }.Select(v => v.ToString("0.######", ci))));
                    }
                    sb.Append(']');
                }
                sb.Append("]}");
                File.WriteAllText(Path.Combine(Out, id + ".fbx.json"), sb.ToString());
                log.AppendLine($"{id}: {c.end - c.start + 1} frames");
            }
            Object.DestroyImmediate(go);
            File.WriteAllText(Path.Combine(Out, "..", "export.txt"), log.ToString());
            EditorApplication.Exit(0);
        }
    }
}
