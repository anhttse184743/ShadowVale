using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ShadowVale.Map01.Editor
{
    /// <summary>
    /// Works out where wild greens grow on Map 1 and writes them to Resources/Forage/Map01ForageSites
    /// (planted at run time by Map01ForageSites; Map 1.unity is not changed). Run it again after moving
    /// camps, guards, bridges or the river.
    /// <para>Rules: on the damp ground of either bank, a few steps back from the water and above it, about every
    /// <see cref="Every"/> m along each bank (the two banks staggered); walkable from the base; out of every guard's
    /// sight (plus 2 m) of his post or beat; at least <see cref="Spacing"/> m from another bush and
    /// <see cref="StoneClearance"/> m from the stones (Map01StoneSites), so [E] offers one thing at a time.</para>
    /// </summary>
    public static class Map01ForageSitesBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Maps/Map 1.unity";
        public const string AssetPath = "Assets/_Project/Map01/Resources/Forage/Map01ForageSites.asset";
        private const string ModelFolder = "Assets/_Project/Art/Environment/Map01Items/Meshes";

        public const float Every = 30f, Spacing = 18f, StoneClearance = 6f, VisionMargin = 2f;
        /// <summary>How far back from the water's edge a bush grows, and how high above the water.</summary>
        public const float BackNear = 2.5f, BackFar = 6.5f, AboveLow = .3f, AboveHigh = 2.6f;
        public const int MostSites = 18;

        [MenuItem("ShadowVale/Map 1/Đặt bụi rau dại")]
        public static void Build()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath);
            }
            Physics.SyncTransforms();

            var river = RiverVertices(out float water);
            if (river.Length == 0) throw new System.InvalidOperationException("Map 1 has no 'Winding river' mesh to grow greens beside.");
            var watched = Watched();
            var stones = Resources.Load<Map01StoneSiteData>(Map01StoneSiteData.ResourcePath)?.sites.Select(s => s.position).ToArray() ?? new Vector3[0];
            var player = Object.FindFirstObjectByType<CharacterController>();
            Vector3 start = player != null ? player.transform.position : Vector3.zero;

            var placed = new List<Vector3>();
            float south = river.Min(v => v.z) + 8, north = river.Max(v => v.z) - 8;
            foreach (int bank in new[] { -1, 1 })
            {
                // Staggered against the other bank, and against the stones' gravel bars (which start each bank at its south end).
                float next = south + (bank < 0 ? Every / 2 : Every / 4);
                for (float z = south; z <= north && placed.Count < MostSites; z += 2)
                    if (z >= next && TryBank(river, water, bank, z, watched, stones, placed, start, out var at)) { placed.Add(at); next = z + Every; }
            }

            // South to north, west bank first where two are level: an id is the place in this list.
            var ordered = placed.OrderBy(p => p.z).ThenBy(p => p.x).ToArray();
            var sites = new Map01ForageSiteData.Site[ordered.Length];
            var random = new System.Random(4231);
            for (int i = 0; i < ordered.Length; i++)
            {
                int style = i % 3; // All three bushes, in turn along the river.
                // The big bush (B) has a third bundle on it.
                sites[i] = new Map01ForageSiteData.Site { position = ordered[i], yaw = random.Next(360), style = style, greens = style == 1 ? 3 : 2 };
            }

            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
            var data = AssetDatabase.LoadAssetAtPath<Map01ForageSiteData>(AssetPath);
            if (data == null) { data = ScriptableObject.CreateInstance<Map01ForageSiteData>(); AssetDatabase.CreateAsset(data, AssetPath); }
            data.sites = sites;
            data.bushes = new[] { "A", "B", "C" }.Select(s => AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/Forage_wild_greens_{s}.fbx")).Where(m => m != null).ToArray();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();

            var report = new StringBuilder();
            report.AppendLine($"[Forage] {sites.Length} bushes, {sites.Sum(s => s.greens)} bundles of greens, regrow {data.regrowSeconds:0} s, {data.bushes.Length} bush models.");
            if (sites.Length > 0)
                report.AppendLine($"[Forage] nearest to the base: {sites.Min(s => Flat(s.position, start)):0} m; widest gap between neighbours along the river: {WidestGap(ordered):0} m.");
            foreach (var site in sites) report.AppendLine($"[Forage]   style {"ABC"[site.style]} x{site.greens} at ({site.position.x:0.0}, {site.position.y:0.0}, {site.position.z:0.0})");
            Debug.Log(report.ToString());
        }

        /// <summary>A bush on one bank at <paramref name="z"/>: walkable ground a few steps from the water, nobody watching.</summary>
        private static bool TryBank(Vector3[] river, float water, int bank, float z, List<(Vector3 at, float sight)> watched,
            Vector3[] stones, List<Vector3> placed, Vector3 start, out Vector3 at)
        {
            at = default;
            if (!Banks(river, z, out float west, out float east)) return false;
            float edge = bank < 0 ? west : east;
            for (float back = BackNear; back <= BackFar; back += 1f)
            {
                var wanted = new Vector3(edge + bank * back, water + 1f, z);
                if (!NavMesh.SamplePosition(wanted, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                Vector3 p = hit.position;
                float above = p.y - water, out_ = (p.x - edge) * bank;
                if (above < AboveLow || above > AboveHigh || out_ < 1.5f || out_ > BackFar + 1f) continue;
                if (InSight(watched, p) || stones.Any(s => Flat(s, p) < StoneClearance) || placed.Any(s => Flat(s, p) < Spacing)) continue;
                if (!Reachable(start, p)) continue;
                at = p;
                return true;
            }
            return false;
        }

        // ---- The map as the rules see it (the same survey as Map01StoneSitesBuilder) ----------

        internal static Vector3[] RiverVertices(out float water)
        {
            water = 0;
            var river = GameObject.Find("Winding river");
            if (river == null || !river.TryGetComponent<MeshFilter>(out var surface) || surface.sharedMesh == null) return new Vector3[0];
            var vertices = surface.sharedMesh.vertices.Select(v => river.transform.TransformPoint(v)).ToArray();
            water = vertices.Average(v => v.y);
            return vertices;
        }

        /// <summary>Every post and beat a guard watches from, with how far he sees plus the margin.</summary>
        internal static List<(Vector3 at, float sight)> Watched()
        {
            var watched = new List<(Vector3, float)>();
            foreach (var guard in Object.FindObjectsByType<Map01EnemyController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                watched.Add((guard.transform.position, guard.VisionRange + VisionMargin));
                foreach (var point in guard.PatrolPoints) watched.Add((point, guard.VisionRange + VisionMargin));
            }
            var layout = Resources.Load<Map01RescueLayout>("Rescue/Map01RescueLayout");
            if (layout != null)
            {
                float sight = Mathf.Max(layout.patrolVision, Map01Rescue.SquadNames.Select(GameObject.Find).Where(g => g != null)
                    .Select(g => g.GetComponent<Map01EnemyController>()).Where(g => g != null).Select(g => g.VisionRange).DefaultIfEmpty(0).Max()) + VisionMargin;
                foreach (var post in layout.guardPosts) if (post != null) watched.Add((post.position, sight));
                foreach (var route in layout.patrolRoutes) if (route != null) foreach (Transform point in route) watched.Add((point.position, sight));
            }
            return watched;
        }

        internal static bool InSight(List<(Vector3 at, float sight)> watched, Vector3 point) => watched.Any(w => Flat(w.at, point) <= w.sight);

        internal static bool Banks(Vector3[] river, float z, out float west, out float east)
        {
            west = float.PositiveInfinity; east = float.NegativeInfinity;
            foreach (var v in river) if (Mathf.Abs(v.z - z) < 6f) { west = Mathf.Min(west, v.x); east = Mathf.Max(east, v.x); }
            return west < east;
        }

        internal static bool Reachable(Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath();
            return NavMesh.SamplePosition(from, out var a, 6, NavMesh.AllAreas) && NavMesh.SamplePosition(to, out var b, 6, NavMesh.AllAreas)
                && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        private static float WidestGap(Vector3[] sites)
        {
            // Either bank counts: a walker on the river path reaches the other side at the bridges.
            float widest = 0;
            for (int i = 1; i < sites.Length; i++) widest = Mathf.Max(widest, sites[i].z - sites[i - 1].z);
            return widest;
        }

        internal static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}
