using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace ShadowVale.Map01.Tests
{
    /// <summary>
    /// Hunger, thirst and the shared breath (PlayerVitals): the numbers of the approved design (16/12/2026) on the
    /// plain model, then Map 1 itself — the drain costs health without a hit, an empty thirst kills, the picture
    /// swims, and a save keeps all three bars.
    /// </summary>
    public sealed class PlayerVitalsTests : ForestSceneTestBase
    {
        private static ForestSettings Settings() => JsonUtility.FromJson<ForestSettings>(
            AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Map01/Map01Balance.json").text);

        /// <summary>Seconds of <see cref="VitalsModel.Tick"/> in 0.1 s steps until <paramref name="empty"/> holds.</summary>
        private static float SecondsUntil(VitalsModel model, bool running, System.Func<VitalsModel, bool> empty)
        {
            float t = 0;
            while (!empty(model) && t < 4000) { model.Tick(.1f, running, true); t += .1f; }
            return t;
        }

        [Test]
        public void BalanceFileCarriesTheApprovedSurvivalNumbers()
        {
            var s = Settings().survival;
            Assert.AreEqual(100, s.hunger_max); Assert.AreEqual(100, s.thirst_max);
            Assert.AreEqual(25, s.hunger_idle_minutes); Assert.AreEqual(15, s.thirst_idle_minutes);
            Assert.AreEqual(5, s.hunger_sprint_minutes); Assert.AreEqual(3, s.thirst_sprint_minutes);
            Assert.AreEqual(2, s.hunger_damage_per_second); Assert.AreEqual(4, s.thirst_damage_per_second);
            Assert.AreEqual(3, s.blur_period_min); Assert.AreEqual(5, s.blur_period_max);
            Assert.AreEqual(120, s.salt_effect_seconds); Assert.AreEqual(2, s.salt_thirst_multiplier);
        }

        [Test]
        public void SprintingEmptiesThirstInThreeMinutesAndHungerInFive()
        {
            Assert.AreEqual(180, SecondsUntil(new VitalsModel(Settings()), true, m => m.Parched), 1);
            Assert.AreEqual(300, SecondsUntil(new VitalsModel(Settings()), true, m => m.Starving), 1);
        }

        [Test]
        public void StandingEmptiesThirstInFifteenMinutesAndHungerInTwentyFive()
        {
            Assert.AreEqual(900, SecondsUntil(new VitalsModel(Settings()), false, m => m.Parched), 1);
            Assert.AreEqual(1500, SecondsUntil(new VitalsModel(Settings()), false, m => m.Starving), 1);
        }

        [Test]
        public void EmptyBarsCostTwoFourOrSixHealthASecond()
        {
            var model = new VitalsModel(Settings());
            Assert.AreEqual(0, model.Tick(1, false, true), 1e-3, "Full bars cost nothing.");
            model.Restore(-1000, 0);
            Assert.AreEqual(2, model.Tick(1, false, true), 1e-3, "Hunger alone: 2 HP/s.");
            model.Restore(1000, -1000);
            Assert.AreEqual(4, model.Tick(1, false, true), 1e-3, "Thirst alone: 4 HP/s.");
            model.Restore(-1000, 0);
            Assert.AreEqual(6, model.Tick(1, false, true), 1e-3, "Both: 6 HP/s.");
        }

        [Test]
        public void SaltWaterDoublesThirstForTwoMinutesThenWearsOff()
        {
            var model = new VitalsModel(Settings());
            float normal = model.ThirstRate(false);
            model.DrankSaltWater();
            Assert.AreEqual(120, model.SaltSeconds, 1e-3);
            Assert.AreEqual(normal * 2, model.ThirstRate(false), 1e-5);
            for (int i = 0; i < 1210; i++) model.Tick(.1f, false, true);
            Assert.AreEqual(0, model.SaltSeconds);
            Assert.AreEqual(normal, model.ThirstRate(false), 1e-5);
        }

        [Test]
        public void NeedsOffLeavesHungerAndThirstButBreathRuns()
        {
            var settings = Settings();
            var model = new VitalsModel(settings);
            Assert.AreEqual(0, model.Tick(10, true, false));
            Assert.AreEqual(model.HungerMax, model.Hunger); Assert.AreEqual(model.ThirstMax, model.Thirst);
            Assert.AreEqual(settings.stamina - 10 * settings.staminaDrain, model.Stamina, 1e-3, "Breath is the same as before the change.");
        }

        [Test]
        public void OlderSavesComeBackWithFullBarsAndTheirStamina()
        {
            var model = new VitalsModel(Settings());
            model.Restore(-50, -60);
            model.Restore(VitalsState.Upgrade(null, 120));
            Assert.AreEqual(120, model.Stamina); Assert.AreEqual(model.HungerMax, model.Hunger); Assert.AreEqual(model.ThirstMax, model.Thirst);
            // JsonUtility gives an older save an empty state rather than null.
            var empty = JsonUtility.FromJson<VitalsState>("{}");
            model.Restore(VitalsState.Upgrade(empty, 80));
            Assert.AreEqual(80, model.Stamina); Assert.AreEqual(model.HungerMax, model.Hunger);
            var saved = new VitalsModel(Settings()); saved.Restore(-40, -70); saved.DrankSaltWater(30);
            model.Restore(JsonUtility.FromJson<VitalsState>(JsonUtility.ToJson(saved.Capture())));
            Assert.AreEqual(60, model.Hunger, 1e-3); Assert.AreEqual(30, model.Thirst, 1e-3); Assert.AreEqual(30, model.SaltSeconds, 1e-3);
        }

        // ---------- Map 1 ----------

        private static Map01Mission mission;

        private static IEnumerator OpenMapOne()
        {
            SessionState.EraseBool(PlayerVitals.NeedsOffKey);
            Map01OpeningCutscene.CancelPending();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            yield return new EnterPlayMode();
            yield return WaitForMap01Ready();
            mission = Object.FindFirstObjectByType<Map01Mission>();
            foreach (var enemy in mission.Enemies) { enemy.enabled = false; var agent = enemy.GetComponent<NavMeshAgent>(); if (agent != null) agent.enabled = false; }
            mission.GetComponent<Map01Rescue>().MarkIntroSeen();
            mission.Cinematic = false;
            mission.Say(null, -1f);
        }

        private static IEnumerator WaitGameSeconds(float seconds)
        {
            for (float until = Time.time + seconds; Time.time < until;) yield return null;
        }

        [UnityTest]
        public IEnumerator HungerDrainsHealthWithoutAHitAndThePictureSwims()
        {
            yield return OpenMapOne();
            var vitals = mission.Vitals;
            Assert.IsNotNull(vitals, "Map 1 runs the shared vitals.");
            Assert.IsTrue(vitals.NeedsRunning, "Hunger and thirst run in Map 1.");
            Assert.AreEqual(vitals.Model.Stamina, mission.Stamina, "Map 1's stamina is the shared one.");
            var health = mission.ModernHealth;
            int hits = 0; health.Damaged += _ => hits++;
            yield return WaitGameSeconds(.5f);
            Assert.Less(vitals.Model.Hunger, vitals.Model.HungerMax, "Hunger falls while Map 1 plays.");
            vitals.Model.Restore(-1000, 0);
            float before = health.Current, drainedBefore = health.DrainedTotal, start = Time.time, peak = 0;
            while (Time.time - start < 5.5f) { peak = Mathf.Max(peak, vitals.Vision.Weight); yield return null; }
            float lost = before - health.Current, seconds = Time.time - start;
            Assert.AreEqual(2 * seconds, lost, 1.5f, "An empty hunger bar costs 2 HP a second.");
            Assert.AreEqual(lost, health.DrainedTotal - drainedBefore, .01f, "All of it counted as drain.");
            Assert.AreEqual(0, hits, "A drain is not a hit: no Damaged notice, so no flash or hit reaction.");
            Assert.Greater(peak, .7f, "Within one 3-5 s swing the picture goes blurred.");
            Assert.IsFalse(health.IsDead);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator EmptyThirstKillsLikeAnyDeath()
        {
            yield return OpenMapOne();
            var vitals = mission.Vitals;
            mission.RestoreHealthFromSave(6);
            vitals.Model.Restore(0, -1000);
            yield return WaitGameSeconds(2.5f);
            Assert.IsTrue(mission.ModernHealth.IsDead, "At 4 HP a second, 6 HP last a second and a half.");
            Assert.IsTrue(mission.Stopped, "The map stops as for any death (and offers the checkpoint).");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ASaveKeepsHungerThirstAndSaltWater()
        {
            yield return OpenMapOne();
            var vitals = mission.Vitals;
            vitals.Model.Restore(-55, -80); vitals.Model.DrankSaltWater(60); vitals.Model.SetStamina(150);
            mission.SetPaused(true);
            var saveSystem = mission.GetComponent<Map01SaveSystem>();
            float hunger = vitals.Model.Hunger, thirst = vitals.Model.Thirst, salt = vitals.Model.SaltSeconds;
            Assert.IsTrue(saveSystem.SaveSlot(1, out var error), error);
            Map01SaveSystem.BeginGame(1);
            yield return null;
            var pending = typeof(Map01SaveSystem).GetField("pendingCheckpoint", BindingFlags.Static | BindingFlags.NonPublic);
            double deadline = Time.realtimeSinceStartupAsDouble + 15;
            while (pending.GetValue(null) != null && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            yield return WaitForMap01CheckpointRestore();
            mission = Object.FindFirstObjectByType<Map01Mission>();
            var restored = mission.Vitals.Model;
            Assert.AreEqual(hunger, restored.Hunger, 1f);
            Assert.AreEqual(thirst, restored.Thirst, 1f);
            Assert.AreEqual(salt, restored.SaltSeconds, 1f);
            Assert.AreEqual(150, restored.Stamina, 20f);
            yield return new ExitPlayMode();
        }
    }
}
