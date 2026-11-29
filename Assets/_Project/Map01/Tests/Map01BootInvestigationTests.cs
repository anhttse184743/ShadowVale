using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ShadowVale.Map01.Tests
{
    // Diagnostic fixture used only in the isolated worktree, never in the main game.
    public sealed class Map01BootInvestigationTests : ForestSceneTestBase
    {
        [UnityTest, Timeout(240000)]
        public IEnumerator BootNewGameThenBriefingAndLiveCampGuardsStayFreeOfExceptions()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_Boot.unity");
            yield return new EnterPlayMode();
            yield return CheckLiveGuards();
            yield return new ExitPlayMode();
        }

        static IEnumerator CheckLiveGuards()
        {
            float deadline = Time.realtimeSinceStartup + 30;
            while (SceneManager.GetActiveScene().name != "01_MainMenu" && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual("01_MainMenu", SceneManager.GetActiveScene().name);
            var menu = Object.FindFirstObjectByType<ForestMenu>();
            var action = typeof(ForestMenu).GetMethod("MainAction", BindingFlags.Instance | BindingFlags.NonPublic);
            action.Invoke(menu, new object[] { 1 }); action.Invoke(menu, new object[] { 1 });
            yield return WaitForMap01Ready();
            var mission = Object.FindFirstObjectByType<Map01Mission>();
            AssertWaitingForCommander(mission);
            yield return WaitGameSeconds(3);
            yield return TakeRescueOrder(mission);
            Assert.False(mission.Stopped);
            mission.ModernHealth.CinematicInvulnerable = true;
            var rows = new System.Collections.Generic.List<string>();
            rows.Add("initialEnemies=" + mission.Enemies.Length);
            int samples = 0;
            try
            {
                for (int camp = 1; camp <= 3; camp++)
                {
                    var guard = mission.Enemies.FirstOrDefault(g => g != null && g.enabled && g.Alive && !g.IsBoss && g.operationIndex == camp && g.GetComponent<NavMeshAgent>().isOnNavMesh);
                    Assert.NotNull(guard, "A live ground guard is required at C" + camp);
                    var at = guard.transform.position + guard.transform.forward * 6;
                    if (NavMesh.SamplePosition(at, out var hit, 3, NavMesh.AllAreas)) at = hit.position;
                    PlaceNam(mission, at);
                    // Use the existing public alert entry to exercise combat without changing tuning or removing guards.
                    guard.Alert(mission.player.position);
                    float until = Time.realtimeSinceStartup + 12;
                    int frames = 0;
                    while (Time.realtimeSinceStartup < until)
                    {
                        Assert.True(mission.IsInitialized); Assert.False(mission.Stopped);
                        Assert.NotNull(guard.Brain); Assert.NotNull(guard.GetComponent<ShadowVale.Gameplay.Combat.Health>());
                        frames++; samples++; yield return null;
                    }
                    rows.Add("C" + camp + " guard=" + guard.name + " frames=" + frames + " state=" + guard.State + " engaged=" + guard.Engaged);
                }
                LogAssert.NoUnexpectedReceived();
                rows.Add("sampledFrames=" + samples);
                Directory.CreateDirectory("Logs/Map01BootInvestigation");
                File.WriteAllLines("Logs/Map01BootInvestigation/live-guards.txt", rows);
            }
            finally { mission.ModernHealth.CinematicInvulnerable = false; }
        }
    }
}
