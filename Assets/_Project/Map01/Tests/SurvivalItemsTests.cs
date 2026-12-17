using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using ShadowVale.Data.Content;
using UnityEngine;

namespace ShadowVale.Map01.Tests
{
    /// <summary>
    /// The survival food and water (dry rations, wild greens, the flask empty, salty or fresh): what each gives back,
    /// where Map 1 hands them out, salt water filtered into fresh, what a version published on the web changes, and
    /// where an empty flask fills. Plain data and <see cref="VitalsModel"/>: no scene.
    /// </summary>
    public sealed class SurvivalItemsTests
    {
        private const string ContentPath = "Assets/_Project/Map01/Generated/Map01Content.json";
        private static ForestBundle Local() => JsonUtility.FromJson<ForestBundle>(File.ReadAllText(ContentPath));
        private static ForestSettings Settings() => JsonUtility.FromJson<ForestSettings>(File.ReadAllText("Assets/_Project/Map01/Map01Balance.json"));

        [Test]
        public void FoodAndWaterGiveTheApprovedAmountsAndSaltWaterFiltersIntoFresh()
        {
            var bundle = Local();
            void Check(string id, float hunger, float thirst, string returns)
            {
                var food = bundle.Consumable(id);
                Assert.IsNotNull(food, id);
                Assert.AreEqual(hunger, food.restore_hunger, id + " hunger");
                Assert.AreEqual(thirst, food.restore_thirst, id + " thirst");
                Assert.AreEqual(returns ?? "", food.returns_item ?? "", id + " leaves behind");
            }
            Check("ration_dry", 35, -5, null);
            Check("wild_greens", 10, 8, null);
            Check("water_flask_fresh", 0, 45, "water_flask");
            Check("water_flask_salt", 0, 15, "water_flask");
            var salt = bundle.Consumable("water_flask_salt");
            Assert.IsTrue(salt.Salty);
            Assert.AreEqual(2f, salt.thirst_drain_multiplier);
            Assert.AreEqual(120f, salt.effect_seconds);
            Assert.IsNull(bundle.Consumable("water_flask"), "The empty flask is not eaten.");
            foreach (var id in ForestInventory.Foods.Append(ForestInventory.EmptyFlask))
            {
                Assert.IsTrue(bundle.items.Any(i => i.id == id), id + " is an item of the bundle.");
                Assert.AreNotEqual(id, ForestInventory.Name(id), id + " has a name in the bag.");
            }
            foreach (var id in ForestInventory.Foods) Assert.IsTrue(ForestInventory.QuickUsable(id), id + " is used from the bag.");

            var recipe = bundle.craft_recipes.Single(r => r.id == Map01Inventory.FreshWaterRecipe);
            Assert.AreEqual("water_flask_fresh", recipe.output_item_id);
            Assert.AreEqual(1, recipe.output_count);
            Assert.AreEqual("water_flask_salt", recipe.inputs.Single().item_id);
            Assert.AreEqual(1, recipe.inputs.Single().count);
            Assert.AreEqual(5f, recipe.craft_seconds, "At the bench.");
            Assert.AreEqual(8f, recipe.field_seconds, "In the field.");
            CollectionAssert.Contains(Map01Inventory.BenchRecipes, Map01Inventory.FreshWaterRecipe);
        }

        [Test]
        public void SuppliesCampChestsAndTheStoreHandOutFoodAndWater()
        {
            var loot = Map01Loot.Load();
            CollectionAssert.IsEmpty(loot.Problems());
            int Guaranteed(string tag, string id) => loot.ContainerTable(tag).entries.Where(e => e.tier == 5 && e.item == id).Sum(e => e.min);
            Assert.AreEqual(2, Guaranteed("supply_delivery_reward", "ration_dry"));
            Assert.AreEqual(2, Guaranteed("supply_delivery_reward", "water_flask_fresh"));
            foreach (var chest in new[] { "camp_chest_c1", "camp_chest_c2", "camp_chest_c3" })
            {
                Assert.AreEqual(2, Guaranteed(chest, "ration_dry"), chest);
                Assert.AreEqual(1, Guaranteed(chest, "water_flask_fresh"), chest);
            }
            Assert.AreEqual(1, Guaranteed("base_start_crate", "water_flask"), "A flask to fill at the river.");
            var store = loot.ContainerTable("base_requisition").entries.Select(e => e.item).ToList();
            CollectionAssert.IsSubsetOf(new[] { "ration_dry", "water_flask_fresh", "water_flask" }, store);
            Assert.AreEqual("smoke_bomb", store.Last(), "The store's last shelf stays the smoke bomb.");
            Assert.IsTrue(loot.TableOf("lt_m1_camp_guard").entries.Any(e => e.item == "ration_dry" && e.tier < 5), "A camp guard sometimes carries a ration.");
            foreach (var id in ForestInventory.Foods.Append(ForestInventory.EmptyFlask)) Assert.Greater(loot.BaseValue(id), 0, id + " has a price.");
        }

        [Test]
        public void EatingDrinkingAndSaltWaterMoveTheBars()
        {
            var bundle = Local();
            var model = new VitalsModel(Settings());
            model.Restore(new VitalsState { hunger = 50, thirst = 50 });
            model.Consume(bundle.Consumable("ration_dry"));
            Assert.AreEqual(85f, model.Hunger, 1e-3f);
            Assert.AreEqual(45f, model.Thirst, 1e-3f, "Dry rations cost a little water.");
            model.Consume(bundle.Consumable("water_flask_fresh"));
            Assert.AreEqual(90f, model.Thirst, 1e-3f);
            Assert.IsTrue(model.Wants(bundle.Consumable("water_flask_fresh")));
            model.Consume(bundle.Consumable("water_flask_fresh"));
            Assert.AreEqual(100f, model.Thirst, 1e-3f, "A bar never goes over full.");
            Assert.IsFalse(model.Wants(bundle.Consumable("water_flask_fresh")), "Nothing to drink for with a full bar.");
            Assert.IsTrue(model.Wants(bundle.Consumable("ration_dry")));
            Assert.AreEqual(0f, model.SaltSeconds, "Fresh water is not salty.");

            model.Restore(new VitalsState { hunger = 100, thirst = 50 });
            float plain = model.ThirstRate(false);
            model.Consume(bundle.Consumable("water_flask_salt"));
            Assert.AreEqual(65f, model.Thirst, 1e-3f);
            Assert.AreEqual(120f, model.SaltSeconds, 1e-3f);
            Assert.AreEqual(plain * 2, model.ThirstRate(false), 1e-5f);
            var saved = model.Capture();
            var loaded = new VitalsModel(Settings()); loaded.Restore(saved);
            Assert.AreEqual(plain * 2, loaded.ThirstRate(false), 1e-5f, "A save keeps salt water's faster thirst.");
            model.Tick(121, false, true);
            Assert.AreEqual(plain, model.ThirstRate(false), 1e-5f, "It wears off.");

            var strong = new ForestConsumable { id = "brine", restore_thirst = 5, thirst_drain_multiplier = 3, effect_seconds = 10 };
            model.Consume(strong);
            Assert.AreEqual(plain * 3, model.ThirstRate(false), 1e-5f, "An item's own multiplier wins over the rules'.");
            model.Refill();
            Assert.AreEqual(plain, model.ThirstRate(false), 1e-5f, "A meal forgets the salt.");
        }

        [Test]
        public void APublishedVersionTunesFoodAndTheSurvivalRules()
        {
            var published = new ContentBundle();
            published.Consumables.Add(new ConsumableDefinition
            {
                Id = "ration_dry", RestoreHunger = 40, RestoreThirst = -8,
            });
            published.Consumables.Add(new ConsumableDefinition
            {
                Id = "water_flask_salt", RestoreThirst = 12,
                ExtraEffects = new JObject { ["returns_item"] = "water_flask", ["thirst_drain_multiplier"] = 2.5, ["effect_seconds"] = 90 },
            });
            published.Consumables.Add(new ConsumableDefinition { Id = "medkit_small", HealHp = 45 });
            published.Maps.Add(new MapDefinition
            {
                Id = Map01Mission.MapId,
                GameRules = new JObject { ["survival"] = new JObject { ["thirst_sprint_minutes"] = 2, ["hunger_damage_per_second"] = 3 } },
            });

            var tuned = Local();
            PublishedContent.Apply(tuned, published);
            Assert.AreEqual(40f, tuned.Consumable("ration_dry").restore_hunger);
            Assert.AreEqual(-8f, tuned.Consumable("ration_dry").restore_thirst);
            Assert.AreEqual(12f, tuned.Consumable("water_flask_salt").restore_thirst);
            Assert.AreEqual(2.5f, tuned.Consumable("water_flask_salt").thirst_drain_multiplier);
            Assert.AreEqual(90f, tuned.Consumable("water_flask_salt").effect_seconds);
            Assert.AreEqual(10f, tuned.Consumable("wild_greens").restore_hunger, "A row the web does not have keeps its local values.");
            Assert.AreEqual(8f, tuned.Consumable("wild_greens").restore_thirst);
            Assert.IsNull(tuned.Consumable("medkit_small"), "A dressing that feeds nobody does not become food.");

            var settings = Settings();
            PublishedContent.ApplySurvival(settings, published);
            Assert.AreEqual(2f, settings.survival.thirst_sprint_minutes);
            Assert.AreEqual(3f, settings.survival.hunger_damage_per_second);
            Assert.AreEqual(25f, settings.survival.hunger_idle_minutes, "A rule the web leaves out keeps Map01Balance's.");
        }

        [Test]
        public void AnEmptyFlaskFillsInAndBesideTheRiverButNotFarFromIt()
        {
            var go = new GameObject("Survival test river");
            try
            {
                var river = go.AddComponent<RiverWater>();
                river.waveAmplitude = 0;
                river.leftBank = new[] { new Vector3(-3, 0, 0), new Vector3(-3, 0, 20) };
                river.rightBank = new[] { new Vector3(3, 0, 0), new Vector3(3, 0, 20) };
                SurvivalWater.Forget();
                Assert.IsTrue(SurvivalWater.Near(new Vector3(0, -.3f, 10)), "Wading in it.");
                Assert.IsTrue(SurvivalWater.Near(new Vector3(4.2f, .4f, 10)), "On the bank, the water an arm's length off.");
                Assert.IsFalse(SurvivalWater.Near(new Vector3(8, .4f, 10)), "Too far up the bank.");
                Assert.IsFalse(SurvivalWater.Near(new Vector3(4.2f, 3, 10)), "On a bluff high over it.");
            }
            finally
            {
                Object.DestroyImmediate(go);
                SurvivalWater.Forget();
            }
        }
    }
}
