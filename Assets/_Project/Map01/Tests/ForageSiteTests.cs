using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace ShadowVale.Map01.Tests
{
    /// <summary>
    /// Wild greens to pick along the river (Map01ForageSites). The places are worked out by an editor tool and
    /// saved; the first test holds them to the tool's rules against the map as it is now, so moving a guard or
    /// the river without running "ShadowVale > Map 1 > Đặt bụi rau dại" again shows up here.
    /// </summary>
    public sealed class ForageSiteTests : ForestSceneTestBase
    {
        // Lambdas stay in static helpers: one capturing an iterator local breaks after the domain
        // reload EnterPlayMode triggers (see the note at the top of ForestFlowTests).

        private const string ScenePath = "Assets/_Project/Scenes/Maps/Map 1.unity";
        private static Map01Mission mission;
        private static Map01Inventory inventory;
        private static Map01ForageSites sites;

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        private static bool Reachable(Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath();
            return NavMesh.SamplePosition(from, out var a, 6, NavMesh.AllAreas) && NavMesh.SamplePosition(to, out var b, 6, NavMesh.AllAreas)
                && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        private static List<(Vector3 at, float sight)> Watched()
        {
            var watched = new List<(Vector3, float)>();
            foreach (var guard in Object.FindObjectsByType<Map01EnemyController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                watched.Add((guard.transform.position, guard.VisionRange + 2));
                foreach (var point in guard.PatrolPoints) watched.Add((point, guard.VisionRange + 2));
            }
            var layout = Resources.Load<Map01RescueLayout>("Rescue/Map01RescueLayout");
            float squad = Mathf.Max(layout.patrolVision, Map01Rescue.SquadNames.Select(GameObject.Find).Where(g => g != null)
                .Max(g => g.GetComponent<Map01EnemyController>().VisionRange)) + 2;
            foreach (var post in layout.guardPosts) watched.Add((post.position, squad));
            foreach (var route in layout.patrolRoutes) if (route != null) foreach (Transform point in route) watched.Add((point.position, squad));
            return watched;
        }

        /// <summary>How far a point is from the river's nearer edge, across the water's width at that point.</summary>
        private static float FromWater(Vector3[] river, Vector3 p)
        {
            float west = float.PositiveInfinity, east = float.NegativeInfinity;
            foreach (var v in river) if (Mathf.Abs(v.z - p.z) < 6f) { west = Mathf.Min(west, v.x); east = Mathf.Max(east, v.x); }
            if (west >= east) return float.PositiveInfinity;
            return p.x < (west + east) / 2 ? west - p.x : p.x - east;
        }

        /// <summary>A picture of the bush from a person's height a few steps off, for looking over (Logs/ForageReview, not committed).</summary>
        private static void Capture(string name, Transform target, float distance, float height, float yaw = 0)
        {
            var go = new GameObject("Review camera"); var camera = go.AddComponent<Camera>();
            camera.fieldOfView = 50; camera.nearClipPlane = .05f;
            Vector3 toward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            go.transform.position = target.position - toward.normalized * distance + Vector3.up * height;
            go.transform.LookAt(target.position + Vector3.up * .2f);
            Debug.Log($"[ForageReview] {name} start {Time.realtimeSinceStartup:0.0}");
            var rt = new RenderTexture(1280, 720, 24); var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                System.IO.Directory.CreateDirectory("Logs/ForageReview");
                WriteReviewFile("Logs/ForageReview/" + name + ".png", tex.EncodeToPNG());
                Debug.Log($"[ForageReview] {name} done {Time.realtimeSinceStartup:0.0}");
            }
            finally { RenderTexture.active = null; camera.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(go); }
        }

        [Test]
        public void SavedBushesGrowOnTheBanksOutOfSightAndWithinReach()
        {
            EditorSceneManager.OpenScene(ScenePath);
            Physics.SyncTransforms();
            var data = Resources.Load<Map01ForageSiteData>(Map01ForageSiteData.ResourcePath);
            Assert.IsNotNull(data, "Run ShadowVale > Map 1 > Đặt bụi rau dại.");
            Assert.GreaterOrEqual(data.sites.Length, 10, "Enough bushes along the river for a mission's worth of greens.");
            Assert.AreEqual(3, data.bushes.Length, "All three bush models are assigned.");
            Assert.Greater(data.regrowSeconds, 0f, "Picked bushes grow back.");

            var riverObject = GameObject.Find("Winding river");
            var mesh = riverObject.GetComponent<MeshFilter>().sharedMesh;
            var river = mesh.vertices.Select(v => riverObject.transform.TransformPoint(v)).ToArray();
            float water = river.Average(v => v.y);
            var watched = Watched();
            var stones = Resources.Load<Map01StoneSiteData>(Map01StoneSiteData.ResourcePath).sites;
            var start = Object.FindFirstObjectByType<CharacterController>().transform.position;

            for (int i = 0; i < data.sites.Length; i++)
            {
                var site = data.sites[i];
                string name = $"Bush {i:00} at {site.position}";
                Assert.That(site.style, Is.InRange(0, 2), name);
                Assert.That(site.greens, Is.InRange(1, 3), name);
                Assert.IsTrue(NavMesh.SamplePosition(site.position, out var ground, .6f, NavMesh.AllAreas), name + " stands on walkable ground.");
                Assert.Greater(ground.position.y, water + .2f, name + " is above the water.");
                Assert.That(FromWater(river, site.position), Is.InRange(1f, 8f), name + " grows a few steps from the water.");
                Assert.IsFalse(watched.Any(w => Flat(w.at, site.position) <= w.sight), name + " is in a guard's sight.");
                Assert.IsTrue(Reachable(start, site.position), name + " can be walked to from the base.");
                foreach (var stone in stones) Assert.GreaterOrEqual(Flat(stone.position, site.position), 6f, name + " is too near stones: [E] would offer both.");
                for (int k = 0; k < i; k++) Assert.GreaterOrEqual(Flat(data.sites[k].position, site.position), 18f, $"{name} is too near bush {k:00}.");
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator GreensArePickedWithEAndTheBushGrowsBack()
        {
            Map01OpeningCutscene.CancelPending();
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode(); yield return null; yield return null;
            mission = Object.FindFirstObjectByType<Map01Mission>();
            inventory = mission.GetComponent<Map01Inventory>();
            sites = mission.GetComponent<Map01ForageSites>();
            var interaction = mission.GetComponent<Map01PlayerInteraction>();
            foreach (var enemy in mission.Enemies) { enemy.enabled = false; enemy.GetComponent<NavMeshAgent>().enabled = false; }
            mission.ModernHealth.CinematicInvulnerable = true;
            mission.GetComponent<Map01Story>().Progress.rescueAccepted = true;
            mission.GetComponent<Map01Rescue>().MarkIntroSeen();

            var data = Resources.Load<Map01ForageSiteData>(Map01ForageSiteData.ResourcePath);
            Assert.IsNotNull(sites, "The mission plants the bushes.");
            Assert.AreEqual(data.sites.Length, sites.Count);
            var terrain = Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)
                .Single(collider => collider.name.StartsWith("Continuous hills", System.StringComparison.Ordinal));
            for (int i = 0; i < sites.Count; i++)
            {
                var point = sites.Point(i);
                // The save records picked points by id: each bush is one of the mission's points, under its own id.
                Assert.Contains(point, mission.Points, "Bush " + i);
                Assert.AreEqual(1, mission.Points.Count(p => p.id == point.id), "Id " + point.id);
                Assert.AreEqual(ForestPointKind.Loot, point.kind);
                Assert.AreEqual(1f, sites.Height(point), "Bush " + i + " starts full.");
                Assert.IsNotNull(point.GetComponentInChildren<Renderer>(), "Bush " + i + " has its model.");
                Assert.IsTrue(terrain.Raycast(new Ray(point.transform.position + Vector3.up, Vector3.down), out var hit, 3f) || Physics.Raycast(point.transform.position + Vector3.up, Vector3.down, out hit, 3f),
                    "Bush " + i + " has ground under it.");
                Assert.Less(Mathf.Abs(hit.point.y - point.transform.position.y), .15f, "Bush " + i + " stands on the ground.");
            }

            // By the real key: walk up to a bush, read the prompt, press [E].
            var routing = RouteInputToGame(); var keyboard = InputSystem.AddDevice<Keyboard>();
            var bush = sites.Point(0);
            int greens = data.sites[0].greens;
            var controller = mission.player.GetComponent<CharacterController>();
            controller.enabled = false; mission.player.position = bush.transform.position + new Vector3(.8f, .1f, 0); controller.enabled = true;
            yield return null; yield return null;
            Assert.AreSame(bush, interaction.Nearby, "Standing at the bush, it is what [E] offers.");
            Assert.AreEqual(Map01ForageSites.Label, bush.label);
            for (int i = 0; i < 3; i++) for (int yaw = 0; yaw < 360; yaw += 90) Capture($"bush_{i:00}_{yaw:000}", sites.Point(i).transform, 2.2f, 2f, yaw);
            int before = inventory.Count(Map01ForageSites.Item);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null; yield return null;
            Assert.AreEqual(before + greens, inventory.Count(Map01ForageSites.Item), "[E] puts the greens in the bag.");
            Assert.IsTrue(bush.used, "A picked bush has nothing more on it for now.");
            Assert.AreEqual(Map01ForageSites.PickedHeight, sites.Height(bush), .02f, "It is cut low.");
            for (int yaw = 0; yaw < 360; yaw += 90) Capture($"bush_00_{yaw:000}_picked", bush.transform, 2.2f, 2f, yaw);
            Assert.AreNotEqual(Map01ForageSites.Item, ForestInventory.Name(Map01ForageSites.Item), "The greens have a name in the bag.");
            Assert.IsNotNull(mission.GetComponent<Map01Hud>().ItemIcon(Map01ForageSites.Item), "And an icon.");
            interaction.Interact(bush);
            Assert.AreEqual(before + greens, inventory.Count(Map01ForageSites.Item), "Nothing twice.");

            // Half way to regrowing it stands half way up; then it has greens again.
            bush.restockAt = Time.time + bush.restockSeconds / 2;
            yield return null;
            Assert.AreEqual((1 + Map01ForageSites.PickedHeight) / 2, sites.Height(bush), .03f, "It grows back while the player is away.");
            bush.restockAt = Time.time;
            yield return null; yield return null;
            Assert.IsFalse(bush.used, "Grown back, it can be picked again.");
            Assert.AreEqual(1f, sites.Height(bush));
            interaction.Interact(bush);
            Assert.AreEqual(before + 2 * greens, inventory.Count(Map01ForageSites.Item), "The same bundles as the first time.");

            // What a restored save does: it sets which points are used. The bush follows either way.
            bush.used = false; yield return null; yield return null;
            Assert.AreEqual(1f, sites.Height(bush));
            bush.used = true; bush.restockAt = Time.time + bush.restockSeconds; yield return null; yield return null;
            Assert.AreEqual(Map01ForageSites.PickedHeight, sites.Height(bush), .02f);

            InputSystem.RemoveDevice(keyboard); RestoreInputRouting(routing);
            yield return new ExitPlayMode();
        }
    }
}
