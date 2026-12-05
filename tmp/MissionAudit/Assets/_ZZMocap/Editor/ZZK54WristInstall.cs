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
    // Claude 29/11 (director approved): the two-handed kneel and the kneeling shot, exported from Nam_K54_QuyNgam_29-11.blend,
    // appended to NamMotionV3 exactly as ZZK54OneHandInstall does (append-only, proof of the path, dry run, backup, then write).
    public static class ZZK54WristInstall
    {
        const string Json = @"D:\DO_AN_GAME\chuyen_dong\xuat_k54_mot_tay_29-11\unity_json_co_tay", MoveJson = @"D:\DO_AN_GAME\chuyen_dong\xuat_k54_mot_tay_29-11\unity_json", OldJson = @"D:\DO_AN_GAME\chuyen_dong\xuat_ty_le_29-11\blender_k54_json";
        const string V3 = "Assets/_Project/Map01/Resources/Characters/NamMotionV3.asset", Copy = "Assets/_ZZMocap/NamMotionWrist.asset";
        const string Backup = @"D:\DO_AN_GAME\chuyen_dong\xuat_k54_mot_tay_29-11\sao_luu_truoc_khi_cai_co_tay", Mark = "BLENDER 30-11 co tay ";
        static readonly string[] Ids = { "pistol_aim", "pistol_fire", "pistol_lower", "pistol_raise", "pistol_carry", "pistol_reload" };
        static Dictionary<string, List<Vector3[]>> LoadParts(string id)
        {
            var path = Path.Combine(Json, id + "_parts.json"); var res = new Dictionary<string, List<Vector3[]>>(); if (!File.Exists(path)) return res;
            var txt = File.ReadAllText(path); var ci = CultureInfo.InvariantCulture;
            foreach (Match m in Regex.Matches(txt, @"""(\w+)"":\s*\[(.*?)\]\]\]"))
            {
                var nums = Regex.Matches(m.Groups[2].Value, @"-?\d+(\.\d+)?([eE][-+]?\d+)?").Cast<Match>().Select(x => float.Parse(x.Value, NumberStyles.Float, ci)).ToArray(); var list = new List<Vector3[]>();
                for (int k = 0; k + 11 < nums.Length; k += 12) list.Add(Enumerable.Range(0, 4).Select(j => new Vector3(nums[k + 3 * j], nums[k + 3 * j + 1], nums[k + 3 * j + 2])).ToArray());
                res[m.Groups[1].Value] = list;
            }
            return res;
        }
        static Matrix4x4 Axes(Vector3[] w)
        {
            var x = (w[1] - w[0]).normalized; var y = Vector3.ProjectOnPlane(w[2] - w[0], x).normalized; var z = Vector3.Cross(x, y);
            var m = Matrix4x4.identity; m.SetColumn(0, x); m.SetColumn(1, y); m.SetColumn(2, z); m.SetColumn(3, new Vector4(w[0].x, w[0].y, w[0].z, 1)); return m;
        }
        static int Depth(Transform t) { int d = 0; while (t.parent) { d++; t = t.parent; } return d; }
        static List<Dictionary<string, (Vector3 p, Quaternion q)>> Load(string dir, string id)
        {
            var txt = File.ReadAllText(Path.Combine(dir, id + ".json")); var ci = CultureInfo.InvariantCulture;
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
        public static void DryRun() => Go(false);
        public static void Run() => Go(true);
        static void Go(bool real)
        {
            var log = new StringBuilder(); string file = "Logs/ZZMocap/k54_co_tay_" + (real ? "ghi" : "thu") + ".txt"; Directory.CreateDirectory("Logs/ZZMocap"); int code = 1;
            try { Work(real, log); code = 0; }
            catch (System.Exception e) { log.AppendLine("DUNG: " + e); }
            File.WriteAllText(file, log.ToString()); EditorApplication.Exit(code);
        }
        static void Check(bool ok, string why) { if (!ok) throw new System.InvalidOperationException(why); }
        static void Work(bool real, StringBuilder log)
        {
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab"));
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var mb in go.GetComponentsInChildren<Behaviour>(true)) if (!(mb is Animator)) mb.enabled = false;
            go.GetComponentInChildren<Animator>().enabled = false;
            var map = go.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            var armature = map["Armature"]; var rest = map.Values.ToDictionary(t => t, t => (t.localPosition, t.localRotation, t.localScale));
            void Rest() { foreach (var kv in rest) { kv.Key.localPosition = kv.Value.Item1; kv.Key.localRotation = kv.Value.Item2; kv.Key.localScale = kv.Value.Item3; } }
            Dictionary<string, Map01PistolAnimationData.Pose> Frame(NamMotionData dd, Dictionary<string, (Vector3 p, Quaternion q)> fr, List<Transform> order)
            {
                Rest();
                foreach (var t in order) { var v = fr[t.name]; t.SetPositionAndRotation(armature.localToWorldMatrix.MultiplyPoint3x4(v.p), armature.rotation * v.q); }
                return dd.bones.Where(tr => map.ContainsKey(tr.name)).ToDictionary(tr => tr.name, tr => Map01PistolAnimationData.Pose.Read(map[tr.name]));
            }
            var d = AssetDatabase.LoadAssetAtPath<NamMotionData>(V3); Check(d != null, "khong co NamMotionV3");
            log.AppendLine($"truoc: {d.frames} khung, {d.clips.Length} dong tac");
            Check(!d.clips.Any(c => c.label != null && c.label.StartsWith(Mark)), "da co ban mot tay trong NamMotionV3: khong cai lai");
            // ---- proof of the path: the previous K-54 takes re-read from their JSON = what the game already holds
            foreach (var (id, dir) in new[] { ("pistol_carry", OldJson), ("pistol_aim", OldJson), ("pistol_fire", OldJson), ("pistol_lower", OldJson), ("pistol_raise", OldJson), ("pistol_reload", OldJson), ("pistol_walk", MoveJson) })
            {
                var js = Load(dir, id); var c = d.Find(id); Check(c.Frames == js.Count, $"{id}: {c.Frames} khung trong game, {js.Count} trong JSON");
                var order = js[0].Keys.Where(map.ContainsKey).Select(n => map[n]).OrderBy(Depth).ToList(); float dp = 0, dr = 0;
                for (int i = 0; i < js.Count; i += 4)
                {
                    var f = Frame(d, js[i], order);
                    foreach (var tr in d.bones) if (f.TryGetValue(tr.name, out var v)) { var g = tr.poses[c.start + i - 1]; dp = Mathf.Max(dp, (g.position - v.position).magnitude); dr = Mathf.Max(dr, Quaternion.Angle(g.rotation, v.rotation)); }
                }
                log.AppendLine($"chung minh {id}: lech {dp:E2} / {dr:F4} do"); Check(dp < 1e-4f && dr < .05f, id + ": duong cai khong trung voi game");
            }
            if (real)
            {
                Directory.CreateDirectory(Backup); var full = Path.GetFullPath(V3); var bk = Path.Combine(Backup, "NamMotionV3.asset");
                Check(!File.Exists(bk), "da co sao luu o " + bk); File.Copy(full, bk); File.Copy(full + ".meta", bk + ".meta"); log.AppendLine("sao luu -> " + Backup);
            }
            else { AssetDatabase.DeleteAsset(Copy); AssetDatabase.CopyAsset(V3, Copy); d = AssetDatabase.LoadAssetAtPath<NamMotionData>(Copy); }
            int frames0 = d.frames; var keep = d.bones.ToDictionary(t => t.name, t => t.poses);
            var takes = new List<(string id, List<Dictionary<string, Map01PistolAnimationData.Pose>> frames, List<Dictionary<string, (Vector3 p, Quaternion q)>> json)>();
            var handW = new Dictionary<string, List<Matrix4x4>>();
            foreach (var id in Ids)
            {
                handW[id] = new List<Matrix4x4>();
                var js = Load(Json, id); var order = js[0].Keys.Where(map.ContainsKey).Select(n => map[n]).OrderBy(Depth).ToList();
                takes.Add((id, js.Select(fr => { var o = Frame(d, fr, order); handW[id].Add(map["RightHand"].localToWorldMatrix); return o; }).ToList(), js)); log.AppendLine($"{id}: {js.Count} khung, {order.Count} xuong tu Blender");
            }
            int start = d.frames + 1, add = takes.Sum(x => x.frames.Count); int refAim = d.Find("pistol_aim").start; var fire = d.Find("pistol_fire"); int fireS = fire.start, fireE = fire.end;
            foreach (var tr in d.bones)
            {
                var list = tr.poses.ToList(); foreach (var tk in takes) foreach (var f in tk.frames) list.Add(f.TryGetValue(tr.name, out var v) ? v : tr.poses[0]);
                tr.poses = list.ToArray();
            }
            var reload = LoadParts("pistol_reload"); var A = armature.localToWorldMatrix; Check(reload.Count == 2 && reload.Values.All(l => l.Count == 114), "thieu bo phan sung cua thay dan");
            foreach (var p in d.props)
            {
                int rf = p.key == "Pistol" ? refAim : p.key == "Knife" ? d.Find("knife_idle").start : 1;
                p.root.poses = p.root.poses.Concat(Enumerable.Repeat(p.root.poses[rf - 1], add)).ToArray();
                foreach (var part in p.parts)
                {
                    var src = part.track.poses; var ext = new List<Map01PistolAnimationData.Pose>(); var vis = new List<bool>(); bool hasVis = part.visible != null && part.visible.Length > 0;
                    foreach (var tk in takes)
                        for (int i = 0; i < tk.frames.Count; i++)
                        {
                            if (p.key == "Pistol" && tk.id == "pistol_reload" && reload.TryGetValue(part.track.name, out var pts))
                            {
                                var Pref = src[refAim - 1]; var Mref = Matrix4x4.TRS(Pref.position, Pref.rotation, Pref.scale);
                                var W0 = Axes(pts[0].Select(v => A.MultiplyPoint3x4(v)).ToArray()); var Wi = Axes(pts[i].Select(v => A.MultiplyPoint3x4(v)).ToArray());
                                var loc = handW[tk.id][i].inverse * (Wi * W0.inverse * handW[tk.id][0] * Mref);
                                ext.Add(new Map01PistolAnimationData.Pose { position = loc.GetColumn(3), rotation = loc.rotation, scale = Pref.scale }); if (hasVis) vis.Add(true);
                                if (i % 12 == 0 || i == 13 || i == 41 || i == 42 || i == 62) log.AppendLine($"   thay dan {part.track.name} khung {i}: lech cho trong sung {((Vector3)loc.GetColumn(3) - Pref.position).magnitude * 100:F1} cm");
                                continue;
                            }
                            // the slide and the parts move as in the approved shot; everywhere else the gun as gripped
                            int sf = p.key == "Pistol" && tk.id.Contains("fire") ? Mathf.RoundToInt(Mathf.Lerp(fireS, fireE, i / (float)(tk.frames.Count - 1))) : rf;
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
                c.start = at; c.end = at + tk.frames.Count - 1; c.label = Mark + tk.id; at += tk.frames.Count;
            }
            d.frames = at - 1;
            foreach (var tr in d.bones) { Check(tr.poses.Length == d.frames, tr.name + ": sai so khung"); var k = keep[tr.name]; for (int i = 0; i < frames0; i++) Check(tr.poses[i].position == k[i].position && tr.poses[i].rotation == k[i].rotation, tr.name + ": khung cu bi doi"); }
            foreach (var p in d.props) { Check(p.root.poses.Length == d.frames, p.key); foreach (var part in p.parts) Check(part.track.poses.Length == d.frames, p.key + " part"); }
            Check(NamMotionData.FitsSkeleton(go.GetComponentInChildren<Animator>().transform, d.bones), "khung xuong khong khop");
            EditorUtility.SetDirty(d); AssetDatabase.SaveAssets();
            log.AppendLine($"ghi {(real ? V3 : Copy)}: {d.clips.Length} dong tac, {d.frames} khung (them {add}); {frames0} khung cu giu nguyen");
            foreach (var tk in takes)
            {
                var c = d.Find(tk.id); float worst = 0, twist = 0;
                for (int i = 0; i < tk.json.Count; i += 3)
                {
                    Rest(); for (int b = 0; b < d.bones.Length; b++) if (map.TryGetValue(d.bones[b].name, out var t)) d.bones[b].At(c.start + i).Apply(t);
                    foreach (var n in new[] { "RightHand", "LeftHand", "RightFoot", "LeftFoot", "Head", "RightHandIndex3", "LeftToeBase" })
                        worst = Mathf.Max(worst, (armature.worldToLocalMatrix.MultiplyPoint3x4(map[n].position) - tk.json[i][n].p).magnitude * armature.lossyScale.x);
                    twist = Mathf.Max(twist, Quaternion.Angle(map["RightForeArmTwist2"].localRotation, rest[map["RightForeArmTwist2"]].Item2));
                }
                log.AppendLine($"  phat lai {tk.id} ({c.start}-{c.end}): lech toi da {worst * 100:F3} cm; xuong xoan cang tay phai toi {twist:F0} do");
            }
            Object.DestroyImmediate(go);
        }
    }
}
