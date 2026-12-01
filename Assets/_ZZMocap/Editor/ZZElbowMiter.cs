using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ShadowVale.Map01;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShadowVale.Editor
{
    // TAM (Claude 28/11): elbow corrective shape by "mitred tubes". At a bend, skin on the upper-arm side keeps the upper arm's
    // shape, skin on the forearm side keeps the forearm's; where either crosses the bisector plane of the two bones it is laid
    // onto that plane. Back of the elbow -> a point, inside -> a crease, no cloth through cloth. Stored as a blend shape
    // (frames at bends 55 and 110, weights 50 and 100) on COPIES of the meshes; faded in by the bend. Nothing written to assets.
    // Close-ups: current | mitred, along the hinge and from the back, bends 0/60/100/130. Logs/ZZMocap/elbow_miter.jpg.
    public static class ZZElbowMiter
    {
        public static readonly float[] Bends = { 55f, 110f }; public static float Soft = .025f; public static bool BodyOnly = false, NoShadow = false, NormalsOn = true;
        static readonly string[] Fore = { "ForeArm", "ForeArmTwist1", "ForeArmTwist2", "Hand" };

        sealed class Arm { public Transform U, M, H; public Vector3 E0, dU0, dF0; public Matrix4x4 U0inv, M0inv; public Vector3 hinge; }
        static Arm Read(ZZMocapSheet.Actor a, string side)
        {
            var r = new Arm { U = a.b[side + "Arm"], M = a.b[side + "ForeArm"], H = a.b[side + "Hand"] };
            r.E0 = r.M.position; r.dU0 = (r.M.position - r.U.position).normalized; r.dF0 = (r.H.position - r.M.position).normalized;
            r.U0inv = r.U.worldToLocalMatrix; r.M0inv = r.M.worldToLocalMatrix; r.hinge = Vector3.Cross(r.dU0, r.dF0).normalized;
            return r;
        }
        /// <summary>Adds the mitred corrective for one arm to every mesh of the actor that bends with that elbow (copies).</summary>
        public static string AddShape(ZZMocapSheet.Actor a, string side)
        {
            var arm = Read(a, side); var sb = new StringBuilder(); var m0 = arm.M.rotation;
            foreach (var sk in a.px.Select(p => p.s).Where(s => s.bones.Any(b => b != null && b.name == side + "ForeArm")).ToArray())
            {
                var mesh = sk.sharedMesh.name.EndsWith(" cs") ? sk.sharedMesh : Object.Instantiate(sk.sharedMesh); mesh.name = sk.sharedMesh.name.Replace(" cs", "") + " cs";
                var names = sk.bones.Select(b => b ? b.name : "").ToArray(); var fore = new HashSet<int>(); int iU = System.Array.IndexOf(names, side + "Arm");
                for (int i = 0; i < names.Length; i++) if (Fore.Any(f => names[i] == side + f)) fore.Add(i);
                var per = mesh.GetBonesPerVertex().ToArray(); var all = mesh.GetAllBoneWeights().ToArray(); var start = new int[per.Length]; for (int i = 1; i < per.Length; i++) start[i] = start[i - 1] + per[i - 1];
                var rest = new Mesh(); sk.BakeMesh(rest, true); var vs0 = rest.vertices; var vsm = mesh.vertices; var bind = mesh.bindposes;
                var deltas = new List<Vector3[]>(); var ndeltas = new List<Vector3[]>(); float maxD = 0; int nd = 0;
                foreach (var bend in Bends)
                {
                    arm.M.rotation = Quaternion.AngleAxis(bend, arm.hinge) * m0;
                    var mats = sk.bones.Select((b, i) => b ? b.localToWorldMatrix * bind[i] : Matrix4x4.identity).ToArray();
                    var MuR = arm.U.localToWorldMatrix * arm.U0inv; var MfR = arm.M.localToWorldMatrix * arm.M0inv; // rigid motion of each bone since rest
                    Vector3 E = arm.M.position, dU = (arm.M.position - arm.U.position).normalized, dF = (arm.H.position - arm.M.position).normalized;
                    var nNow = (dU + dF).normalized; var n0 = (arm.dU0 + arm.dF0).normalized;
                    var delta = new Vector3[vsm.Length]; var dWorld = new Vector3[vsm.Length]; var blendInv = new Matrix4x4[vsm.Length];
                    for (int i = 0; i < vsm.Length; i++)
                    {
                        float wu = 0, wf = 0; var lbsM = new Matrix4x4();
                        for (int k = 0; k < per[i]; k++)
                        {
                            var w = all[start[i] + k]; if (w.boneIndex == iU) wu += w.weight; else if (fore.Contains(w.boneIndex)) wf += w.weight;
                            var m = mats[w.boneIndex]; for (int e = 0; e < 16; e++) lbsM[e] += w.weight * m[e];
                        }
                        if (wu + wf < .3f) continue;
                        var p0 = sk.transform.TransformPoint(vs0[i]); if ((p0 - arm.E0).magnitude > .25f) continue; var pl = lbsM.MultiplyPoint3x4(vsm[i]);
                        float sB = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-Soft, Soft, Vector3.Dot(p0 - arm.E0, n0))); // 0 upper arm .. 1 forearm
                        var q = Vector3.Lerp(MuR.MultiplyPoint3x4(p0), MfR.MultiplyPoint3x4(p0), sB);
                        float side01 = Vector3.Dot(q - E, nNow), want = sB - .5f;
                        if (side01 * want < 0) q -= nNow * side01 * Mathf.Abs(2 * want);
                        // keep the other skin (shoulder, hand) share as linear skinning had it
                        float inner = Mathf.Clamp01(Vector3.Dot(p0 - arm.E0, Vector3.ProjectOnPlane(arm.dF0 - arm.dU0, n0).normalized) / .04f);
                        float share = wu + wf; var target = Vector3.Lerp(pl, q, Mathf.Clamp01(share) * (1 - .5f * inner));
                        var d = lbsM.inverse.MultiplyVector(target - pl); delta[i] = d; dWorld[i] = target - pl; blendInv[i] = lbsM.inverse;
                        float dm = (target - pl).magnitude; if (dm > .001f) { maxD = Mathf.Max(maxD, dm); if (bend == Bends[1]) nd++; }
                    }
                    deltas.Add(delta);
                    { // normals of the corrected surface, as blend-shape normal deltas (bind space)
                        var baked = new Mesh(); sk.BakeMesh(baked, true); var bv = baked.vertices; var bn = baked.normals;
                        for (int i = 0; i < bv.Length; i++) if (dWorld[i] != Vector3.zero) bv[i] += sk.transform.InverseTransformVector(dWorld[i]);
                        baked.vertices = bv; baked.RecalculateNormals(); var rn = baked.normals;
                        foreach (var g in Enumerable.Range(0, bv.Length).GroupBy(i => Vector3Int.RoundToInt(vs0[i] * 2000f)))
                        { if (g.Count() < 2) continue; var avg = Vector3.zero; foreach (var i in g) avg += rn[i]; avg.Normalize(); foreach (var i in g) rn[i] = avg; } /* weld seams */
                        var mn = mesh.normals; var nd2 = new Vector3[vsm.Length];
                        for (int i = 0; i < bv.Length; i++)
                        {
                            if (dWorld[i].sqrMagnitude < 2.5e-7f) continue;
                            var nWorld = sk.transform.TransformDirection(rn[i]); var nBind = blendInv[i].MultiplyVector(nWorld).normalized; nd2[i] = nBind - mn[i];
                        }
                        ndeltas.Add(nd2);
                    }
                }
                arm.M.rotation = m0;
                string nm = "CS_Elbow" + side[0];
                if (mesh.GetBlendShapeIndex(nm) < 0) { mesh.AddBlendShapeFrame(nm, 50f, deltas[0], NormalsOn ? ndeltas[0] : null, null); mesh.AddBlendShapeFrame(nm, 100f, deltas[1], NormalsOn ? ndeltas[1] : null, null); }
                sk.sharedMesh = mesh; sb.Append($"{sk.name}: {nd} dinh, day toi da {maxD * 100:F1} cm; ");
            }
            return sb.ToString();
        }
        public static float Weight(float bendFromRest) => bendFromRest <= 0 ? 0 : bendFromRest <= Bends[0] ? 50f * bendFromRest / Bends[0] : Mathf.Min(100f, 50f + 50f * (bendFromRest - Bends[0]) / (Bends[1] - Bends[0]));

        public static void Run()
        {
            var log = new StringBuilder();
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var v3 = AssetDatabase.LoadAssetAtPath<NamMotionData>("Assets/_Project/Map01/Resources/Characters/NamMotionV3.asset");
            var A = ZZMocapSheet.MakeActor(v3, Vector3.zero); var D = ZZMocapSheet.MakeActor(v3, Vector3.zero);
            foreach (var a in new[] { A, D }) { a.gun.SetActive(false); a.knife.SetActive(false); }
            log.AppendLine("phai: " + AddShape(D, "Right")); log.AppendLine("trai: " + AddShape(D, "Left"));
            var arm = Read(A, "Right");
            var cam = Camera.main; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.82f, .84f, .8f); cam.fieldOfView = 30;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) { l.transform.rotation = Quaternion.LookRotation(new Vector3(-.3f, -.6f, .7f)); l.intensity = 1.1f; if (NoShadow) l.shadows = LightShadows.None; }
            const int W = 300, Hh = 300; var rt = new RenderTexture(W, Hh, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
            var bends = new[] { 0f, 60f, 100f, 130f }; var sheet = new Texture2D(W * 4, Hh * bends.Length, TextureFormat.RGB24, false);
            var m0 = arm.M.rotation;
            for (int r = 0; r < bends.Length; r++)
            {
                var rot = Quaternion.AngleAxis(bends[r], arm.hinge) * m0; A.b["RightForeArm"].rotation = rot; D.b["RightForeArm"].rotation = rot;
                foreach (var sk in D.px.Select(p => p.s)) { int bi = sk.sharedMesh.GetBlendShapeIndex("CS_ElbowR"); if (bi >= 0) sk.SetBlendShapeWeight(bi, Weight(bends[r])); }
                var f2 = (arm.H.position - arm.M.position).normalized; var back = (arm.dU0 - f2).normalized;
                for (int v = 0; v < 2; v++)
                    for (int k = 0; k < 2; k++)
                    {
                        ZZMocapSheet.Show(A, false); ZZMocapSheet.Show(D, false); var act = k == 0 ? A : D;
                        foreach (var (sk, mf) in act.px) { sk.BakeMesh(mf.sharedMesh, false); mf.sharedMesh.RecalculateBounds(); mf.transform.SetPositionAndRotation(sk.transform.position, sk.transform.rotation); }
                        ZZMocapSheet.Show(act, true); act.gun.SetActive(false); act.knife.SetActive(false);
                        if (BodyOnly) foreach (var (sk2, mf2) in act.px) if (sk2.name != "Character_Game") mf2.gameObject.SetActive(false);
                        var dir = (v == 0 ? arm.hinge : back).normalized; cam.transform.position = arm.E0 + dir * .7f; cam.transform.LookAt(arm.E0, Vector3.up);
                        cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, Hh), (v * 2 + k) * W, (bends.Length - 1 - r) * Hh); RenderTexture.active = null;
                    }
            }
            // folded triangles near the elbow (face normal against its vertices' normals) at each bend, current vs mitred
            foreach (var bd in new[] { 60f, 100f, 130f })
            {
                var rot2 = Quaternion.AngleAxis(bd, arm.hinge) * m0; A.b["RightForeArm"].rotation = rot2; D.b["RightForeArm"].rotation = rot2;
                foreach (var sk in D.px.Select(p => p.s)) { int bi = sk.sharedMesh.GetBlendShapeIndex("CS_ElbowR"); if (bi >= 0) sk.SetBlendShapeWeight(bi, Weight(bd)); }
                var line = $"gap {bd}: ";
                foreach (var act in new[] { A, D })
                {
                    var sk = act.px.Select(p => p.s).First(x => x.name == "Character_Game"); var mm = new Mesh(); sk.BakeMesh(mm, true);
                    var v = mm.vertices; var nrm = mm.normals; var tri = mm.triangles; int near = 0, flip = 0;
                    for (int t = 0; t < tri.Length; t += 3)
                    {
                        var c = sk.transform.TransformPoint((v[tri[t]] + v[tri[t + 1]] + v[tri[t + 2]]) / 3); if ((c - arm.M.position).magnitude > .15f) continue; near++;
                        var fn = Vector3.Cross(v[tri[t + 1]] - v[tri[t]], v[tri[t + 2]] - v[tri[t]]); if (Vector3.Dot(fn, nrm[tri[t]] + nrm[tri[t + 1]] + nrm[tri[t + 2]]) < 0) flip++;
                    }
                    line += $"{(act == A ? "hien tai" : "sua")} {flip}/{near} tam giac lat; ";
                }
                log.AppendLine(line);
            }
            sheet.Apply(); File.WriteAllBytes("Logs/ZZMocap/elbow_miter.jpg", sheet.EncodeToJPG(88)); File.WriteAllText("Logs/ZZMocap/elbow_miter.txt", log.ToString());
            EditorApplication.Exit(0);
        }
    }
}
