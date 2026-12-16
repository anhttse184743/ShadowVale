using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ShadowVale.Gameplay.Combat;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
using ShadowVale.AI.Perception;

namespace ShadowVale.Map01.Tests
{
    public sealed class RescueTests:ForestSceneTestBase
    {
        private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        private static readonly FieldInfo Storage=typeof(ForestSaveSlots).GetField("storageRoot",BindingFlags.Static|BindingFlags.NonPublic);
        private static Map01Mission Mission=>Object.FindFirstObjectByType<Map01Mission>();
        private static Map01Rescue Rescue=>Mission.GetComponent<Map01Rescue>();
        private static Map01Quest Quest=>Mission.GetComponent<Map01Quest>();
        private static Map01EnemyController GuardById(string id)=>Mission.Enemies.FirstOrDefault(e=>e.SaveId==id);
        private IEnumerator UnusedOpen()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            yield return new EnterPlayMode();yield return null;yield return null;
            Storage.SetValue(null,Path.GetFullPath("Logs/Rescue/saves/"+Guid.NewGuid().ToString("N")));
            Assert.NotNull(Rescue.Layout);Assert.AreEqual(4,Rescue.Squad.Count);
        }
        private static void PlayerAt(Vector3 position,Quaternion rotation)
        {
            Rescue.MarkIntroSeen();
            var body=Mission.player.GetComponent<CharacterController>();bool enabled=body.enabled;
            body.enabled=false;Mission.player.SetPositionAndRotation(position,rotation);body.enabled=enabled;
            Mission.ModernPlayer.RestoreMotion(true);Mission.Crouched=true;
            Physics.SyncTransforms();
        }
        private static void Behind(Map01EnemyController guard)
        {
            var spot=guard.transform.position-guard.transform.forward*1.25f;
            if(NavMesh.SamplePosition(spot,out var hit,1,NavMesh.AllAreas))spot=hit.position;
            PlayerAt(spot,guard.transform.rotation);Mission.ModernCombat.Equip(WeaponKind.Knife);
        }
        private IEnumerator WaitFree()
        {
            float until=Time.time+18;
            while(Quest.Stage==Map01Quest.RescueStage&&Time.time<until)yield return null;
            Assert.AreEqual(Map01Quest.EscortStage,Quest.Stage,"Untie and stand-up must finish.");
        }
        private IEnumerator ClearAndFree()
        {
            foreach(var enemy in Mission.Enemies)enemy.enabled=false;
            foreach(var guard in Rescue.Squad)guard.GetComponent<Health>().TakeDamage(9999,guard.transform.position,null);
            PlayerAt(Mission.hung.position-Mission.hung.forward*.7f,Mission.hung.rotation);
            Quest.TryRescueHung();yield return WaitFree();
        }
        private static float RouteLength(Vector3[] points)
        {float d=0;for(int i=1;i<points.Length;i++)d+=Vector3.Distance(points[i-1],points[i]);return d;}

        [UnityTest, Timeout(240000)]
        public IEnumerator HungFollowsFootpathFromJettyToShelter()
        {
            Map01OpeningCutscene.CancelPending();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            yield return new EnterPlayMode();
            yield return WaitForMap01Ready();
            yield return ClearAndFree();
            var trail = Rescue.Layout.escortTrail;
            Assert.That(trail.Length, Is.GreaterThan(2));
            PlayerAt(Rescue.RetryPoint, Quaternion.identity);
            var hung = Mission.hung;
            var mud = GameObject.Find("Continuous hills — 220 x 200").GetComponent<MeshRenderer>().sharedMaterial;
            var footpath = mud.GetTexture("_EscortFootpath") as Texture2D;
            Assert.IsNotNull(footpath, "The forest floor should show the same route used by Hùng.");
            float timer = Time.time + RouteLength(trail) / Map01HungVisual.EscortSpeed + 45;
            float widest = 0;
            float lightestTrackSample = 1;
            float lastSample = -1;
            float originalSpeed = Time.timeScale;
            try
            {
                Time.timeScale = 4;
                while (Rescue.CurrentPhase == Map01Rescue.Phase.Escorting && Time.time < timer)
                {
                    foreach (var enemy in Rescue.Pursuers)
                        if (enemy.enabled) enemy.enabled = false;
                    if (Time.time >= lastSample + .3f)
                    {
                        widest = Mathf.Max(widest, FootpathOffset(trail, hung.position));
                        var at = hung.position;
                        float track = footpath.GetPixelBilinear((at.x+110)/220, (at.z+100)/200).r;
                        lightestTrackSample = Mathf.Min(track,lightestTrackSample);
                        lastSample = Time.time;
                    }
                    yield return null;
                }
            }
            finally { Time.timeScale = originalSpeed; }
            Assert.AreEqual(Map01Rescue.Phase.EnteringShelter, Rescue.CurrentPhase, hung.position.ToString("F2"));
            Assert.LessOrEqual(widest, .7f, "Hùng must remain close to the centre of the marked footpath.");
            Assert.GreaterOrEqual(lightestTrackSample, .7f, "Hùng must stay on the visibly compacted mud.");
            Mission.GetComponent<Map01RescueCinematic>().Skip();
            Assert.AreEqual(Map01Rescue.Phase.Delivered, Rescue.CurrentPhase);
            yield return new ExitPlayMode();
        }

        private static float FootpathOffset(Vector3[] trail, Vector3 position)
        {
            position.y = 0;
            float nearest = float.PositiveInfinity;
            for (int i = 1; i < trail.Length; i++)
            {
                Vector3 start = trail[i - 1], end = trail[i];
                start.y = end.y = 0;
                Vector3 segment = end - start;
                if (segment.sqrMagnitude < .0001f) continue;
                float along = Mathf.Clamp01(Vector3.Dot(position - start, segment) / segment.sqrMagnitude);
                nearest = Mathf.Min(nearest, Vector3.Distance(position, start + segment * along));
            }
            return nearest;
        }
        private static Vector3 Along(Vector3[] points,float fraction)
        {
            float d=RouteLength(points)*fraction;
            for(int i=1;i<points.Length;i++){
                float length=Vector3.Distance(points[i-1],points[i]);if(d<=length)return Vector3.Lerp(points[i-1],points[i],d/length);d-=length;
            }return points.Last();
        }
        private static void EscortAt(Vector3 position)
        {
            Mission.hung.GetComponent<NavMeshAgent>().Warp(position);
            PlayerAt(position+Vector3.left*.7f,Quaternion.identity);
            // Look away from the forest banks so the test still exercises the offscreen check.
            var rig=Mission.gameCamera.GetComponent<ShadowVale.Gameplay.Player.ThirdPersonCamera>();
            rig.SetCinematicView(position+Vector3.up*3-Vector3.forward*5,Quaternion.LookRotation(Vector3.forward+Vector3.down*.4f),45,1);
        }
        [UnityTest]public IEnumerator FourGuardsHaveThreeSeparatedConnectedRoutesAndApproaches()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;yield return null;
            Storage.SetValue(null,Path.GetFullPath("Logs/Rescue/saves/"+Guid.NewGuid().ToString("N")));Assert.NotNull(Rescue.Layout);Assert.AreEqual(4,Rescue.Squad.Count);
            Assert.AreEqual(0,Rescue.Squad[0].PatrolPoints.Count);
            for(int i=1;i<4;i++){
                var guard=Rescue.Squad[i];float distance=Vector3.Distance(Rescue.Layout.guardPosts[i].position,Rescue.CaptivePost);
                Assert.That(distance,Is.InRange(18f,30f));Assert.AreEqual(4,guard.PatrolPoints.Count);
                foreach(var p in guard.PatrolPoints)Assert.Greater(Map01Rescue.Path(p,Rescue.CaptivePost).Length,1);
            }
            var approaches=Rescue.Layout.transform.Find("Three approach directions");Assert.AreEqual(3,approaches.childCount);
            foreach(Transform marker in approaches)Assert.Greater(Map01Rescue.Path(Mission.player.position,marker.position).Length,1);
            Assert.GreaterOrEqual(Rescue.Layout.pursuitSites.Length,8);
            yield return new ExitPlayMode();
        }
        [UnityTest]public IEnumerator FootstepsAndStonesInvestigateWithoutExecutingHung()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;yield return null;
            Storage.SetValue(null,Path.GetFullPath("Logs/Rescue/saves/"+Guid.NewGuid().ToString("N")));Assert.NotNull(Rescue.Layout);Assert.AreEqual(4,Rescue.Squad.Count);var guard=Rescue.Squad[1];var overseer=Rescue.Squad[0];
            Assert.IsTrue(guard.Hear(guard.transform.position+Vector3.left*3,9,NoiseKind.Footstep));
            Assert.IsFalse(guard.Alerted,"A footstep has a short reaction; rocks remain immediate.");Assert.IsTrue(overseer.Hear(overseer.transform.position+Vector3.left*9,14,NoiseKind.Stone));
            Assert.AreEqual(Map01Rescue.Phase.Captive,Rescue.CurrentPhase);
            yield return WaitGameSeconds(1.15f);Assert.IsTrue(guard.Alerted);yield return WaitGameSeconds(.85f);
            Assert.LessOrEqual(Vector3.Distance(overseer.transform.position,Rescue.Layout.guardPosts[0].position),6.5f);
            Assert.IsFalse(Rescue.Failed);yield return new ExitPlayMode();
        }
        [UnityTest]public IEnumerator RealGunshotCommitsExecutionBeforeLethalHitscanAndRetryRestoresItems()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;yield return null;
            Storage.SetValue(null,Path.GetFullPath("Logs/Rescue/saves/"+Guid.NewGuid().ToString("N")));Assert.NotNull(Rescue.Layout);Assert.AreEqual(4,Rescue.Squad.Count);var overseer=Rescue.Squad[0];var inventory=Mission.GetComponent<Map01Inventory>();
            // The commander's briefing first: it is also the moment a failed rescue starts over from.
            yield return TakeRescueOrder(Mission);
            int stones=inventory.Count("stone");Behind(overseer);Mission.ModernCombat.Equip(WeaponKind.Rifle);
            inventory.Spend("stone",2);
            typeof(PlayerCombat).GetMethod("Attack",Private).Invoke(Mission.ModernCombat,null);
            Assert.AreEqual(Map01Rescue.Phase.Alarm,Rescue.CurrentPhase,"Shot event must precede hitscan.");
            overseer.GetComponent<Health>().TakeDamage(9999,overseer.transform.position,Mission.player.gameObject);
            Assert.IsTrue(overseer.Alive,"The alarm's execution cannot be cancelled by the same shot.");
            Assert.IsFalse(Mission.GetComponent<Map01SaveSystem>().SaveSlot(1,out _,true));
            yield return WaitGameSeconds(15f);Assert.IsTrue(Rescue.Failed);
            Rescue.Retry();yield return WaitGameSeconds(.8f);
            Assert.AreEqual(Map01Quest.RescueStage,Quest.Stage);Assert.IsFalse(Rescue.Failed);Assert.AreEqual(4,Rescue.Remaining);
            Assert.IsTrue(Quest.RescueOrderAccepted,"The retry starts after the briefing, not before it.");
            Assert.AreEqual(stones,Mission.GetComponent<Map01Inventory>().Count("stone"));
            Assert.IsFalse(Rescue.Squad[0].GetComponent<Health>().CinematicInvulnerable);
            yield return new ExitPlayMode();
        }
        [UnityTest]public IEnumerator ConfirmedSightExecutesButPartialSuspicionDoesNot()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;yield return null;
            Storage.SetValue(null,Path.GetFullPath("Logs/Rescue/saves/"+Guid.NewGuid().ToString("N")));Assert.NotNull(Rescue.Layout);Assert.AreEqual(4,Rescue.Squad.Count);var guard=Rescue.Squad[2];
            foreach(var g in Mission.Enemies)g.enabled=g==guard;
            // Before the commander's briefing the jetty is not Nam's job: a sighting there costs Hùng nothing.
            Rescue.ReportDetection(new Map01Detection(guard,Map01DetectionCause.Sight,Mission.player.position));
            Assert.AreEqual(Map01Rescue.Phase.Captive,Rescue.CurrentPhase);Assert.IsFalse(Rescue.Failed);
            yield return TakeRescueOrder(Mission);
            PlayerAt(guard.transform.position+guard.transform.forward*5,Quaternion.LookRotation(-guard.transform.forward));
            var until=Time.time+20;while(!Rescue.Failed&&Time.time<until)yield return null;
            Assert.IsTrue(Rescue.Failed);StringAssert.Contains("phát hiện",Rescue.FailureReason);
            yield return new ExitPlayMode();
        }
        [UnityTest]public IEnumerator KnifeUsesPreDamageValidationAndPausesOtherGuardsThenRestoresInput()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;yield return null;
            Storage.SetValue(null,Path.GetFullPath("Logs/Rescue/saves/"+Guid.NewGuid().ToString("N")));Assert.NotNull(Rescue.Layout);Assert.AreEqual(4,Rescue.Squad.Count);var guard=Rescue.Squad[0];
            PlayerAt(guard.transform.position+guard.transform.forward*1.1f,guard.transform.rotation);Mission.ModernCombat.Equip(WeaponKind.Knife);
            Assert.IsFalse(guard.CanSilentTakedown());
            Behind(guard);Assert.IsTrue(guard.CanSilentTakedown());
            var others=Rescue.Squad.Skip(1).Select(g=>g.transform.position).ToArray();
            int rounds=Mission.ModernCombat.RoundsInMagazine;
            typeof(PlayerCombat).GetMethod("Attack",Private).Invoke(Mission.ModernCombat,null);
            Assert.IsFalse(guard.Alive);Assert.IsTrue(guard.TakenDownSilently);Assert.IsTrue(Mission.Cinematic);
            Assert.IsFalse(guard.TrySilentTakedown());Assert.IsFalse(Mission.GetComponent<Map01SaveSystem>().SaveSlot(1,out _,true));
            yield return WaitGameSeconds(2);
            for(int i=0;i<3;i++)Assert.Less(Vector3.Distance(others[i],Rescue.Squad[i+1].transform.position),.03f);
            yield return WaitGameSeconds(3);
            Assert.IsFalse(Mission.Cinematic);Assert.IsTrue(Mission.ModernPlayer.enabled);Assert.IsTrue(Mission.ModernCombat.enabled);
            Assert.AreEqual(rounds,Mission.ModernCombat.RoundsInMagazine);Assert.IsFalse(Rescue.OverseerAlive);
            Rescue.Squad[1].Hear(Mission.player.position,100,NoiseKind.Gunshot);
            Rescue.ReportDetection(new Map01Detection(Rescue.Squad[1],Map01DetectionCause.Sight,Mission.player.position));
            Assert.IsFalse(Rescue.Failed);Assert.AreEqual(Map01Rescue.Phase.Captive,Rescue.CurrentPhase);
            yield return new ExitPlayMode();
        }
        [UnityTest]public IEnumerator FreeRequiresFourKillsButNoHealingItemAndWaitsForStandingUp()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;yield return null;
            Storage.SetValue(null,Path.GetFullPath("Logs/Rescue/saves/"+Guid.NewGuid().ToString("N")));Assert.NotNull(Rescue.Layout);Assert.AreEqual(4,Rescue.Squad.Count);var inventory=Mission.GetComponent<Map01Inventory>();
            inventory.Spend("herb",inventory.Count("herb"));inventory.Spend("medkit_small",inventory.Count("medkit_small"));
            PlayerAt(Mission.hung.position,Mission.hung.rotation);Quest.TryRescueHung();Assert.AreEqual(Map01Rescue.Phase.Captive,Rescue.CurrentPhase);
            foreach(var guard in Mission.Enemies)guard.enabled=false;
            foreach(var guard in Rescue.Squad)guard.GetComponent<Health>().TakeDamage(9999,guard.transform.position,null);
            Quest.TryRescueHung();Assert.AreEqual(Map01Quest.RescueStage,Quest.Stage);Assert.AreEqual(Map01Rescue.Phase.Untying,Rescue.CurrentPhase);
            yield return WaitGameSeconds(2);Assert.AreEqual(Map01Quest.RescueStage,Quest.Stage);
            yield return WaitFree();Assert.AreEqual(Map01Rescue.Phase.Escorting,Rescue.CurrentPhase);
            var visual=Mission.hung.GetComponentInChildren<Map01HungVisual>();Assert.IsFalse(visual.RopeVisible);Assert.IsFalse(visual.IsRising);
            Assert.Greater(visual.actor.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position.y-Mission.hung.position.y,.3f);
            Assert.Greater(visual.actor.GetBoneTransform(HumanBodyBones.RightLowerLeg).position.y-Mission.hung.position.y,.3f);
            Assert.AreEqual(0,inventory.Count("herb"));yield return new ExitPlayMode();
        }
        [UnityTest]public IEnumerator ThreeWavesSpawnOnlyOnceOffscreenAndReloadKeepsDefeatedEnemies()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;yield return null;
            Storage.SetValue(null,Path.GetFullPath("Logs/Rescue/saves/"+Guid.NewGuid().ToString("N")));Assert.NotNull(Rescue.Layout);Assert.AreEqual(4,Rescue.Squad.Count);yield return ClearAndFree();
            var path=Map01Rescue.Path(Rescue.CaptivePost,Rescue.Layout.shelterDoor.position);
            foreach(float fraction in new[]{.23f,.5f,.76f}){
                EscortAt(Along(path,fraction));yield return WaitGameSeconds(.8f);
                foreach(var guard in Rescue.Pursuers)guard.enabled=false;
            }
            Assert.AreEqual(7,Rescue.WaveMask);Assert.AreEqual(6,Rescue.Pursuers.Count);
            var dead=Rescue.Pursuers[0];dead.GetComponent<Health>().TakeDamage(9999,dead.transform.position,Mission.player.gameObject);string id=dead.SaveId;
            Rescue.HitHung(25);float hp=Rescue.HungHealth;
            Assert.IsTrue(Mission.GetComponent<Map01SaveSystem>().SaveSlot(2,out var error,true),error);
            Map01SaveSystem.BeginGame(2);yield return WaitGameSeconds(.8f);
            Assert.AreEqual(6,Rescue.Pursuers.Count);Assert.AreEqual(7,Rescue.WaveMask);Assert.AreEqual(hp,Rescue.HungHealth);
            Assert.IsFalse(GuardById(id).Alive);
            EscortAt(Along(path,.85f));yield return WaitGameSeconds(.8f);Assert.AreEqual(6,Rescue.Pursuers.Count);
            yield return new ExitPlayMode();
        }
        [UnityTest]public IEnumerator NamAloneAtDoorStartsShelterAndSkipRewardsExactlyOnce()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;yield return null;
            Storage.SetValue(null,Path.GetFullPath("Logs/Rescue/saves/"+Guid.NewGuid().ToString("N")));Assert.NotNull(Rescue.Layout);Assert.AreEqual(4,Rescue.Squad.Count);yield return ClearAndFree();
            var layout=Rescue.Layout;
            PlayerAt(Rescue.RetryPoint,Quaternion.identity);yield return WaitGameSeconds(.6f);Assert.IsFalse(Rescue.SafeReached);
            PlayerAt(layout.shelterDoor.position,Quaternion.identity);yield return WaitGameSeconds(.6f);Assert.IsTrue(Rescue.SafeReached);
            var cinematic=Mission.GetComponent<Map01RescueCinematic>();Assert.IsTrue(cinematic.IsPlaying);
            int before=Mission.GetComponent<Map01Inventory>().Count("supplies");
            cinematic.Skip();Assert.AreEqual(Map01Quest.BriefingStage,Quest.Stage);Assert.IsTrue(Rescue.RewardDelivered);
            Assert.AreEqual(before,Mission.GetComponent<Map01Inventory>().Count("supplies"),"The retired river-delivery item is not a rescue reward.");Assert.IsFalse(Rescue.CompleteDelivery());
            Assert.Less(Vector3.Distance(Mission.player.position,layout.reportPoint.position),.15f);
            Assert.IsTrue(Mission.ModernPlayer.enabled);Assert.IsTrue(Mission.ModernCombat.enabled);
            yield return new ExitPlayMode();
        }
        [UnityTest]public IEnumerator HungKeepsWalkingHomeAndCallsForCoverWhenPursuersArrive()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;yield return null;
            Storage.SetValue(null,Path.GetFullPath("Logs/Rescue/saves/"+Guid.NewGuid().ToString("N")));yield return ClearAndFree();
            Mission.GetComponent<DialogueVoice>()?.Stop();
            var path=Map01Rescue.Path(Rescue.CaptivePost,Rescue.Layout.shelterDoor.position);
            EscortAt(Along(path,.23f));yield return WaitGameSeconds(.8f);
            foreach(var enemy in Rescue.Pursuers){enemy.enabled=false;var navigation=enemy.GetComponent<NavMeshAgent>();if(navigation.isOnNavMesh)navigation.isStopped=true;}
            Assert.AreEqual(1,Rescue.WaveMask);Assert.AreEqual(1,Rescue.HelpWaveMask,"A new wave makes Hùng ask Nam for cover.");
            Assert.AreEqual("m1_story_15",Mission.GetComponent<DialogueVoice>().CurrentId,"Use Hùng's existing approved voice.");
            var agent=Mission.hung.GetComponent<NavMeshAgent>();float remaining=Rescue.RemainingHomeDistance();
            PlayerAt(Rescue.RetryPoint,Quaternion.identity);
            yield return WaitGameSeconds(2f);
            Assert.IsFalse(agent.isStopped,"Calling for cover must not stop the wounded walk.");
            Assert.Less(Rescue.RemainingHomeDistance(),remaining-1f,"Hùng keeps moving forward while Nam covers him.");
            Assert.AreEqual(1,Rescue.HelpWaveMask,"Do not repeatedly call for the same wave.");
            for(int frame=0;frame<3;frame++){CaptureHomeboundWalk(frame);yield return WaitGameSeconds(.25f);}
            var snapshot=Rescue.Capture();Assert.AreEqual(1,snapshot.helpWaveMask);
            Rescue.Restore(snapshot,Array.Empty<Map01EnemyController.Snapshot>());Assert.AreEqual(1,Rescue.HelpWaveMask,"Loading must not replay an acknowledged call.");
            yield return new ExitPlayMode();
        }
        private static void CaptureHomeboundWalk(int frame)
        {
            Directory.CreateDirectory("Logs/Rescue/homebound");
            var camera=Mission.gameCamera;var position=camera.transform.position;var rotation=camera.transform.rotation;float fov=camera.fieldOfView;
            var previous=camera.targetTexture;var active=RenderTexture.active;var target=RenderTexture.GetTemporary(1920,1080,24);
            var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            try{
                var focus=Mission.hung.position+Vector3.up*.85f;
                camera.transform.SetPositionAndRotation(focus+Mission.hung.forward*3.5f+Mission.hung.right*1.8f+Vector3.up*.6f,
                    Quaternion.LookRotation(-Mission.hung.forward*3.5f-Mission.hung.right*1.8f-Vector3.up*.6f));
                camera.fieldOfView=48;camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();
                File.WriteAllBytes($"Logs/Rescue/homebound/hung-walking-{frame}.png",image.EncodeToPNG());
            }finally{camera.targetTexture=previous;RenderTexture.active=active;camera.transform.SetPositionAndRotation(position,rotation);camera.fieldOfView=fov;RenderTexture.ReleaseTemporary(target);Object.Destroy(image);}
        }
        // Do not capture an iterator local across the EnterPlayMode domain reload.
        private static ForestPoint EscortPile(string id) =>
            Mission.GetComponent<Map01RescueStones>().Pickups.Single(p => p.id == id);

        [UnityTest,Timeout(240000)] public IEnumerator PlayerDeathRestoresEscortBagAndReopensTheCheckpointPile()
        {
            Map01OpeningCutscene.CancelPending();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
            yield return new EnterPlayMode();yield return null;yield return null;
            Storage.SetValue(null,Path.GetFullPath("Logs/Rescue/saves/"+Guid.NewGuid().ToString("N")));
            yield return ClearAndFree();
            var bag = Mission.GetComponent<Map01Inventory>();
            var pile = Mission.GetComponent<Map01RescueStones>().Pickups.First(p => !p.used);
            string id = pile.id;
            int stones = bag.Stones, amount = pile.items[0].count;
            Mission.GetComponent<Map01PlayerInteraction>().Interact(pile);
            Assert.IsTrue(pile.used);
            bag.Spend("stone",1);
            Mission.ModernHealth.CinematicInvulnerable=false;
            Mission.ModernHealth.TakeDamage(100000,Mission.player.position,null);
            for (int i=0;i<5;i++) yield return null;
            Assert.LessOrEqual(Mission.PlayerHealth,0);
            Rescue.Retry();yield return WaitGameSeconds(.9f);
            Assert.AreEqual(Map01Quest.EscortStage,Quest.Stage);
            Assert.AreEqual(Map01Rescue.Phase.Escorting,Rescue.CurrentPhase);
            Assert.Greater(Mission.PlayerHealth,0);
            var restored=EscortPile(id);
            Assert.IsFalse(restored.used);
            Assert.AreEqual(stones,Mission.GetComponent<Map01Inventory>().Stones);
            Assert.AreEqual(amount,restored.items[0].count);
            Mission.GetComponent<Map01PlayerInteraction>().Interact(restored);
            Assert.IsTrue(restored.used);
            Assert.AreEqual(stones+amount,Mission.GetComponent<Map01Inventory>().Stones);
            yield return new ExitPlayMode();
        }

        [UnityTest]public IEnumerator EscortFailureRetriesFromFreedHungWithOriginalInventory()
        {
            Map01OpeningCutscene.CancelPending();EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;yield return null;
            Storage.SetValue(null,Path.GetFullPath("Logs/Rescue/saves/"+Guid.NewGuid().ToString("N")));Assert.NotNull(Rescue.Layout);Assert.AreEqual(4,Rescue.Squad.Count);yield return ClearAndFree();int stones=Mission.GetComponent<Map01Inventory>().Count("stone");
            Mission.GetComponent<Map01Inventory>().Spend("stone",2);Rescue.HitHung(9999);Assert.IsTrue(Rescue.Failed);
            Rescue.Retry();yield return WaitGameSeconds(.8f);
            Assert.AreEqual(Map01Quest.EscortStage,Quest.Stage);Assert.AreEqual(Map01Rescue.Phase.Escorting,Rescue.CurrentPhase);
            Assert.IsFalse(Rescue.Failed);Assert.AreEqual(stones,Mission.GetComponent<Map01Inventory>().Count("stone"));Assert.AreEqual(0,Rescue.WaveMask);
            Assert.AreEqual(0,Rescue.Remaining);yield return new ExitPlayMode();
        }
        [TearDown]public void ResetStorage()=>Storage.SetValue(null,null);
    }
}
