using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace ShadowVale.Map01.Tests
{
    public sealed class ForestSettingsTests : ForestSceneTestBase
    {
        private static Keyboard keyboard;
        private static Key held;

        private static void PumpKey()
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, held == Key.None ? new KeyboardState() : new KeyboardState(held));
        }

        private static IEnumerator Tap(Key key)
        {
            held = key;
            for (int i = 0; i < 5; i++) yield return null;
            held = Key.None;
            for (int i = 0; i < 5; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator SettingsRespondOncePerKeyAndEscapeReturnsToTitle()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/01_MainMenu.unity");
            yield return new EnterPlayMode();
            yield return null;
            const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
            const string sensitivity = "options.sensitivity";
            var menu = Object.FindFirstObjectByType<ForestMenu>();
            var selected = typeof(ForestMenu).GetField("selected", Private);
            var settings = typeof(ForestMenu).GetField("settings", Private);
            bool saved = PlayerPrefs.HasKey(sensitivity);
            float old = GameOptions.Sensitivity;
            var routing = RouteInputToGame();
            keyboard = InputSystem.AddDevice<Keyboard>();
            held = Key.None;
            InputSystem.onBeforeUpdate += PumpKey;
            try
            {
                GameOptions.SetSensitivity(1f);
                typeof(ForestMenu).GetMethod("MainAction", Private).Invoke(menu, new object[] {3});
                for (int i = 0; i < 15; i++) yield return null;
                double until = Time.realtimeSinceStartupAsDouble + 1.2;
                while (Time.realtimeSinceStartupAsDouble < until) yield return null;
                yield return Tap(Key.DownArrow);
                Assert.AreEqual(1, selected.GetValue(menu));
                yield return Tap(Key.LeftArrow);
                Assert.AreEqual(.9f, GameOptions.Sensitivity, .001f);
                yield return Tap(Key.RightArrow);
                Assert.AreEqual(1f, GameOptions.Sensitivity, .001f);
                yield return Tap(Key.Enter);
                Assert.AreEqual(1.1f, GameOptions.Sensitivity, .001f);
                yield return Tap(Key.NumpadEnter);
                Assert.AreEqual(1.2f, GameOptions.Sensitivity, .001f);
                yield return Tap(Key.UpArrow);
                Assert.AreEqual(0, selected.GetValue(menu));
                yield return Tap(Key.Escape);
                Assert.IsFalse((bool)settings.GetValue(menu));
                Assert.AreEqual(3, selected.GetValue(menu));
            }
            finally
            {
                InputSystem.onBeforeUpdate -= PumpKey;
                InputSystem.RemoveDevice(keyboard);
                RestoreInputRouting(routing);
                GameOptions.SetSensitivity(old);
                if (!saved) { PlayerPrefs.DeleteKey(sensitivity); PlayerPrefs.Save(); }
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator SevenOptionsApplyAndResetWithoutChangingOtherPreferences()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/01_MainMenu.unity");
            yield return new EnterPlayMode();
            yield return null;
            VerifyOptions();
            yield return new ExitPlayMode();
        }

        private static void VerifyOptions()
        {
            const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
            var menu = Object.FindFirstObjectByType<ForestMenu>();
            Assert.NotNull(menu);
            var change = typeof(ForestMenu).GetMethod("ChangeSetting", Private);
            void Step(int row, int direction) => change.Invoke(menu, new object[] {row, direction});
            var floats = new[] {"options.volume", "options.sensitivity"};
            var ints = new[] {"options.fullscreen", "options.width", "options.height", "options.vsync", "options.quality", "options.filmlook"};
            var oldFloat = floats.Where(PlayerPrefs.HasKey).ToDictionary(key => key, key => PlayerPrefs.GetFloat(key));
            var oldInt = ints.Where(PlayerPrefs.HasKey).ToDictionary(key => key, key => PlayerPrefs.GetInt(key));
            int level = QualitySettings.GetQualityLevel(), vsync = QualitySettings.vSyncCount;
            float volume = AudioListener.volume;
            try
            {
                typeof(ForestMenu).GetMethod("MainAction", Private).Invoke(menu, new object[] {3});
                Assert.IsTrue((bool)typeof(ForestMenu).GetField("settings", Private).GetValue(menu));
                GameOptions.ResetToDefaults();
                Step(0, -1);
                Assert.AreEqual(.9f, AudioListener.volume, .001f);
                Step(1, -1);
                Assert.AreEqual(.9f, GameOptions.Sensitivity, .001f);
                bool wasFull = GameOptions.Fullscreen;
                Step(2, 1);
                Assert.AreNotEqual(wasFull, GameOptions.Fullscreen);
                var sizes = GameOptions.Resolutions();
                var next = sizes[(sizes.IndexOf(GameOptions.Resolution) + 1) % sizes.Count];
                Step(3, 1);
                Assert.AreEqual(next, GameOptions.Resolution);
                Step(4, 1);
                Assert.AreEqual(1, QualitySettings.vSyncCount);
                Step(5, -1);
                Assert.AreEqual(GameOptions.MediumTier, GameOptions.Quality);
                Assert.AreEqual(1, QualitySettings.vSyncCount);
                Step(6, -1);
                Assert.IsFalse(GameOptions.FilmLook);
                Assert.IsTrue(floats.Concat(ints).All(PlayerPrefs.HasKey));
                GameOptions.ResetToDefaults();
                Assert.IsFalse(floats.Concat(ints).Any(PlayerPrefs.HasKey));
                Assert.AreEqual(1f, AudioListener.volume);
                Assert.AreEqual(1f, GameOptions.Sensitivity);
                Assert.AreEqual(GameOptions.HighTier, GameOptions.Quality);
                Assert.IsFalse(GameOptions.VSync);
                Assert.IsTrue(GameOptions.FilmLook);
            }
            finally
            {
                foreach (var key in floats.Concat(ints)) PlayerPrefs.DeleteKey(key);
                foreach (var item in oldFloat) PlayerPrefs.SetFloat(item.Key, item.Value);
                foreach (var item in oldInt) PlayerPrefs.SetInt(item.Key, item.Value);
                PlayerPrefs.Save();
                GameOptions.ApplySaved();
                QualitySettings.SetQualityLevel(level);
                QualitySettings.vSyncCount = vsync;
                AudioListener.volume = volume;
            }
        }
    }
}
