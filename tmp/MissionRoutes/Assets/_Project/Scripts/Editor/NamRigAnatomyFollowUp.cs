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
    /// 28/11, follow-up of NamRigAnatomyInstall (tests after the joint move):
    ///  - Reach: on the moved shoulders a few retargeted frames of Nam's bone-track data hold the arm locked straight (the stone
    ///    throws). Where an arm reaches past 97.5% of its length the clavicle turns toward the hand (up to 12°) and the arm is
    ///    solved again with the hand kept exactly where it is: the elbow bends again instead of locking.
    ///  - Hug hands: the refined rescue hug hand meshes bind to Player.fbx's current hand bind poses (vertices kept, as the game
    ///    hand meshes were rebound).
    /// Idempotent: frames already within reach and hands already bound are left alone.
    /// </summary>
    public static class NamRigAnatomyFollowUp
    {
        const string Fbx = "Assets/_Project/Art/Characters/Player/Player.fbx";
        const string PrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        const string Backup = @"D:\DO_AN_GAME\chuyen_dong\xuat_khop_giai_phau_28-11\sao_luu_follow_up";
        const float Limit = .975f, Aim = .965f;

        public static void RunBatch() => EditorApplication.Exit(Go());
        [MenuItem("ShadowVale/Nam/Khop giai phau - sua vuon tay va tay om")] public static void Run() => Go();

        static int Go()
        {
            var log = new StringBuilder(); int code = 0; GameObject go = null;
            try
            {
                Directory.CreateDirectory(Backup);
                // ---- reach ----
                go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (var mb in go.GetComponentsInChildren<Behaviour>(true)) mb.enabled = false;
                var anim = go.GetComponentInChildren<Animator>();
                var b = anim.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                var rest = b.ToDictionary(kv => kv.Key, kv => (kv.Value.localPosition, kv.Value.localRotation));
                foreach (var guid in AssetDatabase.FindAssets("t:NamMotionData t:Map01PistolAnimationData t:NamProneAnimationData"))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid); var asset = AssetDatabase.LoadMainAssetAtPath(path);
                    var groups = new List<(Map01PistolAnimationData.Track[] t, string n)>();
                    if (asset is NamMotionData nm) groups.Add((nm.bones, "bones"));
                    else if (asset is Map01PistolAnimationData pd) groups.Add((pd.bones, "bones"));
                    else if (asset is NamProneAnimationData pr) foreach (var tk in pr.takes) groups.Add((tk.bones, "take " + tk.name));
                    bool dirty = false;
                    foreach (var (tracks, n) in groups)
                    {
                        if (tracks == null || tracks.Length == 0) continue;
                        var by = tracks.Where(t => t.poses != null && t.poses.Length > 0).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                        // only data recorded on Nam's current rest (the same filter as the installer, on the new rest)
                        int match = 0, seen = 0;
                        foreach (var t in by.Values) if (t.name != "Hips" && rest.ContainsKey(t.name) && t.name.Contains("Arm")) { seen++; if ((t.poses[0].position - rest[t.name].Item1).magnitude < .002f) match++; }
                        if (seen == 0 || match < seen * .8f) continue;
                        int frames = by.Values.Max(t => t.poses.Length); int fixedF = 0; float worstBefore = 0, worstAfter = 0, worstHand = 0;
                        foreach (var side in new[] { "Left", "Right" })
                        {
                            string c = side + "Shoulder", u = side + "Arm", m = side + "ForeArm", e = side + "Hand";
                            if (!by.ContainsKey(c) || !by.ContainsKey(u) || !by.ContainsKey(m) || !by.ContainsKey(e)) continue;
                            for (int f = 0; f < frames; f++)
                            {
                                foreach (var kv in rest) b[kv.Key].SetLocalPositionAndRotation(kv.Value.Item1, kv.Value.Item2);
                                foreach (var t in by.Values) if (b.TryGetValue(t.name, out var tr) && f < t.poses.Length) tr.SetLocalPositionAndRotation(t.poses[f].position, t.poses[f].rotation);
                                Transform C = b[c], U = b[u], M = b[m], E = b[e];
                                float l1 = (M.position - U.position).magnitude, l2 = (E.position - M.position).magnitude;
                                Vector3 hand = E.position; Quaternion handRot = E.rotation;
                                float reach = (hand - U.position).magnitude / (l1 + l2);
                                worstBefore = Mathf.Max(worstBefore, reach);
                                if (reach <= Limit) { worstAfter = Mathf.Max(worstAfter, reach); continue; }
                                var piv = C.position; var v = hand - piv;
                                for (int it = 0; it < 6 && (hand - U.position).magnitude / (l1 + l2) > Aim; it++)
                                {
                                    var uu = U.position - piv; float need = (hand - U.position).magnitude - Aim * (l1 + l2);
                                    var axis = Vector3.Cross(uu, v); if (axis.sqrMagnitude < 1e-12f) break;
                                    float ang = Mathf.Min(3f, need / Mathf.Max(uu.magnitude, 1e-4f) * Mathf.Rad2Deg);
                                    if (Quaternion.Angle(C.localRotation, by[c].poses[f].rotation) + ang > 12f) break;
                                    C.rotation = Quaternion.AngleAxis(ang, axis.normalized) * C.rotation;
                                }
                                // two-bone solve back to the same hand, elbow in its current bend plane
                                var a0 = U.position; var at = hand - a0; float d = at.magnitude; var dir = at / d;
                                float dc = Mathf.Clamp(d, Mathf.Abs(l1 - l2) + 1e-4f, l1 + l2 - 1e-4f);
                                var pole = M.position - a0; pole -= dir * Vector3.Dot(pole, dir); pole.Normalize();
                                float x = (l1 * l1 - l2 * l2 + dc * dc) / (2 * dc), h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
                                var elbow = a0 + dir * x + pole * h;
                                U.rotation = Quaternion.FromToRotation(M.position - a0, elbow - a0) * U.rotation;
                                M.rotation = Quaternion.FromToRotation(E.position - M.position, a0 + dir * dc - M.position) * M.rotation;
                                E.rotation = handRot;
                                worstAfter = Mathf.Max(worstAfter, (E.position - U.position).magnitude / (l1 + l2));
                                worstHand = Mathf.Max(worstHand, (E.position - hand).magnitude);
                                foreach (var nme in new[] { c, u, m, e })
                                {
                                    var p = by[nme].poses[f]; p.rotation = b[nme].localRotation; by[nme].poses[f] = p;
                                }
                                fixedF++;
                            }
                        }
                        log.AppendLine($"{path} [{n}]: {frames} frames, arm reach worst {worstBefore:F3} -> {worstAfter:F3}, {fixedF} arm-frames bent again, hand moved at most {worstHand * 1000:F2} mm");
                        if (fixedF > 0) dirty = true;
                    }
                    if (dirty)
                    {
                        string bk = Path.Combine(Backup, path); Directory.CreateDirectory(Path.GetDirectoryName(bk)); if (!File.Exists(bk)) File.Copy(path, bk);
                        EditorUtility.SetDirty(asset);
                    }
                }
                // ---- hug hands ----
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
                foreach (var side in new[] { "Left", "Right" })
                {
                    var original = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "Player_" + side + "Hand");
                    var hug = Resources.Load<Mesh>("Rescue/Story/Nam_Hug_" + side + "Hand");
                    string hp = AssetDatabase.GetAssetPath(hug);
                    var want = original.sharedMesh.bindposes; var have = hug.bindposes;
                    float diff = 0; for (int i = 0; i < Mathf.Min(want.Length, have.Length); i++) for (int k = 0; k < 16; k++) diff = Mathf.Max(diff, Mathf.Abs(want[i][k] - have[i][k]));
                    if (want.Length != have.Length) throw new Exception($"hug {side} hand: {have.Length} bind poses vs {want.Length}");
                    if (diff < 1e-7f) { log.AppendLine($"hug {side} hand already bound"); continue; }
                    string bk = Path.Combine(Backup, hp); Directory.CreateDirectory(Path.GetDirectoryName(bk)); if (!File.Exists(bk)) File.Copy(hp, bk);
                    hug.bindposes = want; EditorUtility.SetDirty(hug);
                    log.AppendLine($"hug {side} hand rebound to Player.fbx ({want.Length} bind poses, largest change {diff:F5})");
                }
                AssetDatabase.SaveAssets();
            }
            catch (Exception ex) { log.AppendLine("FAILED " + ex); code = 1; }
            finally { if (go) Object.DestroyImmediate(go); File.WriteAllText("Logs/NamRigAnatomyFollowUp.txt", log.ToString()); }
            return code;
        }
    }
}
