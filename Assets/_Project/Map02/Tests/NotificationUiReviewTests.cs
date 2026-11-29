using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using ShadowVale.Gameplay.Player;
using Object=UnityEngine.Object;
namespace ShadowVale.Map01.Tests
{
    public sealed class NotificationUiReviewTests:ForestSceneTestBase
    {
        const string Folder="Logs/C3Loot_Notice_20261128";
        [TestCase("Không đủ điểm hậu cần",HudNotice.Tone.Warning)]
        [TestCase("Đã lưu tiến độ",HudNotice.Tone.Success)]
        [TestCase("Tìm nơi an toàn để báo cáo",HudNotice.Tone.Info)]
        public void NoticeToneDistinguishesResultsAndRequiredActions(string text,HudNotice.Tone tone)=>Assert.AreEqual(tone,HudNotice.Classify(text));
        [Test]public void NoticeHeightWrapsLongTextInsteadOfCropping()
        {
            string text=string.Join(" ",Enumerable.Repeat("Hướng dẫn thao tác cần được đọc đầy đủ.",8));
            Assert.Greater(HudNotice.Height(300,text),HudNotice.Height(680,text));Assert.GreaterOrEqual(HudNotice.Height(680,"Ngắn"),82);
        }
        [UnityTest,Timeout(240000)]public IEnumerator MapOneRetiredLootIsAbsentAndNewNotificationsStayReadable()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");SetPreviewResolution(1280,720);yield return new EnterPlayMode();yield return MapOne();yield return new ExitPlayMode();
        }
        IEnumerator MapOne()
        {
            Map01Mission m=null;float until=Time.realtimeSinceStartup+100;while(Time.realtimeSinceStartup<until){m=Object.FindFirstObjectByType<Map01Mission>();if(m?.IsInitialized==true)break;yield return null;}Assert.NotNull(m);
            foreach(var enemy in m.Enemies)enemy.enabled=false;var q=m.GetComponent<Map01Quest>();q.RestoreStage(Map01Quest.BossStage);yield return WaitGameSeconds(.4f);
            Assert.IsNull(m.GetComponent<Map01C3Mission>().CachePoint);Assert.IsFalse(m.Points.Any(p=>p!=null&&p.id!=null&&(p.id==Map01C3Mission.CacheId||p.id.StartsWith(Map01FieldSupplies.IdPrefix))));
            var story=m.GetComponent<Map01Story>();Assert.True(story.Target(out var destination,out var label));Assert.AreEqual("ĐIỂM 3 — QUAN SÁT DOANH TRẠI [F]",label);Assert.Less(Vector3.Distance(destination,story.Layout.commanderPost.position),.01f);
            var at=destination+Vector3.back*32;Assert.True(NavMesh.SamplePosition(at,out var ground,80,NavMesh.AllAreas));PlaceNam(m,ground.position+Vector3.up*.1f);
            var rig=m.gameCamera.GetComponent<ThirdPersonCamera>();var eye=m.player.position+Vector3.up*6;rig.SetCinematicView(eye,Quaternion.LookRotation(destination+Vector3.up*1.5f-eye),60,1);
            Directory.CreateDirectory(Folder);yield return WaitGameSeconds(.4f);m.Say("Đã lưu tiến độ. Bạn có thể tiếp tục nhiệm vụ.",6);m.GetComponent<Map01Inventory>().Receive("medkit_small",1,1);yield return WaitGameSeconds(.6f);
            ScreenCapture.CaptureScreenshot(Folder+"/Map1_1280_Notice.png");yield return null;yield return null;
            SetPreviewResolution(1920,1080);yield return WaitGameSeconds(.6f);ScreenCapture.CaptureScreenshot(Folder+"/Map1_1920_Notice.png");yield return null;yield return null;
            q.RestoreStage(Map01Quest.ReportCampsStage);m.Say("Không đủ điểm hậu cần để đổi vật phẩm.",6);yield return WaitGameSeconds(.6f);
            ScreenCapture.CaptureScreenshot(Folder+"/Map1_Action_Warning.png");yield return null;yield return null;rig.ClearCinematicView();
        }
        [UnityTest,Timeout(240000)]public IEnumerator MapTwoUsesTheSameNotificationCards()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 2.unity");SetPreviewResolution(1280,720);yield return new EnterPlayMode();yield return MapTwo();yield return new ExitPlayMode();
        }
        IEnumerator MapTwo()
        {
            Map02Mission m=null;float until=Time.realtimeSinceStartup+100;while(Time.realtimeSinceStartup<until){m=Object.FindFirstObjectByType<Map02Mission>();Object.FindFirstObjectByType<Map02Arrival>()?.Skip();if(m?.Ready==true&&m.Chapter!=null)break;yield return null;}Assert.NotNull(m?.Chapter);var c=m.Chapter;c.Cancel();
            var save=m.Capture();save.chapter=new Map02ChapterState();foreach(var task in Map02ChapterDefinition.Load().tasks){if(task.id=="N2_01")break;save.chapter.Complete(task.id);}save.chapter.dayOne.arrivalSeen=true;m.Restore(save);c.Cancel();
            var cc=m.Player.GetComponent<CharacterController>();cc.enabled=false;m.Player.position=c.NightObservationSpawn;cc.enabled=true;yield return WaitGameSeconds(.5f);
            Assert.NotNull(c.RequiredObservationReminder);m.Say("Đã lưu tiến độ trực đêm.");yield return WaitGameSeconds(.6f);Directory.CreateDirectory(Folder);ScreenCapture.CaptureScreenshot(Folder+"/Map2_1280_Notice.png");yield return null;yield return null;
            SetPreviewResolution(1920,1080);yield return WaitGameSeconds(.6f);ScreenCapture.CaptureScreenshot(Folder+"/Map2_1920_Notice.png");yield return null;yield return null;
        }
    }
}
