using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ShadowVale.Map01;
using UnityEditor;
using UnityEngine;

namespace ShadowVale.Editor
{
    // TAM (Claude 29/11): the director-approved K-54 Blender takes (blender_scripts/k54_to_unity_json.py -> blender_k54_json)
    // written into a COPY of the mocap motion data (Assets/_ZZMocap/NamMotionBlender.asset) for the in-game video; the game's
    // NamMotionV3 is not touched. Each JSON frame = every bone's pose relative to the "Armature" node; poses are applied parent
    // first on a Player instance and read back as the tracks' local poses. Pistol prop: the game grip (pistol_aim's first
    // frame) held for every new frame; for pistol_fire the slide/parts follow the old fire take, time-normalised.
    // Check: each take is replayed from the written tracks and compared with the JSON (hand / foot / head error).
    public static class ZZBlenderK54Install
    {
        const string Json = @"D:\DO_AN_GAME\chuyen_dong\xuat_ty_le_29-11\blender_k54_json";
        const string Src = "Assets/_ZZMocap/NamMotionMocap.asset", Out = "Assets/_ZZMocap/NamMotionBlender.asset";
        static readonly string[] Ids = { "pistol_aim", "pistol_fire", "pistol_lower", "pistol_raise", "pistol_aim_walk", "pistol_walk", "pistol_run", "pistol_crouch", "pistol_kneel", "pistol_carry", "pistol_reload" };
        static int Depth(Transform t) { int d = 0; while (t.parent) { d++; t = t.parent; } return d; }
        static List<Dictionary<string, (Vector3 p, Quaternion q)>> Load(string id)
        {
            var txt = File.ReadAllText(Path.Combine(Json, id + ".json")); var ci = CultureInfo.InvariantCulture;
            var body = txt.Substring(txt.IndexOf("\"frames\"")); var res = new List<Dictionary<string, (Vector3, Quaternion)>>();
            foreach (Match m in Regex.Matches(body, @"\[(""[^\[\]]*)\]"))
            {
                var tok = m.Groups[1].Value.Split(',').Select(s => s.Trim().Trim('"')).ToArray(); var fr = new Dictionary<string, (Vector3, Quaternion)>();
                for (int k = 0; k + 7 < tok.Length; k += 8)
                {
                    float F(int i) => float.Parse(tok[k + i], ci);
                    fr[tok[k]] = (new Vector3(F(1), F(2), F(3)), new Quaternion(F(4), F(5), F(6), F(7)).normalized);
                }
                res.Add(fr);
            }
            return res;
        }
        // reload gun parts: 4 points per frame (origin + 5 cm along local x, y, z), Unity Armature-local
        static Dictionary<string, List<Vector3[]>> LoadParts(string id)
        {
            var path = Path.Combine(Json, id + "_parts.json"); var res = new Dictionary<string, List<Vector3[]>>();
            if (!File.Exists(path)) return res;
            var txt = File.ReadAllText(path); var ci = CultureInfo.InvariantCulture;
            foreach (Match m in Regex.Matches(txt, @"""(\w+)"":\s*\[(.*?)\]\]\]"))
            {
                var nums = Regex.Matches(m.Groups[2].Value, @"-?\d+(\.\d+)?([eE][-+]?\d+)?").Cast<Match>().Select(x => float.Parse(x.Value, NumberStyles.Float, ci)).ToArray();
                var list = new List<Vector3[]>();
                for (int k = 0; k + 11 < nums.Length; k += 12) list.Add(Enumerable.Range(0, 4).Select(j => new Vector3(nums[k + 3 * j], nums[k + 3 * j + 1], nums[k + 3 * j + 2])).ToArray());
                res[m.Groups[1].Value] = list;
            }
            return res;
        }
        static Matrix4x4 Frame(Vector3[] w)
        {
            var x = (w[1] - w[0]).normalized; var y = Vector3.ProjectOnPlane(w[2] - w[0], x).normalized; var z = Vector3.Cross(x, y);
            var m = Matrix4x4.identity; m.SetColumn(0, x); m.SetColumn(1, y); m.SetColumn(2, z); m.SetColumn(3, new Vector4(w[0].x, w[0].y, w[0].z, 1)); return m;
        }
        const string V3 = "Assets/_Project/Map01/Resources/Characters/NamMotionV3.asset";
        const string Backup = @"D:\DO_AN_GAME\chuyen_dong\xuat_ty_le_29-11\sao_luu_NamMotionV3_truoc_blender_k54";
        public static void Run() => Go(false);
        // director 29/11 "Ghi vao game that": the same takes written into the game's NamMotionV3 itself (backed up first), plus
        // the mocap kneeling shot (pistol_kneel_fire, seen in the approved video; kneeling needs it). The game's own approved
        // draw / holster (T049) stay.
        public static void RunReal() => Go(true);
        static void Go(bool real)
        {
            var log = new StringBuilder();
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab"));
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var mb in go.GetComponentsInChildren<Behaviour>(true)) if (!(mb is Animator)) mb.enabled = false;
            go.GetComponentInChildren<Animator>().enabled = false;
            var map = go.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            var armature = map["Armature"]; var rest = map.Values.ToDictionary(t => t, t => (t.localPosition, t.localRotation, t.localScale));
            void Rest() { foreach (var kv in rest) { kv.Key.localPosition = kv.Value.Item1; kv.Key.localRotation = kv.Value.Item2; kv.Key.localScale = kv.Value.Item3; } }
            NamMotionData d;
            if (real)
            {
                Directory.CreateDirectory(Backup); var full = Path.GetFullPath(V3);
                File.Copy(full, Path.Combine(Backup, "NamMotionV3.asset"), true); File.Copy(full + ".meta", Path.Combine(Backup, "NamMotionV3.asset.meta"), true);
                d = AssetDatabase.LoadAssetAtPath<NamMotionData>(V3); log.AppendLine($"sao luu {V3} -> {Backup}; truoc: {d.frames} khung, {d.clips.Length} dong tac");
            }
            else { AssetDatabase.DeleteAsset(Out); AssetDatabase.CopyAsset(Src, Out); d = AssetDatabase.LoadAssetAtPath<NamMotionData>(Out); }
            var takes = new List<(string id, List<Dictionary<string, Map01PistolAnimationData.Pose>> frames, List<Dictionary<string, (Vector3, Quaternion)>> json)>();
            var handW = new Dictionary<string, List<Matrix4x4>>();
            foreach (var id in Ids)
            {
                var js = Load(id); var order = js[0].Keys.Where(map.ContainsKey).Select(n => map[n]).OrderBy(Depth).ToList(); var outF = new List<Dictionary<string, Map01PistolAnimationData.Pose>>();
                foreach (var fr in js)
                {
                    Rest();
                    foreach (var t in order) { var v = fr[t.name]; t.SetPositionAndRotation(armature.localToWorldMatrix.MultiplyPoint3x4(v.p), armature.rotation * v.q); }
                    outF.Add(d.bones.Where(tr => map.ContainsKey(tr.name)).ToDictionary(tr => tr.name, tr => Map01PistolAnimationData.Pose.Read(map[tr.name])));
                    if (!handW.ContainsKey(id)) handW[id] = new List<Matrix4x4>(); handW[id].Add(map["RightHand"].localToWorldMatrix);
                }
                takes.Add((id, outF, js)); log.AppendLine($"{id}: {js.Count} khung, {order.Count} xuong tu Blender");
            }
            if (real)
            {   // the mocap kneeling shot, copied frame by frame from the mocap set
                var mc = AssetDatabase.LoadAssetAtPath<NamMotionData>(Src); var kf = mc.Find("pistol_kneel_fire"); var outF = new List<Dictionary<string, Map01PistolAnimationData.Pose>>();
                for (int f = kf.start; f <= kf.end; f++) outF.Add(mc.bones.ToDictionary(tr => tr.name, tr => tr.poses[f - 1]));
                takes.Add(("pistol_kneel_fire", outF, null)); log.AppendLine($"pistol_kneel_fire: {outF.Count} khung tu bo mocap");
            }
            int start = d.frames + 1, add = takes.Sum(x => x.frames.Count);
            foreach (var tr in d.bones)
            {
                var list = tr.poses.ToList();
                foreach (var tk in takes) foreach (var f in tk.frames) list.Add(f.TryGetValue(tr.name, out var v) ? v : tr.poses[0]);
                tr.poses = list.ToArray();
            }
            int refAim = d.Find("pistol_aim").start; var oldFire = d.Find("pistol_fire");
            var reloadParts = LoadParts("pistol_reload"); var A = armature.localToWorldMatrix;
            log.AppendLine("bo phan sung thay dan tu Blender: " + string.Join(", ", reloadParts.Select(kv => kv.Key + " " + kv.Value.Count + " khung")));
            foreach (var p in d.props)
            {
                int rf = p.key == "Pistol" ? refAim : p.key == "Knife" ? d.Find("knife_idle").start : 1;
                p.root.poses = p.root.poses.Concat(Enumerable.Repeat(p.root.poses[rf - 1], add)).ToArray();
                foreach (var part in p.parts)
                {
                    var src = part.track.poses; var ext = new List<Map01PistolAnimationData.Pose>(); var vis = new List<bool>();
                    bool hasVis = part.visible != null && part.visible.Length > 0;
                    foreach (var tk in takes)
                        for (int i = 0; i < tk.frames.Count; i++)
                        {
                            if (p.key == "Pistol" && tk.id == "pistol_reload" && reloadParts.TryGetValue(part.track.name, out var pts))
                            {   // the Blender part's rigid motion (from its 4 points) applied to the game part's grip pose
                                var Pref = src[refAim - 1]; var Mref = Matrix4x4.TRS(Pref.position, Pref.rotation, Pref.scale);
                                var W0 = Frame(pts[0].Select(v => A.MultiplyPoint3x4(v)).ToArray()); var Wi = Frame(pts[i].Select(v => A.MultiplyPoint3x4(v)).ToArray());
                                var world = Wi * W0.inverse * handW[tk.id][0] * Mref; var loc = handW[tk.id][i].inverse * world;
                                ext.Add(new Map01PistolAnimationData.Pose { position = loc.GetColumn(3), rotation = loc.rotation, scale = Pref.scale });
                                if (hasVis) vis.Add(true);
                                if (i % 10 == 0 || i == 41 || i == 42 || i == 62) log.AppendLine($"   {part.track.name} khung {i}: lech cho cu {(loc.GetColumn(3) - (Vector4)Pref.position).magnitude:F3}");
                                continue;
                            }
                            int sf = p.key == "Pistol" && (tk.id == "pistol_fire" || tk.id == "pistol_kneel_fire") ? Mathf.RoundToInt(Mathf.Lerp(oldFire.start, oldFire.end, i / (float)(tk.frames.Count - 1))) : rf;
                            ext.Add(src[Mathf.Min(sf - 1, src.Length - 1)]); if (hasVis) vis.Add(part.visible[Mathf.Min(sf - 1, part.visible.Length - 1)]);
                        }
                    part.track.poses = src.Concat(ext).ToArray(); if (hasVis) part.visible = part.visible.Concat(vis).ToArray();
                }
            }
            int at = start;
            foreach (var tk in takes)
            {
                var c = d.Find(tk.id);
                if (c == null) { c = new NamMotionData.Clip { id = tk.id, prop = "Pistol" }; d.clips = d.clips.Concat(new[] { c }).ToArray(); log.AppendLine("them dong tac moi " + tk.id); }
                c.start = at; c.end = at + tk.frames.Count - 1; c.label = "BLENDER 29-11 " + tk.id; at += tk.frames.Count;
            }
            d.frames = at - 1; EditorUtility.SetDirty(d); AssetDatabase.SaveAssets();
            log.AppendLine($"ghi {(real ? V3 : Out)}: {d.clips.Length} dong tac, {d.frames} khung (them {add}); khop khung xuong: {NamMotionData.FitsSkeleton(go.GetComponentInChildren<Animator>().transform, d.bones)}");
            // replay check
            foreach (var tk in takes.Where(x => x.json != null))
            {
                var c = d.Find(tk.id); float worst = 0; string where = "";
                for (int i = 0; i < tk.json.Count; i += 5)
                {
                    Rest(); for (int b = 0; b < d.bones.Length; b++) if (map.TryGetValue(d.bones[b].name, out var t)) d.bones[b].At(c.start + i).Apply(t);
                    foreach (var n in new[] { "RightHand", "LeftHand", "RightFoot", "LeftFoot", "Head" })
                    {
                        var got = armature.worldToLocalMatrix.MultiplyPoint3x4(map[n].position); float e = (got - tk.json[i][n].Item1).magnitude * armature.lossyScale.x;
                        if (e > worst) { worst = e; where = $"{n} khung {i}"; }
                    }
                }
                log.AppendLine($"  phat lai {tk.id} ({c.start}-{c.end}): lech toi da {worst * 100:F2} cm ({where})");
            }
            Object.DestroyImmediate(go);
            Directory.CreateDirectory("Logs/ZZMocap"); File.WriteAllText(real ? "Logs/ZZMocap/blender_install_V3.txt" : "Logs/ZZMocap/blender_install.txt", log.ToString());
            EditorApplication.Exit(0);
        }
    }
}
