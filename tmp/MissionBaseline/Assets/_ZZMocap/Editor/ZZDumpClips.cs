using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using ShadowVale.Map01;
using UnityEditor;
using UnityEngine;

namespace ShadowVale.Editor
{
    // TAM (Claude 30/11): read-only dump of NamMotionV3 takes (Armature-local pose of every bone, 60 fps, the JSON form of the Blender
    // scripts) for rework in Blender. Writes nothing in the project but Logs.
    public static class ZZDumpClips
    {
        public static void Run()
        {
            var ids = new[] { "pistol_draw", "pistol_holster", "knife_holster" }; var ci = CultureInfo.InvariantCulture; string dir = @"D:\DO_AN_GAME\chuyen_dong\xuat_k54_rutcat_30-11\json_game"; Directory.CreateDirectory(dir);
            var d = AssetDatabase.LoadAssetAtPath<NamMotionData>("Assets/_Project/Map01/Resources/Characters/NamMotionV3.asset");
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab"));
            foreach (var mb in go.GetComponentsInChildren<Behaviour>(true)) if (!(mb is Animator)) mb.enabled = false;
            go.GetComponentInChildren<Animator>().enabled = false;
            var map = go.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First()); var arm = map["Armature"]; var log = new StringBuilder();
            foreach (var c in d.clips) log.AppendLine($"{c.id} {c.start}-{c.end} {c.label}");
            foreach (var id in ids)
            {
                var c = d.Find(id); var sb = new StringBuilder("{\"clip\":\"" + id + "\",\"fps\":60,\"frames\":[");
                for (int f = c.start; f <= c.end; f++)
                {
                    foreach (var tr in d.bones) if (map.TryGetValue(tr.name, out var t)) tr.At(f).Apply(t);
                    if (f > c.start) sb.Append(','); sb.Append('['); bool first = true;
                    foreach (var tr in d.bones)
                    {
                        if (!map.TryGetValue(tr.name, out var t)) continue; var m = arm.worldToLocalMatrix * t.localToWorldMatrix; Vector3 p = m.GetColumn(3); var q = m.rotation;
                        if (!first) sb.Append(','); first = false; sb.Append('"').Append(tr.name).Append("\",").Append(string.Join(",", new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w }.Select(v => v.ToString("0.######", ci))));
                    }
                    sb.Append(']');
                }
                sb.Append("]}"); File.WriteAllText(Path.Combine(dir, id + ".json"), sb.ToString());
                // is the gun where the grip puts it during the whole take?
                foreach (var p in d.props.Where(x => x.key == "Pistol")) { var r0 = p.root.poses[d.Find("pistol_aim").start - 1]; float dp = 0, dr = 0; for (int f = c.start; f <= c.end; f++) { var r = p.root.poses[f - 1]; dp = Mathf.Max(dp, (r.position - r0.position).magnitude); dr = Mathf.Max(dr, Quaternion.Angle(r.rotation, r0.rotation)); } log.AppendLine($"{id}: sung lech cho cam {dp:F3} / {dr:F1} do"); }
            }
            Object.DestroyImmediate(go); File.WriteAllText("Logs/ZZMocap/dump_rutcat.txt", log.ToString()); EditorApplication.Exit(0);
        }
    }
}
