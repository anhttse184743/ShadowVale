using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ShadowVale.Map01.Tests
{
    // TAM (Claude 28/11): real-time video of the mocap K-54 / knife locomotion in the game. The sandbox map runs as in play,
    // Nam is driven by synthetic keys (W, Shift sprint, Ctrl crouch, right mouse aim); NamMotionRefresh is re-bound to the
    // mocap COPY of the motion data for the run only (nothing written to the game's assets). Every frame at 1/30 s game time:
    // game camera | side camera -> Logs/ZZMocap/video/*.jpg. Delete after use.
    public sealed class ZzMocapVideoTests : ForestSceneTestBase
    {
        const string Dir = "Logs/ZZMocap/video";
        static Map01Mission M => Object.FindFirstObjectByType<Map01Mission>();
        static NamMotionRefresh Motion => M.player.GetComponent<NamMotionRefresh>();
        static Keyboard keys; static Mouse mouse; static readonly HashSet<Key> held = new(); static Key tap = Key.None; static bool aim, shot;
        static void Pump()
        {
            if (keys == null) return;
            var k = new List<Key>(held); if (tap != Key.None) { k.Add(tap); tap = Key.None; }
            keys.MakeCurrent(); InputSystem.QueueStateEvent(keys, new KeyboardState(k.ToArray()));
            var ms = new MouseState(); if (aim) ms = ms.WithButton(MouseButton.Right); if (shot) { ms = ms.WithButton(MouseButton.Left); shot = false; }
            mouse.MakeCurrent(); InputSystem.QueueStateEvent(mouse, ms);
        }
        [TearDown] public void Release() { InputSystem.onBeforeUpdate -= Pump; if (keys != null && keys.added) InputSystem.RemoveDevice(keys); if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse); keys = null; mouse = null; held.Clear(); aim = false; shot = false; Time.captureDeltaTime = 0; }

        const int W = 960, H = 540;
        static StringBuilder log; static int frame; static string label = ""; static bool sideLeft; static RenderTexture rt; static Texture2D sheet; static Camera gameCam, side;
        static IEnumerator Rec(float seconds, string lbl)
        {
            label = lbl; int n = Mathf.RoundToInt(seconds * 30);
            for (int i = 0; i < n; i++)
            {
                yield return null;
                var p = M.player.position; var fw = M.player.forward;
                var right = Vector3.Cross(Vector3.up, fw).normalized;
                side.transform.position = p + right * (sideLeft ? -2.6f : 3.4f) + fw * (sideLeft ? 1.2f : .4f) + Vector3.up * 1.05f; side.transform.LookAt(p + Vector3.up * .85f);
                for (int c = 0; c < 2; c++)
                {
                    var cam = c == 0 ? gameCam : side; var prior = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prior;
                    RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), c * W, 0); RenderTexture.active = null;
                }
                sheet.Apply(); File.WriteAllBytes($"{Dir}/f{frame:D5}.jpg", sheet.EncodeToJPG(88));
                log.AppendLine($"{frame}	{label}	{Motion.MotionId}	{M.ModernPlayer.PlanarSpeed:F2}"); frame++;
            }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator RecordMocapLocomotion()
        {
            K54IntegrationTests.OpenSandbox(); yield return new EnterPlayMode(); yield return WaitForMap01Ready();
            var data = AssetDatabase.LoadAssetAtPath<NamMotionData>("Assets/_ZZMocap/NamMotionMocap.asset"); Assert.NotNull(data); Assert.NotNull(data.bones);
            foreach (var e in M.Enemies) { e.enabled = false; var a = e.GetComponent<NavMeshAgent>(); if (a != null) a.enabled = false; }
            M.ModernHealth.CinematicInvulnerable = true; M.GetComponent<Map01Rescue>().MarkIntroSeen(); M.Cinematic = false;
            Assert.NotNull(Motion);
            typeof(NamMotionRefresh).GetMethod("Bind", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Motion, new object[] { M, data });
            // a long checker floor (1 m squares) above the map, so speed and foot slide read against the ground
            var at = M.player.position; var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "mocap video floor";
            floor.transform.position = at + Vector3.up * 11.9f; floor.transform.localScale = new Vector3(400, .2f, 400);
            var tex = new Texture2D(2, 2) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            tex.SetPixels(new[] { new Color(.30f, .33f, .29f), new Color(.40f, .43f, .38f), new Color(.40f, .43f, .38f), new Color(.30f, .33f, .29f) }); tex.Apply();
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", new Vector2(200, 200)); mat.SetFloat("_Smoothness", .1f);
            floor.GetComponent<Renderer>().material = mat;
            PlaceNam(M, at + Vector3.up * 12.08f); yield return WaitGameSeconds(.5f);
            var elbow = M.player.gameObject.AddComponent<ZzElbowCorrective>(); Debug.Log("ZZELBOW " + elbow.Report);
            var routing = RouteInputToGame(); keys = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>(); InputSystem.onBeforeUpdate += Pump;
            Directory.CreateDirectory(Dir); foreach (var f in Directory.GetFiles(Dir, "*.jpg")) File.Delete(f);
            log = new StringBuilder(); frame = 0;
            rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; sheet = new Texture2D(W * 2, H, TextureFormat.RGB24, false);
            gameCam = M.gameCamera != null ? M.gameCamera : Camera.main; Assert.NotNull(gameCam, "game camera");
            side = new GameObject("mocap side camera").AddComponent<Camera>(); side.CopyFrom(gameCam); side.tag = "Untagged"; side.fieldOfView = 40; side.enabled = false;
            var bag = M.GetComponent<Map01Inventory>(); Assert.NotNull(bag, "bag"); Assert.NotNull(Motion, "motion"); Assert.NotNull(M.ModernPlayer, "player");
            Time.captureDeltaTime = 1f / 30;
            try
            {
                Assert.IsTrue(bag.Draw(Map01Inventory.Slot.Pistol)); yield return Rec(1.8f, "K-54: rut sung");
                yield return Rec(2f, "K-54: dung (S1)");
                tap = Key.R; yield return Rec(2.4f, "K-54: nap dan");
                aim = true; yield return Rec(2f, "K-54: dung ngam");
                shot = true; yield return Rec(1f, "K-54: ban");
                shot = true; yield return Rec(1.2f, "K-54: ban");
                aim = false; yield return Rec(1.4f, "K-54: ha sung");
                held.Add(Key.W); yield return Rec(4f, "K-54: di (S3 + tay S1)");
                tap = Key.LeftShift; yield return Rec(3.5f, "K-54: chay (S4)");
                tap = Key.LeftShift; yield return Rec(1.5f, "K-54: di");
                held.Remove(Key.W); yield return Rec(1.2f, "K-54: dung");
                tap = Key.LeftCtrl; yield return Rec(1.3f, "K-54: khom dung");
                held.Add(Key.W); yield return Rec(4.5f, "K-54: khom di (D3 + tay S1)");
                held.Remove(Key.W); yield return Rec(1f, "K-54: khom dung");
                aim = true; yield return Rec(2.5f, "K-54: quy ngam (S6)");
                shot = true; yield return Rec(1f, "K-54: ban khi quy");
                shot = true; yield return Rec(1.2f, "K-54: ban khi quy");
                aim = false; yield return Rec(1.5f, "K-54: dung day khom");
                tap = Key.LeftCtrl; yield return Rec(1f, "K-54: dung");
                aim = true; yield return Rec(1f, "K-54: ngam");
                held.Add(Key.W); yield return Rec(3.5f, "K-54: di ngam (S3)");
                held.Remove(Key.W); aim = false; yield return Rec(1.2f, "K-54: ha sung");
                Assert.IsTrue(bag.Draw(Map01Inventory.Slot.Knife)); yield return Rec(2.2f, "Dao: doi sang dao");
                yield return Rec(2f, "Dao: dung the thu (D4)");
                shot = true; yield return Rec(1.5f, "Dao: dam");
                shot = true; yield return Rec(1.5f, "Dao: dam");
                held.Add(Key.W); yield return Rec(4f, "Dao: di (S3 + tay D1)");
                tap = Key.LeftShift; yield return Rec(3.5f, "Dao: chay (Running)");
                tap = Key.LeftShift; yield return Rec(1.5f, "Dao: di");
                held.Remove(Key.W); yield return Rec(1.2f, "Dao: dung");
                tap = Key.LeftCtrl; yield return Rec(1.3f, "Dao: khom dung");
                held.Add(Key.W); yield return Rec(4.5f, "Dao: khom di (D3)");
                held.Remove(Key.W); yield return Rec(1.2f, "Dao: khom dung");
            }
            finally
            {
                Time.captureDeltaTime = 0; File.WriteAllText($"{Dir}/frames.tsv", log.ToString());
                InputSystem.onBeforeUpdate -= Pump; RestoreInputRouting(routing);
            }
            yield return new ExitPlayMode();
        }

        // TAM (Claude 29/11): the director-approved Blender K-54 set (Isosceles stand/fire/lower/raise, v4 locomotion, one-handed
        // standing idle) from the COPY Assets/_ZZMocap/NamMotionBlender.asset, real time, game camera | side camera.
        [UnityTest, Timeout(900000)]
        public IEnumerator RecordBlenderK54()
        {
            K54IntegrationTests.OpenSandbox(); yield return new EnterPlayMode(); yield return WaitForMap01Ready();
            var data = AssetDatabase.LoadAssetAtPath<NamMotionData>("Assets/_Project/Map01/Resources/Characters/NamMotionV3.asset");   // 29/11: the real game data now Assert.NotNull(data); Assert.NotNull(data.bones);
            foreach (var e in M.Enemies) { e.enabled = false; var a = e.GetComponent<NavMeshAgent>(); if (a != null) a.enabled = false; }
            M.ModernHealth.CinematicInvulnerable = true; M.GetComponent<Map01Rescue>().MarkIntroSeen(); M.Cinematic = false;
            typeof(NamMotionRefresh).GetMethod("Bind", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Motion, new object[] { M, data });
            var at = M.player.position; var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "mocap video floor";
            floor.transform.position = at + Vector3.up * 11.9f; floor.transform.localScale = new Vector3(400, .2f, 400);
            var tex = new Texture2D(2, 2) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            tex.SetPixels(new[] { new Color(.30f, .33f, .29f), new Color(.40f, .43f, .38f), new Color(.40f, .43f, .38f), new Color(.30f, .33f, .29f) }); tex.Apply();
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", new Vector2(200, 200)); mat.SetFloat("_Smoothness", .1f);
            floor.GetComponent<Renderer>().material = mat;
            PlaceNam(M, at + Vector3.up * 12.08f); yield return WaitGameSeconds(.5f);
            var routing = RouteInputToGame(); keys = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>(); InputSystem.onBeforeUpdate += Pump;
            Directory.CreateDirectory(Dir); foreach (var f in Directory.GetFiles(Dir, "*.jpg")) File.Delete(f);
            log = new StringBuilder(); frame = 0;
            rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; sheet = new Texture2D(W * 2, H, TextureFormat.RGB24, false);
            gameCam = M.gameCamera != null ? M.gameCamera : Camera.main; Assert.NotNull(gameCam, "game camera");
            side = new GameObject("mocap side camera").AddComponent<Camera>(); side.CopyFrom(gameCam); side.tag = "Untagged"; side.fieldOfView = 40; side.enabled = false;
            var bag = M.GetComponent<Map01Inventory>(); Assert.NotNull(bag, "bag");
            Time.captureDeltaTime = 1f / 30;
            try
            {
                Assert.IsTrue(bag.Draw(Map01Inventory.Slot.Pistol)); yield return Rec(1.8f, "K-54: rut sung");
                yield return Rec(4f, "K-54: dung doi, cam 1 tay");
                sideLeft = true; tap = Key.R; yield return Rec(2.4f, "K-54: nap dan (camera ben trai)"); sideLeft = false;
                aim = true; yield return Rec(2f, "K-54: nang sung, ngam Isosceles");
                shot = true; yield return Rec(1f, "K-54: ban");
                shot = true; yield return Rec(1.2f, "K-54: ban");
                aim = false; yield return Rec(1.6f, "K-54: ha sung");
                held.Add(Key.W); yield return Rec(4f, "K-54: di, sung san sang");
                tap = Key.LeftShift; yield return Rec(3.5f, "K-54: chay, the Sul");
                tap = Key.LeftShift; yield return Rec(1.5f, "K-54: di");
                held.Remove(Key.W); yield return Rec(2f, "K-54: dung doi");
                aim = true; yield return Rec(1f, "K-54: ngam");
                held.Add(Key.W); yield return Rec(3.5f, "K-54: di ngam");
                held.Remove(Key.W); aim = false; yield return Rec(1.2f, "K-54: ha sung");
                tap = Key.LeftCtrl; yield return Rec(1.3f, "K-54: khom");
                held.Add(Key.W); yield return Rec(4.5f, "K-54: khom di");
                held.Remove(Key.W); yield return Rec(1f, "K-54: khom dung");
                aim = true; yield return Rec(2.5f, "K-54: quy ngam");
                shot = true; yield return Rec(1.2f, "K-54: ban khi quy");
                aim = false; yield return Rec(1.5f, "K-54: dung day khom");
                tap = Key.LeftCtrl; yield return Rec(3f, "K-54: dung doi");
            }
            finally
            {
                Time.captureDeltaTime = 0; File.WriteAllText($"{Dir}/frames.tsv", log.ToString());
                InputSystem.onBeforeUpdate -= Pump; RestoreInputRouting(routing);
            }
            yield return new ExitPlayMode();
        }
    }
}
