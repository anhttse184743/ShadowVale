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
    /// 28/11 (director approved proposal v2: "Duyệt, dời khớp"): Nam's joints move into the body where a person's joints are
    /// (shoulder inside the deltoid, clavicle from the sternum, hips/knees at 0.53/0.285 of his 1.88 m height, knees and
    /// ankles in the middle of the legs, toes at the ball of the foot). Sources in chuyen_dong\xuat_khop_giai_phau_28-11:
    ///  - Player.fbx from Player_AK47_WalkReload_khop_giai_phau_28-11.blend (apply_joint_heads.py: heads only, no bone turns);
    ///  - Nam_AoBaBa_Body_goc.fbx / _nang.fbx: the áo bà ba body re-weighted for the new joints (reweight_joints.py), without and
    ///    with the right sleeve raised to match the left; Nam_AoBaBa_Body_T050cu.fbx: the current weights, which must map back
    ///    onto the game mesh exactly (proves the vertex match).
    /// Steps: avatar + prefab rest, rebind the own-asset skins, new weights (+ raised sleeve) on the game body, and every
    /// bone-track asset recorded on Nam's rig is retargeted: same joint rotations, pelvis kept where the mesh was, then legs and
    /// arms solved (two-bone IK) so feet and hands land where they were before, with knees/elbows in the same bend plane.
    /// Skin contact data is rebuilt from the new weights. DryRun writes nothing; Run is idempotent.
    /// </summary>
    public static class NamRigAnatomyInstall
    {
        const string Fbx = "Assets/_Project/Art/Characters/Player/Player.fbx";
        const string Src = @"D:\DO_AN_GAME\chuyen_dong\xuat_khop_giai_phau_28-11";
        const string Stage = "Assets/_Project/Art/Characters/Player/_KhopGiaiPhau";
        const string PrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        const string BodyPath = "Assets/_Project/Art/Characters/NamAoBaBa_20261111/BoundActive/Nam_AoBaBa_Character_Game.asset";
        const string Backup = @"D:\DO_AN_GAME\chuyen_dong\xuat_khop_giai_phau_28-11\sao_luu_truoc_khi_cai";
        const float Moved = .0001f;
        static readonly string[] Sides = { "Left", "Right" };

        [MenuItem("ShadowVale/Nam/Khop giai phau (chay thu)")] public static void DryRun() => Go(false);
        [MenuItem("ShadowVale/Nam/Khop giai phau (cai)")] public static void Run() => Go(true);
        public static void DryRunBatch() => EditorApplication.Exit(Go(false));
        public static void RunBatch() => EditorApplication.Exit(Go(true));

        static Dictionary<string, (Vector3 pos, Quaternion rot)> Rest(string path)
        {
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try { return go.GetComponentsInChildren<Transform>(true).Where(t => t != go.transform).GroupBy(t => t.name).ToDictionary(g => g.Key, g => (g.First().localPosition, g.First().localRotation)); }
            finally { Object.DestroyImmediate(go); }
        }

        sealed class Rig
        {
            public GameObject go; public Dictionary<string, Transform> b; Dictionary<string, (Vector3 pos, Quaternion rot)> rest;
            public Rig(GameObject prefab, Dictionary<string, (Vector3, Quaternion)> rest)
            {
                go = (GameObject)Object.Instantiate(prefab); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (var mb in go.GetComponentsInChildren<Behaviour>(true)) mb.enabled = false;
                var anim = go.GetComponentInChildren<Animator>();
                b = anim.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                this.rest = rest; Reset();
            }
            public void Reset() { foreach (var kv in b) if (rest.TryGetValue(kv.Key, out var r)) kv.Value.SetLocalPositionAndRotation(r.pos, r.rot); }
        }

        static int Go(bool write)
        {
            var log = new StringBuilder(); int code = 0; Rig A = null, B = null;
            try
            {
                Directory.CreateDirectory(Stage);
                foreach (var f in new[] { "Player.fbx", "Nam_AoBaBa_Body_goc.fbx", "Nam_AoBaBa_Body_nang.fbx", "Nam_AoBaBa_Body_T050cu.fbx" })
                    File.Copy(Path.Combine(Src, f), $"{Stage}/{f}", true);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                foreach (var f in new[] { "Nam_AoBaBa_Body_goc.fbx", "Nam_AoBaBa_Body_nang.fbx", "Nam_AoBaBa_Body_T050cu.fbx" })
                {
                    var imp = (ModelImporter)AssetImporter.GetAtPath($"{Stage}/{f}");
                    imp.isReadable = true; imp.materialImportMode = ModelImporterMaterialImportMode.None; imp.importAnimation = false;
                    imp.animationType = ModelImporterAnimationType.Generic; imp.SaveAndReimport();
                }
                var oldRest = Rest(Fbx); var newRest = Rest($"{Stage}/Player.fbx");
                var delta = new Dictionary<string, Vector3>(); float worstTurn = 0;
                foreach (var kv in newRest)
                {
                    if (!oldRest.TryGetValue(kv.Key, out var o)) { log.AppendLine("new-only transform " + kv.Key); continue; }
                    worstTurn = Mathf.Max(worstTurn, Quaternion.Angle(o.rot, kv.Value.rot));
                    var d = kv.Value.pos - o.pos; if (d.magnitude > Moved) delta[kv.Key] = d;
                }
                log.AppendLine($"rest: {delta.Count} transforms move, worst rest rotation change {worstTurn:F3}° (must be ~0)");
                foreach (var kv in delta.OrderByDescending(k => k.Value.magnitude).Take(24)) log.AppendLine($"  {kv.Key,-22} local offset change {kv.Value * 100} cm");
                if (worstTurn > .05f) throw new Exception("the new rig turns bones; this installer only moves joints");

                var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                bool rigDone = delta.Count == 0;
                if (rigDone) log.AppendLine("rig already installed");

                // --- retarget plan: bone-track data recorded on Nam's old rest ---
                var sets = new List<(Object asset, Map01PistolAnimationData.Track[] tracks, string what)>();
                if (!rigDone)
                {
                    A = new Rig(prefabAsset, oldRest); B = new Rig(prefabAsset, newRest);
                    foreach (var guid in AssetDatabase.FindAssets("t:NamMotionData t:Map01PistolAnimationData t:NamProneAnimationData"))
                    {
                        var path = AssetDatabase.GUIDToAssetPath(guid); var asset = AssetDatabase.LoadMainAssetAtPath(path);
                        var groups = new List<(Map01PistolAnimationData.Track[] t, string n)>();
                        if (asset is NamMotionData nm) groups.Add((nm.bones, "bones"));
                        else if (asset is Map01PistolAnimationData pd) groups.Add((pd.bones, "bones"));
                        else if (asset is NamProneAnimationData pr) foreach (var tk in pr.takes) groups.Add((tk.bones, "take " + tk.name));
                        foreach (var (tracks, n) in groups)
                        {
                            if (tracks == null || tracks.Length == 0) continue;
                            int match = 0, seen = 0;
                            foreach (var t in tracks) if (t.name != "Hips" && delta.ContainsKey(t.name) && oldRest.TryGetValue(t.name, out var o) && t.poses.Length > 0) { seen++; if ((t.poses[0].position - o.pos).magnitude < .002f) match++; }
                            string what = $"{path} [{n}]: {tracks.Length} tracks, {match}/{seen} moved bones on Nam's old rest";
                            if (seen > 0 && match >= seen * .8f) sets.Add((asset, tracks, what)); else log.AppendLine("  skip " + what);
                        }
                    }
                    var restA = A.b.ToDictionary(k => k.Key, k => (k.Value.position, k.Value.rotation));
                    var restB = B.b.ToDictionary(k => k.Key, k => k.Value.position);
                    var Dl = A.b.Keys.ToDictionary(k => k, k => Quaternion.Inverse(restA[k].rotation) * (restB[k] - restA[k].position));
                    foreach (var s in sets) Retarget(A, B, s.tracks, delta, oldRest, Dl, write, log, s.what);
                    if (write) foreach (var s in sets) EditorUtility.SetDirty(s.asset);
                }

                // --- body weights (+ raised right sleeve) ---
                var body = AssetDatabase.LoadAssetAtPath<Mesh>(BodyPath) ?? throw new Exception("Missing " + BodyPath);
                var smr = prefabAsset.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.sharedMesh == body);
                var gameBones = smr.bones.Select(x => x ? x.name : null).ToArray();
                var (mapCu, cuW, _, _, _) = Mapped($"{Stage}/Nam_AoBaBa_Body_T050cu.fbx", body, gameBones, log, "T050 (current)");
                var (mapGoc, gocW, gocM, _, _) = Mapped($"{Stage}/Nam_AoBaBa_Body_goc.fbx", body, gameBones, log, "new weights");
                var nangR = Model($"{Stage}/Nam_AoBaBa_Body_nang.fbx"); var nang = nangR.sharedMesh;
                var curW = body.boneWeights;
                var proofCur = Count(curW, Enumerable.Range(0, curW.Length).Select(i => cuW[mapCu[i]]).ToArray());
                var proofNew = Count(curW, Enumerable.Range(0, curW.Length).Select(i => gocW[mapGoc[i]]).ToArray());
                bool weightsDone = proofNew <= body.vertexCount / 200;
                log.AppendLine($"weights: game vs T050 export differ on {proofCur} verts (proof, must be ~0); game vs new differ on {proofNew}{(weightsDone ? " -> already installed" : "")}");
                if (!weightsDone && proofCur > body.vertexCount / 200) throw new Exception("vertex match not proven: the T050 export does not reproduce the game weights");
                var gv = body.vertices; var gn = body.normals; var nv = nang.vertices; var nn = nang.normals; var ov = gocM.vertices; var ou = gocM.uv; var nu = nang.uv;
                // Unity splits the two imports differently (normals differ), so pair them by identical uv + nearest position.
                var byUv = new Dictionary<Vector2Int, List<int>>();
                for (int k = 0; k < nv.Length; k++) { var key = Vector2Int.RoundToInt(nu[k] * 100000f); if (!byUv.TryGetValue(key, out var l)) byUv[key] = l = new List<int>(); l.Add(k); }
                var pair = new int[ov.Length]; int unpaired = 0; float rise = 0; int raised = 0;
                for (int j = 0; j < ov.Length; j++)
                {
                    pair[j] = -1; float best = .06f;
                    if (byUv.TryGetValue(Vector2Int.RoundToInt(ou[j] * 100000f), out var l))
                        foreach (var k in l) { float d = (nv[k] - ov[j]).magnitude; if (d < best) { best = d; pair[j] = k; } }
                    if (pair[j] < 0) unpaired++; else rise = Mathf.Max(rise, best);
                }
                log.AppendLine($"raised export: {nv.Length} verts vs {ov.Length}; unpaired {unpaired}");
                if (unpaired > 0) throw new Exception("raised export: some vertices have no uv/position partner");
                var newV = (Vector3[])gv.Clone(); var newN = (Vector3[])gn.Clone(); var newW = new BoneWeight[gv.Length];
                for (int i = 0; i < gv.Length; i++)
                {
                    int j = mapGoc[i], k = pair[j]; newW[i] = gocW[j];
                    if ((nv[k] - ov[j]).sqrMagnitude > 1e-10f) { newV[i] = gv[i] + (nv[k] - ov[j]); newN[i] = nn[k]; raised++; }
                }
                log.AppendLine($"right sleeve: {raised} vertices raised, max {rise * 100:F1} (mesh units x100)");

                if (!write) { log.AppendLine("dry run: nothing written"); return Finish(log, 0); }
                Directory.CreateDirectory(Backup);
                foreach (var p in new[] { BodyPath, Fbx, Fbx + ".meta", PrefabPath }) File.Copy(p, Path.Combine(Backup, Path.GetFileName(p)), true);
                if (!weightsDone)
                {
                    body.vertices = newV; body.normals = newN; body.boneWeights = newW; body.RecalculateBounds(); EditorUtility.SetDirty(body);
                    log.AppendLine("body: new weights and raised sleeve written");
                }
                if (!rigDone)
                {
                    var root = PrefabUtility.LoadPrefabContents(PrefabPath);
                    try
                    {
                        var anim = root.GetComponentInChildren<Animator>();
                        var bones = anim.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                        foreach (var kv in delta) if (bones.TryGetValue(kv.Key, out var t)) t.localPosition = newRest[kv.Key].pos;
                        foreach (var s in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        {
                            if (!s.sharedMesh || AssetDatabase.GetAssetPath(s.sharedMesh) == Fbx) continue;
                            var bp = s.sharedMesh.bindposes;
                            for (int i = 0; i < s.bones.Length; i++) if (s.bones[i]) bp[i] = s.bones[i].worldToLocalMatrix * s.transform.localToWorldMatrix;
                            s.sharedMesh.bindposes = bp; EditorUtility.SetDirty(s.sharedMesh); log.AppendLine($"  rebind {s.name} ({AssetDatabase.GetAssetPath(s.sharedMesh)})");
                        }
                        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                    File.Copy($"{Stage}/Player.fbx", Fbx, true);
                    var mi = (ModelImporter)AssetImporter.GetAtPath(Fbx); var hd = mi.humanDescription; var sk = hd.skeleton; int fixedSk = 0;
                    for (int i = 0; i < sk.Length; i++) if (delta.ContainsKey(sk[i].name)) { sk[i].position = newRest[sk[i].name].pos; fixedSk++; }
                    hd.skeleton = sk; mi.humanDescription = hd; mi.SaveAndReimport();
                    log.AppendLine($"Player.fbx replaced; avatar skeleton entries moved: {fixedSk}; avatar valid {AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault()?.isValid}");
                    // Other prefabs that carry Nam's rig: move the same bones where they sit at the old rest.
                    var affected = new HashSet<Mesh>(AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Mesh>());
                    foreach (var s in prefabAsset.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (s.sharedMesh) affected.Add(s.sharedMesh);
                    foreach (var guid in AssetDatabase.FindAssets("t:Prefab"))
                    {
                        var path = AssetDatabase.GUIDToAssetPath(guid); if (path == PrefabPath) continue;
                        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                        if (!asset.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(s => s.sharedMesh && affected.Contains(s.sharedMesh))) continue;
                        var contents = PrefabUtility.LoadPrefabContents(path);
                        try
                        {
                            var rigBones = contents.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s.sharedMesh && affected.Contains(s.sharedMesh)).SelectMany(s => s.bones).Where(x => x).Distinct().ToList();
                            int atRest = 0, posed = 0;
                            foreach (var x in rigBones) if (delta.ContainsKey(x.name)) { if ((x.localPosition - oldRest[x.name].pos).magnitude < .002f) { atRest++; x.localPosition = newRest[x.name].pos; } else posed++; }
                            log.AppendLine($"  prefab {path}: {atRest} bones moved, {posed} posed (left)");
                            if (atRest > 0) PrefabUtility.SaveAsPrefabAsset(contents, path);
                        }
                        finally { PrefabUtility.UnloadPrefabContents(contents); }
                    }
                }
                // Skin contact data: rebuilt from the meshes' current weights and bind poses.
                var player = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                var mine = new HashSet<Mesh>(player.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s.sharedMesh).Select(s => s.sharedMesh));
                foreach (var guid in AssetDatabase.FindAssets("t:Map01SkinContactData"))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid); var cd = AssetDatabase.LoadAssetAtPath<Map01SkinContactData>(path); int redone = 0;
                    foreach (var skin in cd.skins)
                    {
                        if (!skin.mesh || !mine.Contains(skin.mesh)) continue;
                        var p = skin.mesh.vertices; var w = skin.mesh.boneWeights; var bind = skin.mesh.bindposes;
                        var v = new Map01SkinContactData.Vertex[p.Length];
                        for (int i = 0; i < p.Length; i++)
                            v[i] = new Map01SkinContactData.Vertex { a = w[i].boneIndex0, b = w[i].boneIndex1, c = w[i].boneIndex2, d = w[i].boneIndex3, wa = w[i].weight0, wb = w[i].weight1, wc = w[i].weight2, wd = w[i].weight3,
                                pa = bind[w[i].boneIndex0].MultiplyPoint3x4(p[i]), pb = bind[w[i].boneIndex1].MultiplyPoint3x4(p[i]), pc = bind[w[i].boneIndex2].MultiplyPoint3x4(p[i]), pd = bind[w[i].boneIndex3].MultiplyPoint3x4(p[i]) };
                        skin.vertices = v; redone++;
                    }
                    log.AppendLine($"  contact data {path}: {redone} Nam skins rebuilt");
                    if (redone > 0) EditorUtility.SetDirty(cd);
                }
                AssetDatabase.SaveAssets(); log.AppendLine("written");
            }
            catch (Exception e) { log.AppendLine("FAILED " + e); code = 1; }
            finally
            {
                if (A != null) Object.DestroyImmediate(A.go); if (B != null) Object.DestroyImmediate(B.go);
                AssetDatabase.DeleteAsset(Stage);
            }
            return Finish(log, code);
        }

        // Same joint rotations on the new rig; pelvis where the mesh was; feet and hands back where they were (two-bone IK).
        static void Retarget(Rig A, Rig B, Map01PistolAnimationData.Track[] tracks, Dictionary<string, Vector3> delta,
            Dictionary<string, (Vector3 pos, Quaternion rot)> oldRest, Dictionary<string, Vector3> Dl, bool write, StringBuilder log, string what)
        {
            var byName = tracks.Where(t => t.poses != null && t.poses.Length > 0).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            int frames = byName.Values.Max(t => t.poses.Length);
            if (byName.Values.Any(t => t.poses.Length != frames)) { log.AppendLine("  !! unequal track lengths, skipped: " + what); return; }
            var limbs = new List<(string r, string m, string e)>();
            foreach (var s in Sides)
            {
                if (byName.ContainsKey(s + "UpLeg") && byName.ContainsKey(s + "Leg") && byName.ContainsKey(s + "Foot")) limbs.Add((s + "UpLeg", s + "Leg", s + "Foot"));
                if (byName.ContainsKey(s + "Arm") && byName.ContainsKey(s + "ForeArm") && byName.ContainsKey(s + "Hand")) limbs.Add((s + "Arm", s + "ForeArm", s + "Hand"));
            }
            var touched = new HashSet<string>(byName.Keys.Where(n => delta.ContainsKey(n)));
            foreach (var l in limbs) { touched.Add(l.r); touched.Add(l.m); touched.Add(l.e); }
            float worstMiss = 0, worstHip = 0; int outOfReach = 0; string worstAt = "";
            var output = touched.ToDictionary(n => n, n => new Map01PistolAnimationData.Pose[frames]);
            for (int f = 0; f < frames; f++)
            {
                A.Reset(); B.Reset();
                foreach (var t in byName.Values)
                {
                    var p = t.poses[f];
                    if (A.b.TryGetValue(t.name, out var ta)) ta.SetLocalPositionAndRotation(p.position, p.rotation);
                    if (!B.b.TryGetValue(t.name, out var tb)) continue;
                    var pos = p.position;
                    if (delta.TryGetValue(t.name, out var d))
                        pos += t.name == "Hips" ? p.rotation * (Quaternion.Inverse(oldRest[t.name].rot) * d) : d;
                    tb.SetLocalPositionAndRotation(pos, p.rotation);
                }
                if (B.b.TryGetValue("Hips", out var hb) && A.b.TryGetValue("Hips", out var ha)) worstHip = Mathf.Max(worstHip, (hb.position - (ha.position + ha.rotation * Dl["Hips"])).magnitude);
                foreach (var (r, m, e) in limbs)
                {
                    var miss = Solve(A, B, r, m, e, Dl, out bool reach);
                    if (!reach) outOfReach++;
                    if (miss > worstMiss) { worstMiss = miss; worstAt = $"{e} frame {f + 1}"; }
                }
                foreach (var n in touched)
                {
                    var src = byName[n].poses[f]; var tb = B.b[n];
                    output[n][f] = new Map01PistolAnimationData.Pose { position = tb.localPosition, rotation = tb.localRotation, scale = src.scale };
                }
            }
            log.AppendLine($"  data {what}: {frames} frames, {limbs.Count} limbs solved, {touched.Count} tracks rewritten; worst hand/foot miss {worstMiss * 100:F2} cm ({worstAt}), {outOfReach} limb-frames out of reach; pelvis check {worstHip * 1000:F2} mm");
            if (write) foreach (var n in touched) byName[n].poses = output[n];
        }

        static float Solve(Rig A, Rig B, string r, string m, string e, Dictionary<string, Vector3> Dl, out bool reach)
        {
            Transform ra = B.b[r], mb = B.b[m], eb = B.b[e], ma = A.b[m], ea = A.b[e];
            var target = ea.position + ea.rotation * Dl[e];
            var hint = ma.position + ma.rotation * Dl[m];
            var a0 = ra.position; float l1 = (mb.position - a0).magnitude, l2 = (eb.position - mb.position).magnitude;
            var at = target - a0; float d = at.magnitude; var dir = d > 1e-6f ? at / d : Vector3.down;
            reach = d <= l1 + l2 - 1e-4f;
            float dc = Mathf.Clamp(d, Mathf.Abs(l1 - l2) + 1e-4f, l1 + l2 - 1e-4f);
            var pole = hint - a0; pole -= dir * Vector3.Dot(pole, dir);
            if (pole.sqrMagnitude < 1e-10f) { pole = mb.position - a0; pole -= dir * Vector3.Dot(pole, dir); }
            pole.Normalize();
            float x = (l1 * l1 - l2 * l2 + dc * dc) / (2 * dc), h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
            var knee = a0 + dir * x + pole * h;
            ra.rotation = Quaternion.FromToRotation(mb.position - a0, knee - a0) * ra.rotation;
            mb.rotation = Quaternion.FromToRotation(eb.position - mb.position, a0 + dir * dc - mb.position) * mb.rotation;
            eb.rotation = ea.rotation;
            return (eb.position - target).magnitude;
        }

        static SkinnedMeshRenderer Model(string fbx) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(fbx).GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x => x.sharedMesh && x.sharedMesh.vertexCount > 10000)
            ?? throw new Exception("No body renderer in " + fbx);

        // Game vertex -> export vertex by mesh-space position (+ normal, uv), and the export's weights in game bone order.
        static (int[] map, BoneWeight[] w, Mesh m, float maxD, int far) Mapped(string fbx, Mesh game, string[] gameBones, StringBuilder log, string label)
        {
            var r = Model(fbx); var m = r.sharedMesh;
            var idx = r.bones.Select(b => Array.IndexOf(gameBones, b.name)).ToArray();
            var missing = r.bones.Where((b, i) => idx[i] < 0).Select(b => b.name).ToList();
            var sv = m.vertices; var sn = m.normals; var su = m.uv; var sw = m.boneWeights;
            var gv = game.vertices; var gn = game.normals; var gu = game.uv;
            const float cell = .002f; var grid = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < sv.Length; i++) { var k = Vector3Int.FloorToInt(sv[i] / cell); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<int>(); l.Add(i); }
            var map = new int[gv.Length]; float maxD = 0; int far = 0, onMissing = 0;
            for (int i = 0; i < gv.Length; i++)
            {
                var k = Vector3Int.FloorToInt(gv[i] / cell); int best = -1; float bestCost = float.MaxValue, bestD = 0;
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
                    if (grid.TryGetValue(k + new Vector3Int(x, y, z), out var l))
                        foreach (var j in l)
                        {
                            float d = (sv[j] - gv[i]).magnitude;
                            float cost = d * 1000f + (1 - Vector3.Dot(sn[j], gn[i])) + (su.Length > 0 && gu.Length > 0 ? (su[j] - gu[i]).magnitude : 0);
                            if (cost < bestCost) { bestCost = cost; best = j; bestD = d; }
                        }
                if (best < 0) throw new Exception($"{label}: game vertex {i} has no match");
                map[i] = best; maxD = Mathf.Max(maxD, bestD);
            }
            var outW = new BoneWeight[sw.Length];
            for (int j = 0; j < sw.Length; j++)
            {
                var w = sw[j]; var list = new List<(int b, float v)>();
                void Add(int bi, float v) { if (v <= 0) return; int g = idx[bi]; if (g < 0) { onMissing++; return; } list.Add((g, v)); }
                Add(w.boneIndex0, w.weight0); Add(w.boneIndex1, w.weight1); Add(w.boneIndex2, w.weight2); Add(w.boneIndex3, w.weight3);
                list = list.OrderByDescending(x => x.v).ToList(); float t = list.Sum(x => x.v); if (t <= 0) t = 1;
                var o = new BoneWeight();
                if (list.Count > 0) { o.boneIndex0 = list[0].b; o.weight0 = list[0].v / t; }
                if (list.Count > 1) { o.boneIndex1 = list[1].b; o.weight1 = list[1].v / t; }
                if (list.Count > 2) { o.boneIndex2 = list[2].b; o.weight2 = list[2].v / t; }
                if (list.Count > 3) { o.boneIndex3 = list[3].b; o.weight3 = list[3].v / t; }
                outW[j] = o;
            }
            log.AppendLine($"{label}: {sv.Length} verts, {r.bones.Length} bones (missing in game: {string.Join(",", missing)}); max match distance {maxD * 1000:F3} mm; weights on missing bones {onMissing}");
            return (map, outW, m, maxD, far);
        }

        static int Count(BoneWeight[] a, BoneWeight[] b)
        {
            int n = 0;
            for (int i = 0; i < a.Length; i++)
            {
                var da = Dict(a[i]); var db = Dict(b[i]);
                if (da.Keys.Union(db.Keys).Any(k => Mathf.Abs(da.GetValueOrDefault(k) - db.GetValueOrDefault(k)) > .02f)) n++;
            }
            return n;
        }

        static Dictionary<int, float> Dict(BoneWeight w)
        {
            var d = new Dictionary<int, float>();
            void Add(int b, float v) { if (v > 0) d[b] = d.GetValueOrDefault(b) + v; }
            Add(w.boneIndex0, w.weight0); Add(w.boneIndex1, w.weight1); Add(w.boneIndex2, w.weight2); Add(w.boneIndex3, w.weight3);
            return d;
        }

        static int Finish(StringBuilder log, int code)
        {
            Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/NamRigAnatomyInstall.txt", log.ToString()); Debug.Log("[NamRigAnatomyInstall]\n" + log);
            return code;
        }
    }
}
