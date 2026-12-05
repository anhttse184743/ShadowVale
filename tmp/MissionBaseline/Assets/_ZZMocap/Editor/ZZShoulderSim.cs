using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowVale.Editor
{
    // TAM (Claude 28/11): why the shoulder opening looks wrong after putting Mixamo clips on Nam. The same frames are put on
    // Nam two ways and compared bone by bone with the X Bot:
    //   H = Unity Humanoid (muscles; Nam's avatar takes his own rest - not a true T-pose - as zero),
    //   D = bone directions: each Nam bone is first turned onto the X Bot's rest direction, then takes the X Bot bone's
    //       world turn from its rest (feet: toe-out only). Delete after use.
    public static class ZZShoulderSim
    {
        const string Src = "Assets/_ZZMocap/src", Gen = "Assets/_ZZMocap/gen";
        static readonly (string clip, float t)[] Shots = { ("S1_Pistol_Idle", .3f), ("S3_Pistol_Walk", .25f), ("S4_Pistol_Run", .3f), ("D4_Fighting_Idle", .4f), ("D1_Sword_And_Shield_Walk", .3f), ("D3_Sneaking_Forward", .3f) };
        static readonly string[] Sides = { "Left", "Right" };
        static readonly Dictionary<string, string> ChildOf = new() { { "Hips", "Spine" }, { "Spine2", "Neck" }, { "LeftHand", "LeftHandMiddle1" }, { "RightHand", "RightHandMiddle1" } };

        sealed class Rig
        {
            public Transform root; public Dictionary<string, Transform> b; public Dictionary<string, (Vector3 p, Quaternion r)> restLocal = new();
            public Dictionary<string, Quaternion> restWorld = new(); public Dictionary<string, Vector3> restPos = new();
            public void Rest() { foreach (var kv in restLocal) b[kv.Key].SetLocalPositionAndRotation(kv.Value.p, kv.Value.r); }
        }
        static Rig Make(Transform top, string prefix)
        {
            var r = new Rig { root = top, b = new() };
            foreach (var t in top.GetComponentsInChildren<Transform>(true)) { string n = prefix.Length > 0 && t.name.StartsWith(prefix) ? t.name.Substring(prefix.Length) : t.name; if (!r.b.ContainsKey(n)) r.b[n] = t; }
            foreach (var kv in r.b) { r.restLocal[kv.Key] = (kv.Value.localPosition, kv.Value.localRotation); r.restWorld[kv.Key] = kv.Value.rotation; r.restPos[kv.Key] = kv.Value.position; }
            return r;
        }
        static string Child(Rig r, string n)
        {
            if (ChildOf.TryGetValue(n, out var c) && r.b.ContainsKey(c)) return c;
            var t = r.b[n]; if (t.childCount == 0) return null;
            foreach (Transform k in t) { string kn = r.b.First(kv => kv.Value == k).Key; if (!kn.Contains("Twist")) return kn; }
            return null;
        }
        static Vector3 Dir(Rig r, string n, bool rest)
        {
            var c = Child(r, n); if (c == null) return Vector3.zero;
            return rest ? (r.restPos[c] - r.restPos[n]).normalized : (r.b[c].position - r.b[n].position).normalized;
        }

        public static void Run()
        {
            var log = new StringBuilder();
            Directory.CreateDirectory(Gen);
            foreach (var s in Shots)
            {
                string g = $"{Gen}/{s.clip}.fbx";
                if (!File.Exists(g)) { File.Copy($"{Src}/{s.clip}.fbx", g); AssetDatabase.ImportAsset(g, ImportAssetOptions.ForceSynchronousImport); }
                var mi = (ModelImporter)AssetImporter.GetAtPath(g);
                if (mi.animationType != ModelImporterAnimationType.Generic) { mi.animationType = ModelImporterAnimationType.Generic; mi.SaveAndReimport(); }
            }
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab");
            GameObject NewNam()
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (var mb in go.GetComponentsInChildren<Behaviour>(true)) if (!(mb is Animator)) mb.enabled = false;
                go.GetComponentInChildren<Animator>().enabled = false; return go;
            }
            var namH = NewNam(); var namD = NewNam();
            var aH = namH.GetComponentInChildren<Animator>(); var hH = new HumanPoseHandler(aH.avatar, aH.transform);
            var RH = Make(aH.transform, ""); var RD = Make(namD.GetComponentInChildren<Animator>().transform, "");
            var twH = namH.GetComponentInChildren<ShadowVale.Gameplay.Player.ForearmTwist>(true); var twD = namD.GetComponentInChildren<ShadowVale.Gameplay.Player.ForearmTwist>(true);

            // ---- Nam's rest against a true T-pose ----
            log.AppendLine("== Tu the nghi cua Nam (avatar lay lam 0) so voi chu T that ==");
            foreach (var s in Sides)
            {
                float sx = s == "Left" ? -1 : 1;
                foreach (var n in new[] { "Shoulder", "Arm", "ForeArm", "Hand" })
                {
                    var d = Dir(RD, s + n, true);
                    log.AppendLine($"  {s}{n}: xuong {Mathf.Asin(-d.y) * Mathf.Rad2Deg:F1} do, ra truoc {Mathf.Asin(d.z) * Mathf.Rad2Deg:F1} do (chu T: 0 / 0)");
                }
            }
            var mats = new Dictionary<Color, Material>();
            Material M(Color c) { if (!mats.TryGetValue(c, out var m)) { m = new Material(Shader.Find("Hidden/Internal-Colored")); m.SetColor("_Color", c); m.SetInt("_ZTest", (int)CompareFunction.Always); m.SetInt("_Cull", 0); m.renderQueue = 4000; mats[c] = m; } return m; }
            var stickParent = new GameObject("sticks");
            void Stick(Rig r, Vector3 offset, float scale, Vector3 pivot, Color col, float w)
            {
                foreach (var n in r.b.Keys.Where(k => !k.Contains("Twist") && !k.Contains("Thumb") && !k.Contains("Index") && !k.Contains("Middle") && !k.Contains("Ring") && !k.Contains("Pinky") && !k.EndsWith("_end") && !k.EndsWith("_End") && k != "root" && r.b[k] != r.root))
                {
                    var c = Child(r, n); if (c == null || !r.b.ContainsKey(c)) continue;
                    Vector3 p0 = pivot + (r.b[n].position - pivot) * scale + offset, p1 = pivot + (r.b[c].position - pivot) * scale + offset;
                    var cy = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(cy.GetComponent<Collider>()); cy.transform.SetParent(stickParent.transform);
                    cy.transform.position = (p0 + p1) / 2; cy.transform.up = (p1 - p0).normalized; cy.transform.localScale = new Vector3(w, (p1 - p0).magnitude / 2, w);
                    cy.GetComponent<Renderer>().sharedMaterial = M(col);
                    var sp = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(sp.GetComponent<Collider>()); sp.transform.SetParent(stickParent.transform);
                    sp.transform.position = p0; sp.transform.localScale = Vector3.one * w * 1.8f; sp.GetComponent<Renderer>().sharedMaterial = M(col);
                }
            }
            void ClearSticks() { foreach (Transform t in stickParent.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(t.gameObject); }

            // ---- per clip ----
            var cam = Camera.main; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.80f, .82f, .78f); cam.fieldOfView = 30;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) { l.transform.rotation = Quaternion.LookRotation(new Vector3(-.3f, -.7f, -.6f)); l.intensity = 1.2f; }
            var bakeH = Bakers(namH); var bakeD = Bakers(namD);
            const int W = 300, Hh = 420; var rt = new RenderTexture(W, Hh, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
            var sheet = new Texture2D(W * 6, Hh * Shots.Length, TextureFormat.RGB24, false);
            var parts = new[] { "Shoulder", "Arm", "ForeArm", "Hand" };
            var sum = new Dictionary<string, (float h, float d, float hm, float dm, int n)>();
            var abd = new StringBuilder();
            for (int k = 0; k < Shots.Length; k++)
            {
                var (clipName, tShot) = Shots[k];
                var hum = AssetDatabase.LoadAllAssetsAtPath($"{Src}/{clipName}.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
                var genAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Gen}/{clipName}.fbx");
                var gen = AssetDatabase.LoadAllAssetsAtPath($"{Gen}/{clipName}.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
                var xGo = (GameObject)Object.Instantiate(genAsset); xGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                // the X Bot's true T-pose: the skeleton its Humanoid avatar was built on (a clip FBX's node pose is a clip frame)
                var skel = ((ModelImporter)AssetImporter.GetAtPath($"{Src}/{clipName}.fbx")).humanDescription.skeleton;
                var xNodes = xGo.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                foreach (var sb in skel) if (xNodes.TryGetValue(sb.name, out var tr) && tr != xGo.transform) tr.SetLocalPositionAndRotation(sb.position, sb.rotation);
                var X = Make(xGo.transform, "mixamorig:");
                // the X Bot's rest = the FBX's node pose (Mixamo T-pose)
                var corr = new Dictionary<string, Quaternion>();
                foreach (var n in RD.b.Keys.Where(X.b.ContainsKey))
                {
                    Vector3 dn = Dir(RD, n, true), dx = Dir(X, n, true);
                    if (dn == Vector3.zero || dx == Vector3.zero) { corr[n] = Quaternion.identity; continue; }
                    if (n.EndsWith("Foot") || n.EndsWith("ToeBase")) { dn.y = 0; dx.y = 0; }
                    corr[n] = Quaternion.FromToRotation(dn, dx);
                }
                if (k == 0)
                {
                    float hk = RD.restPos["Hips"].y / X.restPos["Hips"].y;
                    string Lx(Rig r, string a, string b, float sc) => ((r.restPos[b] - r.restPos[a]).magnitude * sc * 100).ToString("F1");
                    log.AppendLine($"== Ti le (cm; X Bot phong theo chieu cao hong Nam, he so {hk:F3}) ==");
                    foreach (var (nm, a, b2) in new[] { ("vai-vai (khop canh tay)", "LeftArm", "RightArm"), ("xuong don trai", "LeftShoulder", "LeftArm"), ("goc co-hong", "Hips", "Neck"), ("canh tay tren", "LeftArm", "LeftForeArm"), ("cang tay", "LeftForeArm", "LeftHand"), ("ban tay (co tay-dot giua)", "LeftHand", "LeftHandMiddle1"), ("dui", "LeftUpLeg", "LeftLeg"), ("cang chan", "LeftLeg", "LeftFoot") })
                        log.AppendLine($"  {nm}: X Bot {Lx(X, a, b2, hk)} | Nam {Lx(RD, a, b2, 1)}");
                    log.AppendLine("== Chu T cua X Bot ==");
                    foreach (var s in Sides) foreach (var n in parts) { var d = Dir(X, s + n, true); log.AppendLine($"  {s}{n}: xuong {Mathf.Asin(-d.y) * Mathf.Rad2Deg:F1}, ra truoc {Mathf.Asin(d.z) * Mathf.Rad2Deg:F1}"); }
                    foreach (var s in Sides) foreach (var n in parts) log.AppendLine($"  quay de Nam ve chu T X Bot: {s}{n} {Quaternion.Angle(Quaternion.identity, corr[s + n]):F1} do");
                }
                float hipK = RD.restPos["Hips"].y / X.restPos["Hips"].y;
                var order = RD.b.Keys.OrderBy(n => Depth(RD.b[n])).ToList();
                void PoseD(float t)
                {
                    gen.SampleAnimation(xGo, t); RD.Rest();
                    foreach (var n in order)
                    {
                        if (!X.b.ContainsKey(n) || n.Contains("Twist")) continue;
                        var Dx = X.b[n].rotation * Quaternion.Inverse(X.restWorld[n]);
                        RD.b[n].rotation = Dx * corr[n] * RD.restWorld[n];
                    }
                    RD.b["Hips"].position = RD.restPos["Hips"] + hipK * (X.b["Hips"].position - X.restPos["Hips"]);
                    twD?.Apply();
                }
                void PoseH(float t) { RH.Rest(); var p = At(hum, t); hH.SetHumanPose(ref p); twH?.Apply(); }
                // whole clip: bone direction error against the X Bot, and the shoulder opening (upper arm to trunk)
                int N = Mathf.Max(2, Mathf.RoundToInt(hum.length * 30));
                float gapX = 0, gapH = 0, gapD = 0;
                float[] abX = new float[2], abHs = new float[2], abDs = new float[2];
                for (int i = 0; i < N; i++)
                {
                    float t = hum.length * i / N; PoseD(t); PoseH(t);
                    // H travels with its body position; compare directions only
                    for (int si = 0; si < 2; si++)
                    {
                        string s = Sides[si];
                        foreach (var n in parts)
                        {
                            var dx = Dir(X, s + n, false); float eh = Vector3.Angle(Dir(RH, s + n, false), dx), ed = Vector3.Angle(Dir(RD, s + n, false), dx);
                            sum.TryGetValue(s + n, out var a); sum[s + n] = (a.h + eh, a.d + ed, Mathf.Max(a.hm, eh), Mathf.Max(a.dm, ed), a.n + 1);
                        }
                        float Ab(Rig r) { var trunk = (r.b["Neck"].position - r.b["Hips"].position).normalized; return Vector3.Angle(-trunk, Dir(r, s + "Arm", false)); }
                        if (si == 0) { gapX += (X.b["LeftHand"].position - X.b["RightHand"].position).magnitude * hipK / N; gapH += (RH.b["LeftHand"].position - RH.b["RightHand"].position).magnitude / N; gapD += (RD.b["LeftHand"].position - RD.b["RightHand"].position).magnitude / N; }
                        abX[si] += Ab(X) / N; abHs[si] += Ab(RH) / N; abDs[si] += Ab(RD) / N;
                    }
                }
                abd.AppendLine($"  {clipName}: do mo vai (canh tay tren so voi than, 0 = buong sat than) trai X {abX[0]:F1} | H {abHs[0]:F1} | D {abDs[0]:F1}; phai X {abX[1]:F1} | H {abHs[1]:F1} | D {abDs[1]:F1}; hai ban tay cach nhau X(theo co Nam) {gapX * 100:F1} cm | H {gapH * 100:F1} | D {gapD * 100:F1}");
                // pictures at the shot time: front and side; columns X | H | D
                float ts = hum.length * tShot; PoseD(ts); PoseH(ts);
                Bake(bakeH); Bake(bakeD);
                for (int v = 0; v < 2; v++)
                    for (int c = 0; c < 3; c++)
                    {
                        ClearSticks();
                        SetActive(bakeH, c == 1); SetActive(bakeD, c == 2);
                        Rig R = c == 0 ? X : c == 1 ? RH : RD;
                        var hp = R.b["Hips"].position;
                        var xh = X.b["Hips"].position;
                        if (c == 0) Stick(X, Vector3.zero, 1, xh, new Color(.15f, .15f, .15f), .035f);
                        else Stick(X, hp - xh, hipK, xh, new Color(.9f, .1f, .1f), .018f);   // the X Bot's pose drawn over Nam (red), scaled to his hips
                        var nk = R.b["Neck"].position;
                        var focus = v == 0 ? nk + Vector3.down * .22f : new Vector3(hp.x, hp.y + .25f, hp.z);
                        var dir = v == 0 ? new Vector3(0, .08f, 1f).normalized : new Vector3(1f, .05f, 0).normalized;
                        cam.transform.position = focus + dir * (v == 0 ? 2.3f : 4.6f); cam.transform.LookAt(focus);
                        cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, Hh), (v * 3 + c) * W, (Shots.Length - 1 - k) * Hh); RenderTexture.active = null;
                    }
                Object.DestroyImmediate(xGo);
            }
            ClearSticks();
            log.AppendLine("== Lech huong xuong so voi X Bot, ca clip (do): trung binh / lon nhat ==");
            foreach (var kv in sum) log.AppendLine($"  {kv.Key}: Humanoid {kv.Value.h / kv.Value.n:F1} / {kv.Value.hm:F1}   theo huong xuong {kv.Value.d / kv.Value.n:F1} / {kv.Value.dm:F1}");
            log.AppendLine("== Do mo vai trung binh ca clip ==").Append(abd);
            sheet.Apply(); Directory.CreateDirectory("Logs/ZZMocap"); File.WriteAllBytes("Logs/ZZMocap/vai_so_sanh.jpg", sheet.EncodeToJPG(85));
            File.WriteAllText("Logs/ZZMocap/vai.txt", log.ToString());
            hH.Dispose(); EditorApplication.Exit(0);
        }
        static int Depth(Transform t) { int d = 0; while (t.parent) { d++; t = t.parent; } return d; }
        static (SkinnedMeshRenderer s, MeshFilter mf)[] Bakers(GameObject g) => g.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled && s.gameObject.activeInHierarchy).Select(s =>
        { var p = new GameObject(s.name + " baked"); var mf = p.AddComponent<MeshFilter>(); mf.sharedMesh = new Mesh(); p.AddComponent<MeshRenderer>().sharedMaterials = s.sharedMaterials; s.forceRenderingOff = true; return (s, mf); }).ToArray();
        static void Bake((SkinnedMeshRenderer s, MeshFilter mf)[] px) { foreach (var (sk, mf) in px) { sk.BakeMesh(mf.sharedMesh, false); mf.sharedMesh.RecalculateBounds(); mf.transform.SetPositionAndRotation(sk.transform.position, sk.transform.rotation); } }
        static void SetActive((SkinnedMeshRenderer s, MeshFilter mf)[] px, bool on) { foreach (var (_, mf) in px) mf.gameObject.SetActive(on); }
        static HumanPose At(AnimationClip c, float t)
        {
            var all = AnimationUtility.GetCurveBindings(c).Where(b => b.type == typeof(Animator)).ToDictionary(b => b.propertyName, b => b);
            float G(string n) => all.TryGetValue(n, out var b) ? AnimationUtility.GetEditorCurve(c, b).Evaluate(t) : 0;
            var p = new HumanPose { muscles = new float[HumanTrait.MuscleCount] };
            p.bodyPosition = new Vector3(G("RootT.x"), G("RootT.y"), G("RootT.z"));
            p.bodyRotation = new Quaternion(G("RootQ.x"), G("RootQ.y"), G("RootQ.z"), G("RootQ.w")).normalized;
            for (int i = 0; i < HumanTrait.MuscleCount; i++)
            {
                var m = System.Text.RegularExpressions.Regex.Match(HumanTrait.MuscleName[i], @"^(Left|Right) (Thumb|Index|Middle|Ring|Little) (.+)$");
                p.muscles[i] = G(m.Success ? $"{m.Groups[1].Value}Hand.{m.Groups[2].Value}.{m.Groups[3].Value}" : HumanTrait.MuscleName[i]);
            }
            return p;
        }
    }
}
