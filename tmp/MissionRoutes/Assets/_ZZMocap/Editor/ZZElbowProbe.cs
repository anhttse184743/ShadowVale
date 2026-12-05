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
    // TAM (Claude 28/11): why Nam's elbow does not read as an elbow. (1) Skin weights around the right elbow: forearm share by
    // distance along the arm, back (point of the elbow) and front (crease) apart; where the joint sits in the arm's section.
    // (2) Close-ups of the right arm bent 0/60/100/130 degrees about its own hinge, seen along the hinge, from the back and
    // from the inside. Output Logs/ZZMocap/elbow.txt, elbow.jpg. Delete after use.
    public static class ZZElbowProbe
    {
        static readonly string[] Fore = { "RightForeArm", "RightForeArmTwist1", "RightForeArmTwist2", "RightHand" };
        public static void Run()
        {
            var log = new StringBuilder();
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var v3 = AssetDatabase.LoadAssetAtPath<NamMotionData>("Assets/_Project/Map01/Resources/Characters/NamMotionV3.asset");
            var A = ZZMocapSheet.MakeActor(v3, Vector3.zero); A.gun.SetActive(false); A.knife.SetActive(false);
            Transform U = A.b["RightArm"], M = A.b["RightForeArm"], H = A.b["RightHand"];
            Vector3 dU = (M.position - U.position).normalized, dF = (H.position - M.position).normalized, E = M.position;
            var n = Vector3.Cross(dU, dF).normalized;
            var axis = (dU + dF).normalized; var front = Vector3.ProjectOnPlane(dF - dU, axis).normalized; // crease side
            log.AppendLine($"goc gap nghi cua khuyu: {Vector3.Angle(dU, dF):F1} do; canh tay tren {(M.position - U.position).magnitude * 100:F1} cm, cang tay {(H.position - M.position).magnitude * 100:F1} cm");
            // ---- weights
            foreach (var (sk, mf) in A.px)
            {
                var bones = sk.bones; var idx = new Dictionary<int, string>();
                for (int i = 0; i < bones.Length; i++) if (bones[i] != null) idx[i] = bones[i].name;
                if (!idx.ContainsValue("RightForeArm")) continue;
                var mesh = new Mesh(); sk.BakeMesh(mesh, true); var vs = mesh.vertices; var bw = sk.sharedMesh.boneWeights;
                var binsB = new float[25]; var binsF = new float[25]; var cB = new int[25]; var cF = new int[25];
                var ring = new List<Vector3>();
                for (int i = 0; i < vs.Length; i++)
                {
                    var w = sk.transform.TransformPoint(vs[i]); var d = w - E; if (d.magnitude > .2f) continue;
                    float wf = 0, wu = 0; var b = bw[i];
                    void Add(int bi, float ww) { if (ww <= 0 || !idx.TryGetValue(bi, out var nm)) return; if (Fore.Contains(nm)) wf += ww; else if (nm == "RightArm") wu += ww; }
                    Add(b.boneIndex0, b.weight0); Add(b.boneIndex1, b.weight1); Add(b.boneIndex2, b.weight2); Add(b.boneIndex3, b.weight3);
                    if (wf + wu < .5f) continue;
                    float t = Vector3.Dot(d, axis); int k = Mathf.RoundToInt(t * 100) + 12; if (k < 0 || k > 24) continue;
                    float share = wf / (wf + wu);
                    if (Vector3.Dot(d, front) < 0) { binsB[k] += share; cB[k]++; } else { binsF[k] += share; cF[k]++; }
                    if (Mathf.Abs(t) < .01f) ring.Add(d);
                }
                log.AppendLine($"\n{sk.name}: phan cang tay theo khoang cach doc tay (cm, am = phia vai) | mat sau khuyu | mat trong (nep gap)");
                for (int k = 0; k < 25; k++) if (cB[k] + cF[k] > 0) log.AppendLine($"  {k - 12,3} | {(cB[k] > 0 ? binsB[k] / cB[k] : -1):F2} ({cB[k]}) | {(cF[k] > 0 ? binsF[k] / cF[k] : -1):F2} ({cF[k]})");
                float Band(float[] s, int[] c) { int a = -1, z = -1; for (int k = 0; k < 25; k++) { if (c[k] == 0) continue; float v = s[k] / c[k]; if (a < 0 && v > .1f) a = k; if (v < .9f) z = k; } return a < 0 ? -1 : z - a + 1; }
                log.AppendLine($"  vung chuyen 10%->90%: mat sau {Band(binsB, cB)} cm, mat trong {Band(binsF, cF)} cm");
                if (ring.Count > 0)
                {
                    float back = ring.Max(r => -Vector3.Dot(r, front)), inner = ring.Max(r => Vector3.Dot(r, front)), side = ring.Max(r => Mathf.Abs(Vector3.Dot(r, n)));
                    log.AppendLine($"  mat cat tai khuyu: khop cach mat sau {back * 100:F1} cm, cach mat trong {inner * 100:F1} cm, nua be ngang {side * 100:F1} cm ({ring.Count} dinh)");
                }
            }
            // ---- close-ups
            var cam = Camera.main; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.82f, .84f, .8f); cam.fieldOfView = 30;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) { l.transform.rotation = Quaternion.LookRotation(new Vector3(-.3f, -.6f, .7f)); l.intensity = 1.1f; }
            const int W = 320, Hh = 320; var rt = new RenderTexture(W, Hh, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
            var bends = new[] { 0f, 60f, 100f, 130f }; var sheet = new Texture2D(W * 3, Hh * bends.Length, TextureFormat.RGB24, false);
            var m0 = M.rotation;
            for (int r = 0; r < bends.Length; r++)
            {
                M.rotation = Quaternion.AngleAxis(bends[r], n) * m0;
                foreach (var (sk, mf) in A.px) { sk.BakeMesh(mf.sharedMesh, false); mf.sharedMesh.RecalculateBounds(); mf.transform.SetPositionAndRotation(sk.transform.position, sk.transform.rotation); }
                ZZMocapSheet.Show(A, true); A.gun.SetActive(false); A.knife.SetActive(false);
                var f2 = (H.position - M.position).normalized; var back = (dU - f2).normalized; if (back.sqrMagnitude < .1f) back = -front;
                var views = new[] { n, back, -back + n * .3f };
                for (int c = 0; c < 3; c++)
                {
                    var dir = views[c].normalized; cam.transform.position = E + dir * .75f; cam.transform.LookAt(E, Vector3.up);
                    cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, Hh), c * W, (bends.Length - 1 - r) * Hh); RenderTexture.active = null;
                }
            }
            sheet.Apply(); Directory.CreateDirectory("Logs/ZZMocap"); File.WriteAllBytes("Logs/ZZMocap/elbow.jpg", sheet.EncodeToJPG(88));
            File.WriteAllText("Logs/ZZMocap/elbow.txt", log.ToString());
            EditorApplication.Exit(0);
        }
    }
}
