using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ShadowVale.Gameplay.Player;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace ShadowVale.Map01.Tests
{
    /// <summary>
    /// Map 2's food and water: the crafting bench now stands, visible, beside the straw cart; each day and each
    /// night one lot of supplies waits on it (never saved up); wild greens grow along the river; supper on
    /// Night 1 fills both bars.
    /// </summary>
    public sealed class Map02SurvivalTests:ForestSceneTestBase
    {
        /// <summary>A picture from 14 m straight above <paramref name="at"/> (the bench, the cart and the store), for review.</summary>
        static void Overhead(Vector3 at,string path)
        {
            var go=new GameObject("Survival review camera");var cam=go.AddComponent<Camera>();
            cam.transform.SetPositionAndRotation(at+Vector3.up*14,Quaternion.Euler(90,0,0));cam.fieldOfView=50;
            var rt=new RenderTexture(1024,1024,24);cam.targetTexture=rt;cam.Render();
            var prior=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(1024,1024,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,1024,1024),0,0);tex.Apply();RenderTexture.active=prior;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));System.IO.File.WriteAllBytes(path,tex.EncodeToPNG());
            cam.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);
        }

        /// <summary>How many of <paramref name="bushes"/> stand inside a patch of tall canal grass.</summary>
        static int BushesInTallGrass(Vector3[] bushes)
        {
            var grass=new System.Collections.Generic.List<Bounds>();
            foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if(r.gameObject.name.IndexOf("grass",System.StringComparison.OrdinalIgnoreCase)>=0)grass.Add(r.bounds);
            int hidden=0;
            foreach(var p in bushes)foreach(var b in grass)if(p.x>b.min.x&&p.x<b.max.x&&p.z>b.min.z&&p.z<b.max.z){hidden++;break;}
            Debug.Log($"[Survival] river bushes {bushes.Length}, in tall grass {hidden} (grass patches {grass.Count}): {string.Join(" ",bushes)}");
            return hidden;
        }

        [Test]public void EachPhaseLotHasARationAndFreshWaterAndOneOrTwoMore()
        {
            var loot=Map01Loot.Load();
            CollectionAssert.IsEmpty(loot.Problems());
            var table=loot.ContainerTable(Map02Mission.PhaseSupplyContainer);
            Assert.NotNull(table,"Map01Loot has the lt_m2_phase_supply container.");
            Assert.AreEqual("lt_m2_phase_supply",table.code,"The same table the web edits.");
            for(int seed=0;seed<40;seed++)
            {
                var drops=Map01LootRoller.Roll(loot,table,seed);
                Assert.GreaterOrEqual(drops.Where(d=>d.item=="ration_dry").Sum(d=>d.count),1,"seed "+seed);
                Assert.GreaterOrEqual(drops.Where(d=>d.item=="water_flask_fresh").Sum(d=>d.count),1,"seed "+seed);
                Assert.LessOrEqual(drops.Sum(d=>d.count),2+2*3,"seed "+seed);
            }
        }

        [Test]public void AChapterSaveFromBeforeSuppliesHasTheCurrentLotWaiting()
        {
            Assert.AreEqual(-1,new Map02ChapterState().supplyPhase);
            Assert.AreEqual(-1,JsonUtility.FromJson<Map02ChapterState>("{\"phase\":3}").supplyPhase,"An older save: this phase's lot still waits.");
        }

        [Test]public void TheLayoutSetsMapOnesBenchBesideTheCart()
        {
            var layout=Resources.Load<Map02ChapterLayout>("Story/Map02ChapterLayout");
            Assert.NotNull(layout);
            Assert.NotNull(layout.workbenchArt,"Map02ChapterLayout.workbenchArt");
            Assert.AreEqual("CraftingWorkbenchEntrance",layout.workbenchArt.name,"The bench of Map 1's base.");
        }

        [UnityTest,Timeout(300000)]public IEnumerator TheBenchByTheCartHandsOutOneLotAPhaseAndSupperFillsTheBars()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 2.unity");yield return new EnterPlayMode();
            Map02Mission m=null;float deadline=Time.realtimeSinceStartup+100;
            while(Time.realtimeSinceStartup<deadline){m=Object.FindFirstObjectByType<Map02Mission>();if(m?.Chapter!=null&&m.Ready)break;Object.FindFirstObjectByType<Map02Arrival>()?.Skip();yield return null;}
            Assert.NotNull(m?.Chapter);
            float until=Time.time+1;while(Time.time<until)yield return null;

            var bench=m.Chapter.Workbench;
            Assert.NotNull(bench,"A bench stands by the straw cart.");
            Assert.Less(Vector3.Distance(bench.position,m.Chapter.StrawCart.transform.position),5f,"…beside the cart.");
            var point=m.CharacterWorkpoints.Single(p=>p.kind==ForestPointKind.Workbench);
            Assert.Less(Vector3.Distance(point.transform.position,bench.position),.01f,"[E] opens the bench where it stands.");
            Assert.Greater(m.Chapter.SupplySpot.y,bench.position.y+.5f,"The supplies lie on the bench top.");

            Assert.IsTrue(m.SupplyWaiting,"This phase's lot waits.");
            Overhead(m.Chapter.StrawCart.transform.position,"Logs/Survival/map2_bench_top.png");
            Debug.Log("[Survival] bench placement: "+m.Chapter.PlacementNote);
            var cc=m.Player.GetComponent<CharacterController>();
            cc.enabled=false;m.Player.position=bench.position-bench.forward*1.3f;cc.enabled=true;
            m.Player.GetComponent<PlayerController>()?.RestoreMotion(false);Physics.SyncTransforms();
            int rations=m.Bag.Count("ration_dry"),fresh=m.Bag.Count("water_flask_fresh");
            string where=$"Nam {m.Player.position} bench {bench.position} fwd {bench.forward} cart {m.Chapter.StrawCart.transform.position} supplies {m.Chapter.SupplySpot} "+
                $"distance {Vector3.Distance(m.Player.position,m.Chapter.SupplySpot):0.00} gearLocked {m.CharacterGearLocked} phase {m.Chapter.State.phase} placement {m.Chapter.PlacementNote}";
            Debug.Log("[Survival] "+where);
            Assert.IsTrue(m.TryTakeSupplies(),"[E] at the bench takes them. "+where);
            Assert.Greater(m.Bag.Count("ration_dry"),rations);
            Assert.Greater(m.Bag.Count("water_flask_fresh"),fresh);
            Assert.IsFalse(m.SupplyWaiting);
            Assert.IsFalse(m.TryTakeSupplies(),"One lot a phase.");
            m.Chapter.State.phase++;
            Assert.IsTrue(m.SupplyWaiting,"The next day or night brings the next lot.");
            m.Chapter.State.phase+=2;
            m.Chapter.State.supplyPhase=m.Chapter.State.phase;
            Assert.IsFalse(m.SupplyWaiting,"Lots not taken are not saved up.");
            m.Chapter.State.phase-=3;m.Chapter.State.supplyPhase=-1;

            Assert.Greater(m.RiverBushCount,0,"Wild greens grow along the river.");
            int hidden=BushesInTallGrass(m.RiverBushPositions.ToArray());
            Assert.GreaterOrEqual(m.RiverBushCount-hidden,3,"At least three bushes stand where the canal grass does not hide them.");

            m.Vitals.Model.Restore(new VitalsState{hunger=10,thirst=10});
            typeof(Map02Mission).GetMethod("OnSurvivalTask",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(m,new object[]{Map02Mission.SupperTask});
            Assert.AreEqual(m.Vitals.Model.HungerMax,m.Vitals.Model.Hunger,1e-3f,"Supper fills hunger…");
            Assert.AreEqual(m.Vitals.Model.ThirstMax,m.Vitals.Model.Thirst,1e-3f,"…and thirst.");
            yield return new ExitPlayMode();
        }
    }
}
