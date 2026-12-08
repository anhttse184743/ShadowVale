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
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ShadowVale.Map01.Editor
{
    internal static class Map01TidalFlat
    {
        private const string ScenePath = "Assets/_Project/Scenes/Maps/Map 1.unity";
        private const string Art = "Assets/_Project/Art/Environment/Map01_Mangrove/";
        private const float EstuaryLevel = -.25f;
        private const float CreekLevel = .14f;
        private const float ShelterShift = -3.65f;
        private static readonly Vector3[] Camps =
        {
            new(40, 3.0977566f, -80), new(65, 6, -13), new(68, 8.25f, 58)
        };
        private static readonly Vector2[] CampRadii = { new(9, 10), new(13, 12), new(19, 18) };

        private sealed class Profile
        {
            private readonly Vector3[] left, right;
            public Profile(RiverWater river)
            {
                left = river.leftBank.ToArray();
                right = river.rightBank.ToArray();
            }

            public (float center, float halfWidth) Channel(float z)
            {
                if (z < left[0].z || z > left[^1].z)
                    return (Mathf.Sin(z * .036f) * 9, 7.6f);
                float row = (z - left[0].z) / (left[^1].z - left[0].z) * (left.Length - 1);
                int i = Mathf.Min(Mathf.FloorToInt(row), left.Length - 2);
                float a = Mathf.Lerp(left[i].x, left[i + 1].x, row - i);
                float b = Mathf.Lerp(right[i].x, right[i + 1].x, row - i);
                return ((a + b) * .5f, (b - a) * .5f);
            }

            public float Land(Vector3 p)
            {
                var (center, originalWidth) = Channel(p.z);
                float distance = Mathf.Abs(p.x - center);
                float profile = Creek(p.z);
                float flat = .37f + Mathf.PerlinNoise(p.x * .040f + 43, p.z * .043f + 77) * .40f;
                flat += Mathf.PerlinNoise(p.x * .15f + 344, p.z * .15f + 41) * .07f;
                // Keep the estuary section and jetty approach at their authored elevations.
                float estuary = 1 - Smooth(1.7f, 6f, distance - originalWidth);
                float landing = 1 - Smooth(11, 16, Vector2.Distance(new(p.x, p.z), new(-7, 87)));
                float estuaryGround = Mathf.Lerp(flat, p.y, Mathf.Max(estuary, landing));
                float halfWidth = 2.0f + Mathf.PerlinNoise(p.z * .036f + 21, 83) * 1.1f;
                float edge = distance - halfWidth;
                float ford = Ford(p.z);
                float water = Water(p.z);
                float depth = Mathf.Lerp(.36f, .075f, ford);
                float low = water - depth * (1 - Smooth(-halfWidth, -.28f, edge));
                low += .058f * Smooth(-.28f, .86f, edge);
                float creek = Mathf.Lerp(low, flat, Smooth(1.9f, 7.3f, edge));
                float y = Mathf.Lerp(estuaryGround, creek, profile);

                for (int i = 0; i < Camps.Length; i++)
                {
                    float radius = Distance(p, Camps[i], CampRadii[i]);
                    float pad = Mathf.Clamp(p.y + CampShift(i), .29f, 1.20f);
                    y = Mathf.Lerp(y, pad, 1 - Smooth(.84f, 1.28f, radius));
                }

                float shelter = ShelterWeight(p);
                y = Mathf.Lerp(y, p.y + ShelterShift, shelter);

                // Preserve the grade to the single timber bridge.
                float flank = Mathf.Abs(Mathf.Abs(p.x - 6.4661837f) - 13.4f);
                float approach = (1 - Smooth(.8f, 6f, flank)) * (1 - Smooth(1.5f, 4.5f, Mathf.Abs(p.z - 65)));
                return Mathf.Lerp(y, 1.39f, approach);
            }
        }

        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open a saved Map 1 in Edit Mode.");
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath);
            var roots = scene.GetRootGameObjects().Select(r => r.transform).ToArray();
            var all = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Named(string name) => all.Single(t => t != null && t.name == name);
            var ground = all.Single(t => t.name.StartsWith("Continuous hills")).GetComponent<MeshCollider>();
            var ring = Named("Ground ring").GetComponent<MeshFilter>();
            var river = Named("Winding river").GetComponent<RiverWater>();
            var nav = ground.transform.parent.GetComponent<NavMeshSurface>();
            if (AssetDatabase.GetAssetPath(ground.sharedMesh) == Art + "Tidal flats.asset")
                throw new InvalidOperationException("Tidal flats are already applied to this scene.");
            var profile = new Profile(river);
            var keep = Named("Crossing 65");
            var remove = new[] { Named("Crossing -65"), Named("Crossing 0") };
            var oldRing = new GameObject("Temporary horizon sampler") { hideFlags = HideFlags.HideAndDontSave };
            var ringCollider = oldRing.AddComponent<MeshCollider>();
            oldRing.transform.SetPositionAndRotation(ring.transform.position, ring.transform.rotation);
            oldRing.transform.localScale = ring.transform.lossyScale;
            ringCollider.sharedMesh = ring.sharedMesh;

            try
            {
                Physics.SyncTransforms();
                var before = RouteStatuses(all);
                var shoreOld = AssetDatabase.GetAssetPath(ground.sharedMesh);
                File.WriteAllText("Library/tidal-flat-old-ground.txt", shoreOld);
                var offsets = BakeCheckpointOffsets(ground, profile);
                var saveSystem = all.Select(t => t.GetComponent<Map01SaveSystem>()).Single(component => component != null);
                var serializedSave = new SerializedObject(saveSystem);
                serializedSave.FindProperty("tidalElevationOffsets").objectReferenceValue = offsets;
                serializedSave.ApplyModifiedPropertiesWithoutUndo();
                var moves = PlanPlacements(roots, ground, ringCollider, profile).ToArray();
                var guards = all.Select(t=>t.GetComponent<Map01EnemyController>()).Where(g=>g != null).ToArray();
                var patrols = guards.ToDictionary(g=>g, g=>g.PatrolPoints.Select(p=>Shift(p, ground, profile, false)).ToArray());
                float oldPeak = ground.bounds.max.y;
                float oldRingPeak = ring.GetComponent<Renderer>().bounds.max.y;
                var flat = Warped(ground.sharedMesh, ground.transform, profile, "Tidal flats");
                ground.GetComponent<MeshFilter>().sharedMesh = flat;
                ground.sharedMesh = flat;
                var newRing = Warped(ring.sharedMesh, ring.transform, profile, "Tidal flats horizon");
                ring.sharedMesh = newRing;
                foreach (var (target, y) in moves)
                {
                    if (target == null)
                        continue;
                    var p = target.position;
                    target.position = new Vector3(p.x, y, p.z);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                }
                foreach (var guard in guards)
                    SetPatrol(guard, patrols[guard]);

                foreach (var crossing in remove)
                    Object.DestroyImmediate(crossing.gameObject);
                Object.DestroyImmediate(keep.Find("Mud and stone crossing").gameObject);
                foreach (var renderer in keep.GetComponentsInChildren<MeshRenderer>(true))
                    renderer.enabled = true;

                foreach (var volume in all.Where(t => t != null && t.name == "River navigation exclusion"))
                    FitExclusion(volume, profile);

                Physics.SyncTransforms();
                ringCollider.sharedMesh = newRing;
                Physics.SyncTransforms();
                RebuildHorizon(all, ringCollider);
                FitWater(river, ground, profile);
                FitOutsideWater(Named("River beyond the map"), profile);
                Object.DestroyImmediate(oldRing);
                RebuildNavigation(nav);
                var after = RouteStatuses(all);
                Verify(river, ground, profile, before, after, oldPeak, oldRingPeak, ring);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save Map 1.");
            }
            finally
            {
                if (oldRing != null)
                    Object.DestroyImmediate(oldRing);
            }
        }

        private static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        private static float Creek(float z) => 1 - Smooth(53, 65, z);
        private static float Water(float z) => Mathf.Lerp(EstuaryLevel, CreekLevel, Creek(z));
        private static float Ford(float z) => 1 - Smooth(2.2f, 4.7f, Mathf.Min(Mathf.Abs(z), Mathf.Abs(z + 65)));
        private static float CampShift(int i) => .68f - Camps[i].y;
        private static float Distance(Vector3 p, Vector3 anchor, Vector2 radius) =>
            new Vector2((p.x - anchor.x) / radius.x, (p.z - anchor.z) / radius.y).magnitude;

        private static float ShelterWeight(Vector3 p)
        {
            float room = Distance(p, new Vector3(-65, 0, -62), new Vector2(13, 12));
            float ramp = (1 - Smooth(2.6f, 7f, Mathf.Abs(p.x + 65))) *
                Smooth(-92, -84, p.z) * (1 - Smooth(-70, -66, p.z));
            return Mathf.Max(1 - Smooth(.83f, 1.35f, room), ramp);
        }

        private static bool Height(MeshCollider surface, Vector3 p, out float y)
        {
            bool hit = surface.Raycast(new Ray(new Vector3(p.x, 110, p.z), Vector3.down), out var contact, 220);
            y = contact.point.y;
            return hit;
        }

        private static Vector3 Shift(Vector3 p, MeshCollider surface, Profile profile, bool rigid)
        {
            for (int i = 0; i < Camps.Length; i++)
                if (rigid && Distance(p, Camps[i], CampRadii[i]) < 1.07f)
                    return p + Vector3.up * CampShift(i);
            float shelter = ShelterWeight(p);
            if (rigid && shelter > .92f)
                return p + Vector3.up * ShelterShift;
            if (!Height(surface, p, out float old))
                return p + Vector3.up * (ShelterShift * shelter);
            float elevation = profile.Land(new Vector3(p.x, old, p.z));
            return p + Vector3.up * (elevation - old);
        }

        private static IEnumerable<(Transform target, float y)> PlanPlacements(
            Transform[] roots, MeshCollider ground, MeshCollider ring, Profile profile)
        {
            foreach (var root in roots)
            {
                if (root.name is "Sun" or "Map 1 / navigation startup")
                    continue;
                if (root.GetComponent<Camera>() != null)
                {
                    yield return (root, Shift(root.position, ground, profile, true).y);
                    continue;
                }
                foreach (Transform child in root)
                    foreach (var move in Move(child, root.name.StartsWith("03 Surroundings")))
                        yield return move;
            }

            IEnumerable<(Transform target, float y)> Move(Transform t, bool outside)
            {
                if (t.name is "Winding river" or "Boundary" or "HUD" or "Ground ring" or "River beyond the map" ||
                    t.name.StartsWith("Continuous hills") || t.name.StartsWith("Crossing ") ||
                    t.name.StartsWith("B — captive jetty") || t.name.StartsWith("River navigation exclusion") ||
                    t.name.StartsWith("Distant forest") || t.GetComponent<Light>() != null)
                    yield break;
                var p = t.position;
                if (t.name == "Near forest" || (p.sqrMagnitude < .00001f && t.childCount > 0))
                {
                    foreach (Transform child in t)
                        foreach (var move in Move(child, outside))
                            yield return move;
                    yield break;
                }

                if (!outside && (Mathf.Abs(p.x) > 110 || Mathf.Abs(p.z) > 100))
                    yield break;
                if (p.z > 76 && Vector2.Distance(new(p.x, p.z), new(-7, 87)) < 13f)
                    yield break;
                bool plant = t.GetComponent<LODGroup>() != null || t.name.StartsWith("hide_bush_", StringComparison.Ordinal);
                float y = Shift(p, outside ? ring : ground, profile, !plant).y;
                if (Mathf.Abs(y - p.y) > .001f)
                    yield return (t, y);
            }
        }

        private static void SetPatrol(Map01EnemyController guard, Vector3[] points)
        {
            var serialized = new SerializedObject(guard);
            var patrol = serialized.FindProperty("patrolPoints");
            for (int i = 0; i < points.Length; i++)
                patrol.GetArrayElementAtIndex(i).vector3Value = points[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TextAsset BakeCheckpointOffsets(MeshCollider oldGround, Profile profile)
        {
            const int width = Map01SaveSystem.TerrainGridWidth, height = Map01SaveSystem.TerrainGridHeight;
            string path = Art + "Tidal elevation offsets.bytes";
            using (var output = new BinaryWriter(File.Create(path)))
            {
                for (int row = 0; row < height; row++)
                for (int col = 0; col < width; col++)
                {
                    var p = new Vector3(col - 110, 0, row - 100);
                    var sample = new Vector3(Mathf.Clamp(p.x, -109.99f, 109.99f), 0, Mathf.Clamp(p.z, -99.99f, 99.99f));
                    float offset;
                    if (Height(oldGround, sample, out float old))
                    {
                        p.y = old;
                        float baseline = old;
                        if ((Mathf.Abs(p.z) < 1.85f && Mathf.Abs(p.x) <= 13.5f) ||
                            (Mathf.Abs(p.z + 65) < 1.85f && Mathf.Abs(p.x + 6.466f) <= 13.5f))
                            baseline = Mathf.Max(baseline, 1.42f);
                        offset = profile.Land(p) - baseline;
                    }
                    else
                        offset = ShelterShift * ShelterWeight(p);
                    output.Write((short)Mathf.RoundToInt(offset * 100));
                }
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<TextAsset>(path);
        }

        private static Mesh Warped(Mesh original, Transform t, Profile profile, string name)
        {
            var mesh = Object.Instantiate(original);
            mesh.name = name;
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                var point = t.TransformPoint(vertices[i]);
                point.y = profile.Land(point);
                vertices[i] = t.InverseTransformPoint(point);
            }
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveMesh(mesh);
        }

        private static void FitExclusion(Transform volume, Profile profile)
        {
            float z = volume.position.z;
            if (z >= 65)
                return;
            if (Mathf.Min(Mathf.Abs(z), Mathf.Abs(z + 65)) < 4.1f)
            {
                volume.gameObject.SetActive(false);
                return;
            }
            var modifier = volume.GetComponent<NavMeshModifierVolume>();
            if (modifier == null)
                return;
            var (center, originalWidth) = profile.Channel(z);
            volume.position = new Vector3(center, Water(z) - .25f, z);
            var size = modifier.size;
            size.x = Mathf.Lerp(originalWidth, 2.25f, Creek(z)) * 2;
            size.y = 1.2f;
            modifier.size = size;
        }

        private static void RebuildHorizon(Transform[] all, MeshCollider ring)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Duoc_Horizon.fbx")
                .GetComponentInChildren<MeshFilter>().sharedMesh;
            foreach (var t in all.Where(t => t != null && t.name.StartsWith("Distant forest ")))
            {
                var original = AssetDatabase.LoadAssetAtPath<Mesh>(
                    "Assets/_Project/Scenes/Maps/Map 1/Surroundings/" + t.name + ".asset");
                var bark = original.GetSubMesh(2);
                var positions = original.vertices;
                var instances = new List<CombineInstance>();
                for (int i = bark.firstVertex; i < bark.firstVertex + bark.vertexCount; i += 10)
                {
                    var p = (positions[i] + positions[i + 2] + positions[i + 4] + positions[i + 6] + positions[i + 8]) / 5;
                    float scale = (positions[i + 1].y - p.y) / 4;
                    var world = t.TransformPoint(p);
                    if (Height(ring, world, out float y))
                        p.y = t.InverseTransformPoint(new Vector3(world.x, y - .05f, world.z)).y;
                    instances.Add(new CombineInstance { mesh = model,
                        transform = Matrix4x4.TRS(p, Quaternion.Euler(0, i * 37, 0), Vector3.one * scale) });
                }
                var mesh = new Mesh { name = t.name + " mangrove", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(instances.ToArray());
                mesh.tangents = Array.Empty<Vector4>();
                MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.High);
                t.GetComponent<MeshFilter>().sharedMesh = SaveMesh(mesh);
            }
        }

        private static void FitWater(RiverWater river, MeshCollider ground, Profile profile)
        {
            const int columns = 48;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var data = new List<Vector2>();
            var bank = new List<Vector3>();
            var bankUv = new List<Vector2>();
            var wetTriangles = new List<int>();
            for (int row = 0; row < river.leftBank.Length; row++)
            {
                float z = river.leftBank[row].z;
                float y = Water(z);
                var (center, width) = profile.Channel(z);
                float sampleZ = Mathf.Clamp(z, -99.999f, 99.999f);
                float GroundAt(float x)
                {
                    if (!Height(ground, new Vector3(x, 0, sampleZ), out float h))
                        throw new InvalidOperationException("Missing channel bed at " + x + ", " + z);
                    return h;
                }
                float FindBank(int direction)
                {
                    float minimum = 0, maximum = width + 5;
                    for (int step = 0; step < 16; step++)
                    {
                        float mid = (minimum + maximum) * .5f;
                        if (GroundAt(center + direction * mid) < y)
                            minimum = mid;
                        else
                            maximum = mid;
                    }
                    return center + direction * (minimum + maximum) * .5f;
                }

                float left = z >= 65 ? river.leftBank[row].x : FindBank(-1);
                float right = z >= 65 ? river.rightBank[row].x : FindBank(1);
                river.leftBank[row] = new Vector3(left, y, z);
                river.rightBank[row] = new Vector3(right, y, z);
                for (int col = 0; col <= columns; col++)
                {
                    float x = Mathf.Lerp(left - 1.75f, right + 1.75f, col / (float)columns);
                    vertices.Add(river.transform.InverseTransformPoint(new Vector3(x, y, z)));
                    uv.Add(new Vector2(Mathf.InverseLerp(left, right, x), z));
                    data.Add(new Vector2(y - GroundAt(x), .9f * Creek(z)));
                }
                foreach (int direction in new[] { -1, 1 })
                {
                    for (int col = 0; col <= 8; col++)
                    {
                        float u = col / 8f;
                        float x = (direction < 0 ? left : right) + direction * Mathf.Lerp(-.08f, 1.7f, u);
                        bank.Add(river.transform.InverseTransformPoint(new Vector3(x, GroundAt(x) + .006f, z)));
                        bankUv.Add(new Vector2(u, z));
                        if (row == 0 || col == 0)
                            continue;
                        int d = bank.Count - 1, a = d - 19, b = d - 18, c = d - 1;
                        wetTriangles.AddRange(direction > 0 ? new[] { a, c, d, a, d, b } : new[] { a, d, c, a, b, d });
                    }
                }
            }
            river.waveDamping = river.leftBank.Select(p => .9f * Creek(p.z)).ToArray();
            var channel = Grid("Tidal creek and estuary", vertices, uv, columns + 1);
            channel.SetUVs(1, data);
            river.GetComponent<MeshFilter>().sharedMesh = SaveMesh(channel);
            var mud = new Mesh { name = "Tidal creek wet bank" };
            mud.SetVertices(bank);
            mud.SetUVs(0, bankUv);
            mud.SetTriangles(wetTriangles, 0);
            mud.RecalculateNormals();
            mud.RecalculateBounds();
            river.transform.Find("Damp shoreline").GetComponent<MeshFilter>().sharedMesh = SaveMesh(mud);
            EditorUtility.SetDirty(river);
            Map01RiverInteractions.Install(river);
        }

        private static void FitOutsideWater(Transform t, Profile profile)
        {
            var filter = t.GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(filter.sharedMesh);
            mesh.name = "Tidal creek horizon water";
            var vertices = mesh.vertices;
            var uv = mesh.uv;
            var data = mesh.uv2;
            for (int i = 0; i < vertices.Length; i++)
            {
                var p = t.TransformPoint(vertices[i]);
                if (p.z >= 0)
                    continue;
                var (center, _) = profile.Channel(p.z);
                float halfWidth = 2 + Mathf.PerlinNoise(p.z * .036f + 21, 83) * 1.1f;
                p.x = center + (uv[i].x * 2 - 1) * (halfWidth + 1.75f);
                p.y = CreekLevel;
                vertices[i] = t.InverseTransformPoint(p);
                data[i].y = .9f;
            }
            mesh.vertices = vertices;
            mesh.uv2 = data;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            filter.sharedMesh = SaveMesh(mesh);
        }

        private static Mesh Grid(string name, List<Vector3> points, List<Vector2> uv, int rowSize)
        {
            var faces = new List<int>();
            for (int i = rowSize; i < points.Count; i++)
            {
                if (i % rowSize == 0)
                    continue;
                int a = i - rowSize - 1;
                faces.AddRange(new[] { a, i, i - rowSize, a, i - 1, i });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh SaveMesh(Mesh mesh)
        {
            string path = Art + mesh.name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        private static void RebuildNavigation(NavMeshSurface navigation)
        {
            navigation.RemoveData();
            navigation.BuildNavMesh();
            var data = navigation.navMeshData;
            if (data == null)
                throw new InvalidOperationException("Could not bake the tidal-flat NavMesh.");
            string path = Art + "Tidal flats navigation.asset";
            var old = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if (old == null)
                AssetDatabase.CreateAsset(data, path);
            else
            {
                EditorUtility.CopySerialized(data, old);
                navigation.RemoveData();
                navigation.navMeshData = old;
                navigation.AddData();
            }
            EditorUtility.SetDirty(navigation);
        }

        private static Dictionary<string, bool> RouteStatuses(Transform[] all)
        {
            var names = new[] { "A_PlayerStart", "A_BaseReport", "B_HungCaptive", "C1_MissionAnchor", "C2_MissionAnchor", "C3_MissionAnchor" };
            var points = names.Select(name => all.Single(t => t != null && t.name == name)).ToArray();
            var results = new Dictionary<string, bool>();
            bool Route(Vector3 from, Vector3 to)
            {
                var path = new NavMeshPath();
                return NavMesh.SamplePosition(from, out var start, 3, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(to, out var end, 3, NavMesh.AllAreas) &&
                    NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) &&
                    path.status == NavMeshPathStatus.PathComplete;
            }
            for (int i = 1; i < points.Length; i++)
            {
                results["Start to " + names[i]] = Route(points[0].position, points[i].position);
                results["Jetty to " + names[i]] = Route(points[2].position, points[i].position);
            }
            foreach (var guard in all.Where(t=>t != null).Select(t=>t.GetComponent<Map01EnemyController>()).Where(g=>g!=null))
                for (int i=0; i<guard.PatrolPoints.Count; i++)
                    results[$"{guard.name} patrol {i} ({guard.GetInstanceID()})"] = Route(guard.PatrolPoints[i],
                        guard.PatrolPoints[(i+1)%guard.PatrolPoints.Count]);
            return results;
        }

        private static void Verify(RiverWater river, MeshCollider ground, Profile profile,
            Dictionary<string, bool> before, Dictionary<string, bool> after, float oldPeak, float oldRingPeak, MeshFilter ring)
        {
            var report = new List<string> { $"Playable ground peak {oldPeak:F2} -> {ground.bounds.max.y:F2} m",
                $"Outside ground peak {oldRingPeak:F2} -> {ring.GetComponent<Renderer>().bounds.max.y:F2} m" };
            var clearances = new List<float>();
            int creekSamples = 0, estuarySamples = 0;
            for (int row = 0; row < river.leftBank.Length; row++)
            {
                var a = river.leftBank[row];
                var b = river.rightBank[row];
                var p = (a + b) * .5f;
                if (p.z >= 65)
                {
                    if (p.y != EstuaryLevel)
                        throw new InvalidOperationException("Estuary level changed.");
                    estuarySamples++;
                }
                else if (p.z > -99 && p.z <= 52)
                {
                    if (!river.TrySample(p, 0, out var water) ||
                        Mathf.Abs(water.height - p.y) > .014f || b.x - a.x > 8)
                        throw new InvalidOperationException("Creek is not contained at " + p);
                    foreach (float x in new[] { a.x - 1.15f, b.x + 1.15f })
                        if (Height(ground, new Vector3(x, 0, p.z), out float h))
                            clearances.Add(h - p.y);
                    creekSamples++;
                }
            }
            clearances.Sort();
            report.Add($"Creek {creekSamples} rows, median bank clearance {clearances[clearances.Count/2]*100:F1} cm at 1.15 m from water's edge.");
            report.Add($"Estuary {estuarySamples} rows retain {EstuaryLevel:F2} m waterline.");
            foreach (var result in after)
                report.Add($"{result.Key}: {before[result.Key]} -> {result.Value}");
            File.WriteAllLines("Library/tidal-flat-verification.txt", report);
            var lost = after.Where(pair => before[pair.Key] && !pair.Value).Select(pair => pair.Key).ToArray();
            if (lost.Length != 0)
                throw new InvalidOperationException("Navigation regression: " + string.Join(", ", lost));
        }
    }
}
