using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Basin = ShadowVale.Map01.Map01ShallowWater.Basin;

namespace ShadowVale.Map01.Editor
{
    public static partial class Map01WetGround
    {
        private const string ScenePath = "Assets/_Project/Scenes/Maps/Map 1.unity";
        private const string Folder = "Assets/_Project/Art/Environment/Map01_Mangrove/";
        private static readonly Vector2[] DryAnchors =
        {
            new(-65,-65), new(40,-80), new(65,-13), new(68,58), new(-6,87)
        };
        private static readonly float[] DryRadii = { 31, 15, 18, 25, 15 };

        private static Vector2[] pickupPositions = Array.Empty<Vector2>();

        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorSceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Map 1 must be saved in Edit Mode.");
            var scene = EditorSceneManager.GetActiveScene().path == ScenePath
                ? EditorSceneManager.GetActiveScene() : EditorSceneManager.OpenScene(ScenePath);
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var ground = all.Single(t => t.name.StartsWith("Continuous hills", StringComparison.Ordinal)).GetComponent<MeshCollider>();
            var mission = all.Select(t => t.GetComponent<Map01Mission>()).Single(m => m != null);
            if (mission.GetComponent<Map01ShallowWater>() != null)
                throw new InvalidOperationException("This scene already has shaped puddles.");
            var river = all.Single(t => t.name == "Winding river").GetComponent<RiverWater>();
            var nav = ground.transform.parent.GetComponent<NavMeshSurface>();
            var existingLayout = all.Select(t => t.GetComponent<Map01RescueLayout>()).FirstOrDefault(t => t != null);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Rescue/Map01RescueLayout.prefab");
            var layout = existingLayout != null ? existingLayout :
                ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponent<Map01RescueLayout>();
            var guards = Map01Rescue.SquadNames.Select(name => all.Single(t => t.name == name)).ToArray();
            var points = layout.guardPosts.Concat(layout.patrolRoutes.Where(t=>t != null).SelectMany(r=>r.Cast<Transform>()))
                .Concat(layout.pursuitSites).Distinct().ToArray();
            var plants = all.Where(t => t.name == "Mangrove visuals").ToArray();
            var random = new System.Random(42593);
            pickupPositions = AssetDatabase.LoadAssetAtPath<Map01StoneSiteData>(Map01StoneSitesBuilder.AssetPath)
                .sites.Select(site => Xz(site.position)).ToArray();

            Physics.SyncTransforms();
            nav.AddData();
            var before = MissionRoutes(all);
            var offsets = new List<string>();
            var basins = PlaceWater(ground, river, plants, points, random, out int ruts);
            if (ruts < 4 || basins.Count - ruts < 14)
                throw new InvalidOperationException($"Could not fit enough water: {ruts} ruts, {basins.Count - ruts} pools.");
            var mesh = ShapeGround(ground, river, basins);
            ground.sharedMesh = mesh;
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            Physics.SyncTransforms();

            var marsh = new GameObject("Shallow forest water");
            marsh.transform.SetParent(ground.transform.parent, false);
            marsh.layer = LayerMask.NameToLayer("Water");
            var water = MakeWater(marsh, ground, river, basins);
            var shallow = mission.gameObject.AddComponent<Map01ShallowWater>();
            shallow.Configure(ground, water, basins.ToArray());

            var mounds = MakeMounds(ground, river, basins, plants, points, random);
            Physics.SyncTransforms();
            RebuildNavigation(nav);

            var roots = new RootClearance(plants, points);
            var reserved = new List<Vector3>();
            for (int i = 0; i < points.Length; i++)
            {
                var marker = points[i];
                var old = marker.position;
                var search = old;
                bool onAuthoredDeck = NavMesh.SamplePosition(old, out var deck, .31f, NavMesh.AllAreas)
                    && Mathf.Abs(deck.position.y - old.y) < .18f;
                if (!onAuthoredDeck && TryGround(ground, old, out float currentGround))
                    search.y = currentGround;
                var clear = ClearPost(search, roots, reserved);
                marker.position = clear;
                PrefabUtility.RecordPrefabInstancePropertyModifications(marker);
                if (i < guards.Length)
                {
                    guards[i].position = clear;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(guards[i]);
                    reserved.Add(clear);
                }
                offsets.Add($"{marker.name}: {old:F2} -> {clear:F2}; root clearance verified.");
            }
            VerifyPatrols(layout, roots);
            var actor = Object.FindFirstObjectByType<CharacterController>();
            var start = actor != null ? actor.transform.position : all.Single(t => t.name == "A_PlayerStart").position;
            FitApproaches(ground, layout, plants, start);
            Physics.SyncTransforms();
            var after = MissionRoutes(all);
            var lost = before.Keys.Where(key => before[key] && !after[key]).ToArray();
            if (lost.Length != 0)
                throw new InvalidOperationException("NavMesh lost mission routes: " + string.Join(", ", lost));

            var wetCenters = basins.Count(b =>
            {
                var p = new Vector3(b.center.x, b.level, b.center.y);
                return TryGround(ground, p, out float y) && shallow.TryGetSurface(new Vector3(p.x, y, p.z), out _);
            });
            if (wetCenters != basins.Count)
                throw new InvalidOperationException($"{basins.Count - wetCenters} basins have an invalid center.");
            EditorUtility.SetDirty(shallow);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the wet terrain scene.");
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Library");
            File.WriteAllLines("Library/wet-ground-validation.txt",
                new[] { $"{basins.Count - ruts} root pools, {ruts} ruts, {mounds} termite mounds.",
                        $"{wetCenters}/{basins.Count} water centers detected from the collision bed.",
                        $"{points.Length} rescue posts, patrol stops and pursuit markers clear; three rescue approaches reachable.",
                        $"{before.Count(pair=>pair.Value)} existing mission routes retained.",
                        $"Playable mesh: {mesh.vertexCount} vertices; visual and physics share the mesh." }
                .Concat(offsets));
        }

        private static bool TryGround(MeshCollider ground, Vector3 at, out float height)
        {
            float top = ground.bounds.max.y + 1;
            bool found = ground.Raycast(new Ray(new Vector3(at.x, top, at.z), Vector3.down),
                out var hit, ground.bounds.size.y + 2);
            height = hit.point.y;
            return found;
        }

        private static float Smooth(float min, float max, float x) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(min, max, x));

        private static float OpenGround(RiverWater river, Vector3 point)
        {
            int row = Mathf.Clamp(Mathf.RoundToInt((point.z + 100) * 2), 0, river.leftBank.Length - 1);
            float channelDistance = Mathf.Max(river.leftBank[row].x - point.x, point.x - river.rightBank[row].x);
            float open = Smooth(1.8f, 5f, channelDistance) *
                (1 - Smooth(102, 107, Mathf.Abs(point.x))) * (1 - Smooth(91, 97, Mathf.Abs(point.z)));
            var p = new Vector2(point.x, point.z);
            for (int i = 0; i < DryAnchors.Length; i++)
                open *= Smooth(DryRadii[i], DryRadii[i] + 5, Vector2.Distance(p, DryAnchors[i]));
            return open;
        }

        private static List<Basin> PlaceWater(MeshCollider ground, RiverWater river, Transform[] plants,
            Transform[] rescue, System.Random random, out int ruts)
        {
            var result = new List<Basin>();
            var lines = new (Vector2 center, float heading)[]
            {
                (new(-30,-76),.37f), (new(-33,-40),.12f), (new(-22,-11),-.2f),
                (new(-22,35),.35f), (new(-26,66),.13f), (new(28,-52),-.34f),
                (new(26,14),.54f), (new(29,63),-.34f)
            };
            foreach (var (center, heading) in lines)
            {
                var direction = new Vector2(Mathf.Sin(heading), Mathf.Cos(heading));
                for (int attempt = 0; attempt < 45; attempt++)
                {
                    var at = center;
                    if (attempt != 0)
                        at += new Vector2(Next(random, -5, 5), Next(random, -6, 6));
                    var shape = new Basin { center = at, direction = direction, radius = new Vector2(Next(random, 4.4f, 7.3f), Next(random, .9f, 1.26f)),
                        depth = Next(random, .08f, .125f), phase = Next(random, 0, 6.3f) };
                    if (!TryBasin(shape, result, ground, river, rescue, out var ready))
                        continue;
                    result.Add(ready);
                    break;
                }
            }
            ruts = result.Count;
            // Sample the actual imported đước instances, consistently across rebakes.
            foreach (var t in plants.Where(p => PrefabUtility.GetCorrespondingObjectFromSource(p.gameObject)?.name == "Duoc")
                      .OrderBy(_ => random.Next()))
            {
                var angle = Next(random, 0, 6.3f);
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var at = new Vector2(t.position.x, t.position.z) + direction * Next(random, .42f, 1.05f);
                var shape = new Basin { center = at, direction = direction,
                    radius = new Vector2(Next(random, 1.45f, 2.75f), Next(random, .92f, 1.6f)),
                    depth = Next(random, .068f, .14f), phase = Next(random, 0, 6.3f) };
                if (!TryBasin(shape, result, ground, river, rescue, out var ready))
                    continue;
                result.Add(ready);
                if (result.Count >= ruts + 32)
                    break;
            }
            return result;
        }

        private static float Next(System.Random random, float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        private static bool TryBasin(Basin basin, List<Basin> used, MeshCollider ground, RiverWater river,
            Transform[] rescue, out Basin ready)
        {
            ready = basin;
            if (pickupPositions.Any(at => Vector2.Distance(at, basin.center) < basin.radius.x + 1.0f) ||
                used.Any(previous => Vector2.Distance(previous.center, basin.center) <
                (previous.radius.x + basin.radius.x) * 1.15f + .8f))
                return false;
            var side = new Vector2(-basin.direction.y, basin.direction.x);
            var samples = new List<float>();
            for (int i = 0; i <= 12; i++)
            {
                float angle = i * Mathf.PI / 6;
                var position = i == 12 ? basin.center : basin.center +
                    basin.direction * (Mathf.Cos(angle) * basin.radius.x * 1.03f) +
                    side * (Mathf.Sin(angle) * basin.radius.y * 1.06f);
                var at = new Vector3(position.x, 0, position.y);
                if (OpenGround(river, at) < .86f || !TryGround(ground, at, out float y) ||
                    rescue.Any(marker => Vector2.Distance(position, new Vector2(marker.position.x, marker.position.z)) < 1.5f))
                    return false;
                samples.Add(y);
            }
            float middle = samples[^1];
            samples.Sort();
            if (samples[^1] - samples[0] > .29f)
                return false;
            ready.level = Mathf.Min(middle + .018f, samples[4] + .072f);
            return true;
        }

        private static Mesh ShapeGround(MeshCollider ground, RiverWater river, List<Basin> basins, bool addRoughness = true)
        {
            var source = ground.sharedMesh;
            var vertices = source.vertices.ToList();
            var uv = source.uv.ToList();
            bool hasUv = uv.Count == vertices.Count;
            var original = source.triangles;
            // Subdivide around the ruts and pools. Split each shared edge only once so the
            // old mesh and subdivided parts meet with identical positions.
            var splits = new Dictionary<(int, int), int>();
            var cells = new bool[original.Length / 3];
            for (int i = 0; i < original.Length; i += 3)
            {
                var midpoint = ground.transform.TransformPoint((vertices[original[i]] + vertices[original[i + 1]] + vertices[original[i + 2]]) / 3f);
                if (!basins.Any(basin => Near(basin, midpoint, 1.8f)))
                    continue;
                cells[i/3] = true;
                Split(original[i], original[i+1]);
                Split(original[i+1], original[i+2]);
                Split(original[i+2], original[i]);
            }

            void Split(int a, int b)
            {
                var key = (Mathf.Min(a,b), Mathf.Max(a,b));
                if (splits.ContainsKey(key))
                    return;
                splits.Add(key, vertices.Count);
                vertices.Add((vertices[a] + vertices[b]) * .5f);
                if (hasUv)
                    uv.Add((uv[a] + uv[b]) * .5f);
            }
            int Edge(int a, int b) => splits.TryGetValue((Mathf.Min(a,b), Mathf.Max(a,b)), out var index) ? index : -1;

            var triangles = new List<int>(original.Length * 2);
            for (int i = 0; i < original.Length; i += 3)
            {
                int a = original[i], b = original[i+1], c = original[i+2];
                int ab = Edge(a,b), bc = Edge(b,c), ca = Edge(c,a);
                if (ab < 0 && bc < 0 && ca < 0)
                {
                    triangles.AddRange(new[] { a,b,c });
                    continue;
                }
                if (cells[i/3])
                {
                    triangles.AddRange(new[] { a,ab,ca, ab,b,bc, ca,bc,c, ab,bc,ca });
                    continue;
                }
                int centre = vertices.Count;
                vertices.Add((vertices[a] + vertices[b] + vertices[c]) / 3);
                if (hasUv)
                    uv.Add((uv[a] + uv[b] + uv[c]) / 3);
                if (ab < 0) triangles.AddRange(new[] { centre,a,b });
                else triangles.AddRange(new[] { centre,a,ab, centre,ab,b });
                if (bc < 0) triangles.AddRange(new[] { centre,b,c });
                else triangles.AddRange(new[] { centre,b,bc, centre,bc,c });
                if (ca < 0) triangles.AddRange(new[] { centre,c,a });
                else triangles.AddRange(new[] { centre,c,ca, centre,ca,a });
            }
            for (int i = 0; i < vertices.Count; i++)
            {
                var p = ground.transform.TransformPoint(vertices[i]);
                float open = OpenGround(river, p);
                float rough = (Mathf.PerlinNoise(p.x * .73f + 63, p.z * .73f + 78) - .5f) * .072f
                    + (Mathf.PerlinNoise(p.x * .24f + 29, p.z * .24f + 27) - .5f) * .07f;
                if (addRoughness) p.y += rough * open;
                foreach (var basin in basins)
                {
                    if (!Near(basin, p, .6f))
                        continue;
                    float r = basin.RadiusAt(p);
                    if (r < 1.16f)
                    {
                        float bottom = Mathf.Lerp(-basin.depth, .065f, Smooth(.42f, .93f, r));
                        p.y = Mathf.Lerp(p.y, basin.level + bottom, 1 - Smooth(.93f, 1.16f, r));
                    }
                }
                vertices[i] = ground.transform.InverseTransformPoint(p);
            }
            var mesh = new Mesh { name = "Tidal flats with rain pools", indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            if (hasUv)
                mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return Save(mesh);
        }

        private static bool Near(Basin basin, Vector3 p, float margin)
        {
            var d = new Vector2(p.x, p.z) - basin.center;
            return Mathf.Abs(Vector2.Dot(d, basin.direction)) < basin.radius.x * 1.24f + margin &&
                Mathf.Abs(Vector2.Dot(d, new Vector2(-basin.direction.y, basin.direction.x))) < basin.radius.y * (1.33f + basin.bend) + margin;
        }

        private static RiverWater MakeWater(GameObject go, MeshCollider terrain, RiverWater river, List<Basin> basins)
        {
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var depths = new List<Vector2>();
            var footprint = new List<bool>();
            var triangles = new List<int>();
            foreach (var basin in basins)
            {
                var side = new Vector2(-basin.direction.y, basin.direction.x);
                int length = Mathf.CeilToInt(basin.radius.x * 9);
                int width = Mathf.CeilToInt(basin.radius.y * 9);
                int first = points.Count;
                for (int z = 0; z <= length; z++)
                for (int x = 0; x <= width; x++)
                {
                    float a = Mathf.Lerp(-1.18f, 1.18f, z/(float)length);
                    float b = Mathf.Lerp(-1.22f, 1.22f, x/(float)width) + basin.BendAt(a);
                    var at = basin.center + basin.direction * (a * basin.radius.x) + side * (b * basin.radius.y);
                    var point = new Vector3(at.x, basin.level, at.y);
                    points.Add(go.transform.InverseTransformPoint(point));
                    uv.Add(new Vector2(x/(float)width, a * basin.radius.x));
                    depths.Add(new Vector2(TryGround(terrain, point, out float ground) ? point.y - ground : 0, 1));
                    footprint.Add(basin.RadiusAt(point) <= 1.12f);
                    if (z == 0 || x == 0)
                        continue;
                    int d = first + z*(width+1)+x, c = d-1, bb = d-width-1, aa = bb-1;
                    if (NearWet(aa, bb, c))
                        triangles.AddRange(new[] { aa,bb,c });
                    if (NearWet(bb, c, d))
                        triangles.AddRange(new[] { bb,d,c });
                }
            }
            bool NearWet(int a, int b, int c) => footprint[a] && footprint[b] && footprint[c] &&
                Mathf.Max(depths[a].x, depths[b].x, depths[c].x) >= -.015f;

            var mesh = new Mesh { name = "Forest puddles and water ruts" };
            mesh.indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, depths);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (go.TryGetComponent<RiverWater>(out var existingWater))
            {
                go.GetComponent<MeshFilter>().sharedMesh = Save(mesh);
                return existingWater;
            }
            go.AddComponent<MeshFilter>().sharedMesh = Save(mesh);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var material = new Material(river.waterRenderer.sharedMaterial) { name = "Still tidal water" };
            material.SetColor("_ShallowColor", new Color(.33f, .32f, .20f));
            material.SetColor("_DeepColor", new Color(.18f, .20f, .115f));
            material.SetFloat("_WaveAmplitude", 0);
            material.SetFloat("_FlowSpeed", .065f);
            renderer.sharedMaterial = Save(material);
            var ripples = go.AddComponent<RiverWater>();
            ripples.waveAmplitude = 0;
            ripples.flowSpeed = .065f;
            ripples.waterRenderer = renderer;
            return ripples;
        }

        private static int MakeMounds(MeshCollider ground, RiverWater river, List<Basin> water, Transform[] plants,
            Transform[] rescue, System.Random random)
        {
            var root = new GameObject("Termite mounds");
            root.transform.SetParent(ground.transform.parent, false);
            var material = TermiteClay(ground.GetComponent<MeshRenderer>().sharedMaterial);
            var candidates = new[] { new Vector2(-25,-78), new Vector2(-30,-48), new Vector2(27,-35),
                new Vector2(-27,-8), new Vector2(-25,26), new Vector2(27,44), new Vector2(-27,64) };
            int built = 0;
            foreach (var center in candidates)
            for (int attempt = 0; attempt < 32; attempt++)
            {
                var at = center + new Vector2(Next(random, -5, 5), Next(random, -5, 5));
                var p = new Vector3(at.x, 0, at.y);
                if (OpenGround(river, p) < .85f || !TryGround(ground, p, out float y) ||
                    water.Any(basin => Near(basin, p, 1)) ||
                    pickupPositions.Any(site => Vector2.Distance(site, at) < 2.5f) ||
                    plants.Any(t => (new Vector2(t.position.x, t.position.z) - at).sqrMagnitude < 2.55f * 2.55f) ||
                    rescue.Any(t => (new Vector2(t.position.x, t.position.z) - at).sqrMagnitude < 4f * 4f))
                    continue;
                p.y = y - .055f;
                var go = new GameObject($"Termite mound {++built:00}");
                go.transform.SetParent(root.transform, false);
                go.transform.position = p;
                var shape = TermiteMesh(go.name, random);
                go.AddComponent<MeshFilter>().sharedMesh = shape;
                go.AddComponent<MeshCollider>().sharedMesh = shape;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
                break;
            }
            if (built < 4)
                throw new InvalidOperationException($"Only {built} mound spots fit.");
            return built;
        }

        internal static Material TermiteClay(Material soil)
        {
            var clay = new Material(soil) { name = "Termite mound clay" };
            clay.SetFloat("_TermiteClay", 1);
            return Save(clay);
        }

        private static Mesh TermiteMesh(string name, System.Random random)
        {
            const int sides = 24;
            float height = Next(random, .61f, .95f), width = Next(random, .39f, .61f), phase = Next(random, 0, 6);
            var vertices = new List<Vector3>();
            var faces = new List<int>();
            float[] profile = { 1, .93f, .77f, .61f, .49f, .33f, .18f, .05f };
            for (int row = 0; row < profile.Length; row++)
            for (int col = 0; col < sides; col++)
            {
                float angle = col * Mathf.PI * 2 / sides;
                float h = row / (float)(profile.Length - 1);
                float radius = width * profile[row] * (1 + .15f * Mathf.Sin(angle*3 + phase+h*4)
                    + .08f * Mathf.Sin(angle*7 - h*9) + Next(random,-.08f,.08f));
                vertices.Add(new Vector3(Mathf.Cos(angle)*radius + h*.07f, height*h + Next(random,-.024f,.024f),
                    Mathf.Sin(angle)*radius*.84f - h*.08f));
                if (row == 0)
                    continue;
                int a = (row-1)*sides+col, c = (row-1)*sides+(col+1)%sides;
                faces.AddRange(new[] { a,a+sides,c, c,a+sides,c+sides });
            }
            int peak = vertices.Count;
            vertices.Add(new Vector3(.07f, height + .025f, -.08f));
            for (int col = 0; col < sides; col++)
                faces.AddRange(new[] { peak, peak - sides + (col + 1) % sides, peak - sides + col });
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Save(mesh);
        }

        private sealed class RootClearance
        {
            private readonly List<(Vector2 center, float y, float radius)> roots = new();

            public RootClearance(Transform[] trees, Transform[] markers)
            {
                foreach (var tree in trees)
                {
                    var at = tree.position;
                    if (!markers.Any(marker => Vector2.Distance(Xz(at), Xz(marker.position)) < 11))
                        continue;
                    var lod = tree.Find("LOD 0")?.GetComponent<MeshFilter>();
                    if (lod == null || lod.sharedMesh == null)
                        continue;
                    float reach = .11f;
                    foreach (var vertex in lod.sharedMesh.vertices)
                    {
                        var world = lod.transform.TransformPoint(vertex);
                        if (world.y >= at.y + .035f && world.y <= at.y + 1.57f)
                            reach = Mathf.Max(reach, Vector2.Distance(Xz(world), Xz(at)));
                    }
                    roots.Add((Xz(at), at.y, reach + .44f));
                }
            }

            public bool Clear(Vector3 point) =>
                !roots.Any(root => Mathf.Abs(root.y - point.y) < 1.8f && Vector2.Distance(root.center, Xz(point)) < root.radius);
        }

        private static Vector2 Xz(Vector3 point) => new(point.x, point.z);

        private static Vector3 ClearPost(Vector3 origin, RootClearance roots, IReadOnlyList<Vector3> reserved,
            Func<Vector3, bool> reachable = null)
        {
            for (float radius = 0; radius <= 6f; radius += .20f)
            for (int i = 0; i < (radius == 0 ? 1 : 36); i++)
            {
                float angle = i * Mathf.PI * 2 / 36;
                var probe = origin + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                if (NavMesh.SamplePosition(probe, out var hit, 1.6f, NavMesh.AllAreas) &&
                    Vector2.Distance(Xz(hit.position), Xz(probe)) < .20f &&
                    roots.Clear(hit.position) && !reserved.Any(p => Vector2.Distance(Xz(p), Xz(hit.position)) < .85f) &&
                    (reachable == null || reachable(hit.position)))
                    return hit.position;
            }
            throw new InvalidOperationException("No root-free rescue location near " + origin.ToString("F2"));
        }

        internal static void FitApproaches(MeshCollider ground, Map01RescueLayout layout, Transform[] plants, Vector3 start)
        {
            var approaches = layout.transform.Find("Three approach directions").Cast<Transform>().ToArray();
            var roots = new RootClearance(plants, approaches);
            if (!NavMesh.SamplePosition(start, out var source, 3f, NavMesh.AllAreas))
                throw new InvalidOperationException("No NavMesh at the start of the rescue.");
            var path = new NavMeshPath();
            foreach (var marker in approaches)
            {
                var probe = marker.position;
                if (TryGround(ground, probe, out var y))
                    probe.y = y;
                marker.position = ClearPost(probe, roots, Array.Empty<Vector3>(), candidate =>
                    NavMesh.CalculatePath(source.position, candidate, NavMesh.AllAreas, path) &&
                    path.status == NavMeshPathStatus.PathComplete);
                PrefabUtility.RecordPrefabInstancePropertyModifications(marker);
            }
        }

        private static void VerifyPatrols(Map01RescueLayout layout, RootClearance roots)
        {
            for (int i = 0; i < layout.patrolRoutes.Length; i++)
            {
                var route = layout.patrolRoutes[i];
                if (route == null || route.childCount == 0)
                    continue;
                var path = new NavMeshPath();
                for (int j = 0; j <= route.childCount; j++)
                {
                    var from = j == 0 ? layout.guardPosts[i].position : route.GetChild(j - 1).position;
                    var to = route.GetChild(j % route.childCount).position;
                    if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                        throw new InvalidOperationException($"Rescue patrol {i} has no path at leg {j}.");
                }
            }
            foreach (var marker in layout.guardPosts.Concat(layout.pursuitSites)
                .Concat(layout.patrolRoutes.Where(t=>t != null).SelectMany(r=>r.Cast<Transform>())))
            {
                if (!roots.Clear(marker.position) || !NavMesh.SamplePosition(marker.position, out _, .14f, NavMesh.AllAreas))
                    throw new InvalidOperationException($"An unsound rescue marker remains at {marker.name}.");
            }
        }

        private static Dictionary<string, bool> MissionRoutes(Transform[] all)
        {
            var source = all.Single(t => t.name == "A_PlayerStart").position;
            var places = new[] { "A_BaseReport", "B_HungCaptive", "C1_MissionAnchor", "C2_MissionAnchor", "C3_MissionAnchor" };
            var path = new NavMeshPath();
            return places.ToDictionary(name => name, name =>
                NavMesh.SamplePosition(source, out var start, 3, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(all.Single(t => t.name == name).position, out var end, 3, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) &&
                path.status == NavMeshPathStatus.PathComplete);
        }

        private static void RebuildNavigation(NavMeshSurface surface)
        {
            surface.RemoveData();
            surface.BuildNavMesh();
            if (surface.navMeshData == null)
                throw new InvalidOperationException("The wet ground NavMesh bake failed.");
            surface.RemoveData();
            surface.navMeshData = Save(surface.navMeshData, "Wet forest navigation");
            surface.AddData();
            EditorUtility.SetDirty(surface);
        }

        private static T Save<T>(T asset, string name = null) where T : Object
        {
            string path = Folder + (name ?? asset.name) + (asset is Material ? ".mat" : ".asset");
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }
            EditorUtility.CopySerialized(asset, existing);
            Object.DestroyImmediate(asset);
            return existing;
        }
    }
}
