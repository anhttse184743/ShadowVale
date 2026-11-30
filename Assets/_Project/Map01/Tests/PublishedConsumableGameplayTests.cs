using System.Collections;
using NUnit.Framework;
using ShadowVale.Content;
using ShadowVale.Core.Services;
using ShadowVale.Data.Content;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShadowVale.Map01.Tests
{
    public sealed class PublishedConsumableGameplayTests : ForestSceneTestBase
    {
        [UnityTest, Timeout(600000)]
        public IEnumerator PublishedMedkitChangesActualHealthAndUseDuration()
        {
            Map01OpeningCutscene.CancelPending();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            yield return new EnterPlayMode();
            yield return null;
            var mission = Object.FindFirstObjectByType<Map01Mission>();
            foreach (var enemy in mission.Enemies) enemy.enabled = false;
            Assert.IsTrue(ServiceLocator.TryResolve<ContentService>(out var service));
            var previous = service.Bundle;
            var previousSource = service.SourceName;
            try
            {
                // Chi thay bundle cua phien test, khong ghi cache va save cua nguoi choi.
                var published = Newtonsoft.Json.JsonConvert.DeserializeObject<ContentBundle>(Newtonsoft.Json.JsonConvert.SerializeObject(previous));
                published.ContentVersionId = "qa-consumable";
                published.Consumables.Clear();
                published.Consumables.Add(new ConsumableDefinition { Id = "medkit_small", HealHp = 46, UseSeconds = 1.2f });
                service.Apply(published, "qa");
                var inventory = mission.GetComponent<Map01Inventory>();
                inventory.Add("medkit_small", 2);
                mission.RestoreHealthFromSave(10);
                var actions = Map01NamActions.For(mission);
                Assert.IsTrue(inventory.UseItem("medkit_small"));
                Assert.AreEqual(56f, mission.PlayerHealth, .01f);
                Assert.IsTrue(actions.Busy);
                yield return WaitGameSeconds(.6f);
                Assert.IsTrue(actions.Busy);
                Assert.IsFalse(inventory.UseItem("medkit_small"));
                yield return WaitGameSeconds(.9f);
                Assert.IsFalse(actions.Busy);
            }
            finally { service.Apply(previous, previousSource); }
            yield return new ExitPlayMode();
        }
    }
}
