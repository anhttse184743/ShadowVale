using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace ShadowVale.Data.Content
{
    /// <summary>
    /// Root of the published content bundle (schema v1). Every balance number in the game
    /// comes from here; no C# file may hard-code damage, HP, loot weights or timings.
    /// JSON keys are snake_case; the serializer maps them onto these PascalCase members.
    /// </summary>
    public sealed class ContentBundle
    {
        public string BundleVersion { get; set; }
        public int SchemaVersion { get; set; }
        public string PublishedAt { get; set; }
        public string Checksum { get; set; }
        /// <summary>Id of the published content version (<c>manifest.versionId</c>) sent with telemetry; null for a bundle shipped with the game.</summary>
        public string ContentVersionId { get; set; }

        public List<ItemDefinition> Items { get; set; } = new();
        public List<WeaponDefinition> Weapons { get; set; } = new();
        public List<ConsumableDefinition> Consumables { get; set; } = new();
        public List<EnemyArchetype> EnemyArchetypes { get; set; } = new();
        public List<LootTable> LootTables { get; set; } = new();
        public List<CraftRecipe> CraftRecipes { get; set; } = new();
        public List<QuestDefinition> Quests { get; set; } = new();
        public List<MapDefinition> Maps { get; set; } = new();
        public List<SkillDefinition> Skills { get; set; } = new();
        public AiSettings AiSettings { get; set; } = new();
    }

    public sealed class ItemDefinition
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        /// <summary>ammo | material | consumable | tool</summary>
        public string Category { get; set; }
        public int StackMax { get; set; } = 1;
        public float Weight { get; set; }
        public int BaseValue { get; set; }
        public string Rarity { get; set; }
        public JObject Stats { get; set; }
    }

    // Giu thong so vat pham su dung tu bundle de gameplay khong bo qua thay doi tren web.
    public sealed class ConsumableDefinition
    {
        public string Id { get; set; }
        public int HealHp { get; set; }
        public int RestoreStamina { get; set; }
        /// <summary>Hunger and thirst given back (negative takes away), database consumables.restore_hunger/_thirst.</summary>
        public int RestoreHunger { get; set; }
        public int RestoreThirst { get; set; }
        public float UseSeconds { get; set; }
        public List<string> Cures { get; set; } = new();
        public JObject ExtraEffects { get; set; }
    }
}
