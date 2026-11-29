using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ShadowVale.Map01.Tests
{
    // TEMPORARY measurement (not for commit): where the time goes from Play to playing Map 1 (New Game, tutorial skipped).
    public sealed class TmpStartupProfileTests : ForestSceneTestBase
    {
        const string Dir = "Logs/StartupProfile";
        static string Raw => Path.GetFullPath(Dir + "/newgame");
        static double T => Time.realtimeSinceStartupAsDouble;

        [UnityTest, Timeout(900000)]
        public IEnumerator NewGameIntoMapOne()
        {
            Directory.CreateDirectory(Dir);
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity"); // as when editing Map 1 and pressing Play
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("ShadowVale/Menu/Luôn bắt đầu từ menu chính"));
            yield return new EnterPlayMode();
            yield return Measure();
            yield return new ExitPlayMode();
            Report();
        }

        static IEnumerator Measure()
        {
            var log = new StringBuilder();
            double start = T;
            while (SceneManager.GetActiveScene().name != "01_MainMenu" && T - start < 60) yield return null;
            ForestMenu menu = null;
            while ((menu = Object.FindFirstObjectByType<ForestMenu>()) == null && T - start < 60) yield return null;
            log.Append($"play->menu scene {T - start:0.00} s (realtime since startup {T:0.0})\n");
            for (int i = 0; i < 30; i++) yield return null;

            Profiler.logFile = Raw; Profiler.enableBinaryLog = true; Profiler.maxUsedMemory = 512 * 1024 * 1024; Profiler.enabled = true;
            var call = typeof(ForestMenu).GetMethod("MainAction", BindingFlags.NonPublic | BindingFlags.Instance);
            double click = T;
            call.Invoke(menu, new object[] { 1 }); // New game: the tutorial choice
            yield return null;
            call.Invoke(menu, new object[] { 1 }); // Skip the tutorial: Map 1
            double last = T, sceneAt = -1, initAt = -1, menuGoneAt = -1, minimapAt = -1, graphAt = -1, settledAt = -1;
            int frames = 0, calm = 0; var slow = new List<string>();
            while (T - click < 40)
            {
                yield return null;
                double now = T, dt = now - last; last = now; frames++;
                if (dt > .1) slow.Add($"{now - click:0.00}s +{dt * 1000:0}ms (frame {Time.frameCount})");
                if (sceneAt < 0 && SceneManager.GetActiveScene().name == "Map 1") sceneAt = now - click;
                var mission = Object.FindFirstObjectByType<Map01Mission>();
                if (initAt < 0 && mission != null && mission.IsInitialized && mission.ModernCombat != null) initAt = now - click;
                if (menuGoneAt < 0 && sceneAt >= 0 && !ForestMenu.Visible) menuGoneAt = now - click;
                var minimap = mission != null ? mission.GetComponent<Map01Minimap>() : null;
                if (minimapAt < 0 && minimap != null && minimap.Ready) minimapAt = now - click;
                var host = mission != null ? mission.GetComponent<ShadowVale.AI.Tactical.TacticalGraphHost>() : null;
                if (graphAt < 0 && host != null && host.Graph != null && host.Graph.VisibilityReady) graphAt = now - click;
                if (initAt >= 0) { calm = dt < .05 ? calm + 1 : 0; if (calm >= 60 && settledAt < 0) settledAt = now - click - .05 * 60; }
                if (settledAt >= 0 && graphAt >= 0 && minimapAt >= 0 && now - click > settledAt + 3) break;
            }
            Profiler.enabled = false; Profiler.enableBinaryLog = false; Profiler.logFile = "";
            log.Append($"click->Map 1 active {sceneAt:0.00} s\nclick->mission initialized {initAt:0.00} s\nclick->menu hidden {menuGoneAt:0.00} s\n")
               .Append($"click->minimap ready {minimapAt:0.00} s\nclick->tactical visibility ready {graphAt:0.00} s\nclick->frames steady (<50 ms) {settledAt:0.00} s\n")
               .Append($"editor ticks measured {frames}\nslow ticks (>100 ms):\n  ").Append(string.Join("\n  ", slow)).Append('\n');
            File.WriteAllText(Dir + "/timeline.txt", log.ToString());
        }

        static void Report()
        {
            var sb = new StringBuilder();
            string raw = Raw + ".raw";
            sb.Append($"profile {raw} exists={File.Exists(raw)} size={(File.Exists(raw) ? new FileInfo(raw).Length : 0)}\n");
            if (File.Exists(raw) && ProfilerDriver.LoadProfile(raw, false))
            {
                int first = ProfilerDriver.firstFrameIndex, lastFrame = ProfilerDriver.lastFrameIndex;
                sb.Append($"frames {first}..{lastFrame}\n");
                var self = new Dictionary<string, double>();
                var frameTimes = new List<(int, float)>();
                for (int f = first; f <= lastFrame; f++)
                {
                    using var view = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);
                    if (view == null || !view.valid) continue;
                    frameTimes.Add((f, view.frameTimeMs));
                    var stack = new Stack<int>(); stack.Push(view.GetRootItemID()); var kids = new List<int>();
                    while (stack.Count > 0)
                    {
                        int id = stack.Pop(); view.GetItemChildren(id, kids);
                        foreach (int k in kids)
                        {
                            string n = view.GetItemName(k);
                            double ms = view.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnSelfTime);
                            self[n] = (self.TryGetValue(n, out var v) ? v : 0) + ms;
                            stack.Push(k);
                        }
                    }
                }
                sb.Append($"total captured {frameTimes.Sum(x => x.Item2) / 1000:0.00} s over {frameTimes.Count} frames\n\nTOP SELF TIME (whole capture):\n");
                foreach (var kv in self.OrderByDescending(x => x.Value).Take(45)) sb.Append($"  {kv.Value,9:0.0} ms  {kv.Key}\n");
                sb.Append("\nSLOWEST FRAMES:\n");
                foreach (var (f, ms) in frameTimes.OrderByDescending(x => x.Item2).Take(6))
                {
                    sb.Append($"frame {f}: {ms:0.0} ms\n");
                    using var view = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);
                    Dump(view, view.GetRootItemID(), 0, ms, sb);
                }
            }
            else sb.Append("profile could not be loaded\n");
            File.WriteAllText(Dir + "/profile.txt", sb.ToString());
        }

        const string Map1 = "Assets/_Project/Scenes/Maps/Map 1.unity";
        const string TmpFolder = "Assets/_TmpStartupProfile";
        static string Unpacked => TmpFolder + "/Map 1 Unpacked.unity";
        static string NoPlants => TmpFolder + "/Map 1 NoPlants.unity";
        static readonly string[] PlantRoots = { "Detailed layout", "03 Surroundings" };

        /// <summary>(A) Play straight from the open Map 1 (no menu): editor time from pressing Play to a playable map.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator DirectPlayFromOpenMapOne()
        {
            Directory.CreateDirectory(Dir);
            EditorSceneManager.OpenScene(Map1);
            EditorSceneManager.playModeStartScene = null;
            SessionState.SetFloat("TmpStartup.t0", (float)EditorApplication.timeSinceStartup);
            yield return new EnterPlayMode();
            yield return AfterDirectPlay();
            yield return new ExitPlayMode();
        }

        static IEnumerator AfterDirectPlay()
        {
            double t0 = SessionState.GetFloat("TmpStartup.t0", 0);
            double resumed = EditorApplication.timeSinceStartup - t0;
            Map01Mission mission = null;
            while ((mission = Object.FindFirstObjectByType<Map01Mission>()) == null || !mission.IsInitialized || mission.ModernCombat == null) yield return null;
            double ready = EditorApplication.timeSinceStartup - t0;
            double last = T; int calm = 0; double steadyAt = -1; double begin = T;
            while (T - begin < 20 && steadyAt < 0) { yield return null; double dt = T - last; last = T; calm = dt < .05 ? calm + 1 : 0; if (calm >= 60) steadyAt = EditorApplication.timeSinceStartup - t0 - 3; }
            File.WriteAllText(Dir + "/direct.txt", $"press Play -> test resumes in play mode {resumed:0.00} s\npress Play -> mission initialized {ready:0.00} s\npress Play -> frames steady (<50 ms) {steadyAt:0.00} s\n");
        }

        /// <summary>(B) Load time of Map 1 as it is, with its plants unpacked from their prefabs, and with no plants at all.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator LoadTimeWithAndWithoutPlantPrefabs()
        {
            Directory.CreateDirectory(Dir);
            if (!File.Exists(Unpacked) || !File.Exists(NoPlants)) BuildVariants();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            yield return CompareLoads();
            yield return new ExitPlayMode();
        }

        static void BuildVariants()
        {
            Directory.CreateDirectory(TmpFolder);
            var sb = new StringBuilder();
            foreach (bool remove in new[] { false, true })
            {
                var scene = EditorSceneManager.OpenScene(Map1, OpenSceneMode.Single);
                int count = 0;
                foreach (var root in scene.GetRootGameObjects().Where(r => PlantRoots.Any(p => r.name.StartsWith(p))))
                    foreach (var t in root.GetComponentsInChildren<Transform>(true).ToArray())
                    {
                        if (t == null || !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
                        var source = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                        string path = source != null ? AssetDatabase.GetAssetPath(source) : "";
                        if (!path.Contains("/ForestV2/Prefabs/")) continue; // the plants only
                        count++;
                        if (remove) Object.DestroyImmediate(t.gameObject);
                        else PrefabUtility.UnpackPrefabInstance(t.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    }
                string target = remove ? NoPlants : Unpacked;
                EditorSceneManager.SaveScene(scene, target, true);
                sb.Append($"{(remove ? "removed" : "unpacked")} {count} plant instances -> {target} ({new FileInfo(target).Length / 1024 / 1024} MB)\n");
            }
            File.WriteAllText(Dir + "/variants.txt", sb.ToString());
            AssetDatabase.Refresh();
        }

        static IEnumerator CompareLoads()
        {
            var sb = new StringBuilder();
            foreach (string path in new[] { Map1, Unpacked, NoPlants, Map1, Unpacked, NoPlants })
            {
                for (int i = 0; i < 10; i++) yield return null;
                double before = T;
                EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
                double worst = 0, last = T; int frames = 0;
                while (SceneManager.GetActiveScene().path != path && T - before < 120) { yield return null; worst = System.Math.Max(worst, T - last); last = T; frames++; }
                double loaded = T - before;
                for (int i = 0; i < 5; i++) { yield return null; worst = System.Math.Max(worst, T - last); last = T; }
                sb.Append($"{Path.GetFileNameWithoutExtension(path),-18} load {loaded:0.00} s, longest frame {worst:0.00} s\n");
                // Unload it with an empty scene before the next one, and give the GC a moment.
                var empty = SceneManager.CreateScene("Tmp empty " + Time.frameCount); SceneManager.SetActiveScene(empty);
                yield return SceneManager.UnloadSceneAsync(path);
                yield return Resources.UnloadUnusedAssets();
            }
            File.WriteAllText(Dir + "/compare.txt", sb.ToString());
        }

        [Test]
        public void AnalyzeSlowFrameDeep()
        {
            Assert.IsTrue(ProfilerDriver.LoadProfile(Raw + ".raw", false));
            var sb = new StringBuilder();
            int worst = -1; float worstMs = 0;
            for (int f = ProfilerDriver.firstFrameIndex; f <= ProfilerDriver.lastFrameIndex; f++)
            {
                using var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);
                if (v != null && v.valid && v.frameTimeMs > worstMs) { worstMs = v.frameTimeMs; worst = f; }
            }
            sb.Append($"frame {worst}: {worstMs:0.0} ms (main thread)\n");
            using (var view = ProfilerDriver.GetHierarchyFrameDataView(worst, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false))
                DumpDeep(view, view.GetRootItemID(), 0, 8f, sb);
            // The loading thread does the reading: find it and dump the same frame there.
            for (int t = 1; t < 64; t++)
            {
                using var tv = ProfilerDriver.GetHierarchyFrameDataView(worst, t, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);
                if (tv == null || !tv.valid) continue;
                var kids = new List<int>(); tv.GetItemChildren(tv.GetRootItemID(), kids);
                float sum = kids.Sum(k => tv.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnTotalTime));
                if (sum < 500) continue;
                sb.Append($"\nTHREAD {t} '{tv.threadName}' ({tv.threadGroupName}): {sum:0.0} ms\n");
                DumpDeep(tv, tv.GetRootItemID(), 0, 40f, sb);
            }
            File.WriteAllText(Dir + "/slowframe.txt", sb.ToString());
        }

        [Test]
        public void AnalyzeSlowFrameThreads()
        {
            Assert.IsTrue(ProfilerDriver.LoadProfile(Raw + ".raw", false));
            int worst = -1; float worstMs = 0;
            for (int f = ProfilerDriver.firstFrameIndex; f <= ProfilerDriver.lastFrameIndex; f++)
            {
                using var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);
                if (v != null && v.valid && v.frameTimeMs > worstMs) { worstMs = v.frameTimeMs; worst = f; }
            }
            var sb = new StringBuilder($"frame {worst}: {worstMs:0.0} ms\n");
            for (int t = 0; t < 128; t++)
            {
                using var tv = ProfilerDriver.GetHierarchyFrameDataView(worst, t, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName | HierarchyFrameDataView.ViewModes.InvertHierarchy, HierarchyFrameDataView.columnSelfTime, false);
                if (tv == null || !tv.valid) continue;
                var kids = new List<int>(); tv.GetItemChildren(tv.GetRootItemID(), kids);
                var busy = kids.Select(k => (name: tv.GetItemName(k), self: tv.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnSelfTime)))
                    .Where(x => x.name != "Semaphore.WaitForSignal" && x.name != "Idle" && !x.name.StartsWith("WaitFor")).OrderByDescending(x => x.self).ToList();
                float work = busy.Sum(x => x.self);
                sb.Append($"\nthread {t} '{tv.threadName}' ({tv.threadGroupName}): busy {work:0.0} ms\n");
                foreach (var x in busy.Take(12)) if (x.self >= 20) sb.Append($"    {x.self,9:0.0} ms  {x.name}\n");
            }
            File.WriteAllText(Dir + "/threads.txt", sb.ToString());
        }

        static void DumpDeep(HierarchyFrameDataView view, int id, int depth, float minMs, StringBuilder sb)
        {
            if (depth > 24) return;
            var kids = new List<int>(); view.GetItemChildren(id, kids);
            foreach (int k in kids.OrderByDescending(k => view.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnTotalTime)))
            {
                float total = view.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnTotalTime);
                if (total < minMs) break;
                float calls = view.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnCalls);
                sb.Append(new string(' ', 2 + depth)).Append($"{total:0.0} ms x{calls:0}  {view.GetItemName(k)}\n");
                DumpDeep(view, k, depth + 1, minMs, sb);
            }
        }

        // Children worth at least 3% of the frame, down to eight levels.
        static void Dump(HierarchyFrameDataView view, int id, int depth, float frameMs, StringBuilder sb)
        {
            if (depth > 8) return;
            var kids = new List<int>(); view.GetItemChildren(id, kids);
            foreach (int k in kids.OrderByDescending(k => view.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnTotalTime)))
            {
                float total = view.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnTotalTime);
                if (total < frameMs * .03f) break;
                sb.Append(new string(' ', 2 + depth * 2)).Append($"{total:0.0} ms  {view.GetItemName(k)}\n");
                Dump(view, k, depth + 1, frameMs, sb);
            }
        }
    }
}
