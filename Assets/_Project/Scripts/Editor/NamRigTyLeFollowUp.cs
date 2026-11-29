using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ShadowVale.Editor
{
    /// <summary>
    /// 29/11, after NamRigTyLeInstall (forearms 4 cm longer): the rescue hug hands are copies of the Player.fbx hand meshes made
    /// on the old rig, so their vertices get the same forearm stretch (in the hand mesh's own space, from the bind poses they
    /// still carry); then NamRigAnatomyFollowUp runs as after the joint move (reach fix of locked-straight arms in the bone-track
    /// data, hug hands rebound to Player.fbx's hand bind poses). Idempotent: hug hands already bound to Player.fbx are left alone.
    /// </summary>
    public static class NamRigTyLeFollowUp
    {
        const string Fbx = "Assets/_Project/Art/Characters/Player/Player.fbx";
        const string Backup = @"D:\DO_AN_GAME\chuyen_dong\xuat_ty_le_29-11\sao_luu_follow_up";
        const float ForePlus = .04f, OldForearm = .244f;

        public static void RunBatch()
        {
            var log = new StringBuilder(); int code = 0;
            try
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
                foreach (var side in new[] { "Left", "Right" })
                {
                    var original = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "Player_" + side + "Hand");
                    var hug = Resources.Load<Mesh>("Rescue/Story/Nam_Hug_" + side + "Hand"); string hp = AssetDatabase.GetAssetPath(hug);
                    var want = original.sharedMesh.bindposes; var have = hug.bindposes;
                    float diff = 0; for (int i = 0; i < Mathf.Min(want.Length, have.Length); i++) for (int k = 0; k < 16; k++) diff = Mathf.Max(diff, Mathf.Abs(want[i][k] - have[i][k]));
                    if (diff < 1e-7f) { log.AppendLine($"hug {side}: already bound to the new Player.fbx, left alone"); continue; }
                    var names = original.bones.Select(b => b ? b.name : "").ToArray();
                    int iE = Array.IndexOf(names, side + "ForeArm"), iH = Array.IndexOf(names, side + "Hand");
                    if (iE < 0 || iH < 0) throw new Exception($"hug {side}: forearm/hand bone missing");
                    // old rig in the mesh's own space: a bone's bind pose inverse is that bone in mesh space
                    Vector3 E = have[iE].inverse.GetColumn(3), H = have[iH].inverse.GetColumn(3); float L = (H - E).magnitude; var dir = (H - E) / L;
                    float plus = ForePlus * L / OldForearm;
                    var fore = original.bones.Select(b => b != null && (b == original.bones[iE] || b.IsChildOf(original.bones[iE]))).ToArray();
                    var v = hug.vertices; var per = hug.GetBonesPerVertex().ToArray(); var all = hug.GetAllBoneWeights().ToArray(); int at = 0, moved = 0;
                    for (int i = 0; i < v.Length; i++)
                    {
                        float tot = 0, f = 0; for (int k = 0; k < per[i]; k++) { var w = all[at + k]; tot += w.weight; if (w.boneIndex < fore.Length && fore[w.boneIndex]) f += w.weight; }
                        at += per[i]; if (tot <= 0 || f <= 0) continue;
                        float t = Mathf.Clamp01(Vector3.Dot(v[i] - E, dir) / L); if (t <= 0) continue;
                        v[i] += dir * (plus * t * f / tot); moved++;
                    }
                    string bk = Path.Combine(Backup, hp); Directory.CreateDirectory(Path.GetDirectoryName(bk)); if (!File.Exists(bk)) File.Copy(hp, bk);
                    hug.vertices = v; hug.RecalculateBounds(); EditorUtility.SetDirty(hug);
                    log.AppendLine($"hug {side}: {moved}/{v.Length} vertices stretched with the forearm ({plus:F4} mesh units)");
                }
                AssetDatabase.SaveAssets();
                var go = typeof(NamRigAnatomyFollowUp).GetMethod("Go", BindingFlags.NonPublic | BindingFlags.Static);
                code = (int)go.Invoke(null, null);
                log.AppendLine("NamRigAnatomyFollowUp: exit " + code + " (its log in Logs)");
            }
            catch (Exception e) { log.AppendLine("FAILED " + e); code = 1; }
            Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/NamRigTyLeFollowUp.txt", log.ToString());
            EditorApplication.Exit(code);
        }
    }
}
