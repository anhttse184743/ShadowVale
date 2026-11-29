using System.IO;
using System.Linq;
using System.Text;
using ShadowVale.Map01;
using UnityEditor;
using UnityEngine;

namespace ShadowVale.Editor
{
    // TAM (Claude 28/11): foot slide and loop seam of the locomotion clips, game data (V3) against the mocap copy. The clip is
    // played in place and the body carried forward at the game's speed for that clip (walk 2.5, run 6, crouch 1.2 m/s, as
    // NamMotionRefresh times them). A foot counts as planted while its sole joint is within 2.5 cm of the clip's lowest; slide =
    // how far a planted foot moves over the ground. Delete after use.
    public static class ZZMocapMeasure
    {
        public static void Run()
        {
            var log = new StringBuilder();
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab"));
            foreach (var mb in go.GetComponentsInChildren<Behaviour>(true)) if (!(mb is Animator)) mb.enabled = false;
            go.GetComponentInChildren<Animator>().enabled = false;
            var map = go.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            log.AppendLine("clip | ban | truot chan lon nhat moi buoc (cm) | trung binh (cm) | so buoc | nhay o cho noi vong (cm, ban tay / ban chan)");
            foreach (var (id, v) in new[] { ("pistol_walk", 2.5f), ("pistol_run", 6f), ("pistol_crouch", 1.2f), ("pistol_aim_walk", 2.5f), ("knife_walk", 2.5f), ("knife_run", 6f), ("knife_crouch", 1.2f) })
                foreach (var (name, path) in new[] { ("game", "Assets/_Project/Map01/Resources/Characters/NamMotionV3.asset"), ("mocap", "Assets/_ZZMocap/NamMotionMocap.asset") })
                {
                    var d = AssetDatabase.LoadAssetAtPath<NamMotionData>(path); var c = d.Find(id);
                    int n = c.end - c.start; var foot = new[] { "LeftToeBase", "RightToeBase" };
                    var pos = new Vector3[2, n + 1]; Vector3 handA = default, handB = default, ftA = default, ftB = default;
                    for (int i = 0; i <= n; i++)
                    {
                        for (int b = 0; b < d.bones.Length; b++) if (map.TryGetValue(d.bones[b].name, out var t)) d.bones[b].At(c.start + i).Apply(t);
                        for (int s = 0; s < 2; s++) pos[s, i] = map[foot[s]].position + Vector3.forward * v * i / 60f;
                        if (i == 0) { handA = map["RightHand"].position; ftA = map["LeftFoot"].position; }
                        if (i == n) { handB = map["RightHand"].position; ftB = map["LeftFoot"].position; }
                    }
                    float worst = 0, sum = 0; int steps = 0;
                    for (int s = 0; s < 2; s++)
                    {
                        float low = Enumerable.Range(0, n + 1).Min(i => pos[s, i].y);
                        bool on = false; Vector3 start = default; float run = 0;
                        for (int i = 0; i <= n; i++)
                        {
                            bool planted = pos[s, i].y < low + .025f;
                            if (planted && !on) { on = true; start = pos[s, i]; run = 0; }
                            if (planted && on) { var dd = pos[s, i] - start; dd.y = 0; run = Mathf.Max(run, dd.magnitude); }
                            if ((!planted || i == n) && on) { on = false; worst = Mathf.Max(worst, run); sum += run; steps++; }
                        }
                    }
                    log.AppendLine($"{id} | {name} | {worst * 100:F1} | {(steps > 0 ? sum / steps * 100 : 0):F1} | {steps} | {(handB - handA).magnitude * 100:F1} / {(ftB - ftA).magnitude * 100:F1}");
                }
            Object.DestroyImmediate(go);
            Directory.CreateDirectory("Logs/ZZMocap"); File.WriteAllText("Logs/ZZMocap/measure.txt", log.ToString());
            EditorApplication.Exit(0);
        }
    }
}
