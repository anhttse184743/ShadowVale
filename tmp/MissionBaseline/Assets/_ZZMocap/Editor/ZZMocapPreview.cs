using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShadowVale.Editor
{
    // TAM (Claude 28/11): what the new Mixamo clips do, to pick the part each game clip uses. Row per clip, 10 even samples,
    // X Bot as sticks (right arm blue, left arm green), seen from the front-right. Log: length, right/left hand height above
    // the hips and the hands' gap at each sample. Output Logs/ZZMocap/preview.jpg / preview.txt. Delete after use.
    public static class ZZMocapPreview
    {
        public static readonly string[] Clips = { "H1_Pistol_Holster", "R1_Gun_Reload_Walk", "K1_Knife_Stab_Rear_Fore", "K2_Withdraw_Sword", "K3_Sheath_Sword", "J1_Pistol_Jump_Run", "T1_Throw_Standard", "T2_Grenade_Throw_Walk", "T3_Throw_Grenade_Crouch" };
        static readonly (string a, string b)[] Segs =
        {
            ("Hips","Spine"),("Spine","Spine1"),("Spine1","Spine2"),("Spine2","Neck"),("Neck","Head"),
            ("Spine2","LeftShoulder"),("LeftShoulder","LeftArm"),("LeftArm","LeftForeArm"),("LeftForeArm","LeftHand"),("LeftHand","LeftHandMiddle1"),
            ("Spine2","RightShoulder"),("RightShoulder","RightArm"),("RightArm","RightForeArm"),("RightForeArm","RightHand"),("RightHand","RightHandMiddle1"),
            ("Hips","LeftUpLeg"),("LeftUpLeg","LeftLeg"),("LeftLeg","LeftFoot"),("LeftFoot","LeftToeBase"),
            ("Hips","RightUpLeg"),("RightUpLeg","RightLeg"),("RightLeg","RightFoot"),("RightFoot","RightToeBase"),
        };
        public static void Run()
        {
            var log = new StringBuilder();
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab"));
            foreach (var mb in go.GetComponentsInChildren<Behaviour>(true)) if (!(mb is Animator)) mb.enabled = false;
            var an = go.GetComponentInChildren<Animator>(); an.enabled = false; var N = ZZMocapBuild.Make(an.transform, ""); go.SetActive(false);
            var sticks = new GameObject("sticks");
            Material Mat(Color c) { var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", c); return m; }
            var red = Mat(new Color(.8f, .25f, .2f)); var blue = Mat(new Color(.2f, .35f, .9f)); var green = Mat(new Color(.15f, .65f, .2f));
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * .5f; ground.GetComponent<Renderer>().sharedMaterial = Mat(new Color(.5f, .52f, .47f));
            var cam = Camera.main; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.85f, .86f, .82f); cam.fieldOfView = 30;
            const int W = 200, H = 260, S = 10; var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
            var sheet = new Texture2D(W * S, H * Clips.Length, TextureFormat.RGB24, false);
            for (int r = 0; r < Clips.Length; r++)
            {
                var s = ZZMocapBuild.Load(Clips[r], N); var X = s.X; float k = s.hipK;
                log.AppendLine($"{Clips[r]}: {s.len:F2} s, di chuyen {s.travel.magnitude * k:F2} m");
                for (int c = 0; c < S; c++)
                {
                    float t = s.len * c / (S - 1); s.clip.SampleAnimation(s.go, t);
                    foreach (Transform tr in sticks.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(tr.gameObject);
                    var h0 = X.b["Hips"].position; Vector3 P(string n) => (X.b[n].position - new Vector3(h0.x, 0, h0.z)) * k;
                    foreach (var (a, b) in Segs)
                    {
                        if (!X.b.ContainsKey(a) || !X.b.ContainsKey(b)) continue; Vector3 p = P(a), q = P(b);
                        var mat = b.StartsWith("Right") && (b.Contains("Arm") || b.Contains("Hand")) ? blue : b.StartsWith("Left") && (b.Contains("Arm") || b.Contains("Hand")) ? green : red;
                        var cy = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(cy.GetComponent<Collider>()); cy.transform.SetParent(sticks.transform);
                        cy.transform.position = (p + q) / 2; cy.transform.up = (q - p).normalized; cy.transform.localScale = new Vector3(.04f, (q - p).magnitude / 2, .04f); cy.GetComponent<Renderer>().sharedMaterial = mat;
                    }
                    var hp = P("Hips"); var focus = new Vector3(0, .85f, 0);
                    cam.transform.position = focus + new Vector3(.7f, .2f, 1f).normalized * 4.3f; cam.transform.LookAt(focus);
                    cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), c * W, (Clips.Length - 1 - r) * H); RenderTexture.active = null;
                    log.AppendLine($"  t {t:F2}: tay phai cao {(P("RightHand").y - hp.y) * 100,5:F0} cm, truoc {(P("RightHand").z - hp.z) * 100,5:F0}, ngang {(P("RightHand").x - hp.x) * 100,5:F0} | tay trai cao {(P("LeftHand").y - hp.y) * 100,5:F0}, truoc {(P("LeftHand").z - hp.z) * 100,5:F0} | hai tay cach {(P("RightHand") - P("LeftHand")).magnitude * 100,4:F0} cm | hong cao {hp.y * 100:F0}");
                }
                Object.DestroyImmediate(s.go);
            }
            sheet.Apply(); Directory.CreateDirectory("Logs/ZZMocap"); File.WriteAllBytes("Logs/ZZMocap/preview.jpg", sheet.EncodeToJPG(85)); File.WriteAllText("Logs/ZZMocap/preview.txt", log.ToString());
            EditorApplication.Exit(0);
        }
    }
}
