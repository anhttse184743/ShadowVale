using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowVale.Map01
{
    /// <summary>
    /// Applies a published map layout: hides the <see cref="MapLayoutGroup"/>s it names. Hidden scenery stops
    /// rendering and also stops hiding Nam: <see cref="Map01SightCover"/> and <see cref="IsHidden"/>-aware
    /// occluders skip it, so guards and the squad solver see through the gap the player sees.
    /// Plants have no solid colliders, so the NavMesh and bullets are unaffected.
    /// </summary>
    public static class MapLayout
    {
        public const string RegistryResource = "MapLayoutGroups";
        public static readonly Regex IdPattern = new Regex("^[a-z][a-z0-9_]*$");
        private static readonly HashSet<Renderer> hidden = new HashSet<Renderer>();

        /// <summary>True if a published layout hid this renderer.</summary>
        public static bool IsHidden(Renderer renderer) => renderer != null && hidden.Contains(renderer);

        /// <summary>True if there is at least one renderer and a published layout hid every one of them.</summary>
        public static bool AllHidden(IEnumerable<Renderer> renderers)
        {
            bool any = false;
            foreach (var renderer in renderers)
            {
                if (renderer == null) continue;
                if (!hidden.Contains(renderer)) return false;
                any = true;
            }
            return any;
        }

        /// <summary>
        /// Why a member cannot be hidden safely, or null if it can. Hiding is visual plus sight only, so anything
        /// with a collider (it would leave an invisible wall or trigger) or a script (gameplay) is refused.
        /// </summary>
        public static string Check(Transform member)
        {
            if (member == null) return "missing object";
            if (member.GetComponentInChildren<Collider>(true) != null) return "has a collider";
            if (member.GetComponentInChildren<MonoBehaviour>(true) != null) return "has a script";
            if (member.GetComponentInChildren<Renderer>(true) == null) return "has no renderer";
            var parentLod = member.parent == null ? null : member.parent.GetComponentInParent<LODGroup>(true);
            if (parentLod != null) return "is inside LOD group '" + parentLod.name + "'; select the LOD group root";
            return null;
        }

        /// <summary>
        /// Hides the named groups in <paramref name="scene"/> and returns how many were hidden. An unknown id or an
        /// unsafe member is reported and skipped on its own; it never cancels the rest of the layout.
        /// </summary>
        public static int Apply(Scene scene, IEnumerable<string> groupIds)
        {
            hidden.RemoveWhere(renderer => renderer == null);
            var ids = (groupIds ?? Array.Empty<string>()).Where(id => !string.IsNullOrEmpty(id)).Distinct(StringComparer.Ordinal).ToArray();
            if (!scene.IsValid() || ids.Length == 0) return 0;
            var groups = new Dictionary<string, MapLayoutGroup>(StringComparer.Ordinal);
            foreach (var group in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MapLayoutGroup>(true)))
            {
                if (string.IsNullOrEmpty(group.Id)) continue;
                if (groups.ContainsKey(group.Id)) Debug.LogWarning($"[MapLayout] Duplicate layout group id '{group.Id}' in {scene.name}; using the first.");
                else groups.Add(group.Id, group);
            }
            int applied = 0;
            foreach (var id in ids)
            {
                if (!groups.TryGetValue(id, out var group))
                {
                    Debug.LogWarning($"[MapLayout] {scene.name} has no layout group '{id}'; it stays visible.");
                    continue;
                }
                int members = 0;
                foreach (var member in group.Members)
                {
                    var problem = Check(member);
                    if (problem != null)
                    {
                        Debug.LogWarning($"[MapLayout] Group '{id}': {(member == null ? "a member" : member.name)} {problem}; it stays visible.");
                        continue;
                    }
                    foreach (var renderer in member.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.forceRenderingOff = true;
                        hidden.Add(renderer);
                    }
                    members++;
                }
                if (members > 0) applied++;
            }
            Debug.Log($"[MapLayout] {scene.name}: hid {applied} of {ids.Length} layout group(s).");
            return applied;
        }

        /// <summary>The group ids a legacy layout_preset_id stands for (content published before hidden_groups).</summary>
        public static IReadOnlyList<string> TemplateGroups(string mapCode, string sceneName, string templateId)
        {
            if (string.IsNullOrEmpty(templateId)) return Array.Empty<string>();
            var map = LoadRegistry()?.maps.FirstOrDefault(entry => entry.map_code == mapCode && entry.scene == sceneName);
            var template = map?.templates.FirstOrDefault(entry => entry.id == templateId);
            if (template == null && templateId != MapDifficulty.OriginalPreset)
                Debug.LogWarning($"[MapLayout] {mapCode} has no layout template '{templateId}'; nothing is hidden.");
            return template?.hidden_groups ?? Array.Empty<string>();
        }

        public static Registry LoadRegistry()
        {
            var asset = Resources.Load<TextAsset>(RegistryResource);
            return asset == null ? null : JsonUtility.FromJson<Registry>(asset.text);
        }

        // Resources/MapLayoutGroups.json, written by ShadowVale > Map Layout > Export and read by the web catalog sync.
        [Serializable] public sealed class Registry { public MapEntry[] maps = Array.Empty<MapEntry>(); }
        [Serializable] public sealed class MapEntry
        {
            public string map_code, scene;
            public GroupEntry[] groups = Array.Empty<GroupEntry>();
            public TemplateEntry[] templates = Array.Empty<TemplateEntry>();
        }
        [Serializable] public sealed class GroupEntry
        {
            public string id, name;
            public float x, z, radius;
            public int objects;
            public bool blocks_sight;
        }
        [Serializable] public sealed class TemplateEntry
        {
            public string id, name, description;
            public string[] hidden_groups = Array.Empty<string>();
        }
    }
}
