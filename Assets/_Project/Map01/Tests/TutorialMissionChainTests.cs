using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ShadowVale.AI.Perception;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShadowVale.Map01.Tests
{
    /// <summary>11/12 step 2: the tutorial as Hùng's last mission (briefing → 9 numbered missions).</summary>
    public sealed class TutorialMissionChainTests : ForestSceneTestBase
    {
        private const string Scene = "Assets/_Project/Scenes/Maps/Map00_Tutorial.unity";
        private static IEnumerator WaitForTutorial()
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 20;
            while (Time.realtimeSinceStartupAsDouble < deadline) {
                var director = Object.FindFirstObjectByType<TutorialDirector>();
                var mission = director != null ? director.GetComponent<Map01Mission>() : null;
                if (mission != null && mission.IsInitialized && mission.ModernCombat != null && mission.RetryRequested != null) yield break;
                yield return null;
            }
            Assert.Fail("Tutorial not ready");
        }
        private static void Teleport(Map01Mission mission, Vector3 at)
        {
            var body = mission.player.GetComponent<CharacterController>();
            body.enabled = false; mission.player.position = at; body.enabled = true;
        }
        private static void Begin(TutorialDirector d, TutorialStep step) =>
            typeof(TutorialDirector).GetMethod("BeginStep", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(d, new object[] { step });
        private static void SetDistance(TutorialDirector d, float metres) =>
            typeof(TutorialDirector).GetField("distance", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(d, metres);
        private static Vector3 LeftPalm(Transform hand)
        {
            foreach (Transform child in hand)
                if (child.name.EndsWith("End", System.StringComparison.OrdinalIgnoreCase)) return Vector3.Lerp(hand.position, child.position, .45f);
            return hand.position;
        }
        private static TutorialDirector Director() => Object.FindFirstObjectByType<TutorialDirector>();
        private static bool IsLeaveBase() => Director().Step == TutorialStep.LeaveBase;
        private static bool IsWeapons() => Director().Step == TutorialStep.Weapons;
        private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + seconds;
            while (!done() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.IsTrue(done(), what);
        }

        [UnityTest]
        public IEnumerator BriefingInTheShelterHandsOverToLeavingBase()
        {
            EditorSceneManager.OpenScene(Scene);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene);
            yield return new EnterPlayMode(); yield return WaitForTutorial(); yield return null; yield return null;
            var d = Director(); var mission = d.GetComponent<Map01Mission>();
            Assert.AreEqual(TutorialStep.Briefing, d.Step);
            StringAssert.Contains("Trinh sát bến cầu gỗ — Nhận lệnh", d.ObjectiveText);
            Assert.IsNotNull(d.Commander, "The allied commander stands at his post.");
            Assert.AreEqual(TutorialDirector.CommanderName, d.Commander.name);
            Assert.Less(Vector3.Distance(d.Commander.transform.position, mission.alliedCommanderPost.position), .05f);
            Assert.Less(mission.player.position.y, -2f, "Hùng starts down in the shelter.");
            Assert.Greater(d.CommanderDistance, TutorialDirector.TalkRange, "He has to walk to the commander first.");
            Assert.Less(d.CommanderDistance, 10f);
            Assert.AreEqual("W A S D", d.KeyLabel);
            Assert.IsFalse(d.TalkToCommander(), "E does nothing out of range.");

            // The corridor wall no longer crosses the shelter: clear all the way from the table to the door.
            var from = d.LessonStart(TutorialStep.Briefing); var door = d.LessonStart(TutorialStep.LeaveBase);
            for (int k = 0; k <= 16; k++) {
                var p = Vector3.Lerp(from, door, k / 16f) ; p.y = Mathf.Lerp(from.y, door.y, k / 16f);
                if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var floor, 3f, ~0, QueryTriggerInteraction.Ignore)) p = floor.point;
                var walls = Physics.OverlapCapsule(p + Vector3.up * .45f, p + Vector3.up * 1.5f, .3f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(c => c.name == "Tutorial boundary").ToArray();
                Assert.IsEmpty(walls, $"Boundary wall blocks the shelter at {p}");
            }

            Teleport(mission, d.LessonStart(TutorialStep.Briefing)); yield return null; yield return null;
            Assert.LessOrEqual(d.CommanderDistance, TutorialDirector.TalkRange);
            Assert.AreEqual("E", d.KeyLabel);
            Assert.IsTrue(d.TalkToCommander()); Assert.IsTrue(d.BriefingStarted);
            yield return WaitGameSeconds(1f);
            Assert.IsFalse(d.Briefed); Assert.Greater(d.Progress, 0);
            // 11/12: he listens at ease (Nam_Rifle_AtEase) — the barrel is lowered and points away from the commander.
            Assert.IsTrue(d.HungAtEase, "Hùng stands at ease while the commander talks.");
            Assert.IsFalse(mission.ModernPlayer.enabled, "He holds still while listening.");
            var rifle = mission.player.GetComponentsInChildren<ShadowVale.Gameplay.Combat.Weapon>()
                .First(w => w.Kind == ShadowVale.Gameplay.Combat.WeaponKind.Rifle);
            var barrel = (rifle.Muzzle.position - rifle.transform.position).normalized;
            var chest = d.Commander.transform.position + Vector3.up * 1.1f;
            float atCommander = Vector3.Angle(barrel, chest - rifle.Muzzle.position);
            Assert.Greater(atCommander, 45f, $"The barrel must not point at the commander ({atCommander:F0}°).");
            Assert.Less(barrel.y, -.1f, $"The barrel is lowered (dir {barrel}).");
            var actor = mission.player.GetComponentsInChildren<Animator>(true).First(a => a.name == "Model");
            float palmGap = Vector3.Distance(LeftPalm(actor.GetBoneTransform(HumanBodyBones.LeftHand)),
                rifle.transform.TransformPoint(new Vector3(-.08f, -.026f, .331f)));
            Assert.Less(palmGap, .06f, $"Left palm on the handguard ({palmGap * 100:F1} cm).");
            Debug.Log($"[AtEase] barrel→commander {atCommander:F0}°, barrel y {barrel.y:F2}, palm gap {palmGap * 100:F1} cm");
            float lines = TutorialDirector.BriefingLines.Sum(l => l.seconds);
            yield return WaitGameSeconds(lines + .3f);
            Assert.IsTrue(d.Briefed);
            Assert.IsFalse(d.HungAtEase, "Back to the carry after the briefing.");
            Assert.IsTrue(mission.ModernPlayer.enabled, "Control returns after the briefing.");
            Assert.IsNotNull(actor.runtimeAnimatorController, "The pose player hands the Animator back.");
            yield return Until(IsLeaveBase, 4, "The briefing advances to mission 1.");
            StringAssert.Contains("1/9: Rời căn cứ", d.ObjectiveText);
            Assert.IsTrue(d.AwaitingArrival, "Mission 1 starts outside the shelter door.");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator EnemyZoneCountsOnlyQuietStepsAndALoudStepStartsOver()
        {
            EditorSceneManager.OpenScene(Scene);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene);
            yield return new EnterPlayMode(); yield return WaitForTutorial(); yield return null;
            var d = Director(); var mission = d.GetComponent<Map01Mission>();
            Teleport(mission, d.LessonStart(TutorialStep.EnemyZone)); Begin(d, TutorialStep.EnemyZone);
            yield return null; yield return null;
            Assert.IsFalse(d.AwaitingArrival);
            StringAssert.Contains("2/9: Vào vùng địch", d.ObjectiveText);
            Assert.AreEqual("CTRL", d.KeyLabel);
            Assert.IsNull(d.Tip);
            mission.EmitNoise(mission.player.position, 9f, NoiseKind.Footstep); yield return null;
            Assert.AreEqual(0, d.LoudSteps, "Walking in before the first crouch is not counted.");

            typeof(TutorialDirector).GetField("sneakSeen", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(d, true);
            SetDistance(d, 6); yield return null;
            Assert.That(d.Progress, Is.EqualTo(6 / mission.Settings.tutorialQuietDistance).Within(.05f));
            mission.EmitNoise(mission.player.position, 3f, NoiseKind.Footstep); yield return null;
            Assert.AreEqual(0, d.LoudSteps, "A sneaking step (3 m) is quiet.");
            mission.EmitNoise(mission.player.position, 9f, NoiseKind.Footstep); yield return null;
            Assert.AreEqual(1, d.LoudSteps); Assert.AreEqual(9f, d.LastLoudRadius);
            Assert.Less(d.Progress, .05f, "A walking step sends the quiet stretch back to the start.");
            StringAssert.Contains("9 m", d.Tip);
            Assert.IsFalse(d.Failed, "No failure screen: the stretch just starts over.");

            SetDistance(d, mission.Settings.tutorialQuietDistance + .1f);
            yield return Until(IsWeapons, 4, "Crossing quietly finishes mission 2.");
            StringAssert.Contains("3/9: Chuẩn bị vũ khí", d.ObjectiveText);
            yield return new ExitPlayMode();
        }

        [Test]
        public void EveryNumberedMissionHasItsLineAndOpener()
        {
            Assert.AreEqual(11, System.Enum.GetValues(typeof(TutorialStep)).Length);
            for (var step = TutorialStep.LeaveBase; step <= TutorialStep.Return; step++)
                Assert.IsNotEmpty(TutorialDirector.Opener(step), step.ToString());
            Assert.IsNull(TutorialDirector.Opener(TutorialStep.Briefing));
            Assert.AreEqual(3, TutorialDirector.BriefingLines.Length);
        }
    }
}
