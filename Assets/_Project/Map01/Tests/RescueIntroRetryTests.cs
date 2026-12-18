using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using ShadowVale.Gameplay.Combat;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace ShadowVale.Map01.Tests
{
    /// <summary>
    /// The interrogation at the jetty belongs to one attempt at the rescue: every new attempt from the base shows it again,
    /// one attempt never shows it twice, and it is over for good once Hùng is free.
    /// </summary>
    public sealed class RescueIntroRetryTests:ForestSceneTestBase
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly FieldInfo Storage=typeof(ForestSaveSlots).GetField("storageRoot",BindingFlags.Static|BindingFlags.NonPublic);
        static Map01Mission M=>Object.FindFirstObjectByType<Map01Mission>();
        static Map01Rescue R=>M.GetComponent<Map01Rescue>();
        static Map01Quest Q=>M.GetComponent<Map01Quest>();
        static Map01SaveSystem Saves=>M.GetComponent<Map01SaveSystem>();
        static Map01RescueCinematic Film=>M.GetComponent<Map01RescueCinematic>();
        static bool IntroPlaying=>M.Cinematic&&Film!=null&&Film.CurrentMode==Map01RescueCinematic.Mode.Intro;

        [TearDown]public void ResetStorage()=>Storage.SetValue(null,null);

        static IEnumerator OrderTaken()
        {
            yield return WaitForMap01Ready();
            Storage.SetValue(null,Path.GetFullPath("Logs/RescueIntroRetry/saves/"+Guid.NewGuid().ToString("N")));
            QuietGuards();
            yield return TakeRescueOrder(M);
            Assert.IsFalse(R.IntroSeen);
        }
        static void QuietGuards(){foreach(var guard in M.Enemies)if(guard!=null)guard.enabled=false;}
        /// <summary>Nam on the footpath, just inside the radius where the jetty comes into view.</summary>
        static void GoToJetty()
        {
            var towards=(R.RetryPoint-R.CaptivePost).normalized;
            Assert.IsTrue(NavMesh.SamplePosition(R.CaptivePost+towards*38,out var at,2,NavMesh.AllAreas));
            PlaceNam(M,at.position);
            Assert.Less(Vector3.Distance(M.player.position,R.CaptivePost),R.Layout.introRadius);
        }
        /// <summary>The game itself (Map01Rescue.Update) has to start the film; nothing here calls for it.</summary>
        static IEnumerator IntroStartsAtJetty(string why)
        {
            GoToJetty();
            float until=Time.time+5;
            while(!IntroPlaying&&Time.time<until)yield return null;
            Assert.IsTrue(IntroPlaying,why);
            Assert.IsTrue(R.IntroSeen);
        }
        static IEnumerator SkipIntro()
        {
            yield return null;Film.Skip();yield return null;
            Assert.IsFalse(M.Cinematic);
            yield return WaitGameSeconds(1.2f); // The guards are calm for a second after the film.
        }
        static IEnumerator NoIntroAtJetty(string why)
        {
            GoToJetty();
            float until=Time.time+3;
            while(Time.time<until){Assert.IsFalse(IntroPlaying,why);yield return null;}
        }
        static void HungExecuted()
        {
            R.ReportDetection(new Map01Detection(R.Squad[0],Map01DetectionCause.Sight,M.player.position));
            Assert.AreEqual(Map01Rescue.Phase.Alarm,R.CurrentPhase);
            Film.Skip();
            Assert.IsTrue(R.Failed);
        }
        static IEnumerator BackAtBase(bool ordered=true)
        {
            yield return null;
            yield return WaitForMap01CheckpointRestore();
            QuietGuards();
            Assert.AreEqual(Map01Quest.RescueStage,Q.Stage);
            Assert.AreEqual(Map01Rescue.Phase.Captive,R.CurrentPhase);
            if(ordered)Assert.IsTrue(Q.RescueOrderAccepted);
            Assert.IsFalse(R.Failed);Assert.AreEqual(4,R.Remaining);Assert.Greater(M.PlayerHealth,0);
            Assert.Greater(Vector3.Distance(M.player.position,R.CaptivePost),R.Layout.introRadius,"The retry starts at the base.");
            Assert.IsFalse(M.Cinematic,"The film waits for Nam to reach the jetty.");
        }
        static void Set(string field,object value)=>typeof(Map01SaveSystem).GetField(field,Private).SetValue(Saves,value);
        static string Get(string field)=>(string)typeof(Map01SaveSystem).GetField(field,Private).GetValue(Saves);

        [UnityTest,Timeout(420000)]public IEnumerator HungExecutedThenRetryShowsTheWholeInterrogationOnceMoreAndTheRescueCanBeFinished()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            yield return new EnterPlayMode();yield return OrderTaken();
            yield return IntroStartsAtJetty("First approach.");yield return SkipIntro();
            // One attempt: going away and coming back does not repeat it.
            PlaceNamAtCommander(M);yield return WaitGameSeconds(.5f);
            yield return NoIntroAtJetty("The same attempt must not show the interrogation twice.");

            HungExecuted();R.Retry();yield return BackAtBase();
            yield return IntroStartsAtJetty("After a failed rescue the interrogation must play again.");
            // This time to its very end, blows included.
            int blows=0;bool captiveShown=false;float until=Time.time+60;
            while(IntroPlaying&&Time.time<until){blows=Mathf.Max(blows,Film.InterrogationHits);captiveShown|=Film.IntroShowsCaptive;yield return null;}
            Assert.IsFalse(M.Cinematic,"The replayed film ends by itself.");
            Assert.IsTrue(captiveShown);Assert.AreEqual(2,blows,"Both blows land in the replay.");
            yield return WaitGameSeconds(1.2f);
            yield return NoIntroAtJetty("The second attempt shows it once as well.");

            // The second attempt plays on as usual: guards down, Hùng untied.
            foreach(var guard in R.Squad)guard.GetComponent<Health>().TakeDamage(9999,guard.transform.position,null);
            PlaceNam(M,M.hung.position-M.hung.forward*.7f);
            Q.TryRescueHung();
            until=Time.time+18;while(Q.Stage==Map01Quest.RescueStage&&Time.time<until)yield return null;
            Assert.AreEqual(Map01Quest.EscortStage,Q.Stage);
            yield return NoIntroAtJetty("Hùng is free.");

            // Failing the escort goes back to the freed Hùng, not to his interrogation.
            R.HitHung(99999);Assert.IsTrue(R.Failed);R.Retry();yield return null;yield return WaitForMap01CheckpointRestore();QuietGuards();
            Assert.AreEqual(Map01Quest.EscortStage,Q.Stage);Assert.AreEqual(Map01Rescue.Phase.Escorting,R.CurrentPhase);
            yield return NoIntroAtJetty("An escort retry keeps Hùng free.");

            // With no safe escort anchor (guards close by at the untying) the retry is the whole rescue again.
            Assert.IsNotEmpty(Get("rescueStart"));Set("escortStart",Get("rescueStart"));
            R.HitHung(99999);Assert.IsTrue(R.Failed);R.Retry();yield return BackAtBase();
            yield return IntroStartsAtJetty("Hùng is captive again, so the film is too.");
            yield return new ExitPlayMode();
        }

        [UnityTest,Timeout(300000)]public IEnumerator NamKilledAfterTheInterrogationSeesItAgainOnEveryRetry()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            yield return new EnterPlayMode();yield return OrderTaken();
            for(int attempt=0;attempt<2;attempt++)
            {
                yield return IntroStartsAtJetty("Attempt "+attempt);yield return SkipIntro();
                M.ModernHealth.CinematicInvulnerable=false;
                M.ModernHealth.TakeDamage(100000,M.player.position,null);
                for(int i=0;i<5;i++)yield return null;
                Assert.LessOrEqual(M.PlayerHealth,0);
                R.Retry();yield return BackAtBase();
            }
            yield return IntroStartsAtJetty("Third attempt.");
            yield return new ExitPlayMode();
        }

        [UnityTest,Timeout(300000)]public IEnumerator QuittingAFailedRescueAndContinuingShowsTheInterrogationAgain()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            yield return new EnterPlayMode();yield return OrderTaken();
            yield return IntroStartsAtJetty("First approach.");yield return SkipIntro();
            HungExecuted();
            Assert.IsTrue(Saves.AutoSaveOnExit(out var error),error);
            // Continuing a failed attempt may go back to before the commander's briefing; then he gives the order again.
            Map01SaveSystem.BeginGame(ForestSaveSlots.AutoSlot);yield return BackAtBase(false);
            if(!Q.RescueOrderAccepted)yield return TakeRescueOrder(M);
            yield return IntroStartsAtJetty("Continue after quitting on the failure screen.");yield return SkipIntro();

            // Quitting in the middle of the attempt: Continue puts Nam back at the base with the order taken.
            // An autosave written before this fix carries the failed attempt's flag on top of a clean anchor.
            Assert.IsTrue(Saves.AutoSaveOnExit(out error),error);
            var entry=ForestSaveSlots.Read(ForestSaveSlots.AutoSlot);
            StringAssert.Contains("\"introSeen\":false",entry.checkpoint);
            entry.checkpoint=entry.checkpoint.Replace("\"introSeen\":false","\"introSeen\":true");
            ForestSaveSlots.Write(ForestSaveSlots.AutoSlot,entry);
            Map01SaveSystem.BeginGame(ForestSaveSlots.AutoSlot);yield return BackAtBase();
            yield return IntroStartsAtJetty("An autosave from the old build recovers too.");
            yield return new ExitPlayMode();
        }
    }
}
