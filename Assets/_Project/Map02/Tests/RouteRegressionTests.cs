using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ShadowVale.Map01.Tests
{
    // Test-only exports. ForestSceneTestBase redirects save slots to the test root.
    public sealed class RouteRegressionTests : ForestSceneTestBase
    {
        [UnityTest, Timeout(180000)]
        public IEnumerator OnlyAnOpenWarehouseAllowsTheRoundTrip()
        {
            Map01OpeningCutscene.CancelPending();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            yield return new EnterPlayMode();
            yield return null;
            yield return null;
            var m=Object.FindFirstObjectByType<Map01Mission>();
            Assert.IsTrue(m.IsInitialized);
            foreach(var g in m.Enemies)g.enabled=false;
            var story=m.GetComponent<Map01Story>();
            var q=m.GetComponent<Map01Quest>();
            var layout=story.Layout;
            var door=layout.doorApproach.position;
            var chest=layout.chestApproach.position;
            var cc=m.player.GetComponent<CharacterController>();
            cc.enabled=false;
            m.player.position=door;
            cc.enabled=true;
            Physics.SyncTransforms();
            foreach(var unlocked in new[]{false,true,false,true}) {
                q.RestoreStoryStage(3,new Map01Story.Snapshot{rescueAccepted=true,keyCollected=true,doorUnlocked=unlocked});
                yield return WaitGameSeconds(.6f);
                Assert.AreEqual(!unlocked,layout.supplyProps.doorCollider.enabled);
                var path=new NavMeshPath();
                Assert.IsTrue(NavMesh.CalculatePath(door,chest,NavMesh.AllAreas,path));
                Debug.Log($"QA_WALK unlocked={unlocked} status={path.status} distance={Vector3.Distance(path.corners.Last(),chest)}");
                Assert.AreEqual(unlocked,path.status==NavMeshPathStatus.PathComplete);
                if(!unlocked)continue;
                Assert.Less(Vector3.Distance(path.corners.Last(),chest),.15f);
                Assert.IsTrue(NavMesh.CalculatePath(chest,door,NavMesh.AllAreas,path));
                Assert.AreEqual(NavMeshPathStatus.PathComplete,path.status);
                Assert.IsTrue(cc.enabled);
                foreach(var goal in new[]{chest,door}) {
                    for(int i=0;i<60;i++){
                        var delta=Vector3.ProjectOnPlane(goal-m.player.position,Vector3.up);
                        if(delta.magnitude<.04f)break;
                        cc.Move(Vector3.ClampMagnitude(delta,.065f)+Vector3.down*.04f);
                    }
                    float gap=Vector3.ProjectOnPlane(goal-m.player.position,Vector3.up).magnitude;
                    Debug.Log($"QA_WALK reached={m.player.position} goal={goal} gap={gap}");
                    Assert.Less(gap,.10f,"Physical passage through the open door");
                }
            }
            yield return new ExitPlayMode();
        }

        [Test]
        public void AllSixDayOneOrdersReachDawnAfterReloadingEveryStep()
        {
            var definition=Map02ChapterDefinition.Load();
            Assert.AreEqual(43,definition.tasks.Length);
            var trace=new System.Collections.Generic.List<string>{"order,step,phase,id,availableAfterReload"};
            foreach(var order in new[]{"345","354","435","453","534","543"})
            {
                var ids=definition.tasks.Select(t=>t.id).ToArray();
                for(int i=0;i<3;i++)ids[i+2]="D1_0"+order[i];
                var state=new Map02ChapterState();
                for(int i=0;i<ids.Length;i++)
                {
                    var id=ids[i];
                    var context=order+" / "+id;
                    Assert.IsTrue(state.Available(definition.Find(id)),context);
                    Assert.IsTrue(state.Complete(id),context);
                    Assert.IsFalse(state.Complete(id),context+" duplicate");
                    state=JsonUtility.FromJson<Map02ChapterState>(JsonUtility.ToJson(state));
                    state.Validate();
                    Assert.IsTrue(state.Done(id),context+" lost progress");
                    Assert.IsTrue(state.finished || state.AvailableTasks.Any(),context+" stalled");
                    var next=string.Join("|",state.AvailableTasks.Select(t=>t.id));
                    trace.Add($"{order},{i+1},{state.phase},{id},{next}");
                }
                Assert.IsTrue(state.finished && state.phase==6 && state.evacuation==100,order);
            }
            Directory.CreateDirectory("Logs/RouteReview");
            File.WriteAllLines("Logs/RouteReview/Map2Orders.csv",trace);
        }

        static void ExportCheckpoint(string name, ForestSaveSlots.Entry entry)
        {
            entry.location = "QA " + name;
            entry.thumbnail = null;
            Directory.CreateDirectory("Logs/RouteReview");
            File.WriteAllText("Logs/RouteReview/" + name + ".json",JsonUtility.ToJson(entry));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator JettyIntroCannotReplayAfterControlReturns()
        {
            Map01OpeningCutscene.CancelPending();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            yield return new EnterPlayMode();
            yield return null;
            yield return null;
            var m=Object.FindFirstObjectByType<Map01Mission>();
            Assert.IsTrue(m.IsInitialized);
            m.GetComponent<Map01Quest>().RestoreStoryStage(Map01Quest.RescueStage,RescueOrdered());
            var r=m.GetComponent<Map01Rescue>();
            Assert.IsFalse(r.IntroSeen);
            var offset=(r.RetryPoint-r.CaptivePost).normalized;
            Assert.IsTrue(NavMesh.SamplePosition(r.CaptivePost+offset*38,out var at,2,NavMesh.AllAreas));
            var cc=m.player.GetComponent<CharacterController>();
            cc.enabled=false;
            m.player.position=at.position;
            m.player.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(-offset,Vector3.up));
            cc.enabled=true;
            Physics.SyncTransforms();
            Assert.Less(Vector3.Distance(m.player.position,r.CaptivePost),r.Layout.introRadius);
            Assert.IsTrue(m.GetComponent<Map01SaveSystem>().SaveSlot(3,out var error,true),error);
            ExportCheckpoint("Map1-Jetty",ForestSaveSlots.Read(3));
            foreach(var g in m.Enemies)g.enabled=false;
            r.TryApproachIntro();
            Assert.IsTrue(m.Cinematic);
            Assert.IsTrue(r.IntroSeen);
            Assert.IsTrue(r.Capture().introSeen);
            yield return null;
            m.GetComponent<Map01RescueCinematic>().Skip();
            for(int i=0;i<60;i++)
            {
                r.TryApproachIntro();
                Assert.IsTrue(r.IntroSeen);
                Assert.IsFalse(m.Cinematic,"Jetty intro still playing after skip at frame "+i);
                yield return null;
            }
            Assert.IsTrue(m.GetComponent<Map01SaveSystem>().SaveSlot(3,out error,true),error);
            Map01SaveSystem.BeginGame(3);
            yield return null;
            var end=Time.realtimeSinceStartup+60;
            do {
                m=Object.FindFirstObjectByType<Map01Mission>();
                if(m!=null && m.IsInitialized && !Map01SaveSystem.IsRestoring)break;
                yield return null;
            }while(Time.realtimeSinceStartup<end);
            Assert.IsTrue(m.IsInitialized);
            r=m.GetComponent<Map01Rescue>();
            Assert.IsTrue(r.IntroSeen,"Reload lost the already-seen flag");
            r.TryApproachIntro();
            Assert.IsFalse(m.Cinematic);
            yield return new ExitPlayMode();
        }

        [UnityTest,Timeout(180000)]
        public IEnumerator FailedMap2CanQuitAndReloadTheLastHealthyCheckpoint()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 2.unity");
            yield return new EnterPlayMode();
            Map02Mission m=null;
            float deadline=Time.realtimeSinceStartup+90;
            while(Time.realtimeSinceStartup<deadline)
            {
                m=Object.FindFirstObjectByType<Map02Mission>();
                if(m?.Ready==true && m.Chapter!=null)break;
                Object.FindFirstObjectByType<Map02Arrival>()?.Skip();
                yield return null;
            }
            Assert.NotNull(m?.Chapter);
            m.Chapter.Cancel();
            m.Chapter.enabled=false;
            var before=m.Capture();
            before.checkpoint=null;
            before.health=2;
            before.stamina=0;
            var original=JsonUtility.ToJson(before);
            before.checkpoint=original;
            m.Restore(before);
            m.World.story.Fail("QA failure");
            Assert.IsTrue(m.World.story.failed);
            Assert.IsFalse(m.CanSave());
            Assert.IsFalse(m.SaveSlot(1,out _),"Manual saves still require normal play");
            Assert.IsTrue(m.AutoSaveOnExit(out var message),message);
            Assert.IsTrue(m.World.story.failed,"Taking an autosave must not run Retry");
            var slot=ForestSaveSlots.Read(ForestSaveSlots.AutoSlot);
            var resume=Map02Mission.Parse(slot.checkpoint);
            Assert.IsFalse(resume.world.story.failed);
            Assert.AreEqual(original,resume.checkpoint);
            Assert.AreEqual(before.health,resume.health);
            Assert.AreEqual(before.stamina,resume.stamina);
            Assert.AreEqual(before.chapter.completed,resume.chapter.completed);
            Assert.AreEqual(before.position,resume.position);
            CollectionAssert.AreEquivalent(before.inventory.Select(x=>x.id+"="+x.count),resume.inventory.Select(x=>x.id+"="+x.count));
            var field=typeof(Map02Mission).GetField("checkpoint",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            field.SetValue(m,null);
            Assert.IsFalse(m.AutoSaveOnExit(out _));
            field.SetValue(m,"{}");
            Assert.IsFalse(m.AutoSaveOnExit(out _));
            Assert.AreEqual(slot.checkpoint,ForestSaveSlots.Read(ForestSaveSlots.AutoSlot).checkpoint);
            m.Restore(resume);
            Assert.IsFalse(m.World.story.failed);
            Assert.IsTrue(m.Retry());
            yield return new ExitPlayMode();
        }

        [UnityTest,Timeout(180000)]
        public IEnumerator NightOneCheckpointRestoresBeforeSupper()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 2.unity");
            yield return new EnterPlayMode();
            Map02Mission m=null;
            float deadline=Time.realtimeSinceStartup+90;
            while(Time.realtimeSinceStartup<deadline)
            {
                m=Object.FindFirstObjectByType<Map02Mission>();
                if(m?.Ready==true && m.Chapter!=null)break;
                Object.FindFirstObjectByType<Map02Arrival>()?.Skip();
                yield return null;
            }
            Assert.NotNull(m?.Chapter);
            var c=m.Chapter;
            c.Cancel();
            c.enabled=false;
            var snapshot=m.Capture();
            var state=new Map02ChapterState();
            foreach(var t in Map02ChapterDefinition.Load().tasks){
                if(t.id=="N1_01") break;
                state.Complete(t.id);
            }
            state.dayOne.arrivalSeen=true;
            Assert.AreEqual(1,state.phase);
            var target=c.Sites["dayOneFamily"].position;
            Assert.IsTrue(NavMesh.SamplePosition(target+Vector3.back*1.4f,out var at,3,NavMesh.AllAreas));
            snapshot.chapter=state;
            snapshot.position=at.position;
            snapshot.yaw=0;
            snapshot.checkpoint=null;
            snapshot.checkpoint=JsonUtility.ToJson(snapshot);
            var slot=new ForestSaveSlots.Entry{sceneName="Map 2",savedAt=DateTime.UtcNow.ToString("o"),location="QA Night 1",checkpoint=JsonUtility.ToJson(snapshot)};
            m.Restore(Map02Mission.Parse(slot.checkpoint));
            Assert.AreEqual(1,m.Chapter.State.phase);
            Assert.IsFalse(m.Chapter.State.Done("N1_01"));
            ExportCheckpoint("Map2-Night1",slot);
            yield return new ExitPlayMode();
        }
    }
}
