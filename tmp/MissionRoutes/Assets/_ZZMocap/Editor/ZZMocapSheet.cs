using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShadowVale.Map01;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShadowVale.Editor
{
    // TAM (Claude 28/11): stills of the mocap build. Row per clip: old V3 (3/4) | new at 4 phases (3/4) | new side. Delete after use.
    public static class ZZMocapSheet
    {
        public sealed class Actor
        {
            public GameObject go; public Dictionary<string, Transform> b; public Transform hand; public GameObject gun, knife; public NamMotionData d;
            public (SkinnedMeshRenderer s, MeshFilter mf)[] px;
        }
        public static Actor MakeActor(NamMotionData d, Vector3 at)
        {
            var a = new Actor { d = d };
            a.go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab"));
            a.go.transform.SetPositionAndRotation(at, Quaternion.identity);
            foreach (var mb in a.go.GetComponentsInChildren<Behaviour>(true)) if (!(mb is Animator)) mb.enabled = false;
            var an = a.go.GetComponentInChildren<Animator>(); an.enabled = false;
            a.b = an.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            a.hand = a.b["RightHand"];
            a.gun = (GameObject)Object.Instantiate(Resources.Load<Map01PistolAnimationData>("Weapons/K54V12").prefab, a.hand, false);
            a.knife = (GameObject)Object.Instantiate(d.FindProp("Knife").prefab, a.hand, false);
            foreach (var r in a.go.GetComponentsInChildren<Renderer>(true)) if (r.GetComponentInParent<ShadowVale.Gameplay.Combat.Weapon>(true) != null && !r.transform.IsChildOf(a.gun.transform) && !r.transform.IsChildOf(a.knife.transform)) r.enabled = false;
            a.px = a.go.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled && s.gameObject.activeInHierarchy).Select(s =>
            { var p = new GameObject(s.name + " baked"); var mf = p.AddComponent<MeshFilter>(); mf.sharedMesh = new Mesh(); p.AddComponent<MeshRenderer>().sharedMaterials = s.sharedMaterials; s.forceRenderingOff = true; return (s, mf); }).ToArray();
            return a;
        }
        public static void Pose(Actor a, NamMotionData.Clip c, float frame)
        {
            var d = a.d;
            for (int i = 0; i < d.bones.Length; i++) if (a.b.TryGetValue(d.bones[i].name, out var t)) d.bones[i].At(frame).Apply(t);
            var twist = a.go.GetComponentInChildren<ShadowVale.Gameplay.Player.ForearmTwist>(true);
            bool pistol = c.prop == "Pistol"; a.gun.SetActive(pistol); a.knife.SetActive(!pistol);
            var prop = d.FindProp(pistol ? "Pistol" : "Knife"); var root = pistol ? a.gun : a.knife;
            prop.root.At(frame).Apply(root.transform);
            if (!pistol) foreach (var part in prop.parts) { var t = root.transform.Find(part.track.name); if (t) part.track.At(frame).Apply(t); }
            foreach (var (sk, mf) in a.px) { sk.BakeMesh(mf.sharedMesh, false); mf.sharedMesh.RecalculateBounds(); mf.transform.SetPositionAndRotation(sk.transform.position, sk.transform.rotation); }
        }
        public static void Show(Actor a, bool on) { if (!on) { a.gun.SetActive(false); a.knife.SetActive(false); } foreach (var (_, mf) in a.px) mf.gameObject.SetActive(on); }

        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var v3 = AssetDatabase.LoadAssetAtPath<NamMotionData>("Assets/_Project/Map01/Resources/Characters/NamMotionV3.asset");
            var nw = AssetDatabase.LoadAssetAtPath<NamMotionData>("Assets/_ZZMocap/NamMotionMocap.asset");
            var A = MakeActor(v3, Vector3.zero); var B = MakeActor(nw, Vector3.zero);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * .5f;
            var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(.45f, .47f, .42f)); ground.GetComponent<Renderer>().sharedMaterial = gm;
            var cam = Camera.main; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.80f, .82f, .78f); cam.fieldOfView = 30;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) { l.transform.rotation = Quaternion.LookRotation(new Vector3(-.3f, -.7f, -.6f)); l.intensity = 1.2f; }
            var ids = ZZMocapBuild.Specs.Select(s => s.id).ToArray();
            const int W = 260, H = 360; var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
            var sheet = new Texture2D(W * 6, H * ids.Length, TextureFormat.RGB24, false);
            for (int k = 0; k < ids.Length; k++)
            {
                var cNew = nw.Find(ids[k]); var cOld = v3.Find(ids[k]);
                for (int col = 0; col < 6; col++)
                {
                    bool old = col == 0; if (old && cOld == null) continue;
                    var act = old ? A : B; var c = old ? cOld : cNew;
                    float ph = col == 0 ? .25f : col == 5 ? .25f : (col - 1) * .25f;
                    Show(A, false); Show(B, false);
                    Pose(act, c, Mathf.Lerp(c.start, c.end, ph)); Show(act, true);
                    var hp = act.b["Hips"].position; var focus = new Vector3(hp.x, hp.y * .82f, hp.z);
                    var dir = col == 5 ? new Vector3(1f, .1f, 0).normalized : new Vector3(.55f, .15f, 1f).normalized;
                    cam.transform.position = focus + dir * 4.2f; cam.transform.LookAt(focus);
                    cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), col * W, (ids.Length - 1 - k) * H); RenderTexture.active = null;
                }
            }
            sheet.Apply(); Directory.CreateDirectory("Logs/ZZMocap"); File.WriteAllBytes("Logs/ZZMocap/sheet.jpg", sheet.EncodeToJPG(85));
            EditorApplication.Exit(0);
        }
    }
}
