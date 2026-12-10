using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowVale.Map01.Editor
{
    /// <summary>
    /// Authoring for map layout groups (<see cref="MapLayoutGroup"/>): the clusters of scenery the web Designer can hide
    /// per difficulty. Groups live under a "_LayoutGroups" root in each map scene and only reference their members.
    /// Export writes Resources/MapLayoutGroups.json, which the game reads for legacy templates and the web catalog sync
    /// (tools/sync-unity-catalog.mjs) turns into the Designer's map. Batch mode:
    /// Unity.exe -batchmode -projectPath . -executeMethod ShadowVale.Map01.Editor.MapLayoutGroupsTool.ExportAll -quit
    /// (also BuildAll, ValidateAll, Survey).
    /// </summary>
    public static class MapLayoutGroupsTool
    {
        public const string RootName = "_LayoutGroups";
        public const string RegistryPath = "Assets/_Project/Resources/MapLayoutGroups.json";
        private const string LegacyPresetsPath = "Assets/_Project/Resources/MapLayoutPresets.json";
        private const float LinkDistance = 8f;
        private const float RegionSize = 30f;
        private const int MinRegionPlants = 4;
        private const int MaxAutoGroups = 16;

        public static readonly (string Code, string Scene, string Prefix)[] Maps =
        {
            ("map01", "Map 1", "m1"),
            ("map02", "Map 2", "m2"),
        };

        private static readonly string[] FoliageWords =
            { "fern", "grass", "bush", "shrub", "hedge", "lotus", "banana", "reed", "weed", "flower", "plant", "bụi" };

        public static string ScenePath(string scene) => $"Assets/_Project/Scenes/Maps/{scene}.unity";

        // ---------------------------------------------------------------- menu

        [MenuItem("ShadowVale/Map Layout/Create Group From Selection")]
        private static void CreateFromSelection()
        {
            var scene = SceneManager.GetActiveScene();
            var map = Maps.FirstOrDefault(entry => entry.Scene == scene.name);
            if (map.Code == null) { EditorUtility.DisplayDialog("Map Layout", "Open Map 1 or Map 2 first.", "OK"); return; }
            var members = Selection.transforms.Where(t => t.gameObject.scene == scene).Distinct().ToArray();
            if (members.Length == 0) { EditorUtility.DisplayDialog("Map Layout", "Select the scenery to group.", "OK"); return; }
            var problems = members.Select(m => (m, MapLayout.Check(m))).Where(p => p.Item2 != null).ToArray();
            if (problems.Length > 0)
            {
                EditorUtility.DisplayDialog("Map Layout", "These cannot be hidden safely:\n" +
                    string.Join("\n", problems.Take(12).Select(p => $"{p.m.name}: {p.Item2}")), "OK");
                return;
            }
            var root = Root(scene);
            var existing = root.GetComponentsInChildren<MapLayoutGroup>(true).Select(g => g.Id).ToHashSet();
            var id = UniqueId(map.Prefix + "_" + Slug(members[0].name), existing);
            var group = CreateGroup(root, id, members[0].name + " (" + members.Length + ")", members);
            Undo.RegisterCreatedObjectUndo(group.gameObject, "Create layout group");
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeObject = group.gameObject;
        }

        [MenuItem("ShadowVale/Map Layout/Validate Open Map")]
        private static void ValidateOpenMap()
        {
            var problems = Validate(SceneManager.GetActiveScene());
            if (problems.Count == 0) Debug.Log("[MapLayout] Layout groups are valid.");
            foreach (var problem in problems) Debug.LogError("[MapLayout] " + problem);
        }

        [MenuItem("ShadowVale/Map Layout/Export Registry For Web")]
        private static void ExportFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try { Export(); }
            finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        // ---------------------------------------------------------------- batch entry points

        /// <summary>Batch: one-time setup. Migrates the legacy presets into groups and templates, adds region groups, exports.</summary>
        public static void BuildAll() => Batch(() =>
        {
            var legacy = File.Exists(LegacyPresetsPath) ? JObject.Parse(File.ReadAllText(LegacyPresetsPath)) : null;
            var templates = new Dictionary<string, JArray>();
            foreach (var map in Maps)
            {
                var scene = EditorSceneManager.OpenScene(ScenePath(map.Scene), OpenSceneMode.Single);
                var root = Root(scene);
                foreach (var old in root.GetComponentsInChildren<MapLayoutGroup>(true)) UnityEngine.Object.DestroyImmediate(old.gameObject);
                var used = new HashSet<Transform>();
                var mapTemplates = new JArray(new JObject { ["id"] = MapDifficulty.OriginalPreset, ["name"] = "Original layout",
                    ["description"] = "Keep every scenery group as placed in Unity.", ["hidden_groups"] = new JArray() });
                var legacyMap = (legacy?["maps"] as JArray)?.OfType<JObject>().FirstOrDefault(m => (string)m["map_code"] == map.Code);
                foreach (var preset in (legacyMap?["presets"] as JArray ?? new JArray()).OfType<JObject>())
                {
                    var presetId = (string)preset["id"];
                    if (presetId == MapDifficulty.OriginalPreset) continue;
                    var markers = (preset["hidden"] as JArray ?? new JArray()).OfType<JObject>().ToArray();
                    var found = markers.Select(marker => FindMarker(scene, marker)).Where(t => t != null && MapLayout.Check(t) == null).Distinct().ToList();
                    if (found.Count < markers.Length) Debug.LogWarning($"[MapLayout] {map.Code}/{presetId}: matched {found.Count} of {markers.Length} legacy markers.");
                    var ids = new JArray();
                    int index = 1;
                    foreach (var cluster in Clusters(found, LinkDistance))
                    {
                        var id = $"{map.Prefix}_{presetId}_{index}";
                        CreateGroup(root, id, $"{(string)preset["name"]} · cluster {index}", cluster.ToArray());
                        ids.Add(id);
                        used.UnionWith(cluster);
                        index++;
                    }
                    mapTemplates.Add(new JObject { ["id"] = presetId, ["name"] = preset["name"], ["description"] = preset["description"], ["hidden_groups"] = ids });
                }
                templates[map.Code] = mapTemplates;
                AddRegionGroups(scene, root, map.Prefix, used);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Export(templates);
            if (File.Exists(LegacyPresetsPath)) AssetDatabase.DeleteAsset(LegacyPresetsPath);
            return ValidateMaps();
        });

        /// <summary>Batch: re-exports Resources/MapLayoutGroups.json from the scenes, keeping its templates.</summary>
        public static void ExportAll() => Batch(() => { Export(); return ValidateMaps(); });

        /// <summary>Batch: fails if any map's layout groups are unsafe or the export is stale.</summary>
        public static void ValidateAll() => Batch(() =>
        {
            int problems = ValidateMaps();
            var expected = BuildRegistry(ReadTemplates()).ToString(Formatting.Indented) + "\n";
            var actual = File.Exists(RegistryPath) ? File.ReadAllText(RegistryPath) : "";
            if (Normalize(actual) != Normalize(expected)) { Debug.LogError("[MapLayout] " + RegistryPath + " is stale: run Export Registry For Web."); problems++; }
            return problems;
        });

        /// <summary>Batch: logs the scenery each map could group (to tune the automatic grouping).</summary>
        public static void Survey() => Batch(() =>
        {
            foreach (var map in Maps)
            {
                var scene = EditorSceneManager.OpenScene(ScenePath(map.Scene), OpenSceneMode.Single);
                var all = Candidates(scene, new HashSet<Transform>(), false);
                var report = new StringBuilder($"[MapLayout] Survey {map.Code}: {all.Count} foliage candidates\n");
                foreach (var kind in all.GroupBy(t => t.name).OrderByDescending(g => g.Count()).Take(30))
                    report.AppendLine($"  {kind.Count(),5} {kind.Key}  eligible={kind.Count(t => MapLayout.Check(t) == null)} " +
                        $"sight={kind.Count(t => BlocksSight(t))} problem={kind.Select(t => MapLayout.Check(t)).FirstOrDefault(p => p != null)}");
                var eligible = Candidates(scene, new HashSet<Transform>(), true);
                report.AppendLine($"  eligible and away from gameplay points: {eligible.Count}; sight cover in scene: " +
                    Objects<Map01SightCover>(scene).Length + "; forest points: " + Objects<ForestPoint>(scene).Length);
                Debug.Log(report.ToString());
            }
            return 0;
        });

        // ---------------------------------------------------------------- groups

        private static GameObject Root(Scene scene)
        {
            var root = scene.GetRootGameObjects().FirstOrDefault(go => go.name == RootName);
            if (root != null) return root;
            root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            return root;
        }

        private static MapLayoutGroup CreateGroup(GameObject root, string id, string name, Transform[] members)
        {
            var go = new GameObject(id);
            go.transform.SetParent(root.transform, false);
            var group = go.AddComponent<MapLayoutGroup>();
            group.Configure(id, name, members);
            return group;
        }

        private static Transform FindMarker(Scene scene, JObject marker)
        {
            var name = (string)marker["name"];
            var position = new Vector3((float)marker["x"], (float)marker["y"], (float)marker["z"]);
            var matches = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Where(t => t.name == name && (t.localPosition - position).sqrMagnitude < .000001f).Take(2).ToArray();
            return matches.Length == 1 ? matches[0] : null;
        }

        /// <summary>Plants that can be hidden: foliage by name, LOD roots or plain meshes, safe per MapLayout.Check.</summary>
        private static List<Transform> Candidates(Scene scene, HashSet<Transform> exclude, bool awayFromGameplay)
        {
            var points = awayFromGameplay ? GameplayPoints(scene) : new List<(Vector3, float)>();
            var result = new List<Transform>();
            foreach (var t in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)))
            {
                if (exclude.Contains(t) || !t.gameObject.activeInHierarchy) continue;
                var label = t.name.ToLowerInvariant();
                if (!FoliageWords.Any(label.Contains)) continue;
                bool lodRoot = t.GetComponent<LODGroup>() != null;
                bool plainMesh = !lodRoot && t.GetComponent<MeshRenderer>() != null && t.GetComponentInParent<LODGroup>(true) == null;
                if (!lodRoot && !plainMesh) continue;
                if (awayFromGameplay && (MapLayout.Check(t) != null || points.Any(p => Flat(p.Item1 - t.position) < p.Item2))) continue;
                result.Add(t);
            }
            return result;
        }

        /// <summary>Interaction points (hide spots, loot, objectives) keep their plants: hiding one would leave an invisible bush.</summary>
        private static List<(Vector3, float)> GameplayPoints(Scene scene)
        {
            var points = Objects<ForestPoint>(scene).Select(p => (p.transform.position, p.radius + 1.5f)).ToList();
            foreach (var behaviour in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)))
                if (behaviour != null && behaviour.GetType().Name == "Map02ObjectiveObject") points.Add((behaviour.transform.position, 4f));
            return points;
        }

        /// <summary>Splits the remaining plants into ~30 m regions and turns the fullest ones into groups.</summary>
        private static void AddRegionGroups(Scene scene, GameObject root, string prefix, HashSet<Transform> used)
        {
            var plants = Candidates(scene, used, true);
            var regions = plants.GroupBy(t => (Mathf.FloorToInt(t.position.x / RegionSize), Mathf.FloorToInt(t.position.z / RegionSize)))
                .Where(region => region.Count() >= MinRegionPlants)
                .OrderByDescending(region => region.Count()).Take(MaxAutoGroups)
                .OrderByDescending(region => region.Key.Item2).ThenBy(region => region.Key.Item1).ToList();
            var existing = root.GetComponentsInChildren<MapLayoutGroup>(true).Select(g => g.Id).ToHashSet();
            foreach (var region in regions)
            {
                var members = region.ToArray();
                var center = Center(members);
                var kind = Dominant(members);
                var id = UniqueId($"{prefix}_{Slug(kind)}_{Compass(center)}", existing);
                existing.Add(id);
                CreateGroup(root, id, RegionName(members), members);
                Debug.Log($"[MapLayout] {scene.name}: group {id} with {members.Length} plants.");
            }
        }

        private static IEnumerable<List<Transform>> Clusters(List<Transform> items, float link)
        {
            var left = new List<Transform>(items);
            while (left.Count > 0)
            {
                var cluster = new List<Transform> { left[0] };
                left.RemoveAt(0);
                for (int i = 0; i < cluster.Count; i++)
                    for (int j = left.Count - 1; j >= 0; j--)
                        if (Flat(cluster[i].position - left[j].position) <= link) { cluster.Add(left[j]); left.RemoveAt(j); }
                yield return cluster;
            }
        }

        // ---------------------------------------------------------------- validation and export

        public static List<string> Validate(Scene scene)
        {
            var problems = new List<string>();
            var groups = Objects<MapLayoutGroup>(scene);
            var owners = new Dictionary<Transform, string>();
            foreach (var group in groups)
            {
                if (string.IsNullOrEmpty(group.Id) || !MapLayout.IdPattern.IsMatch(group.Id)) problems.Add($"{scene.name}: group '{group.name}' has an invalid id '{group.Id}'.");
                if (groups.Count(other => other.Id == group.Id) > 1) problems.Add($"{scene.name}: duplicate group id '{group.Id}'.");
                if (group.Members.Count == 0) problems.Add($"{scene.name}: group '{group.Id}' has no members.");
                foreach (var member in group.Members)
                {
                    var problem = MapLayout.Check(member);
                    if (problem != null) problems.Add($"{scene.name}: group '{group.Id}': {(member == null ? "member" : member.name)} {problem}.");
                    if (member == null) continue;
                    if (owners.TryGetValue(member, out var owner) && owner != group.Id) problems.Add($"{scene.name}: {member.name} is in both '{owner}' and '{group.Id}'.");
                    owners[member] = group.Id;
                }
            }
            return problems.Distinct().ToList();
        }

        private static int ValidateMaps()
        {
            int count = 0;
            foreach (var map in Maps)
            {
                var scene = EditorSceneManager.OpenScene(ScenePath(map.Scene), OpenSceneMode.Single);
                foreach (var problem in Validate(scene)) { Debug.LogError("[MapLayout] " + problem); count++; }
            }
            return count;
        }

        private static Dictionary<string, JArray> ReadTemplates()
        {
            var templates = new Dictionary<string, JArray>();
            if (!File.Exists(RegistryPath)) return templates;
            foreach (var map in (JObject.Parse(File.ReadAllText(RegistryPath))["maps"] as JArray ?? new JArray()).OfType<JObject>())
                templates[(string)map["map_code"]] = map["templates"] as JArray ?? new JArray();
            return templates;
        }

        private static void Export(Dictionary<string, JArray> templates = null)
        {
            var registry = BuildRegistry(templates ?? ReadTemplates());
            File.WriteAllText(RegistryPath, registry.ToString(Formatting.Indented) + "\n", new UTF8Encoding(false));
            AssetDatabase.ImportAsset(RegistryPath);
            Debug.Log("[MapLayout] Wrote " + RegistryPath);
        }

        private static JObject BuildRegistry(Dictionary<string, JArray> templates)
        {
            var maps = new JArray();
            foreach (var map in Maps)
            {
                var scene = EditorSceneManager.OpenScene(ScenePath(map.Scene), OpenSceneMode.Single);
                var groups = Objects<MapLayoutGroup>(scene).OrderBy(g => g.Id, StringComparer.Ordinal).ToArray();
                var ids = groups.Select(g => g.Id).ToHashSet();
                var mapTemplates = templates.TryGetValue(map.Code, out var list) ? (JArray)list.DeepClone() : new JArray();
                foreach (var template in mapTemplates.OfType<JObject>())
                    template["hidden_groups"] = new JArray((template["hidden_groups"] as JArray ?? new JArray()).Select(id => (string)id).Where(ids.Contains));
                maps.Add(new JObject
                {
                    ["map_code"] = map.Code, ["scene"] = map.Scene,
                    ["groups"] = new JArray(groups.Select(group =>
                    {
                        var members = group.Members.Where(m => m != null).ToArray();
                        var center = Center(members);
                        float radius = members.Length == 0 ? 1 : Mathf.Max(1, members.Max(m => Flat(Bounds(m).center - center) + Mathf.Max(Bounds(m).extents.x, Bounds(m).extents.z)));
                        return new JObject
                        {
                            ["id"] = group.Id, ["name"] = group.DisplayName,
                            ["x"] = Round(center.x), ["z"] = Round(center.z), ["radius"] = Round(radius),
                            ["objects"] = members.Length,
                            ["blocks_sight"] = map.Code == "map01" && members.Any(BlocksSight),
                        };
                    })),
                    ["templates"] = mapTemplates,
                });
            }
            return new JObject { ["maps"] = maps };
        }

        // ---------------------------------------------------------------- helpers

        private static void Batch(Func<int> work)
        {
            int code = 1;
            try { code = work() == 0 ? 0 : 1; }
            catch (Exception exception) { Debug.LogException(exception); }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        private static T[] Objects<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        /// <summary>Map 1's foliage sight cover counts this plant (Map01SightCover's rule).</summary>
        private static bool BlocksSight(Transform member) =>
            member != null && member.GetComponentsInChildren<LODGroup>(true).Any(Map01SightCover.IsSightCover);

        private static Bounds Bounds(Transform member)
        {
            var renderers = member.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(member.position, Vector3.zero);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static Vector3 Center(IReadOnlyCollection<Transform> members) =>
            members.Count == 0 ? Vector3.zero : members.Aggregate(Vector3.zero, (sum, m) => sum + Bounds(m).center) / members.Count;

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        private static double Round(float value) => Math.Round(value, 2);
        private static string Normalize(string text) => text.Replace("\r\n", "\n").Trim();

        private static string Dominant(IEnumerable<Transform> members)
        {
            var words = members.Select(m => FoliageWords.FirstOrDefault(m.name.ToLowerInvariant().Contains) ?? "plant");
            return words.GroupBy(w => w).OrderByDescending(g => g.Count()).First().Key;
        }

        private static string EnglishKind(string word) => word switch
        {
            "fern" => "Ferns", "grass" => "Grass", "bush" or "shrub" or "bụi" => "Bushes", "hedge" => "Hedges",
            "lotus" => "Lotus", "banana" => "Banana plants", "reed" => "Reeds", "flower" => "Flowers", _ => "Plants",
        };

        private static string RegionName(IReadOnlyCollection<Transform> members) => $"{EnglishKind(Dominant(members))} · {CompassName(Center(members))}";

        /// <summary>Batch: renames every group in English from its members (template clusters keep their template's name).</summary>
        public static void RenameAll() => Batch(() =>
        {
            var templates = ReadTemplates();
            foreach (var map in Maps)
            {
                var scene = EditorSceneManager.OpenScene(ScenePath(map.Scene), OpenSceneMode.Single);
                var mapTemplates = templates.TryGetValue(map.Code, out var list) ? list.OfType<JObject>().ToArray() : Array.Empty<JObject>();
                foreach (var group in Objects<MapLayoutGroup>(scene))
                {
                    var members = group.Members.Where(m => m != null).ToArray();
                    var template = mapTemplates.FirstOrDefault(t => group.Id.StartsWith(map.Prefix + "_" + (string)t["id"] + "_", StringComparison.Ordinal));
                    var name = template == null ? RegionName(members)
                        : $"{(string)template["name"]} · cluster {group.Id.Substring(group.Id.LastIndexOf('_') + 1)}";
                    group.Configure(group.Id, name, group.Members.ToArray());
                    EditorUtility.SetDirty(group);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Export();
            return ValidateMaps();
        });

        private static string Compass(Vector3 p) => (p.z >= 35 ? "n" : p.z <= -35 ? "s" : "c") + (p.x >= 35 ? "e" : p.x <= -35 ? "w" : "");

        private static string CompassName(Vector3 p)
        {
            string ns = p.z >= 35 ? "North" : p.z <= -35 ? "South" : "";
            string ew = p.x >= 35 ? "east" : p.x <= -35 ? "west" : "";
            var name = ns.Length == 0 ? (ew.Length == 0 ? "Centre" : char.ToUpperInvariant(ew[0]) + ew.Substring(1)) : ns + ew;
            return name + string.Format(CultureInfo.InvariantCulture, " ({0:0}, {1:0})", p.x, p.z);
        }

        public static string Slug(string text)
        {
            var normalized = text.Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder();
            foreach (var c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                var lower = char.ToLowerInvariant(c == 'đ' || c == 'Đ' ? 'd' : c);
                builder.Append(lower >= 'a' && lower <= 'z' || lower >= '0' && lower <= '9' ? lower : '_');
            }
            var slug = string.Join("_", builder.ToString().Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries));
            return slug.Length == 0 ? "group" : slug;
        }

        private static string UniqueId(string id, ICollection<string> taken)
        {
            if (!char.IsLetter(id[0])) id = "g_" + id;
            if (!taken.Contains(id)) return id;
            for (int i = 2; ; i++) if (!taken.Contains(id + "_" + i)) return id + "_" + i;
        }
    }
}
