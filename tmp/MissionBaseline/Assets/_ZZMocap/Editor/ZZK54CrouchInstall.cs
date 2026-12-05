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
    // Claude 30/11 (director approved): crouched draw / holster of the K-54 and the knife (Nam_K54_KhomRutCat_30-11.blend), appended to
    // NamMotionV3 as ZZK54HolsterInstall does (append-only, proof of the path, dry run, backup, then write).
    public static class ZZK54CrouchInstall
    {
        const string Json = @"D:/DO_AN_GAME/chuyen_dong/xuat_k54_khom_30-11/unity_json", PrevJson = @"D:/DO_AN_GAME/chuyen_dong/xuat_k54_rutcat_30-11/unity_json", CrouchJson = @"D:/DO_AN_GAME/chuyen_dong/xuat_k54_mot_tay_29-11/unity_json", KnifeJson = @"D:/DO_AN_GAME/chuyen_dong/xuat_dao_29-11/unity_json";
        const string V3 = "Assets/_Project/Map01/Resources/Characters/NamMotionV3.asset", Copy = "Assets/_ZZMocap/NamMotionCrouch.asset";
        const string Backup = @"D:\DO_AN_GAME\chuyen_dong\xuat_k54_khom_30-11\sao_luu_truoc_khi_cai", Mark = "BLENDER 30-11 khom rut cat ";
        static readonly string[] Ids = { "pistol_draw_crouch", "pistol_holster_crouch", "knife_holster_crouch", "knife_draw_crouch" };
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
            var log = new StringBuilder(); string file = "Logs/ZZMocap/k54_khom_" + (real ? "ghi" : "thu") + ".txt"; Directory.CreateDirectory("Logs/ZZMocap"); int code = 1;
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
            Check(!d.clips.Any(c => c.label != null && c.label.StartsWith(Mark)), "da co ban khom rut cat trong NamMotionV3: khong cai lai");
            // ---- proof of the path: the previous K-54 takes re-read from their JSON = what the game already holds
            foreach (var (id, dir) in new[] { ("pistol_draw", PrevJson), ("pistol_holster", PrevJson), ("knife_holster_move", PrevJson), ("pistol_crouch", CrouchJson), ("knife_crouch", KnifeJson), ("knife_draw", KnifeJson) })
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
            foreach (var id in Ids)
            {
                var js = Load(Json, id); var order = js[0].Keys.Where(map.ContainsKey).Select(n => map[n]).OrderBy(Depth).ToList();
                takes.Add((id, js.Select(fr => Frame(d, fr, order)).ToList(), js)); log.AppendLine($"{id}: {js.Count} khung, {order.Count} xuong tu Blender");
            }
            int start = d.frames + 1, add = takes.Sum(x => x.frames.Count); int refAim = d.Find("pistol_aim").start; var fire = d.Find("pistol_fire"); foreach (var k in new[] { "knife_holster", "knife_draw" }) Check(d.Find(k).Frames == 60, k + " khong phai 60 khung"); int KnifeAt(string id, int i, int other) => id == "knife_holster_crouch" ? d.Find("knife_holster").start + i : id == "knife_draw_crouch" ? d.Find("knife_draw").start + i : other;
            foreach (var tr in d.bones)
            {
                var list = tr.poses.ToList(); foreach (var tk in takes) foreach (var f in tk.frames) list.Add(f.TryGetValue(tr.name, out var v) ? v : tr.poses[0]);
                tr.poses = list.ToArray();
            }
            foreach (var p in d.props)
            {
                int rf = p.key == "Pistol" ? refAim : p.key == "Knife" ? d.Find("knife_idle").start : 1;
                var rootSrc = p.root.poses; var rootExt = new List<Map01PistolAnimationData.Pose>(); foreach (var tk in takes) for (int i = 0; i < tk.frames.Count; i++) rootExt.Add(rootSrc[(p.key == "Knife" ? KnifeAt(tk.id, i, rf) : rf) - 1]); p.root.poses = rootSrc.Concat(rootExt).ToArray();
                foreach (var part in p.parts)
                {
                    var src = part.track.poses; var ext = new List<Map01PistolAnimationData.Pose>(); var vis = new List<bool>(); bool hasVis = part.visible != null && part.visible.Length > 0;
                    foreach (var tk in takes)
                        for (int i = 0; i < tk.frames.Count; i++)
                        {   // the slide and the parts move as in the approved shot; everywhere else the gun as gripped
                            int sf = p.key == "Knife" ? KnifeAt(tk.id, i, rf) : rf;
                            ext.Add(src[Mathf.Min(sf - 1, src.Length - 1)]); if (hasVis) vis.Add(part.visible[Mathf.Min(sf - 1, part.visible.Length - 1)]);
                        }
                    part.track.poses = src.Concat(ext).ToArray(); if (hasVis) part.visible = part.visible.Concat(vis).ToArray();
                }
            }
            int at = start;
            foreach (var tk in takes)
            {
                var c = d.Find(tk.id);
                if (c == null) { c = new NamMotionData.Clip { id = tk.id, prop = d.Find(tk.id.Replace("_crouch", "")).prop }; d.clips = d.clips.Concat(new[] { c }).ToArray(); log.AppendLine("them dong tac moi " + tk.id); }
                c.start = at; c.end = at + tk.frames.Count - 1; c.label = Mark + tk.id + (tk.id == "pistol_draw_crouch" ? "|event=" + (at + 15) : tk.id == "pistol_holster_crouch" ? "|event=" + (at + 36) : ""); at += tk.frames.Count;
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
