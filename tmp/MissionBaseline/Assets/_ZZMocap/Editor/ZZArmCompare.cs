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
    // TAM (Claude 28/11): arms side by side for the director's complaint ("tay khong giong mau Mixamo, khuyu khong ra khuyu").
    // Row per move, same phase: X Bot (Mixamo sample, sticks scaled to Nam) | Nam old game clip (V3) | Nam mocap v2 |
    // Nam mocap v2 + elbow re-weight (both elbows; trial on a mesh copy) | side: X Bot | side: mocap v2 + elbow.
    // Output Logs/ZZMocap/arms.jpg. Delete after use.
    public static class ZZArmCompare
    {
        static readonly (string id, string src, float ph)[] Rows =
        {
            ("knife_run", "R1_Running", .3f), ("knife_crouch", "D3_Sneaking_Forward", .3f), ("pistol_aim", "S3_Pistol_Walk", .25f),
            ("pistol_walk", "S3_Pistol_Walk", .25f), ("knife_idle", "D4_Fighting_Idle", .4f),
        };
        static readonly (string a, string b)[] Segs =
        {
            ("Hips","Spine"),("Spine","Spine1"),("Spine1","Spine2"),("Spine2","Neck"),("Neck","Head"),
            ("Spine2","LeftShoulder"),("LeftShoulder","LeftArm"),("LeftArm","LeftForeArm"),("LeftForeArm","LeftHand"),("LeftHand","LeftHandMiddle1"),
            ("Spine2","RightShoulder"),("RightShoulder","RightArm"),("RightArm","RightForeArm"),("RightForeArm","RightHand"),("RightHand","RightHandMiddle1"),
            ("Hips","LeftUpLeg"),("LeftUpLeg","LeftLeg"),("LeftLeg","LeftFoot"),("LeftFoot","LeftToeBase"),
            ("Hips","RightUpLeg"),("RightUpLeg","RightLeg"),("RightLeg","RightFoot"),("RightFoot","RightToeBase"),
        };
        static readonly string[] Fore = { "ForeArm", "ForeArmTwist1", "ForeArmTwist2" };

        /// <summary>Elbow re-weight on a copy of the body mesh: back of the elbow switches over ~4 cm, the crease over ~8 cm.</summary>
        public static int Reweight(ZZMocapSheet.Actor a, string side)
        {
            int total = 0;
            foreach (var sk in a.px.Select(p => p.s).Where(s => s.bones.Any(b => b != null && b.name == side + "ForeArm"))) total += Reweight(a, sk, side);
            return total;
        }
        public static bool DryCopy; public static int Big; public static StringBuilder Note = new();
        static int Reweight(ZZMocapSheet.Actor a, SkinnedMeshRenderer sk, string side)
        {
            Transform U = a.b[side + "Arm"], M = a.b[side + "ForeArm"], H = a.b[side + "Hand"];
            Vector3 dU = (M.position - U.position).normalized, dF = (H.position - M.position).normalized, E = M.position;
            var axis = (dU + dF).normalized; var front = Vector3.ProjectOnPlane(dF - dU, axis).normalized;
            var mesh = sk.sharedMesh.name.EndsWith(" fix") ? sk.sharedMesh : Object.Instantiate(sk.sharedMesh); mesh.name = sk.sharedMesh.name.Replace(" fix", "") + " fix";
            var names = sk.bones.Select(b => b ? b.name : "").ToArray(); int iU = System.Array.IndexOf(names, side + "Arm"), iF = System.Array.IndexOf(names, side + "ForeArm");
            var fore = Fore.Select(f => side + f).ToArray();
            var rest = new Mesh(); sk.BakeMesh(rest, true); var vs = rest.vertices;
            // every influence of every vertex (the mesh has more than 4 on some; the 4-weight API would drop them)
            var per = mesh.GetBonesPerVertex().ToArray(); var all = mesh.GetAllBoneWeights().ToArray();
            var lists = new List<BoneWeight1>[vs.Length]; int at = 0;
            for (int i = 0; i < vs.Length; i++) { lists[i] = new List<BoneWeight1>(); for (int k = 0; k < per[i]; k++) lists[i].Add(all[at++]); }
            int changed = 0;
            for (int i = 0; i < vs.Length; i++)
            {
                var d = sk.transform.TransformPoint(vs[i]) - E; if (DryCopy || d.magnitude > .2f) continue;
                var L = lists[i]; float wu = 0, wf = 0;
                foreach (var w in L) { if (w.boneIndex == iU) wu += w.weight; else if (fore.Contains(names[w.boneIndex])) wf += w.weight; }
                float tot = wu + wf; if (tot < .05f) continue;
                float t = Vector3.Dot(d, axis); if (Mathf.Abs(t) > .12f) continue;
                float q = Mathf.Clamp(Vector3.Dot(d, front) / .06f, -1, 1), f01 = (q + 1) / 2;
                float half = Mathf.Lerp(.02f, .04f, f01), c = Mathf.Lerp(.005f, 0f, f01);
                float share = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(c - half, c + half, t));
                float nu = tot * (1 - share), nf = tot * share;
                var outL = new List<BoneWeight1>();
                foreach (var w in L)
                {
                    if (w.boneIndex == iU) continue;
                    if (fore.Contains(names[w.boneIndex])) { if (wf > 0) outL.Add(new BoneWeight1 { boneIndex = w.boneIndex, weight = w.weight / wf * nf }); continue; }
                    outL.Add(w);
                }
                if (wf <= 0 && nf > 0) outL.Add(new BoneWeight1 { boneIndex = iF, weight = nf });
                if (nu > 0) outL.Add(new BoneWeight1 { boneIndex = iU, weight = nu });
                outL.RemoveAll(w => w.weight <= 1e-5f); float sum = outL.Sum(w => w.weight);
                float oldShare = wf / tot; if (Mathf.Abs(share - oldShare) > .3f) { Big++; if (Big <= 12) Note.AppendLine($"  v{i} t {t * 100:F1} q {q:F2} cu {oldShare:F2} moi {share:F2} anh huong {L.Count}: {string.Join(",", L.Select(w => names[w.boneIndex] + ":" + w.weight.ToString("F2")))}"); }
                lists[i] = outL.Select(w => new BoneWeight1 { boneIndex = w.boneIndex, weight = w.weight / sum }).OrderByDescending(w => w.weight).ToList();
                changed++;
            }
            var nPer = new Unity.Collections.NativeArray<byte>(lists.Select(l => (byte)l.Count).ToArray(), Unity.Collections.Allocator.Temp);
            var nAll = new Unity.Collections.NativeArray<BoneWeight1>(lists.SelectMany(l => l).ToArray(), Unity.Collections.Allocator.Temp);
            mesh.SetBoneWeights(nPer, nAll); nPer.Dispose(); nAll.Dispose();
            sk.sharedMesh = mesh; return changed;
        }

        public static void Run()
        {
            var log = new StringBuilder();
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var v3 = AssetDatabase.LoadAssetAtPath<NamMotionData>("Assets/_Project/Map01/Resources/Characters/NamMotionV3.asset");
            var mc = AssetDatabase.LoadAssetAtPath<NamMotionData>("Assets/_ZZMocap/NamMotionMocap.asset");
            var old = ZZMocapSheet.MakeActor(v3, Vector3.zero); var neu = ZZMocapSheet.MakeActor(mc, Vector3.zero); var fix = ZZMocapSheet.MakeActor(mc, Vector3.zero);
            log.AppendLine($"lam lai trong luong khuyu: phai {Reweight(fix, "Right")}, trai {Reweight(fix, "Left")} dinh");
            // X Bot sources (generic copies) and a Nam rig for the scale
            var N = ZZMocapBuild.Make(neu.go.GetComponentInChildren<Animator>().transform, "");
            var src = Rows.Select(r => r.src).Distinct().ToDictionary(s => s, s => ZZMocapBuild.Load(s, N));
            var sticks = new GameObject("sticks"); var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.SetColor("_BaseColor", new Color(.85f, .25f, .2f));
            void Stick(ZZMocapBuild.Source s, Vector3 at)
            {
                foreach (Transform t in sticks.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(t.gameObject);
                var X = s.X; var k = s.hipK; var h0 = X.b["Hips"].position; Vector3 P(string n) => at + (X.b[n].position - new Vector3(h0.x, 0, h0.z)) * k;
                foreach (var (a, b) in Segs)
                {
                    if (!X.b.ContainsKey(a) || !X.b.ContainsKey(b)) continue; Vector3 p = P(a), q = P(b);
                    var cy = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(cy.GetComponent<Collider>()); cy.transform.SetParent(sticks.transform);
                    cy.transform.position = (p + q) / 2; cy.transform.up = (q - p).normalized; cy.transform.localScale = new Vector3(.035f, (q - p).magnitude / 2, .035f); cy.GetComponent<Renderer>().sharedMaterial = mat;
                    var sp = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(sp.GetComponent<Collider>()); sp.transform.SetParent(sticks.transform);
                    sp.transform.position = q; sp.transform.localScale = Vector3.one * .055f; sp.GetComponent<Renderer>().sharedMaterial = mat;
                }
            }
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * .5f;
            var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(.45f, .47f, .42f)); ground.GetComponent<Renderer>().sharedMaterial = gm;
            var cam = Camera.main; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.80f, .82f, .78f); cam.fieldOfView = 30;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) { l.transform.rotation = Quaternion.LookRotation(new Vector3(-.3f, -.7f, -.6f)); l.intensity = 1.2f; }
            const int W = 280, Hh = 380; var rt = new RenderTexture(W, Hh, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
            var sheet = new Texture2D(W * 6, Hh * Rows.Length, TextureFormat.RGB24, false);
            var front3 = new Vector3(.55f, .15f, 1f).normalized; var side = new Vector3(1f, .1f, 0).normalized;
            for (int r = 0; r < Rows.Length; r++)
            {
                var (id, sn, ph) = Rows[r]; var s = src[sn]; s.clip.SampleAnimation(s.go, ph * s.len);
                var cOld = v3.Find(id); var cNew = mc.Find(id);
                for (int col = 0; col < 6; col++)
                {
                    foreach (var a in new[] { old, neu, fix }) ZZMocapSheet.Show(a, false); sticks.SetActive(false);
                    Vector3 focus;
                    if (col == 0 || col == 4) { sticks.SetActive(true); Stick(s, Vector3.zero); focus = new Vector3(0, s.X.b["Hips"].position.y * s.hipK * .82f, 0); }
                    else
                    {
                        var act = col == 1 ? old : col == 2 ? neu : fix; var c = col == 1 ? cOld : cNew;
                        ZZMocapSheet.Pose(act, c, Mathf.Lerp(c.start, c.end, ph)); ZZMocapSheet.Show(act, true);
                        var hp = act.b["Hips"].position; focus = new Vector3(hp.x, hp.y * .82f, hp.z);
                    }
                    var dir = col >= 4 ? side : front3; cam.transform.position = focus + dir * 4.2f; cam.transform.LookAt(focus);
                    cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, Hh), col * W, (Rows.Length - 1 - r) * Hh); RenderTexture.active = null;
                }
            }
            sheet.Apply(); Directory.CreateDirectory("Logs/ZZMocap"); File.WriteAllBytes("Logs/ZZMocap/arms.jpg", sheet.EncodeToJPG(86));
            File.WriteAllText("Logs/ZZMocap/arms.txt", log.ToString());
            foreach (var s in src.Values) Object.DestroyImmediate(s.go);
            EditorApplication.Exit(0);
        }
    }
}
