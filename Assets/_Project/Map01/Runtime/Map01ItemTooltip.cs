using System;
using System.Collections.Generic;
using System.Linq;
using ShadowVale.Content;
using ShadowVale.Gameplay.Combat;
using ShadowVale.Gameplay.Skills;
using UnityEngine;

namespace ShadowVale.Map01
{
    public sealed class Map01ItemTooltip
    {
        public readonly struct Stat
        {
            public string Label { get; }
            public string Value { get; }
            public float Fraction { get; }

            internal Stat(string label, string value, float fraction)
            {
                Label = label;
                Value = value;
                Fraction = Mathf.Clamp01(fraction);
            }
        }

        public string Name { get; }
        public string Usage { get; }
        public IReadOnlyList<Stat> Stats { get; }

        private Map01ItemTooltip(string name, string usage, List<Stat> stats)
        {
            Name = name;
            Usage = usage;
            Stats = stats;
        }

        public static Map01ItemTooltip Build(string id, int quantity, float condition, Map01Inventory inventory,
            ForestBundle bundle = null, CharacterHudSession session = null, PlayerSkills skills = null)
        {
            bundle ??= session?.Bundle;
            skills ??= session?.Skills;
            var stats = new List<Stat>(7);

            if (Map01Inventory.HasCondition(id))
                AddGunStats(stats, id, condition, inventory, bundle, session, skills);
            else if (id == "knife")
                AddKnifeStats(stats, session, skills);
            else
                AddItemStats(stats, id, quantity, inventory, bundle, session?.Settings, skills);

            return new Map01ItemTooltip(ForestInventory.Name(id), UsageFor(id, bundle), stats);
        }

        private static void AddGunStats(List<Stat> stats, string id, float condition, Map01Inventory inventory,
            ForestBundle bundle, CharacterHudSession session, PlayerSkills skills)
        {
            var weapons = bundle?.weapons ?? Array.Empty<ForestWeapon>();
            var profile = weapons.FirstOrDefault(weapon => weapon?.id == id);
            var combat = session?.ModernCombat;
            var kind = id == "pistol_k54" ? WeaponKind.Pistol : id == "rifle_mosin" ? WeaponKind.Sniper : WeaponKind.Rifle;
            var liveWeapon = combat?.WeaponFor(kind);
            if (kind == WeaponKind.Rifle && liveWeapon != null &&
                (liveWeapon.GetComponent<Map01RifleVisual>()?.ItemId ?? "rifle_standard") != id)
                liveWeapon = null;

            // An offline AK can be in the bag while the shared rifle mount is set up for the M16.
            // Its player prefab supplies the offline damage, range and cooldown in that case.
            if (liveWeapon == null && session != null && id == "rifle_standard" &&
                (!ContentService.TryGetPublished(out var published) || !published.Weapons.Any(weapon => weapon.Id == id)))
                liveWeapon = Map01ItemCatalog.Load()?.Model(id)?.GetComponent<Weapon>();

            if (profile != null || liveWeapon != null)
            {
                var gunProfiles = weapons.Where(weapon => weapon != null && Map01Inventory.HasCondition(weapon.id));
                float damage = liveWeapon != null ? liveWeapon.Damage : profile.damage;
                float range = liveWeapon != null ? liveWeapon.Range : profile.range;
                float fireRate = liveWeapon != null && liveWeapon.Cooldown > 0f ? 1f / liveWeapon.Cooldown : profile?.fire_rate ?? 0f;
                var handling = new WeaponTuning
                {
                    magazineCapacity = profile?.magazine_size ?? 0,
                    reloadSeconds = profile?.reload_seconds ?? 0f
                }.OrDefault();
                float contextReloadMultiplier = Mathf.Max(.1f, combat?.ReloadDurationMultiplier ?? 1f);
                float reloadTime = Mathf.Max(.01f, handling.reloadSeconds * contextReloadMultiplier * (skills?.ReloadMultiplier ?? 1f));
                float longestReload = gunProfiles.Select(weapon => weapon.reload_seconds).Append(handling.reloadSeconds).Max();

                // Gauges use the largest configured gun value as the comparison point for each measure.
                Add(stats, "Sát thương", damage, gunProfiles.Select(weapon => weapon.damage).DefaultIfEmpty(damage).Max());
                Add(stats, "Tầm bắn", range, gunProfiles.Select(weapon => weapon.range).DefaultIfEmpty(range).Max(), " m");
                Add(stats, "Tốc độ bắn", fireRate * 60f, gunProfiles.Select(weapon => weapon.fire_rate * 60f).DefaultIfEmpty(fireRate * 60f).Max(), " viên/phút");
                Add(stats, "Băng đạn", handling.magazineCapacity,
                    gunProfiles.Select(weapon => weapon.magazine_size).DefaultIfEmpty(handling.magazineCapacity).Max(), " viên");
                Add(stats, "Nạp đầy băng", reloadTime, Mathf.Max(.01f, longestReload * contextReloadMultiplier), " giây");
                float recoil = skills?.RecoilMultiplier ?? 1f;
                stats.Add(new Stat("Độ giật", $"×{recoil:0.##}", recoil));
            }

            float maxCondition = inventory != null ? inventory.MaxCondition(id) : profile != null && profile.durability_max > 0f ? profile.durability_max : 100f;
            float currentCondition = condition < 0f ? maxCondition : Mathf.Clamp(condition, 0f, maxCondition);
            stats.Add(new Stat("Độ bền", $"{currentCondition:0.#}/{maxCondition:0.#}", currentCondition / maxCondition));
        }

        private static void AddKnifeStats(List<Stat> stats, CharacterHudSession session, PlayerSkills skills)
        {
            var knife = session?.ModernCombat?.WeaponFor(WeaponKind.Knife);
            if (knife == null && session != null) knife = Map01ItemCatalog.Load()?.Model("knife")?.GetComponent<Weapon>();

            if (knife != null)
            {
                Add(stats, "Sát thương", knife.Damage, session?.Settings?.playerHP ?? 100f);
                Add(stats, "Tầm đánh", knife.Range, knife.Range, " m");
            }

            const float takedownBase = 1.6f;
            float takedown = skills?.TakedownRange(takedownBase) ?? takedownBase;
            float maxTakedown = skills != null ? takedownBase * skills.Multiplier(SkillKind.Stealth, skills.MaxLevel(SkillKind.Stealth)) : takedownBase;
            Add(stats, "Tầm ám sát", takedown, maxTakedown, " m");
        }

        private static void AddItemStats(List<Stat> stats, string id, int quantity, Map01Inventory inventory,
            ForestBundle bundle, ForestSettings settings, PlayerSkills skills)
        {
            int stackLimit = inventory != null ? inventory.StackLimit(id) : bundle?.items?.FirstOrDefault(item => item?.id == id)?.stack_max ?? quantity;
            stackLimit = Mathf.Max(1, stackLimit);
            stats.Add(new Stat("Số lượng", $"{quantity}/{stackLimit}", (float)quantity / stackLimit));

            var loot = Map01Loot.Load();
            switch (id)
            {
                case "medkit_small":
                    Add(stats, "Hồi máu", PublishedContent.HealAmount(id, settings?.medkitHeal ?? 45f), settings?.playerHP ?? 100f, " HP");
                    return;
                case "stone":
                    Add(stats, "Tầm ném", settings?.stoneRange ?? 20f, settings?.stoneRange ?? 20f, " m");
                    Add(stats, "Bán kính tiếng động", settings?.stoneNoise ?? 14f, Map01StoneThrow.GrenadeNoise, " m");
                    return;
                case "smoke_bomb":
                    Add(stats, "Bán kính khói", Map01StoneThrow.SmokeRadius, Map01StoneThrow.WoundRadius, " m");
                    Add(stats, "Thời gian khói", Map01StoneThrow.SmokeSeconds, Map01StoneThrow.SmokeSeconds, " giây");
                    return;
                case "grenade_f1":
                    Add(stats, "Bán kính sát thương", Map01StoneThrow.WoundRadius, Map01StoneThrow.WoundRadius, " m");
                    Add(stats, "Bán kính hạ gục", Map01StoneThrow.KillRadius, Map01StoneThrow.WoundRadius, " m");
                    Add(stats, "Bán kính tiếng động", Map01StoneThrow.GrenadeNoise, Map01StoneThrow.GrenadeNoise, " m");
                    return;
                case "repair_kit":
                    float repair = loot.repair.fieldFraction;
                    float gain = skills?.RepairGain(repair, 1f) ?? repair;
                    float cap = skills?.FieldRepairCap ?? inventory?.FieldCap ?? .8f;
                    Add(stats, "Phục hồi độ bền", gain * 100f, 100f, "/100");
                    Add(stats, "Giới hạn sửa", cap * 100f, 100f, "/100");
                    return;
                case "weapon_parts":
                    int engineering = skills != null ? skills.Level(SkillKind.Engineering) : 0;
                    float discount = engineering >= loot.repair.benchDiscountLevel ? 1f : 0f;
                    Add(stats, "Giảm phí sửa tối đa", discount, 1f, " linh kiện");
                    break;
            }

            var item = loot.ItemOf(id);
            if (item != null && item.weight > 0f)
                Add(stats, "Khối lượng mỗi món", item.weight, loot.items.Max(entry => entry.weight), " kg");
        }

        private static string UsageFor(string id, ForestBundle bundle)
        {
            bool crafting = bundle?.craft_recipes != null
                ? bundle.craft_recipes.Any(recipe => recipe?.inputs?.Any(input => input?.item_id == id) == true)
                : id is "cloth" or "herb" or "scrap_metal" or "gunpowder" or "gun_oil" or "smoke_module" or "fuse_module" or "blast_charge"
                    or Map01Inventory.RecoveredAmmo or Map01Inventory.AkLoadingPack or "ammo_556";

            switch (id)
            {
                case "rifle_standard": case "rifle_m16": case "rifle_mosin": return "Súng trường tấn công";
                case "pistol_k54": case "knife": return "Súng ngắn";
                case "gun_oil": case "repair_kit": case "weapon_parts": return crafting ? "Sửa chữa và chế tạo" : "Sửa chữa";
                case "medkit_small": return "Hồi máu";
                case "stone": return "Đánh lạc hướng";
                case "smoke_bomb": return "Che khuất tầm nhìn";
                case "grenade_f1": return "Gây sát thương diện rộng";
                case "m1_supply_key": return "Mở kho nhiệm vụ";
                case "m1_supply_cargo": return "Vật phẩm nhiệm vụ";
                case "ammo_556": return crafting ? "Nạp đạn và chế tạo" : "Nạp đạn";
                case "ammo_rifle": case "ammo_pistol": case "ammo_sniper": return "Nạp đạn";
                case "scope_lens": return crafting ? "Chế tạo" : "Đổi ở kho căn cứ";
                default: return crafting ? "Chế tạo" : "Vật phẩm";
            }
        }

        private static void Add(List<Stat> stats, string label, float value, float maximum, string suffix = "")
            => stats.Add(new Stat(label, $"{value:0.##}{suffix}", maximum > 0f ? value / maximum : 0f));
    }
}
