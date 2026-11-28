using System.IO;
using System.Linq;
using System.Text;
using ShadowVale.Map01;
using UnityEditor;
using UnityEngine;

namespace ShadowVale.Editor
{
    // TAM (Claude 29/11): list the K-54 prop parts and what the current reload does with them. Delete after use.
    public static class ZZPistolPartsDump
    {
        public static void Run()
        {
            var d = AssetDatabase.LoadAssetAtPath<NamMotionData>("Assets/_ZZMocap/NamMotionBlender.asset");
            var p = d.FindProp("Pistol"); var sb = new StringBuilder();
            sb.AppendLine($"prefab {(p.prefab ? p.prefab.name : "null")}; root poses {p.root.poses.Length}");
            if (p.prefab) foreach (var t in p.prefab.GetComponentsInChildren<Transform>(true)) sb.AppendLine($"  prefab child {t.name} parent {(t.parent ? t.parent.name : "-")} local {t.localPosition.ToString("F4")} {t.localEulerAngles.ToString("F1")} scale {t.localScale.ToString("F3")}");
            var rl = d.Find("pistol_reload"); var aim = d.Find("pistol_aim");
            sb.AppendLine($"reload {rl.start}-{rl.end} label {rl.label}; aim {aim.start}");
            foreach (var part in p.parts)
            {
                sb.AppendLine($"part {part.track.name}: visible {(part.visible == null ? "null" : part.visible.Length.ToString())}");
                for (int f = rl.start; f <= rl.end; f += Mathf.Max(1, (rl.end - rl.start) / 12))
                {
                    var q = part.track.At(f); sb.AppendLine($"   f{f - rl.start}: pos {q.position.ToString("F3")} vis {part.Visible(f)}");
                }
                var a = part.track.At(aim.start); sb.AppendLine($"   aim: pos {a.position.ToString("F4")} rot {a.rotation.eulerAngles.ToString("F1")} scale {a.scale.ToString("F3")}");
            }
            var r0 = p.root.At(aim.start); sb.AppendLine($"root at aim: pos {r0.position.ToString("F4")} rot {r0.rotation.eulerAngles.ToString("F1")} scale {r0.scale.ToString("F3")}");
            Directory.CreateDirectory("Logs/ZZMocap"); File.WriteAllText("Logs/ZZMocap/pistol_parts.txt", sb.ToString());
            EditorApplication.Exit(0);
        }
    }
}
