using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ShadowVale.Content;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowVale.Map01
{
    public sealed class MapDifficulty
    {
        public const string OriginalPreset = "original";
        public static readonly MapDifficulty Default = new MapDifficulty(100, 100, OriginalPreset, null);
        public int DamagePercent { get; }
        public int VisionPercent { get; }
        /// <summary>Legacy layout template id, used only when the level has no hidden_groups.</summary>
        public string PresetId { get; }
        /// <summary>Layout groups the active level hides, or null for content published before hidden_groups.</summary>
        public IReadOnlyList<string> HiddenGroups { get; }

        private MapDifficulty(int damage, int vision, string preset, IReadOnlyList<string> hiddenGroups)
        {
            DamagePercent = damage;
            VisionPercent = vision;
            PresetId = preset;
            HiddenGroups = hiddenGroups;
        }

        public float Damage(float baseline) => baseline * (DamagePercent / 100f);
        public float Vision(float baseline) => baseline * (VisionPercent / 100f);

        public static MapDifficulty Read(JObject rules)
        {
            if (!(rules?["difficulty"] is JObject difficulty) ||
                difficulty["active_level"]?.Type != JTokenType.String) return Default;
            var level = difficulty.Value<string>("active_level");
            if (level != "easy" && level != "normal" && level != "hard") return Default;
            if (!(difficulty["levels"] is JObject levels) || !(levels[level] is JObject settings)) return Default;
            if (!TryPercent(settings["guard_damage_percent"], out var damagePercent) ||
                !TryPercent(settings["guard_vision_percent"], out var visionPercent)) return Default;
            var preset = settings["layout_preset_id"];
            return new MapDifficulty(damagePercent, visionPercent,
                preset?.Type == JTokenType.String ? preset.Value<string>() : OriginalPreset,
                ReadGroups(settings["hidden_groups"]));
        }

        private static IReadOnlyList<string> ReadGroups(JToken token)
        {
            if (!(token is JArray array)) return null;
            return array.Where(entry => entry.Type == JTokenType.String).Select(entry => entry.Value<string>())
                .Where(id => MapLayout.IdPattern.IsMatch(id)).Distinct(StringComparer.Ordinal).ToArray();
        }

        private static bool TryPercent(JToken token, out int percent)
        {
            percent = 100;
            if (token?.Type != JTokenType.Integer && token?.Type != JTokenType.Float) return false;
            if (!double.TryParse(token.ToString(Formatting.None), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
                value < 50 || value > 150 || value != Math.Truncate(value)) return false;
            percent = (int)value;
            return true;
        }

        public static MapDifficulty ForScene(Scene scene, string mapCode)
        {
            if (!ContentService.TryGetPublished(out var content)) return Default;
            var map = content.Maps.FirstOrDefault(entry => entry.Id == mapCode && entry.SceneName == scene.name);
            return map == null ? Default : Read(map.GameRules);
        }

        /// <summary>The group ids this difficulty hides on the given map: hidden_groups, else the legacy template's.</summary>
        public IReadOnlyList<string> GroupsFor(string mapCode, string sceneName) =>
            HiddenGroups ?? MapLayout.TemplateGroups(mapCode, sceneName, PresetId);

        /// <summary>
        /// Hides the active level's layout groups, then rebuilds any foliage sight cover already built so hidden
        /// plants stop blocking sight. Missions call this before adding their sight cover and tactical graph.
        /// </summary>
        public int ApplyLayout(Scene scene, string mapCode)
        {
            if (!scene.IsValid()) return 0;
            var groups = GroupsFor(mapCode, scene.name);
            if (groups.Count == 0) return 0;
            int applied = MapLayout.Apply(scene, groups);
            if (applied > 0)
                foreach (var cover in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Map01SightCover>(true)))
                    cover.Build();
            return applied;
        }
    }
}
