using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShadowVale.Editor
{
    /// <summary>
    /// 29/11 copy for the arm-proportion change (NamRigTyLeInstall): old rig = the Player.fbx it backed up, Work = xuat_ty_le_29-11.
    /// 28/11, after NamRigAnatomyInstall (director: "Chuyển lại các clip"): Nam's Humanoid clips keep their joint angles on the
    /// moved joints, so hands and feet land elsewhere (two-hand gap up to 12.7 cm, soles up to 10 cm). Each clip is played on
    /// Nam's original rig (Player.fbx at HEAD, with its own avatar, so the clip reads exactly as it did in the game), then put on
    /// the new rig the same way the bone-track data was: same local rotations, pelvis where the pelvis mesh was, both legs and arms
    /// solved (two-bone IK) to the old hands and feet (mesh-consistent targets), knees/elbows toward the old ones; an arm that cannot
    /// reach turns its clavicle up to 12° first.
    ///  - .anim clips: the muscle and root curves are rewritten in place (other curves, settings and events kept).
    ///  - FBX clips: the solved pose is written to JSON; blender_scripts\clip_from_unity_khop.py turns it into an FBX on the new
    ///    Player.fbx armature; InstallFbx copies those over the clip FBX files, keeping every .meta.
    /// Originals are backed up to Work\goc_anim and Work\goc_fbx before anything is written. Measure compares old rig + original
    /// clip with new rig + current clip (hands, feet, two-hand gap).
    /// </summary>
    public static class NamHumanoidClipRetargetTyLe
    {
        const string Work = @"D:\DO_AN_GAME\chuyen_dong\xuat_ty_le_29-11\clip_humanoid";
        const string OldFbxSrc = @"D:\DO_AN_GAME\chuyen_dong\xuat_ty_le_29-11\sao_luu_truoc_khi_cai\Player.fbx";
        const string NewFbx = "Assets/_Project/Art/Characters/Player/Player.fbx";
        const string PlayerAvatarGuid = "69052aafa8761084fb62c9c7eaf74a2c";
        const string Tmp = "Assets/_ZZTyLeOld";
        const string Controller = "Assets/_Project/Art/Characters/Animations/Controllers/AC_Player.controller";
        static readonly string[] DayOneNam = { "Medicine", "RestNam", "Hammer", "MealNam", "PlaceCrate", "Assist", "AssistWalk", "CarryWalk" };
        static readonly (string up, string mid, string end, string clav)[] Limbs = {
            ("LeftUpLeg", "LeftLeg", "LeftFoot", null), ("RightUpLeg", "RightLeg", "RightFoot", null),
            ("LeftArm", "LeftForeArm", "LeftHand", "LeftShoulder"), ("RightArm", "RightForeArm", "RightHand", "RightShoulder") };

        public static void DumpBatch() => EditorApplication.Exit(Go(false, false));
        public static void WriteAnimBatch() => EditorApplication.Exit(Go(true, false));
        public static void InstallFbxBatch() => EditorApplication.Exit(InstallFbx());
        public static void MeasureBatch() => EditorApplication.Exit(Go(false, true));

        // ---------- targets ----------
        static List<string> FbxClips() => AssetDatabase.FindAssets("t:Model").Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p != NewFbx && File.Exists(p + ".meta") && File.ReadAllText(p + ".meta").Contains("guid: " + PlayerAvatarGuid)
                && AssetImporter.GetAtPath(p) is ModelImporter mi && mi.animationType == ModelImporterAnimationType.Human && mi.importAnimation)
            .OrderBy(p => p).ToList();

        static List<string> AnimClips()
        {
            var used = new HashSet<string>(AssetDatabase.GetDependencies(Controller, true).Where(p => p.EndsWith(".anim")));
            return AssetDatabase.FindAssets("t:AnimationClip").Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".anim")).Distinct()
                .Where(p => !p.Contains("WeaponAnimationReview"))
                .Where(p => { var n = Path.GetFileNameWithoutExtension(p); return used.Contains(p) || n.StartsWith("Nam_") || n.Contains("Nam_") ||
                    (p.Contains("/Map02DayOne/") && DayOneNam.Contains(n)); })
                .Where(p => { var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(p); return c && c.humanMotion; })
                .OrderBy(p => p).ToList();
        }

        // ---------- rigs ----------
        sealed class R
        {
            public GameObject go; public Animator a; public HumanPoseHandler h; public Dictionary<string, Transform> b;
            public Transform arm; Dictionary<Transform, (Vector3, Quaternion)> rest;
            public R(GameObject model)
            {
                go = (GameObject)Object.Instantiate(model); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                a = go.GetComponent<Animator>() ?? go.GetComponentInChildren<Animator>();
                b = a.GetComponentsInChildren<Transform>(true).Where(t => t != a.transform).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                arm = b["Armature"]; rest = b.Values.ToDictionary(t => t, t => (t.localPosition, t.localRotation));
                h = new HumanPoseHandler(a.avatar, a.transform);
            }
            public void Reset() { foreach (var kv in rest) kv.Key.SetLocalPositionAndRotation(kv.Value.Item1, kv.Value.Item2); }
            public void Dispose() { h.Dispose(); Object.DestroyImmediate(go); }
        }

        static string MuscleAttr(string m)
        {
            var x = Regex.Match(m, @"^(Left|Right) (Thumb|Index|Middle|Ring|Little) (.+)$");
            return x.Success ? $"{x.Groups[1].Value}Hand.{x.Groups[2].Value}.{x.Groups[3].Value}" : m;
        }
        static readonly string[] Muscles = HumanTrait.MuscleName.Select(MuscleAttr).ToArray();

        sealed class Curves
        {
            public AnimationCurve[] m = new AnimationCurve[HumanTrait.MuscleCount]; public AnimationCurve[] t = new AnimationCurve[3], q = new AnimationCurve[4];
            public Curves(AnimationClip c)
            {
                var all = AnimationUtility.GetCurveBindings(c).Where(b => b.type == typeof(Animator)).ToDictionary(b => b.propertyName, b => b);
                AnimationCurve G(string n) => all.TryGetValue(n, out var b) ? AnimationUtility.GetEditorCurve(c, b) : null;
                for (int i = 0; i < m.Length; i++) m[i] = G(Muscles[i]);
                for (int i = 0; i < 3; i++) t[i] = G("RootT." + "xyz"[i]);
                for (int i = 0; i < 4; i++) q[i] = G("RootQ." + "xyzw"[i]);
            }
            public bool Ok => t.All(x => x != null) && q.All(x => x != null);
            public HumanPose At(float time)
            {
                var p = new HumanPose { muscles = new float[HumanTrait.MuscleCount] };
                p.bodyPosition = new Vector3(t[0].Evaluate(time), t[1].Evaluate(time), t[2].Evaluate(time));
                p.bodyRotation = new Quaternion(q[0].Evaluate(time), q[1].Evaluate(time), q[2].Evaluate(time), q[3].Evaluate(time)).normalized;
                for (int i = 0; i < m.Length; i++) p.muscles[i] = m[i] != null ? m[i].Evaluate(time) : 0;
                return p;
            }
        }

        // ---------- solve (same rule as NamRigAnatomyInstall.Solve) ----------
        static float Solve(R A, R B, string r, string m, string e, string clav, Dictionary<string, Vector3> Dl, out float reachOut, out bool clavTurned)
        {
            Transform ra = B.b[r], mb = B.b[m], eb = B.b[e], ma = A.b[m], ea = A.b[e];
            var target = ea.position + ea.rotation * Dl[e];
            var hint = ma.position + ma.rotation * Dl[m];
            clavTurned = false;
            float L() => (mb.position - ra.position).magnitude + (eb.position - mb.position).magnitude;
            if (clav != null && (target - ra.position).magnitude > .985f * L())
            {
                var c = B.b[clav]; var u = ra.position - c.position; var v = target - c.position;
                float need = (target - ra.position).magnitude - .975f * L();
                float ang = Mathf.Min(12f, need / Mathf.Max(u.magnitude, 1e-4f) * Mathf.Rad2Deg);
                var axis = Vector3.Cross(u, v);
                if (axis.sqrMagnitude > 1e-12f) { c.rotation = Quaternion.AngleAxis(ang, axis.normalized) * c.rotation; clavTurned = true; }
            }
            var a0 = ra.position; float l1 = (mb.position - a0).magnitude, l2 = (eb.position - mb.position).magnitude;
            var at = target - a0; float d = at.magnitude; var dir = d > 1e-6f ? at / d : Vector3.down;
            reachOut = d / (l1 + l2);
            float dc = Mathf.Clamp(d, Mathf.Abs(l1 - l2) + 1e-4f, l1 + l2 - 1e-4f);
            var pole = hint - a0; pole -= dir * Vector3.Dot(pole, dir);
            if (pole.sqrMagnitude < 1e-10f) { pole = mb.position - a0; pole -= dir * Vector3.Dot(pole, dir); }
            pole.Normalize();
            float x = (l1 * l1 - l2 * l2 + dc * dc) / (2 * dc), hh = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
            var knee = a0 + dir * x + pole * hh;
            ra.rotation = Quaternion.FromToRotation(mb.position - a0, knee - a0) * ra.rotation;
            mb.rotation = Quaternion.FromToRotation(eb.position - mb.position, a0 + dir * dc - mb.position) * mb.rotation;
            eb.rotation = ea.rotation;
            return (eb.position - target).magnitude;
        }

        // Old pose of the clip on A -> new pose on B.
        static void Pose(R A, R B, HumanPose p, Dictionary<string, Vector3> Dl, Stat s, int frame)
        {
            A.Reset(); B.Reset(); A.h.SetHumanPose(ref p);
            foreach (var kv in B.b) if (A.b.TryGetValue(kv.Key, out var ta) && kv.Key != "Armature") kv.Value.localRotation = ta.localRotation;
            var ha = A.b["Hips"]; B.b["Hips"].SetPositionAndRotation(ha.position + ha.rotation * Dl["Hips"], ha.rotation);
            foreach (var (u, m, e, c) in Limbs)
            {
                float miss = Solve(A, B, u, m, e, c, Dl, out float reach, out bool turned);
                if (turned) s.clav++;
                if (reach > 1) s.outOfReach++;
                if (miss > s.miss) { s.miss = miss; s.missAt = $"{e}@{frame}"; }
            }
        }
        sealed class Stat { public float hips, hipsRot, hand, foot, miss, recon, gapBefore, gapAfter, endBefore, endAfter; public string missAt = ""; public int clav, outOfReach, frames; }

        static Dictionary<string, Vector3> MakeDl(R A, R B)
        {
            A.Reset(); B.Reset();
            return B.b.Where(kv => A.b.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => Quaternion.Inverse(A.b[kv.Key].rotation) * (kv.Value.position - A.b[kv.Key].position));
        }

        static string OldAvatarCopy()
        {
            Directory.CreateDirectory(Tmp);
            File.Copy(OldFbxSrc, Tmp + "/Player_old.fbx", true);
            var meta = File.ReadAllText(OldFbxSrc + ".meta");
            var g = GUID.Generate().ToString();
            meta = Regex.Replace(meta, @"^guid: \w+", "guid: " + g, RegexOptions.Multiline);
            File.WriteAllText(Tmp + "/Player_old.fbx.meta", meta);
            return g;
        }

        // A copy of a clip FBX whose avatar is the old Player avatar: the clip reads (root height and all) as it did in the game.
        static AnimationClip OldFbxClip(string src, string oldGuid, int i)
        {
            string dst = $"{Tmp}/c{i:D3}_{Path.GetFileName(src)}";
            File.Copy(src, dst, true);
            var meta = File.ReadAllText(src + ".meta").Replace("guid: " + PlayerAvatarGuid, "guid: " + oldGuid);
            meta = Regex.Replace(meta, @"^guid: \w+", "guid: " + GUID.Generate(), RegexOptions.Multiline);
            File.WriteAllText(dst + ".meta", meta);
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAllAssetsAtPath(dst).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
        }

        static string F(float v) => v.ToString("0.######", CultureInfo.InvariantCulture);

        static int Go(bool writeAnims, bool measure)
        {
            var log = new StringBuilder(); int code = 0; R A = null, B = null, C = null;
            try
            {
                var oldGuid = OldAvatarCopy();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                A = new R(AssetDatabase.LoadAssetAtPath<GameObject>(Tmp + "/Player_old.fbx"));
                B = new R(AssetDatabase.LoadAssetAtPath<GameObject>(NewFbx));
                C = new R(AssetDatabase.LoadAssetAtPath<GameObject>(NewFbx));
                var Dl = MakeDl(A, B);
                log.AppendLine($"old avatar valid {A.a.avatar.isValid}, human scale old {A.a.humanScale:F4} new {B.a.humanScale:F4}");
                Directory.CreateDirectory(Path.Combine(Work, "json")); Directory.CreateDirectory(Path.Combine(Work, "goc_anim"));
                if (!measure)
                {
                    // rest of the new rig in Armature space, for the Blender side to line its bones up with Unity's
                    B.Reset(); var rj = new StringBuilder("{\"rest\":{");
                    rj.Append(string.Join(",", B.b.Where(kv => kv.Key != "Armature" && kv.Value.IsChildOf(B.arm)).Select(kv =>
                    { var p = B.arm.InverseTransformPoint(kv.Value.position); var q = Quaternion.Inverse(B.arm.rotation) * kv.Value.rotation;
                      return $"\"{kv.Key}\":[{F(p.x)},{F(p.y)},{F(p.z)},{F(q.x)},{F(q.y)},{F(q.z)},{F(q.w)}]"; })));
                    rj.Append("}}"); File.WriteAllText(Path.Combine(Work, "rest_unity.json"), rj.ToString());
                }
                var fbx = FbxClips(); var anims = AnimClips();
                var only = Environment.GetEnvironmentVariable("KHOP_ONLY");
                if (!string.IsNullOrEmpty(only)) { fbx = fbx.Where(p => p.Contains(only)).ToList(); anims = anims.Where(p => p.Contains(only)).ToList(); }
                log.AppendLine($"targets: {fbx.Count} FBX clips, {anims.Count} .anim clips");
                int idx = 0;
                foreach (var path in fbx.Concat(anims))
                {
                    bool isFbx = path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase); idx++;
                    AnimationClip oldClip, curClip;
                    if (isFbx)
                    {
                        string orig = Path.Combine(Work, "goc_fbx", path);
                        // the original clip and its original .meta (the avatar copy in it is how the old game read the clip)
                        string src = File.Exists(orig) && File.Exists(orig + ".meta") ? orig : path;
                        oldClip = OldFbxClip(src, oldGuid, idx);
                        curClip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
                    }
                    else
                    {
                        string orig = Path.Combine(Work, "goc_anim", path);
                        curClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                        if (measure && File.Exists(orig)) { string d = $"{Tmp}/a{idx:D3}_{Path.GetFileName(path)}"; File.Copy(orig, d, true); AssetDatabase.ImportAsset(d, ImportAssetOptions.ForceSynchronousImport); oldClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(d); }
                        else oldClip = curClip;
                    }
                    var co = new Curves(oldClip);
                    if (!co.Ok) { log.AppendLine($"SKIP {path}: no root curves"); continue; }
                    float fps = oldClip.frameRate > 0 ? oldClip.frameRate : 30; int n = Mathf.RoundToInt(oldClip.length * fps) + 1;
                    var s = new Stat { frames = n };
                    if (measure)
                    {
                        var cn = new Curves(curClip);
                        for (int f = 0; f < n; f++)
                        {
                            float t = Mathf.Min(f / fps, oldClip.length);
                            var po = co.At(t); A.Reset(); A.h.SetHumanPose(ref po);
                            var pn = cn.At(Mathf.Min(f / fps, curClip.length)); C.Reset(); C.h.SetHumanPose(ref pn);
                            var pb = co.At(t); B.Reset(); B.h.SetHumanPose(ref pb); // original clip as it plays on the new rig (before the fix)
                            foreach (var (u, m, e, c) in Limbs)
                            {
                                var want = A.b[e].position + A.b[e].rotation * Dl[e];
                                s.endAfter = Mathf.Max(s.endAfter, (C.b[e].position - want).magnitude);
                                float ee = (C.b[e].position - want).magnitude; if (e.EndsWith("Hand")) s.hand = Mathf.Max(s.hand, ee); else s.foot = Mathf.Max(s.foot, ee);
                                s.endBefore = Mathf.Max(s.endBefore, (B.b[e].position - want).magnitude);
                            }
                            s.hips = Mathf.Max(s.hips, (C.b["Hips"].position - (A.b["Hips"].position + A.b["Hips"].rotation * Dl["Hips"])).magnitude);
                            s.hipsRot = Mathf.Max(s.hipsRot, Quaternion.Angle(C.b["Hips"].rotation, A.b["Hips"].rotation));
                            float G(R r) => (r.b["LeftHand"].position - r.b["RightHand"].position).magnitude;
                            float g0 = (A.b["LeftHand"].position + A.b["LeftHand"].rotation * Dl["LeftHand"] - A.b["RightHand"].position - A.b["RightHand"].rotation * Dl["RightHand"]).magnitude;
                            s.gapAfter = Mathf.Max(s.gapAfter, Mathf.Abs(G(C) - g0)); s.gapBefore = Mathf.Max(s.gapBefore, Mathf.Abs(G(B) - g0));
                        }
                        log.AppendLine($"{path} | {n} f | hand/foot off target before {s.endBefore * 100:F1} -> now {s.endAfter * 100:F1} cm | two-hand gap change before {s.gapBefore * 100:F1} -> now {s.gapAfter * 100:F1} cm | now: hips {s.hips * 100:F1} cm {s.hipsRot:F1} deg, hands {s.hand * 100:F1}, feet {s.foot * 100:F1}");
                        continue;
                    }
                    var json = isFbx ? new StringBuilder() : null;
                    var outPoses = new List<HumanPose>();
                    for (int f = 0; f < n; f++)
                    {
                        float t = Mathf.Min(f / fps, oldClip.length);
                        Pose(A, B, co.At(t), Dl, s, f);
                        // what the new avatar reads back, and how close a replay of that comes to the solved pose
                        var np = new HumanPose { muscles = new float[HumanTrait.MuscleCount] }; B.h.GetHumanPose(ref np); outPoses.Add(np);
                        var cp = np; C.Reset(); C.h.SetHumanPose(ref cp);
                        foreach (var (u, m, e, c) in Limbs) s.recon = Mathf.Max(s.recon, (C.b[e].position - B.b[e].position).magnitude);
                        if (isFbx)
                        {
                            json.Append(f == 0 ? "[" : ",[");
                            json.Append(string.Join(",", B.b.Where(kv => kv.Key != "Armature" && kv.Value.IsChildOf(B.arm)).Select(kv =>
                            { var p = B.arm.InverseTransformPoint(kv.Value.position); var q = Quaternion.Inverse(B.arm.rotation) * kv.Value.rotation;
                              return $"\"{kv.Key}\",{F(p.x)},{F(p.y)},{F(p.z)},{F(q.x)},{F(q.y)},{F(q.z)},{F(q.w)}"; })));
                            json.Append("]");
                        }
                    }
                    log.AppendLine($"{(isFbx ? "FBX " : "ANIM")} {path} | {n} f @ {fps} | worst IK miss {s.miss * 100:F2} cm ({s.missAt}) | out of reach {s.outOfReach} | clavicle turned {s.clav} | avatar replay error {s.recon * 100:F2} cm");
                    if (isFbx)
                    {
                        var mi = (ModelImporter)AssetImporter.GetAtPath(path); var ca = mi.clipAnimations.Length > 0 ? mi.clipAnimations[0] : null;
                        string take = ca != null ? ca.takeName : "Scene"; float first = ca != null ? ca.firstFrame : 0;
                        var head = $"{{\"clip\":\"{path}\",\"take\":\"{take}\",\"fps\":{F(fps)},\"first\":{F(first)},\"frames\":[";
                        string jp = Path.Combine(Work, "json", path + ".json"); Directory.CreateDirectory(Path.GetDirectoryName(jp));
                        File.WriteAllText(jp, head + json + "]}");
                    }
                    else if (writeAnims)
                    {
                        string orig = Path.Combine(Work, "goc_anim", path); Directory.CreateDirectory(Path.GetDirectoryName(orig));
                        if (!File.Exists(orig)) File.Copy(path, orig);
                        var binds = new List<EditorCurveBinding>(); var curves = new List<AnimationCurve>();
                        void Add(string name, Func<HumanPose, float> v)
                        {
                            var k = new Keyframe[n]; for (int f = 0; f < n; f++) k[f] = new Keyframe(Mathf.Min(f / fps, oldClip.length), v(outPoses[f]));
                            var cv = new AnimationCurve(k); for (int i = 0; i < n; i++) AnimationUtility.SetKeyLeftTangentMode(cv, i, AnimationUtility.TangentMode.ClampedAuto);
                            for (int i = 0; i < n; i++) AnimationUtility.SetKeyRightTangentMode(cv, i, AnimationUtility.TangentMode.ClampedAuto);
                            binds.Add(EditorCurveBinding.FloatCurve("", typeof(Animator), name)); curves.Add(cv);
                        }
                        for (int i = 0; i < 3; i++) { int j = i; Add("RootT." + "xyz"[i], p => p.bodyPosition[j]); }
                        for (int i = 0; i < 4; i++) { int j = i; Add("RootQ." + "xyzw"[i], p => p.bodyRotation[j]); }
                        for (int i = 0; i < HumanTrait.MuscleCount; i++) { int j = i; if (co.m[i] != null) Add(Muscles[i], p => p.muscles[j]); }
                        AnimationUtility.SetEditorCurves(curClip, binds.ToArray(), curves.ToArray());
                        EditorUtility.SetDirty(curClip);
                    }
                }
                AssetDatabase.SaveAssets();
            }
            catch (Exception e) { log.AppendLine("FAILED " + e); code = 1; }
            finally
            {
                A?.Dispose(); B?.Dispose(); C?.Dispose();
                AssetDatabase.DeleteAsset(Tmp);
                string lp = Path.Combine(Work, measure ? "measure.txt" : writeAnims ? "write_anim.txt" : "dump.txt");
                Directory.CreateDirectory(Work); File.WriteAllText(lp, log.ToString());
            }
            return code;
        }

        // FBX files made by clip_from_unity_khop.py replace the clip FBX files; every .meta stays.
        static int InstallFbx()
        {
            var log = new StringBuilder(); int code = 0;
            try
            {
                foreach (var path in FbxClips())
                {
                    string made = Path.Combine(Work, "fbx", path); if (!File.Exists(made)) { log.AppendLine("missing " + made); code = 1; continue; }
                    string orig = Path.Combine(Work, "goc_fbx", path); Directory.CreateDirectory(Path.GetDirectoryName(orig));
                    if (!File.Exists(orig)) File.Copy(path, orig);
                    if (!File.Exists(orig + ".meta")) File.Copy(path + ".meta", orig + ".meta");
                    File.Copy(made, path, true); log.AppendLine("installed " + path);
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                // The clip .meta files hold a copy of an older Player skeleton, and the importer reads the clip through it (body
                // height and muscles). Copy Player's current avatar definition again so the solved pose reads back as solved.
                var playerHd = ((ModelImporter)AssetImporter.GetAtPath(NewFbx)).humanDescription;
                foreach (var path in FbxClips())
                {
                    if (!File.Exists(Path.Combine(Work, "fbx", path))) continue;
                    var mi = (ModelImporter)AssetImporter.GetAtPath(path);
                    int before = mi.humanDescription.skeleton.Length;
                    mi.humanDescription = playerHd; mi.SaveAndReimport();
                    var hips = ((ModelImporter)AssetImporter.GetAtPath(path)).humanDescription.skeleton.FirstOrDefault(k => k.name == "Hips");
                    log.AppendLine($"  avatar copied again {path}: skeleton {before} -> {mi.humanDescription.skeleton.Length} entries, Hips {hips.position:F4}");
                }
            }
            catch (Exception e) { log.AppendLine("FAILED " + e); code = 1; }
            File.WriteAllText(Path.Combine(Work, "install_fbx.txt"), log.ToString());
            return code;
        }
    }
}
