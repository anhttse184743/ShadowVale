using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using ShadowVale.Bootstrap;
using ShadowVale.Content;
using ShadowVale.Gameplay.Combat;
using ShadowVale.Gameplay.Skills;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ShadowVale.Map01.Tests
{
    [InitializeOnLoad]
    public sealed class PublishedContentVideoTests : ForestSceneTestBase
    {
        private const string RunKey = "ShadowVale.PublishedContentVideo";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static TestRunnerApi runner;
        public static string Output => Environment.GetEnvironmentVariable("SVL_CONTENT_AUDIT_DIR");

        static PublishedContentVideoTests()
        {
            EditorApplication.delayCall += () => { if (SessionState.GetBool(RunKey, false)) Register(); };
        }

        private static void Register()
        {
            if (runner != null) return;
            runner = ScriptableObject.CreateInstance<TestRunnerApi>();
            runner.RegisterCallbacks(new Results());
        }

        public static void Record()
        {
            if (string.IsNullOrEmpty(Output)) throw new InvalidOperationException("Set SVL_CONTENT_AUDIT_DIR.");
            Directory.CreateDirectory(Output);
            SessionState.SetBool(RunKey, true);
            Register();
            runner.Execute(new ExecutionSettings(new Filter
            {
                testMode = UnityEditor.TestTools.TestRunner.Api.TestMode.EditMode,
                testNames = new[] { typeof(PublishedContentVideoTests).FullName + "." + nameof(LivePublishedBundleChangesActualGameplay) }
            }));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator LivePublishedBundleChangesActualGameplay()
        {
            if (string.IsNullOrEmpty(Output)) Assert.Ignore("Can duong dan bundle Render da luu de quay video.");
            Map01OpeningCutscene.CancelPending();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/01_MainMenu.unity");
            SetPreviewResolution(1280, 720);
            yield return new EnterPlayMode();
            yield return null;
            yield return RecordGameplay();
            yield return new ExitPlayMode();
        }

        private static IEnumerator RecordGameplay()
        {
            Application.runInBackground = true;
            FocusGameView();
            File.AppendAllText(Path.Combine(Output, "video-stages.txt"), "Entered play mode\n");
            yield return Until(() => GameBootstrap.Instance != null && GameBootstrap.Instance.Content != null, 30, "Bootstrap initializes");
            var boot = GameBootstrap.Instance;
            yield return Until(() => typeof(GameBootstrap).GetField("_fetch", Private).GetValue(boot) == null, 100, "Initial content request settles");
            File.AppendAllText(Path.Combine(Output, "video-stages.txt"), "Initial backend check finished\n");
            var cache = new BundleCache(Path.Combine(Output, "video-cache"));
            typeof(GameBootstrap).GetField("_cache", Private).SetValue(boot, cache);
            var baseline = JObject.Parse(File.ReadAllText(Path.Combine(Output, "before-publish-manifest.json")));
            var bytes = File.ReadAllBytes(Path.Combine(Output, "before-publish-bundle.json"));
            Assert.AreEqual(baseline.Value<string>("checksum"), BundleCache.Sha256(bytes));
            cache.Save(new BundleCache.Meta
            {
                VersionId = baseline.Value<string>("versionId"), VersionNo = baseline.Value<long>("versionNo"),
                Checksum = baseline.Value<string>("checksum"), PublishedAt = baseline.Value<string>("publishedAt")
            }, bytes);
            Assert.IsTrue(boot.Content.Load(new IBundleSource[] { cache }, out var error), error);
            var recorder = new GameObject("Published content QA recording").AddComponent<PublishedContentVideoCapture>();
            Object.DontDestroyOnLoad(recorder.gameObject);
            recorder.Begin(Output);
            FocusGameView();
            try
            {
                // Dung ban live cu da luu truoc publish, sau do tai ban moi tu Render that.
                recorder.Heading = "BEFORE - cached published #" + baseline.Value<long>("versionNo");
                yield return LoadMap();
                yield return Demonstrate(recorder, 30f, 45f, 30, 2.4f);
                recorder.Heading = "UPDATE - Unity checks the real Render backend";
                recorder.Details = "GET /api/game/content/manifest -> bundle -> SHA-256 -> isolated cache";
                SceneManager.LoadScene(GameBootstrap.MenuScene);
                yield return Until(() => SceneManager.GetActiveScene().name == GameBootstrap.MenuScene, 30, "Main menu");
                var expected = JObject.Parse(File.ReadAllText(Path.Combine(Output, "published-manifest.json")));
                yield return Until(() => boot.Content.ContentVersionId == expected.Value<string>("versionId") && boot.Content.SourceName == "backend", 100, "Download published QA version from Render");
                Assert.AreEqual(expected.Value<string>("checksum"), boot.Content.Bundle.Checksum);
                Assert.AreEqual(expected.Value<long>("versionNo"), cache.Current.VersionNo);
                recorder.Details = boot.MenuContentMessage + "\nSHA-256: " + boot.Content.Bundle.Checksum;
                yield return Hold(5);
                recorder.Heading = "AFTER - downloaded published #" + expected.Value<long>("versionNo");
                yield return LoadMap();
                yield return Demonstrate(recorder, 37f, 46f, 28, 2.6f);
                recorder.Heading = "VERIFIED - gameplay uses the approved/published bundle";
                recorder.Details = "AK47 damage 30 -> 37 | magazine 30 -> 28 | reload 2.4s -> 2.6s\nMedkit heal 45 -> 46 | server version/checksum match the Unity cache.\nQuest flow, new models and arbitrary scene spawns still require Unity implementation.";
                yield return Hold(7);
                File.WriteAllText(Path.Combine(Output, "video-result.json"), new JObject
                {
                    ["result"] = "PASS", ["beforeVersion"] = baseline.Value<long>("versionNo"),
                    ["afterVersion"] = expected.Value<long>("versionNo"), ["afterChecksum"] = boot.Content.Bundle.Checksum,
                    ["backend"] = "https://shadowvale-web.onrender.com", ["recordedAtUtc"] = DateTimeOffset.UtcNow.ToString("O")
                }.ToString());
            }
            finally { recorder.End(); Object.Destroy(recorder.gameObject); }
        }

        private static IEnumerator LoadMap()
        {
            Map01OpeningCutscene.CancelPending();
            var previous = Object.FindFirstObjectByType<Map01Mission>();
            SceneManager.LoadScene("Map 1");
            yield return Until(() => Object.FindFirstObjectByType<Map01Mission>() is { IsInitialized: true } m && m != previous, 60, "Map 1 initializes");
            yield return Hold(1.5);
            FocusGameView();
        }

        private static IEnumerator Demonstrate(PublishedContentVideoCapture recorder, float damage, float heal, int capacity, float reload)
        {
            var mission = Object.FindFirstObjectByType<Map01Mission>();
            foreach (var enemy in mission.Enemies) { enemy.enabled = false; enemy.GetComponent<Health>().CinematicInvulnerable = true; }
            var inventory = mission.GetComponent<Map01Inventory>();
            inventory.Receive("rifle_standard", 1);
            Assert.IsTrue(inventory.EquipItem("rifle_standard"));
            var combat = mission.ModernCombat;
            var weapon = combat.WeaponFor(WeaponKind.Rifle);
            Assert.AreEqual(damage, weapon.Damage, .001f);
            Assert.AreEqual(capacity, combat.MagazineCapacity);
            Assert.AreEqual(reload, combat.BaseReloadSeconds, .001f);
            mission.ModernHealth.CinematicInvulnerable = true;
            mission.RestoreHealthFromSave(10);
            recorder.Mission = mission;
            recorder.Details = $"ACTUAL PLAYER AK47\nDamage: {weapon.Damage} HP | range: {weapon.Range}m | fire rate: {1f / weapon.Cooldown:0.##}/s\nMagazine: {combat.MagazineCapacity} | reload: {combat.BaseReloadSeconds:0.##}s\nMedkit: {PublishedContent.HealAmount("medkit_small", mission.Settings.medkitHeal)} HP";
            yield return Hold(5);

            // Goi dung hitscan cua gameplay voi huong ban co dinh de do luong sat thuong.
            var cam = Camera.main;
            var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.name = "QA hitscan target";
            target.transform.position = cam.transform.position + cam.transform.forward * 4;
            target.transform.localScale = new Vector3(2, 2, .5f);
            var health = target.AddComponent<Health>(); health.SetMaxHealth(100);
            target.GetComponent<Renderer>().material.color = new Color(.85f, .25f, .15f);
            Physics.SyncTransforms();
            yield return Hold(2);
            // Bo qua vat can cua canh QA de phep do chi phu thuoc vao khau sung va muc tieu.
            var previousCollisionRule = combat.ShotPassesThrough;
            target.transform.position = cam.transform.position + cam.transform.forward * 4;
            Physics.SyncTransforms();
            combat.ShotPassesThrough = collider => collider.gameObject != target;
            try
            {
                typeof(PlayerCombat).GetMethod("FireShotAlongRay", Private).Invoke(combat,
                    new object[] { weapon, ShooterStance.Standing, true, new Ray(cam.transform.position, cam.transform.forward) });
            }
            finally { combat.ShotPassesThrough = previousCollisionRule; }
            Assert.AreEqual(100 - damage, health.Current, .01f);
            recorder.Details = $"ACTUAL HITSCAN DAMAGE\nTarget health: 100 -> {health.Current:0.##}\nDamage applied by PlayerCombat: {100 - health.Current:0.##} HP\nWeapon model, muzzle flash and tracer use the normal gameplay code.";
            yield return Hold(4);
            Object.Destroy(target);

            inventory.Receive("medkit_small", 2);
            Assert.IsTrue(inventory.UseItem("medkit_small"));
            Assert.AreEqual(10 + heal, mission.PlayerHealth, .01f);
            recorder.Details = $"ACTUAL MEDKIT USE\nPlayer HP: 10 -> {mission.PlayerHealth:0.##} | healed: {heal} HP\nBandage duration: {PublishedContent.UseSeconds("medkit_small", 141f / 30f / 1.4f):0.##}s\nThis action reads the published consumable profile after the mapper fix.";
            yield return Hold(5);

            var loot = Map01Loot.Load();
            var recipe = mission.Bundle.craft_recipes.First(r => r.id == "craft_medkit_small");
            var stock = PublishedContent.TradeStock(false, Array.Empty<CampTrader.Offer>());
            recorder.Details = $"OTHER RUNTIME VALUES\nAK base value: {loot.BaseValue("rifle_standard")} | loot rolls: {loot.lootTables.First(t => t.code == "lt_m1_patrol").rollsMin}-{loot.lootTables.First(t => t.code == "lt_m1_patrol").rollsMax}\nCraft medkit: output {recipe.output_count}, bench {recipe.craft_seconds:0.##}s, field {recipe.field_seconds:0.##}s\nEngineering XP level 1: {mission.Skills.Threshold(SkillKind.Engineering, 1)}\nTrade stock entries: {stock.Length} | first rounds: {(stock.Length > 0 ? stock[0].Rounds : 0)}\nEnemy grunt HP: {mission.GuardData.max_hp} | vision: {mission.GuardData.vision_range}m";
            yield return Hold(6);
            File.AppendAllText(Path.Combine(Output, "gameplay-evidence.txt"), recorder.Heading + "\n" + recorder.Details + "\n");
        }

        private static IEnumerator Until(Func<bool> condition, double seconds, string description)
        {
            var until = Time.realtimeSinceStartupAsDouble + seconds;
            while (!condition() && Time.realtimeSinceStartupAsDouble < until) yield return null;
            Assert.IsTrue(condition(), description + ": " + GameBootstrap.Instance?.MenuContentMessage);
        }

        private static IEnumerator Hold(double seconds)
        {
            var until = Time.realtimeSinceStartupAsDouble + seconds;
            while (Time.realtimeSinceStartupAsDouble < until) yield return null;
        }

        // Giu Game View hoat dong de Unity tao frame hinh khi Test Runner dang chay.
        private static void FocusGameView()
        {
            var view = EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
            view.Focus();
            view.Repaint();
        }

        private sealed class Results : ICallbacks
        {
            public void RunStarted(ITestAdaptor tests) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result)
                => File.AppendAllText(Path.Combine(Output, "video-tests.txt"), result.Test.FullName + " " + result.ResultState + "\n" + result.Message + "\n" + result.StackTrace + "\n");
            public void RunFinished(ITestResultAdaptor result)
            {
                SessionState.EraseBool(RunKey);
                EditorApplication.delayCall += () => EditorApplication.Exit(result.FailCount == 0 && result.PassCount == 1 ? 0 : 2);
            }
        }
    }

    public sealed class PublishedContentVideoCapture : MonoBehaviour
    {
        private MediaEncoder encoder;
        private string directory;
        private int frames;
        public string Heading = "Published content verification";
        public string Details = "";
        public Map01Mission Mission;
        public void Begin(string output) { directory = output; StartCoroutine(Capture()); }
        private void OnGUI()
        {
            GUI.depth = -1000;
            var title = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold, normal = { textColor = Color.white }, wordWrap = true };
            var text = new GUIStyle(GUI.skin.label) { fontSize = 19, normal = { textColor = Color.white }, wordWrap = true };
            GUI.color = new Color(0, 0, 0, .92f); GUI.DrawTexture(new Rect(12, 12, Screen.width - 24, 250), Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.Label(new Rect(28, 22, Screen.width - 56, 36), Heading, title);
            var content = GameBootstrap.Instance?.Content;
            GUI.Label(new Rect(28, 58, Screen.width - 56, 28), $"Unity version #{content?.Version} | source: {content?.SourceName} | checksum: {content?.Bundle?.Checksum?.Substring(0, 12)}", text);
            GUI.Label(new Rect(28, 94, Screen.width - 56, 162), Details, text);
            GUI.Label(new Rect(15, Screen.height - 32, Screen.width - 30, 28), "Isolated QA scene | real Render content | no player save changes | 2026-11-30", text);
        }
        private IEnumerator Capture()
        {
            var next = 0d;
            while (true)
            {
                yield return new WaitForEndOfFrame();
                if (Time.realtimeSinceStartupAsDouble < next) continue;
                next = Time.realtimeSinceStartupAsDouble + 1d / 12;
                var texture = ScreenCapture.CaptureScreenshotAsTexture();
                try
                {
                    encoder ??= new MediaEncoder(Path.Combine(directory, "shadowvale-web-unity-verification.mp4"),
                        new VideoTrackAttributes { frameRate = new MediaRational(12), width = (uint)texture.width, height = (uint)texture.height, includeAlpha = false });
                    encoder.AddFrame(texture); frames++;
                    if (frames % 48 == 1) File.WriteAllBytes(Path.Combine(directory, $"video-frame-{frames:D4}.png"), texture.EncodeToPNG());
                }
                finally { Object.Destroy(texture); }
            }
        }
        public void End()
        {
            StopAllCoroutines(); encoder?.Dispose(); encoder = null;
            File.WriteAllText(Path.Combine(directory, "video-frames.txt"), frames.ToString());
        }
    }
}
