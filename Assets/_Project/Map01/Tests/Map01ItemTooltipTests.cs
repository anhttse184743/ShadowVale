using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ShadowVale.Gameplay.Skills;
using UnityEngine;

namespace ShadowVale.Map01.Tests
{
    public sealed class Map01ItemTooltipTests
    {
        private ForestBundle bundle;

        [SetUp]
        public void LoadItemContent()
        {
            var hudData = Resources.Load<CharacterHudData>("Hud/CharacterHudData");
            bundle = JsonUtility.FromJson<ForestBundle>(hudData.content.text);
        }

        [TestCase("rifle_standard", "Súng trường tấn công")]
        [TestCase("rifle_m16", "Súng trường tấn công")]
        [TestCase("rifle_mosin", "Súng trường tấn công")]
        [TestCase("pistol_k54", "Súng ngắn")]
        [TestCase("knife", "Súng ngắn")]
        [TestCase("gun_oil", "Sửa chữa và chế tạo")]
        [TestCase("repair_kit", "Sửa chữa")]
        [TestCase("gunpowder", "Chế tạo")]
        public void ItemShowsItsNameAndUsage(string id, string expectedUsage)
        {
            var tooltip = Map01ItemTooltip.Build(id, 1, Map01Inventory.NoCondition, null, bundle);

            Assert.AreEqual(ForestInventory.Name(id), tooltip.Name);
            Assert.AreEqual(expectedUsage, tooltip.Usage);
        }

        [Test]
        public void CopiesOfTheSameGunShowTheirOwnCondition()
        {
            const string id = "pistol_k54";
            float maximum = bundle.weapons.Single(weapon => weapon.id == id).durability_max;
            var worn = Map01ItemTooltip.Build(id, 1, maximum * .25f, null, bundle);
            var broken = Map01ItemTooltip.Build(id, 1, 0, null, bundle);
            var fromOldSave = Map01ItemTooltip.Build(id, 1, Map01Inventory.NoCondition, null, bundle);

            Assert.That(worn.Stats.Single(stat => stat.Label == "Độ bền").Fraction, Is.EqualTo(.25f).Within(.001f));
            Assert.AreEqual(0f, broken.Stats.Single(stat => stat.Label == "Độ bền").Fraction);
            Assert.AreEqual(1f, fromOldSave.Stats.Single(stat => stat.Label == "Độ bền").Fraction);
        }

        [Test]
        public void QuantityBarUsesTheHoveredStackAndItsContentLimit()
        {
            const string id = "cloth";
            int limit = bundle.items.Single(item => item.id == id).stack_max;
            int quantity = limit / 4;
            var tooltip = Map01ItemTooltip.Build(id, quantity, Map01Inventory.NoCondition, null, bundle);
            var amount = tooltip.Stats.Single(stat => stat.Label == "Số lượng");

            Assert.AreEqual($"{quantity}/{limit}", amount.Value);
            Assert.That(amount.Fraction, Is.EqualTo((float)quantity / limit).Within(.001f));
        }

        [TestCase(SkillKind.Shooting, "rifle_standard", "Nạp đầy băng", false)]
        [TestCase(SkillKind.Shooting, "rifle_standard", "Độ giật", false)]
        [TestCase(SkillKind.Stealth, "knife", "Tầm ám sát", true)]
        [TestCase(SkillKind.Engineering, "repair_kit", "Phục hồi độ bền", true)]
        [TestCase(SkillKind.Engineering, "repair_kit", "Giới hạn sửa", true)]
        public void AwardingSkillPointsUpdatesTheSameItemImmediately(SkillKind kind, string id, string label, bool increases)
        {
            var owner = new GameObject("Item tooltip skills");
            try
            {
                var skills = owner.AddComponent<PlayerSkills>();
                var balance = Resources.Load<TextAsset>("Skills/SkillBalance");
                skills.Configure(JsonUtility.FromJson<SkillBalance>(balance.text));
                var before = Map01ItemTooltip.Build(id, 1, Map01Inventory.NoCondition, null, bundle, skills: skills)
                    .Stats.Single(stat => stat.Label == label);

                skills.Award(kind, skills.Threshold(kind, 1));
                var after = Map01ItemTooltip.Build(id, 1, Map01Inventory.NoCondition, null, bundle, skills: skills)
                    .Stats.Single(stat => stat.Label == label);

                Assert.AreNotEqual(before.Value, after.Value);
                StringAssert.DoesNotContain("%", after.Value);
                if (increases) Assert.Greater(after.Fraction, before.Fraction);
                else Assert.Less(after.Fraction, before.Fraction);
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [TestCase(1600)]
        [TestCase(2000)]
        public void HoverPanelStaysInsideTheHudBesideTheInventory(int width)
        {
            var viewport = new Rect(0, 0, width, 900);
            var inventory = new Rect(width - 1175, 60, 1132, 805);
            var bottomRightSlot = new Rect(width - 145.5f, 520, 74, 74);
            var size = new Vector2(374, 433);
            var position = typeof(Map01Hud).GetMethod("PositionItemHover", BindingFlags.NonPublic | BindingFlags.Static);
            var tooltip = (Rect)position.Invoke(null, new object[] { bottomRightSlot, inventory, viewport, size });

            Assert.GreaterOrEqual(tooltip.xMin, viewport.xMin);
            Assert.Less(tooltip.xMax, inventory.xMin);
            Assert.GreaterOrEqual(tooltip.yMin, viewport.yMin);
            Assert.LessOrEqual(tooltip.yMax, viewport.yMax);
            Assert.Less(tooltip.yMin, bottomRightSlot.yMin);
            Assert.AreEqual(size, tooltip.size);
        }
    }
}
