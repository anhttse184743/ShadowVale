using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ShadowVale.Map01;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShadowVale.Editor
{
    /// <summary>
    /// 27/11 (user: "có xương lệch thì chỉnh ngay"): Nam's rig midline and his shoulder/hip/knee/ankle joints sat ~1.5 cm
    /// right of his body's midline (left upper arm 28.9 cm, right 25.9). The master copy
    /// chuyen_dong\Player_AK47_WalkReload_canh_giua_27-11.blend (fix_rig_center.py) moves those joints onto the mirror plane
    /// without turning any bone, and its export (chuyen_dong\xuat_canh_giua_27-11\Player.fbx) is installed here:
    ///  1. Player.fbx replaced; the avatar skeleton entries of the bones that moved take their new rest offsets.
    ///  2. Player.prefab's bones take the new rest offsets; skins whose mesh is its own asset (the áo bà ba body, the Rut10
    ///     hands) get bind poses recomputed for the new joints (vertices unchanged). Skins from Player.fbx come with it.
    ///  3. Every bone-track data asset (NamMotionData, Map01PistolAnimationData, NamProneAnimationData) recorded on Nam's
    ///     rig shifts each moved bone's position by the same rest offset change. Rotations are untouched: the rig fix turns
    ///     no bone. Assets recorded on other rigs (Hùng, enemies share bone names) are told apart by their offsets and left.
    /// DryRun reports everything without writing. Run is idempotent: once installed, nothing differs.
    /// </summary>
    public static class NamRigCenterInstall
    {
        const string Fbx = "Assets/_Project/Art/Characters/Player/Player.fbx";
        static string Staged => Environment.GetEnvironmentVariable("NAM_RIG_FBX") ?? @"D:\DO_AN_GAME\chuyen_dong\xuat_canh_giua_27-11\Player.fbx";
        const string StageAsset = "Assets/_Project/Art/Characters/Player/_CanhGiua/Player_CanhGiua.fbx";
        const string PrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        const float Moved = .0001f;

        [MenuItem("ShadowVale/Nam/Can giua khung xuong (chay thu)")] public static void DryRun() => Go(false);
        [MenuItem("ShadowVale/Nam/Can giua khung xuong (cai)")] public static void Run() => Go(true);
        public static void DryRunBatch() { int c = Go(false); EditorApplication.Exit(c); }
        public static void RunBatch() { int c = Go(true); EditorApplication.Exit(c); }

        static Dictionary<string, (Vector3 pos, Quaternion rot)> Rest(string path)
        {
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try { return go.GetComponentsInChildren<Transform>(true).Where(t => t != go.transform).GroupBy(t => t.name).ToDictionary(g => g.Key, g => (g.First().localPosition, g.First().localRotation)); }
            finally { Object.DestroyImmediate(go); }
        }

        static int Go(bool write)
        {
            var log = new StringBuilder(); int code = 0;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(StageAsset));
                File.Copy(Staged, StageAsset, true); AssetDatabase.ImportAsset(StageAsset, ImportAssetOptions.ForceSynchronousImport);
                var oldRest = Rest(Fbx); var newRest = Rest(StageAsset);
                var delta = new Dictionary<string, Vector3>(); float worstTurn = 0;
                foreach (var kv in newRest)
                {
                    if (!oldRest.TryGetValue(kv.Key, out var o)) { log.AppendLine("new-only transform " + kv.Key); continue; }
                    worstTurn = Mathf.Max(worstTurn, Quaternion.Angle(o.rot, kv.Value.rot));
                    var d = kv.Value.pos - o.pos; if (d.magnitude > Moved) delta[kv.Key] = d;
                }
                log.AppendLine($"rest: {delta.Count} transforms move, worst rest rotation change {worstTurn:F3}° (must be ~0)");
                foreach (var kv in newRest.Where(k => oldRest.ContainsKey(k.Key)).Select(k => (k.Key, a: Quaternion.Angle(oldRest[k.Key].rot, k.Value.rot))).Where(x => x.a > .05f).OrderByDescending(x => x.a).Take(20)) log.AppendLine($"  turned {kv.Key,-22} {kv.a:F2}°");
                foreach (var kv in delta.OrderByDescending(k => k.Value.magnitude).Take(16)) log.AppendLine($"  {kv.Key,-22} local offset change {kv.Value * 100} cm");
                if (worstTurn > .05f) throw new Exception("the new rig turns bones; this installer only moves joints");
                if (delta.Count == 0) { log.AppendLine("already installed: nothing to do"); return Finish(log, 0); }

                // 3 (planned first, written last): bone-track data recorded on Nam's rig.
                var dataPlans = new List<(Object asset, List<Map01PistolAnimationData.Track> tracks, string what)>();
                foreach (var guid in AssetDatabase.FindAssets("t:NamMotionData t:Map01PistolAnimationData t:NamProneAnimationData"))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid); var asset = AssetDatabase.LoadMainAssetAtPath(path);
                    var tracks = new List<Map01PistolAnimationData.Track>();
                    if (asset is NamMotionData nm) tracks.AddRange(nm.bones);
                    else if (asset is Map01PistolAnimationData pd) tracks.AddRange(pd.bones);
                    else if (asset is NamProneAnimationData pr) foreach (var f in typeof(NamProneAnimationData).GetFields().Where(f => f.FieldType.IsArray)) foreach (var take in ((Array)f.GetValue(pr)).Cast<object>()) { var bf = take?.GetType().GetField("bones"); if (bf?.GetValue(take) is Map01PistolAnimationData.Track[] tb) tracks.AddRange(tb); }
                    // Nam's rig: the moved non-root bones' recorded offsets equal Nam's old rest offsets.
                    int match = 0, seen = 0;
                    foreach (var t in tracks) if (t.name != "Hips" && delta.ContainsKey(t.name) && oldRest.TryGetValue(t.name, out var o) && t.poses.Length > 0) { seen++; if ((t.poses[0].position - o.pos).magnitude < .002f) match++; }
                    string what = $"{path}: {tracks.Count} tracks, {match}/{seen} moved bones on Nam's old rest";
                    if (seen > 0 && match >= seen * .8f) dataPlans.Add((asset, tracks.Where(t => delta.ContainsKey(t.name)).ToList(), what)); else log.AppendLine("  skip " + what);
                }
                foreach (var p in dataPlans) log.AppendLine("  data " + p.what + $" -> {p.tracks.Count} tracks shift");

                // 2 (planned): Player.prefab skins with their own mesh assets.
                var root = PrefabUtility.LoadPrefabContents(PrefabPath);
                try
                {
                    var anim = root.GetComponentInChildren<Animator>();
                    var bones = anim.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                    int prefabMoved = 0; foreach (var kv in delta) if (bones.TryGetValue(kv.Key, out var t) && (t.localPosition - (oldRest[kv.Key].pos)).magnitude < .002f) prefabMoved++;
                    log.AppendLine($"prefab: {prefabMoved}/{delta.Count} moved bones sit at the old rest (others are posed or absent)");
                    var skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    var rebind = new List<(SkinnedMeshRenderer s, Matrix4x4[] binds)>();
                    // Bind check before moving: inverse(bone world) * skin world must equal the stored bind pose.
                    foreach (var s in skins)
                    {
                        var mp = AssetDatabase.GetAssetPath(s.sharedMesh);
                        if (s.sharedMesh == null) continue;
                        if (mp == Fbx) { log.AppendLine($"  skin {s.name}: mesh from Player.fbx (rebound by the reimport)"); continue; }
                        float worst = 0; var bp = s.sharedMesh.bindposes;
                        for (int i = 0; i < s.bones.Length; i++) if (s.bones[i]) { var m = s.bones[i].worldToLocalMatrix * s.transform.localToWorldMatrix; for (int r = 0; r < 4; r++) for (int c2 = 0; c2 < 4; c2++) worst = Mathf.Max(worst, Mathf.Abs(m[r, c2] - bp[i][r, c2])); }
                        log.AppendLine($"  skin {s.name}: own asset {mp}, {bp.Length} binds, bind vs prefab rest worst {worst:F5}");
                        if (worst > .01f) { log.AppendLine("    !! prefab is not at this skin's bind: will not rebind it"); continue; }
                        rebind.Add((s, null));
                    }
                    if (write)
                    {
                        foreach (var kv in delta) if (bones.TryGetValue(kv.Key, out var t)) t.localPosition = newRest[kv.Key].pos;
                        for (int k = 0; k < rebind.Count; k++)
                        {
                            var s = rebind[k].s; var mesh = s.sharedMesh; var bp = mesh.bindposes;
                            for (int i = 0; i < s.bones.Length; i++) if (s.bones[i]) bp[i] = s.bones[i].worldToLocalMatrix * s.transform.localToWorldMatrix;
                            mesh.bindposes = bp; EditorUtility.SetDirty(mesh);
                        }
                        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }

                if (write)
                {
                    // 1. The model and its avatar.
                    File.Copy(Staged, Fbx, true);
                    var mi = (ModelImporter)AssetImporter.GetAtPath(Fbx); var hd = mi.humanDescription; var sk = hd.skeleton; int fixedSk = 0;
                    for (int i = 0; i < sk.Length; i++) if (delta.ContainsKey(sk[i].name)) { sk[i].position = newRest[sk[i].name].pos; fixedSk++; }
                    hd.skeleton = sk; mi.humanDescription = hd; mi.SaveAndReimport();
                    log.AppendLine($"Player.fbx replaced; avatar skeleton entries moved: {fixedSk}; avatar valid {AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault()?.isValid}");
                    // 3. Data.
                    foreach (var p in dataPlans)
                    {
                        foreach (var t in p.tracks) { var d = delta[t.name]; for (int i = 0; i < t.poses.Length; i++) { var q = t.poses[i]; q.position += d; t.poses[i] = q; } }
                        EditorUtility.SetDirty(p.asset);
                    }
                    AssetDatabase.SaveAssets();
                }

                // 4. Other prefabs that carry Nam's rig (scene doubles): move the same bones where they sit at the old rest.
                var affected = new HashSet<Mesh>(AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Mesh>());
                var playerAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                foreach (var s in playerAsset.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (s.sharedMesh) affected.Add(s.sharedMesh);
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab"))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid); if (path == PrefabPath) continue;
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var skins = asset.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s.sharedMesh && affected.Contains(s.sharedMesh)).ToArray();
                    if (skins.Length == 0) continue;
                    var contents = PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        var rigBones = contents.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s.sharedMesh && affected.Contains(s.sharedMesh)).SelectMany(s => s.bones).Where(b => b).Distinct().ToList();
                        int atRest = 0, posed = 0;
                        foreach (var b in rigBones) if (delta.ContainsKey(b.name)) { if ((b.localPosition - oldRest[b.name].pos).magnitude < .002f) { atRest++; if (write) b.localPosition = newRest[b.name].pos; } else posed++; }
                        log.AppendLine($"  prefab {path}: {skins.Length} Nam skins, {atRest} bones at the old rest{(write ? " moved" : " to move")}, {posed} not at rest (left)");
                        if (write && atRest > 0) PrefabUtility.SaveAsPrefabAsset(contents, path);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(contents); }
                }
                // 5. Skin contact data: vertices in bone space come from the bind poses, so re-derive them for the rebound meshes.
                foreach (var guid in AssetDatabase.FindAssets("t:Map01SkinContactData"))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid); var cd = AssetDatabase.LoadAssetAtPath<Map01SkinContactData>(path); int redone = 0;
                    foreach (var skin in cd.skins)
                    {
                        if (!skin.mesh || !affected.Contains(skin.mesh)) continue;
                        var p = skin.mesh.vertices; var bind = skin.mesh.bindposes; if (p.Length != skin.vertices.Length) { log.AppendLine($"  !! {path} {skin.mesh.name}: vertex count changed"); continue; }
                        if (write) for (int i = 0; i < p.Length; i++) { var v = skin.vertices[i]; v.pa = bind[v.a].MultiplyPoint3x4(p[i]); v.pb = bind[v.b].MultiplyPoint3x4(p[i]); v.pc = bind[v.c].MultiplyPoint3x4(p[i]); v.pd = bind[v.d].MultiplyPoint3x4(p[i]); skin.vertices[i] = v; }
                        redone++;
                    }
                    log.AppendLine($"  contact data {path}: {redone} Nam skins {(write ? "re-derived" : "to re-derive")}");
                    if (write && redone > 0) EditorUtility.SetDirty(cd);
                }
                if (write) { AssetDatabase.SaveAssets(); log.AppendLine("written"); }
                else log.AppendLine("dry run: nothing written");
            }
            catch (Exception e) { log.AppendLine("FAILED " + e); code = 1; }
            finally { AssetDatabase.DeleteAsset(Path.GetDirectoryName(StageAsset).Replace('\\', '/')); }
            return Finish(log, code);
        }
        static int Finish(StringBuilder log, int code)
        {
            Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/NamRigCenterInstall.txt", log.ToString()); Debug.Log("[NamRigCenterInstall]\n" + log);
            return code;
        }
    }
}
