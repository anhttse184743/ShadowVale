using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ShadowVale.Map01.Editor
{
    internal static class Map01Mangrove
    {
        private const string MapPath = "Assets/_Project/Scenes/Maps/Map 1.unity";
        private const string Art = "Assets/_Project/Art/Environment/Map01_Mangrove/";
        private static readonly HashSet<string> TreeNames = new()
        {
            "BroadleafTall_A", "BroadleafTall_B", "SpreadingTree", "Sapling", "BambooClump"
        };

        [MenuItem("ShadowVale/Map 1/Apply mangrove landscape")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != MapPath)
                scene = EditorSceneManager.OpenScene(MapPath);
            if (scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Apply the landscape to a saved Map 1 in Edit Mode.");

            var transforms = SceneTransforms(scene);
            var river = transforms.Select(t => t.GetComponent<RiverWater>()).Single(r => r != null && r.name == "Winding river");
            var ground = transforms.Select(t => t.GetComponent<MeshCollider>()).Single(c => c != null && c.sharedMesh != null &&
                AssetDatabase.GetAssetPath(c.sharedMesh).EndsWith("/StageTerrain.asset", StringComparison.Ordinal));
            var groundRing = transforms.Single(t => t.name == "Ground ring").GetComponent<MeshRenderer>();
            var mud = MaterialFor("Tidal mud", "ShadowVale/Map 1 Tidal Mud");
            var shoal = MaterialFor("Mud and stone", mud.shader.name);
            shoal.SetFloat("_Shoal", 1);
            var foliage = MaterialFor("Mangroves", "Universal Render Pipeline/Lit");
            foliage.SetTexture("_BaseMap", Load<Texture2D>("MangrovePalette.png"));
            foliage.SetFloat("_Cull", (float)CullMode.Off);
            foliage.SetFloat("_Smoothness", .17f);
            foliage.enableInstancing = true;
            EditorUtility.SetDirty(shoal);
            EditorUtility.SetDirty(foliage);

            var models = new[] { "Duoc", "Ban", "DuaNuoc" }
                .Select(name => new[] { Model(name), Model(name + "_LOD") }).ToArray();
            var horizon = Model("Duoc_Horizon");
            var plantPrefabs = models.Select((meshes, species) =>
                SavePlantPrefab(meshes[0].name, meshes, species == 0 ? horizon : meshes[1], foliage)).ToArray();
            var treeGroups = transforms.Where(t => TreeNames.Contains(t.name))
                .Select(t => t.GetComponent<LODGroup>()).Where(g => g != null).ToArray();
            var crossings = transforms.Where(t => t.name is "Crossing -65" or "Crossing 0" or "Crossing 65").ToArray();
            if (treeGroups.Length < 500 || crossings.Length != 3)
                throw new InvalidOperationException("The Map 1 landscape source is incomplete.");

            Physics.SyncTransforms();
            var planted = new int[3];
            foreach (var group in treeGroups)
            {
                var t = group.transform;
                var p = t.position;
                var isLowPlant = t.name is "BambooClump" or "Sapling";
                float bank = DistanceToBank(river, p);
                float patch = Mathf.PerlinNoise(p.x * .083f + 42, p.z * .058f + 19);
                // Bần occupies the tidal fringe. Đước dominates inland. Use established
                // understorey slots for dừa nước along the sheltered/brackish reach.
                int species = isLowPlant && bank < 32 && p.z > -15 && patch > .35f ? 2 :
                    bank < Mathf.Lerp(6, 19, patch) ? 1 : 0;
                var position = t.InverseTransformPoint(p);
                if (ground.Raycast(new Ray(p + Vector3.up * 20, Vector3.down), out var hit, 40))
                    position = t.InverseTransformPoint(new Vector3(p.x, hit.point.y, p.z));

                float target = Mathf.Clamp(group.size, 2.7f, 13f) * .91f;
                var capsule = t.GetComponent<CapsuleCollider>();
                float radius = capsule != null && capsule.enabled ? capsule.radius / .24f : .85f;
                radius = Mathf.Clamp(radius, .55f, 1.45f);
                if (species == 2)
                    target = Mathf.Min(target, 4.1f);

                foreach (var renderer in group.GetLODs().SelectMany(l => l.renderers).Where(r => r != null))
                {
                    renderer.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }

                var visuals = t.Find("Mangrove visuals");
                if (visuals != null && PrefabUtility.GetCorrespondingObjectFromSource(visuals.gameObject) != plantPrefabs[species])
                {
                    Object.DestroyImmediate(visuals.gameObject);
                    visuals = null;
                }
                if (visuals == null)
                {
                    visuals = ((GameObject)PrefabUtility.InstantiatePrefab(plantPrefabs[species], t)).transform;
                    visuals.name = "Mangrove visuals";
                }
                visuals.localPosition = position;
                visuals.localScale = new Vector3(radius, target / models[species][0].bounds.max.y, radius);
                PrefabUtility.RecordPrefabInstancePropertyModifications(visuals);
                PrefabUtility.RecordPrefabInstancePropertyModifications(visuals.gameObject);
                planted[species]++;
            }

            ground.GetComponent<MeshRenderer>().sharedMaterial = mud;
            groundRing.sharedMaterial = mud;
            foreach (var crossing in crossings)
                ReplaceCrossing(crossing, ground, shoal);

            int distant = ReplaceHorizon(transforms, horizon, foliage);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save Map 1.");
            Debug.Log($"Mangrove landscape: {planted[0]} đước, {planted[1]} bần, {planted[2]} dừa nước, {distant} distant tiles and {crossings.Length} crossing surfaces.");
        }

        private static GameObject SavePlantPrefab(string name, Mesh[] models, Mesh distant, Material foliage)
        {
            var root = new GameObject(name);
            try
            {
                var group = root.AddComponent<LODGroup>();
                var meshes = new[] { models[0], models[1], distant };
                var heights = new[] { .15f, .05f, .009f };
                var lods = new LOD[meshes.Length];
                for (int level = 0; level < meshes.Length; level++)
                {
                    var renderer = Visual(root.transform, "LOD " + level, meshes[level], foliage);
                    renderer.shadowCastingMode = level == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    lods[level] = new LOD(heights[level], new Renderer[] { renderer });
                }
                group.SetLODs(lods);
                group.RecalculateBounds();
                return PrefabUtility.SaveAsPrefabAsset(root, Art + name + ".prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static float DistanceToBank(RiverWater river, Vector3 point)
        {
            int index = Mathf.Clamp(Mathf.RoundToInt(Mathf.InverseLerp(river.leftBank[0].z, river.leftBank[^1].z, point.z) *
                (river.leftBank.Length - 1)), 0, river.leftBank.Length - 1);
            return Mathf.Min(Mathf.Abs(point.x - river.leftBank[index].x), Mathf.Abs(point.x - river.rightBank[index].x));
        }

        private static void ReplaceCrossing(Transform crossing, MeshCollider ground, Material material)
        {
            var deck = crossing.Find("Walkable deck").GetComponent<BoxCollider>();
            var rails = crossing.Cast<Transform>().Where(t => t.name == "Handrail")
                .Select(t => t.GetComponent<BoxCollider>()).OrderBy(c => c.bounds.center.z).ToArray();
            if (rails.Length != 2)
                throw new InvalidOperationException("Crossing collider layout changed: " + crossing.name);

            // Rail and deck tops track the original supporting colliders. The skirts extend
            // into the bed outside the traversable top and are presentation geometry.
            var floor = deck.bounds;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const int segments = 54;
            const int rows = 9;
            for (int i = 0; i <= segments; i++)
            {
                float x = Mathf.Lerp(floor.min.x, floor.max.x, i / (float)segments);
                foreach (var rail in rails)
                {
                    var bounds = rail.bounds;
                    float side = bounds.center.z < floor.center.z ? -1 : 1;
                    float inner = side < 0 ? bounds.max.z : bounds.min.z;
                    float outer = side < 0 ? bounds.min.z : bounds.max.z;
                    float bulge = Mathf.PerlinNoise(x * .63f + 10, 7 + side);
                    float skirt = outer + side * Mathf.Lerp(.19f, .72f, bulge);
                    var ray = new Ray(new Vector3(x, 30, skirt), Vector3.down);
                    float bottom = ground.Raycast(ray, out var hit, 60) ? hit.point.y - .08f : -.8f;
                    float opening = Mathf.Max(
                        Mathf.Clamp01(1 - Mathf.Abs(x - floor.center.x + 3.3f) / 2.2f),
                        Mathf.Clamp01(1 - Mathf.Abs(x - floor.center.x - 2.5f) / 2.9f));
                    bottom = Mathf.Lerp(bottom, floor.max.y - .32f, Mathf.SmoothStep(0, 1, opening));
                    float topple = (bulge - .5f) * .44f;
                    var profile = new[]
                    {
                        new Vector3(x, floor.max.y, floor.center.z),
                        new Vector3(x, floor.max.y, Mathf.Lerp(floor.center.z, inner, .52f)),
                        new Vector3(x, floor.max.y, inner - side * .008f),
                        new Vector3(x, bounds.min.y, inner),
                        new Vector3(x, bounds.max.y + topple, Mathf.Lerp(inner, outer, .24f)),
                        new Vector3(x, bounds.max.y - .18f + topple, outer + side * (bulge - .5f) * .18f),
                        new Vector3(x, Mathf.Lerp(bounds.max.y, bottom, .34f), skirt),
                        new Vector3(x, Mathf.Lerp(bounds.max.y, bottom, .71f), skirt + side * .07f),
                        new Vector3(x, bottom, skirt + side * .06f)
                    };
                    vertices.AddRange(profile.Select(crossing.InverseTransformPoint));
                    if (i == 0)
                        continue;
                    int current = vertices.Count - rows;
                    for (int j = 0; j < rows - 1; j++)
                    {
                        int a = current + j - 2 * rows, b = a + 1, c = current + j, d = c + 1;
                        triangles.AddRange(side < 0 ? new[] { a, c, b, b, c, d } : new[] { a, b, c, b, d, c });
                    }
                }
            }

            string name = crossing.name + " rock shelf";
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            foreach (Transform child in crossing)
                if (child.name is "Walkable deck" or "Deck plank" or "Handrail" or "Pile")
                    child.GetComponent<MeshRenderer>().enabled = false;
            Visual(crossing, "Mud and stone crossing", SaveMesh(mesh), material);
        }

        private static int ReplaceHorizon(Transform[] transforms, Mesh model, Material foliage)
        {
            int count = 0;
            foreach (var t in transforms.Where(t => t.name.StartsWith("Distant forest ", StringComparison.Ordinal)))
            {
                var filter = t.GetComponent<MeshFilter>();
                var original = AssetDatabase.LoadAssetAtPath<Mesh>(
                    "Assets/_Project/Scenes/Maps/Map 1/Surroundings/" + t.name + ".asset");
                if (original == null || original.subMeshCount != 3)
                    throw new InvalidOperationException("Missing original horizon geometry: " + t.name);
                var bark = original.GetSubMesh(2);
                var source = original.vertices;
                var instances = new List<CombineInstance>();
                // The original horizon trunks are five-sided alternating base/tip rings.
                for (int i = bark.firstVertex; i < bark.firstVertex + bark.vertexCount; i += 10)
                {
                    var basePoint = (source[i] + source[i + 2] + source[i + 4] + source[i + 6] + source[i + 8]) / 5;
                    float size = (source[i + 1].y - basePoint.y) / 4;
                    instances.Add(new CombineInstance
                    {
                        mesh = model,
                        transform = Matrix4x4.TRS(basePoint, Quaternion.Euler(0, i * 37, 0), Vector3.one * size)
                    });
                }

                var combined = new Mesh { name = t.name + " mangrove", indexFormat = IndexFormat.UInt32 };
                combined.CombineMeshes(instances.ToArray());
                combined.tangents = Array.Empty<Vector4>();
                MeshUtility.SetMeshCompression(combined, ModelImporterMeshCompression.High);
                filter.sharedMesh = SaveMesh(combined);
                t.GetComponent<MeshRenderer>().sharedMaterials = new[] { foliage };
                count++;
            }
            return count;
        }

        private static Transform[] SceneTransforms(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();

        private static Transform Child(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null)
                return existing;
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static MeshRenderer Visual(Transform parent, string name, Mesh mesh, Material material)
        {
            var child = Child(parent, name).gameObject;
            var filter = child.GetComponent<MeshFilter>();
            if (filter == null)
                filter = child.AddComponent<MeshFilter>();
            var renderer = child.GetComponent<MeshRenderer>();
            if (renderer == null)
                renderer = child.AddComponent<MeshRenderer>();
            filter.sharedMesh = mesh;
            renderer.sharedMaterial = material;
            renderer.enabled = true;
            return renderer;
        }

        private static Mesh Model(string name)
        {
            var model = Load<GameObject>(name + ".fbx");
            var mesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
            if (mesh.bounds.max.y < 1 || mesh.bounds.min.y > 0 || mesh.subMeshCount != 1)
                throw new InvalidOperationException("Unexpected mesh axes, units or material slots: " + name +
                    " " + mesh.bounds + " (" + mesh.subMeshCount + " submeshes)");
            return mesh;
        }

        private static T Load<T>(string name) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Art + name);
            if (asset == null)
                throw new FileNotFoundException(Art + name);
            return asset;
        }

        private static Material MaterialFor(string name, string shaderName)
        {
            string path = Art + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;
            var shader = Shader.Find(shaderName);
            if (shader == null || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("Unavailable shader: " + shaderName);
            var material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
            return material;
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
    }
}

