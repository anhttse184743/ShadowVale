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
    // TAM (Claude 28/11): trial elbow fixes on COPIES of Nam's body mesh (nothing written to assets).
    //  B = right elbow re-weighted: back of the elbow switches arm->forearm over ~3 cm (a point), the crease over ~8 cm.
    //  C = B + a corrective blend shape: the difference between volume-keeping (dual quaternion) skinning and Unity's linear
    //      skinning at a 100 degree bend, turned into a shape and faded in with the bend (CGDive "CS elbow fix" idea).
    // Close-ups at bends 0/60/100/130: A | B | C along the hinge, then A | B | C from the back. Logs/ZZMocap/elbow_fix.jpg.
    public static class ZZElbowFix
    {
        static readonly string[] Fore = { "RightForeArm", "RightForeArmTwist1", "RightForeArmTwist2" };
        const float FullBend = 100f;
        static float Drive(float bend) => 100f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(20f, FullBend, bend));

        public static void Run()
        {
            var log = new StringBuilder();
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var v3 = AssetDatabase.LoadAssetAtPath<NamMotionData>("Assets/_Project/Map01/Resources/Characters/NamMotionV3.asset");
            var actors = new[] { ZZMocapSheet.MakeActor(v3, Vector3.zero), ZZMocapSheet.MakeActor(v3, Vector3.zero), ZZMocapSheet.MakeActor(v3, Vector3.zero) };
            foreach (var a in actors) { a.gun.SetActive(false); a.knife.SetActive(false); }
            var A0 = actors[0];
            Transform U = A0.b["RightArm"], M = A0.b["RightForeArm"], H = A0.b["RightHand"];
            Vector3 dU = (M.position - U.position).normalized, dF = (H.position - M.position).normalized, E = M.position;
            var n = Vector3.Cross(dU, dF).normalized; var axis = (dU + dF).normalized; var front = Vector3.ProjectOnPlane(dF - dU, axis).normalized;

            SkinnedMeshRenderer Body(ZZMocapSheet.Actor a) => a.px.Select(p => p.s).Where(s => s.bones.Any(b => b != null && b.name == "RightForeArm")).OrderByDescending(s => s.sharedMesh.vertexCount).First();
            // ---- B and C: re-weighted copies (every mesh around the elbow: sleeve and the skin under it)
            for (int k = 1; k <= 2; k++) { ZZArmCompare.DryCopy = k == 1; log.AppendLine($"{(k == 1 ? "B (chi sao chep)" : "C")}: lam lai trong luong {ZZArmCompare.Reweight(actors[k], "Right")} dinh quanh khuyu phai"); } ZZArmCompare.DryCopy = false; log.AppendLine($"doi > 0.3: {ZZArmCompare.Big}"); log.Append(ZZArmCompare.Note);
            // ---- C: corrective shape from dual-quaternion skinning at FullBend
            {
                var a = actors[2]; var sk = Body(a); var mesh = sk.sharedMesh; var Mc = a.b["RightForeArm"]; var m0 = Mc.rotation;
                Mc.rotation = Quaternion.AngleAxis(FullBend, n) * m0;
                var bones = sk.bones; var bind = mesh.bindposes; var mats = new Matrix4x4[bones.Length];
                var toLocal = sk.transform.worldToLocalMatrix;
                for (int i = 0; i < bones.Length; i++) mats[i] = bones[i] ? bones[i].localToWorldMatrix * bind[i] : Matrix4x4.identity;
                var vs = mesh.vertices; var bw = mesh.boneWeights; var delta = new Vector3[vs.Length]; var names = bones.Select(b => b ? b.name : "").ToArray();
                float maxD = 0; int nd = 0; int dbg = 0;
                for (int i = 0; i < vs.Length; i++)
                {
                    var b = bw[i]; var idx = new[] { b.boneIndex0, b.boneIndex1, b.boneIndex2, b.boneIndex3 }; var w = new[] { b.weight0, b.weight1, b.weight2, b.weight3 };
                    bool arm = false; for (int j = 0; j < 4; j++) if (w[j] > 0 && (names[idx[j]] == "RightArm" || Fore.Contains(names[idx[j]]))) arm = true;
                    if (!arm) continue;
                    var lbsM = new Matrix4x4(); Quaternion r0 = default; Vector4 b0 = default, be = default; float sc = 1;
                    for (int j = 0; j < 4; j++)
                    {
                        if (w[j] <= 0) continue; var m = mats[idx[j]];
                        for (int e = 0; e < 16; e++) lbsM[e] += w[j] * m[e];
                        sc = m.GetColumn(0).magnitude; var r = Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1)); Vector3 tr = m.GetColumn(3);
                        if (j == 0) r0 = r; if (Quaternion.Dot(r0, r) < 0) r = new Quaternion(-r.x, -r.y, -r.z, -r.w);
                        var qe = new Quaternion(tr.x, tr.y, tr.z, 0) * r; // 2 * dual part
                        b0 += w[j] * new Vector4(r.x, r.y, r.z, r.w); be += w[j] * .5f * new Vector4(qe.x, qe.y, qe.z, qe.w);
                    }
                    float len = b0.magnitude; b0 /= len; be /= len;
                    var q0 = new Quaternion(b0.x, b0.y, b0.z, b0.w); var qd = new Quaternion(be.x, be.y, be.z, be.w);
                    var tq = qd * new Quaternion(-q0.x, -q0.y, -q0.z, q0.w); var tdq = new Vector3(tq.x, tq.y, tq.z) * 2;
                    var pDq = q0 * (vs[i] * sc) + tdq; var pLbs = lbsM.MultiplyPoint3x4(vs[i]);
                    if (dbg < 3 && w[1] > .3f) { dbg++; log.AppendLine($"dbg v{i}: w {string.Join(",", Enumerable.Range(0, 4).Select(j => names[idx[j]] + ":" + w[j].ToString("F2")))} lbs {pLbs.ToString("F4")} dq {pDq.ToString("F4")} sc {sc:F3} bake? fore {Mc.name} inBones {System.Array.IndexOf(bones, Mc)}"); }
                    var d = lbsM.inverse.MultiplyVector(pDq - pLbs); delta[i] = d; float dm = (pDq - pLbs).magnitude; if (dm > .001f) { nd++; maxD = Mathf.Max(maxD, dm); }
                }
                Mc.rotation = m0;
                mesh.AddBlendShapeFrame("CS_ElbowR", 100f, delta, null, null);
                log.AppendLine($"C: hinh sua khuyu tu skinning giu the tich o {FullBend} do: {nd} dinh, day toi da {maxD * 100:F1} cm");
            }
            // ---- close-ups
            var cam = Camera.main; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.82f, .84f, .8f); cam.fieldOfView = 30;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) { l.transform.rotation = Quaternion.LookRotation(new Vector3(-.3f, -.6f, .7f)); l.intensity = 1.1f; }
            const int W = 300, Hh = 300; var rt = new RenderTexture(W, Hh, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
            var bends = new[] { 0f, 60f, 100f, 130f }; var sheet = new Texture2D(W * 6, Hh * bends.Length, TextureFormat.RGB24, false);
            int shape = Body(actors[2]).sharedMesh.GetBlendShapeIndex("CS_ElbowR");
            for (int r = 0; r < bends.Length; r++)
            {
                foreach (var a in actors) { var Mi = a.b["RightForeArm"]; Mi.localRotation = A0.b["RightForeArm"].localRotation; }
                var m0 = M.rotation; var rot = Quaternion.AngleAxis(bends[r], n) * m0;
                foreach (var a in actors) a.b["RightForeArm"].rotation = rot;
                Body(actors[2]).SetBlendShapeWeight(shape, Drive(bends[r]));
                var f2 = (H.position - M.position).normalized; var back = (dU - f2).normalized; if (back.sqrMagnitude < .1f) back = -front;
                for (int v = 0; v < 2; v++)
                    for (int k = 0; k < 3; k++)
                    {
                        foreach (var a in actors) ZZMocapSheet.Show(a, false);
                        var act = actors[k];
                        foreach (var (sk, mf) in act.px) { sk.BakeMesh(mf.sharedMesh, false); mf.sharedMesh.RecalculateBounds(); mf.transform.SetPositionAndRotation(sk.transform.position, sk.transform.rotation); }
                        ZZMocapSheet.Show(act, true); act.gun.SetActive(false); act.knife.SetActive(false);
                        var dir = (v == 0 ? n : back).normalized; cam.transform.position = E + dir * .7f; cam.transform.LookAt(E, Vector3.up);
                        cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, Hh), (v * 3 + k) * W, (bends.Length - 1 - r) * Hh); RenderTexture.active = null;
                    }
                M.rotation = m0; foreach (var a in actors) a.b["RightForeArm"].rotation = m0;
            }
            sheet.Apply(); File.WriteAllBytes("Logs/ZZMocap/elbow_fix.jpg", sheet.EncodeToJPG(88));
            File.WriteAllText("Logs/ZZMocap/elbow_fix.txt", log.ToString());
            EditorApplication.Exit(0);
        }
    }
}
