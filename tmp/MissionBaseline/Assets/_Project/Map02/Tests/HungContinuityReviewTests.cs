using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace ShadowVale.Map01.Tests
{
    public sealed class HungContinuityReviewTests:ForestSceneTestBase
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        const string Folder="Logs/HungContinuity_20261128";
        public static void AssertCurrentCast(Animator nam,Animator hung)
        {
            var approved=nam.transform.Find("Nam_AoBaBa_Visual");Assert.NotNull(approved,"Nam uses the approved black outfit.");
            bool Visible(Renderer r)=>r.enabled&&!r.forceRenderingOff&&r.gameObject.activeInHierarchy;
            var namBodies=nam.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>Visible(r)&&r.GetComponentInParent<ShadowVale.Gameplay.Combat.Weapon>()==null).ToArray();
            Assert.IsNotEmpty(namBodies);foreach(var skin in namBodies)Assert.True(skin.transform.IsChildOf(approved),"Retired Nam skin is visible: "+skin.name);
            var hungBodies=hung.GetComponentsInChildren<SkinnedMeshRenderer>().Where(Visible).ToArray();Assert.IsNotEmpty(hungBodies);
            foreach(var skin in hungBodies)StringAssert.Contains("Hung_Meshy",AssetDatabase.GetAssetPath(skin.sharedMesh),"Hùng must render the shared approved model: "+skin.name);
        }
        [UnityTest,Timeout(300000)]public IEnumerator NightOneHeadRestsOnThePillowWithTheCurrentCastAndRestoresOnCancel()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 2.unity");SetPreviewResolution(1280,720);yield return new EnterPlayMode();yield return CheckSleep();yield return new ExitPlayMode();
        }
        static IEnumerator CheckSleep()
        {
            Map02Mission m=null;float until=Time.realtimeSinceStartup+100;
            while(Time.realtimeSinceStartup<until){m=Object.FindFirstObjectByType<Map02Mission>();Object.FindFirstObjectByType<Map02Arrival>()?.Skip();if(m?.Ready==true&&m.Chapter!=null)break;yield return null;}
            Assert.NotNull(m?.Chapter);var c=m.Chapter;c.Cancel();c.enabled=false;
            object Get(string n)=>typeof(Map02ChapterDirector).GetField(n,Private).GetValue(c);
            void Set(string n,object v)=>typeof(Map02ChapterDirector).GetField(n,Private).SetValue(c,v);
            void Call(string n,params object[] args)=>typeof(Map02ChapterDirector).GetMethod(n,Private).Invoke(c,args);
            var save=m.Capture();save.chapter=new Map02ChapterState();foreach(var t in Map02ChapterDefinition.Load().tasks){if(t.id=="N1_04")break;save.chapter.Complete(t.id);}save.chapter.dayOne.arrivalSeen=true;m.Restore(save);
            var hung=c.Actor("Hùng");var originalScale=hung.Animator.transform.localScale;var originalLocal=hung.Animator.transform.localPosition;
            Directory.CreateDirectory(Folder);Call("BeginScene",Map02ChapterDefinition.Load().Find("N1_04"),0,0);
            var mat=(Transform)Get("restMat");var pillow=mat.Find("Folded pillow");Assert.NotNull(pillow);
            var notes=new System.Collections.Generic.List<string>();
            try{
                foreach(float time in new[]{0f,3f,8f,11f}){
                    for(int i=0;i<3;i++){Set("sceneClock",time);Call("LateUpdate");yield return null;}
                    Set("sceneClock",time);Call("LateUpdate");
                    var head=hung.Animator.GetBoneTransform(HumanBodyBones.Head);var hips=hung.Animator.GetBoneTransform(HumanBodyBones.Hips);
                    var relative=pillow.InverseTransformPoint(head.position);notes.Add($"{time:F1}: head={head.position:F4}, pillow={pillow.position:F4}, local={relative:F4}");
                    Assert.Less(Vector3.ProjectOnPlane(head.position-pillow.position,Vector3.up).magnitude,.025f,"Head stays centered on the pillow at "+time);
                    Assert.AreEqual(pillow.GetComponent<Renderer>().bounds.max.y+.075f,head.position.y,.015f,"The skull rests on the cushion rather than hovering or clipping.");
                    Assert.Less(Mathf.Abs(head.position.y-hips.position.y),.25f,"Hùng is lying, not sitting.");
                    foreach(var bone in new[]{HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot})Assert.AreEqual(mat.position.y+.115f,hung.Animator.GetBoneTransform(bone).position.y,.035f,"Heels stay over the mat rather than floating in the sleeping pose.");
                    AssertCurrentCast(m.Player.GetComponentInChildren<Animator>(),hung.Animator);
                    ScreenCapture.CaptureScreenshot(Folder+"/Sleep_"+time.ToString("00")+".png");yield return null;yield return null;
                }
            }finally{File.WriteAllLines(Folder+"/sleep-contacts.txt",notes);c.Cancel();c.enabled=true;}
            Assert.Less(Vector3.Distance(originalScale,hung.Animator.transform.localScale),.001f,"Cancel restores the gameplay body scale.");
            Assert.Less(Vector3.Distance(originalLocal,hung.Animator.transform.localPosition),.001f,"Cancel restores the gameplay visual origin.");
        }
        [UnityTest,Timeout(180000)]public IEnumerator MenuUsesOnlyTheFirstMinuteAndCreditsUseTheTail()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/01_MainMenu.unity");yield return new EnterPlayMode();yield return CheckMusic();yield return new ExitPlayMode();
        }
        static IEnumerator CheckMusic()
        {
            var menuClip=Resources.Load<AudioClip>("Menu/Music");var outroClip=Resources.Load<AudioClip>("Credits/Music");
            Assert.NotNull(menuClip);Assert.NotNull(outroClip);Assert.AreEqual(60,menuClip.length,.08);Assert.AreEqual(180.1f,outroClip.length,.15);
            var menu=Object.FindFirstObjectByType<ForestMenu>();Assert.NotNull(menu);yield return null;
            var tick=typeof(ForestMenu).GetMethod("TickTitleMusic",Private);tick.Invoke(menu,null);
            var music=menu.GetComponents<AudioSource>().Single(a=>a.clip==menuClip);Assert.True(music.loop);Assert.True(music.isPlaying);
            typeof(ForestMenu).GetField("visible",Private).SetValue(menu,false);tick.Invoke(menu,null);Assert.False(music.isPlaying,"Title music stops when intro/loading takes over.");
            GameCredits.AllowInBatchMode=true;var credits=GameCredits.Roll(0,false);
            try{yield return null;yield return null;var audio=credits.GetComponent<AudioSource>();Assert.NotNull(audio);Assert.AreSame(outroClip,audio.clip);Assert.True(audio.isPlaying);Assert.False(music.isPlaying,"No overlapping title and outro tracks.");}
            finally{Object.Destroy(credits.gameObject);GameCredits.AllowInBatchMode=false;}
        }
    }
}
