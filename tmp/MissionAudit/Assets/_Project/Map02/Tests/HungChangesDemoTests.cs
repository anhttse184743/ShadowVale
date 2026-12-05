using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace ShadowVale.Map01.Tests
{
    public sealed class HungChangesDemoTests:ForestSceneTestBase
    {
        const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
        const string Folder="Logs/HungDemoCurrent_20261129";
        static IEnumerator Seconds(float duration){float until=Time.time+duration;while(Time.time<until)yield return null;}
        static DockMovieCapture Begin(string name)
        {
            var capture=new GameObject("Changes demo capture").AddComponent<DockMovieCapture>();capture.Folder=Folder+"/"+name;
            Time.captureFramerate=24;capture.Begin();return capture;
        }
        static void End(DockMovieCapture capture){capture.End();Object.Destroy(capture.gameObject);Time.captureFramerate=0;}
        [UnityTest,Timeout(300000),Explicit("Record clean menu and outro excerpts with real audio.")]
        public IEnumerator RecordCleanMenuAndOutro()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/01_MainMenu.unity");SetPreviewResolution(1280,720);
            yield return new EnterPlayMode();yield return FilmMenu();yield return new ExitPlayMode();
        }
        static IEnumerator FilmMenu()
        {
            Directory.CreateDirectory(Folder);int previous=Time.captureFramerate;DockMovieCapture capture=null;
            try{
                var menu=Object.FindFirstObjectByType<ForestMenu>();Assert.NotNull(menu);yield return Seconds(1);
                var music=typeof(ForestMenu).GetField("titleMusic",F).GetValue(menu) as AudioSource;Assert.NotNull(music);music.Stop();music.Play();
                capture=Begin("01_Menu");yield return Seconds(8);End(capture);capture=null;yield return null;
                typeof(ForestMenu).GetField("visible",F).SetValue(menu,false);typeof(ForestMenu).GetMethod("TickTitleMusic",F).Invoke(menu,null);
                GameCredits.AllowInBatchMode=true;var credits=GameCredits.Roll(0,false);
                capture=Begin("02_Outro");yield return Seconds(11);End(capture);capture=null;Object.Destroy(credits.gameObject);yield return null;
            }finally{if(capture!=null)End(capture);Time.captureFramerate=previous;GameCredits.AllowInBatchMode=false;}
        }
        [UnityTest,Timeout(600000),Explicit("Record the natural Map 1 to Map 2 landing with real audio.")]
        public IEnumerator RecordCleanArrival()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");SetPreviewResolution(1280,720);
            yield return new EnterPlayMode();yield return FilmArrival();yield return new ExitPlayMode();
        }
        static IEnumerator FilmArrival()
        {
            Map02ArrivalMisstepFilm film=null;int previous=Time.captureFramerate;
            try{
                yield return WaitForMap01Ready();var mission=Object.FindFirstObjectByType<Map01Mission>();mission.GetComponent<Map01Quest>().RestoreStage(Map01Quest.ExtractionStage);
                var extraction=mission.GetComponentInChildren<Map01Extraction>();extraction.autoContinueToMap2=false;
                var cc=mission.player.GetComponent<CharacterController>();cc.enabled=false;mission.player.position=extraction.approach;cc.enabled=true;
                yield return Seconds(.3f);extraction.Skip();extraction.ContinueToMap2();
                float deadline=Time.realtimeSinceStartup+300;while(SceneManager.GetActiveScene().name!="Map 2"&&Time.realtimeSinceStartup<deadline)yield return null;
                var arrival=Object.FindFirstObjectByType<Map02Arrival>();Assert.NotNull(arrival);var clock=typeof(Map02Arrival).GetField("clock",F);
                while(arrival.CurrentPhase==Map02Arrival.Phase.Loading&&Time.realtimeSinceStartup<deadline)yield return null;
                // Skip only the boat pre-roll for this close-up demo; the real transferred party still plays the landing.
                if(arrival.CurrentPhase==Map02Arrival.Phase.Approaching){clock.SetValue(arrival,100f);yield return null;yield return null;}
                if(arrival.CurrentPhase==Map02Arrival.Phase.Mooring){clock.SetValue(arrival,100f);yield return null;yield return null;}
                if(arrival.CurrentPhase==Map02Arrival.Phase.Disembarking){clock.SetValue(arrival,10f);yield return null;yield return null;}
                while(Time.realtimeSinceStartup<deadline&&(arrival.CurrentPhase!=Map02Arrival.Phase.Disembarking||(float)clock.GetValue(arrival)<10))yield return null;
                Assert.AreEqual(Map02Arrival.Phase.Disembarking,arrival.CurrentPhase);
                film=new Map02ArrivalMisstepFilm(Folder+"/Hung_FootFix.mp4",1280,720,30);
                var pump=arrival.gameObject.AddComponent<ExtractionCapturePump>();System.Action draw=null;draw=()=>{if(arrival.MisstepClock<0||film.Shoot(arrival))pump.draw=draw;};pump.draw=draw;
                while(arrival.IsPlaying&&arrival.MisstepClock<11.5f&&Time.realtimeSinceStartup<deadline)yield return null;
                Assert.True(arrival.MisstepPlayed);film.Dispose();film=null;pump.draw=null;yield return null;arrival.Skip();
            }finally{film?.Dispose();Time.captureFramerate=previous;}
        }
        [UnityTest,Timeout(300000),Explicit("Record the Night 1 sleeping scene with the current cast.")]
        public IEnumerator RecordCleanNightOne()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 2.unity");SetPreviewResolution(1280,720);
            yield return new EnterPlayMode();yield return FilmSleep();yield return new ExitPlayMode();
        }
        static IEnumerator FilmSleep()
        {
            DockMovieCapture capture=null;int previous=Time.captureFramerate;Map02Mission map=null;
            try{
                float deadline=Time.realtimeSinceStartup+100;while(Time.realtimeSinceStartup<deadline){map=Object.FindFirstObjectByType<Map02Mission>();Object.FindFirstObjectByType<Map02Arrival>()?.Skip();if(map?.Ready==true&&map.Chapter!=null)break;yield return null;}
                Assert.NotNull(map?.Chapter);var chapter=map.Chapter;chapter.Cancel();
                var save=map.Capture();save.chapter=new Map02ChapterState();foreach(var task in Map02ChapterDefinition.Load().tasks){if(task.id=="N1_04")break;save.chapter.Complete(task.id);}save.chapter.dayOne.arrivalSeen=true;map.Restore(save);
                capture=Begin("04_Sleep");typeof(Map02ChapterDirector).GetMethod("BeginScene",F).Invoke(chapter,new object[]{Map02ChapterDefinition.Load().Find("N1_04"),0,0});
                float stop=Time.time+15;while(Time.time<stop&&chapter.CurrentScene?.id=="N1_04")yield return null;
                End(capture);capture=null;yield return null;chapter.Cancel();
            }finally{if(capture!=null)End(capture);Time.captureFramerate=previous;map?.Chapter?.Cancel();}
        }
    }
}
