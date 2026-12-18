using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using ShadowVale.Gameplay.Combat;
using ShadowVale.Gameplay.Player;
using ShadowVale.Gameplay.Skills;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace ShadowVale.Map01.Tests {
public sealed class Map02ArrivalTests:ForestSceneTestBase {
[UnityTest,Timeout(300000)]public IEnumerator FullNaturalDepartureKeepsBoatVisibleAfterSceneLoad() {
EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;
yield return RecordFullTransfer(false);
yield return new ExitPlayMode();
}
[UnityTest,Timeout(300000)]public IEnumerator FullGameViewDepartureKeepsBoatVisibleAfterSceneLoad() {
EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;
SetPreviewResolution(1920,1080);yield return RecordFullTransfer(true);yield return new ExitPlayMode();
}
static IEnumerator RecordFullTransfer(bool gameViewOnly) {
string folder=gameViewOnly?"Logs/GameViewTransfer":"Logs/FullTransfer";
Directory.CreateDirectory(folder+"/frames");
string storage=Path.GetFullPath("Logs/FullTransfer/saves/"+System.Guid.NewGuid().ToString("N"));Directory.CreateDirectory(storage);
typeof(ForestSaveSlots).GetField("storageRoot",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,storage);
var mission=Object.FindFirstObjectByType<Map01Mission>();
var quest=mission.GetComponent<Map01Quest>();
if(gameViewOnly) {
// Exercise the actual commander-death -> radio -> extraction handoff too.
quest.RestoreStoryStage(Map01Quest.BossStage,new Map01Story.Snapshot{supplies=true,suppliesDelivered=true,radioDisabled=true,commanderAreaReached=true,commanderConfirmed=true,commanderReported=true});
foreach(var enemy in mission.Enemies)if(!enemy.IsBoss)enemy.GetComponent<Health>().TakeDamage(99999,enemy.transform.position,null);
var boss=mission.Enemies.Single(e=>e.IsBoss);boss.GetComponent<Health>().TakeDamage(99999,boss.transform.position,null);
float radioDeadline=Time.realtimeSinceStartup+75;
while((quest.Stage!=Map01Quest.ReportBossStage||mission.Cinematic)&&Time.realtimeSinceStartup<radioDeadline)yield return null;
Assert.AreEqual(Map01Quest.ReportBossStage,quest.Stage);
Assert.IsTrue(mission.GetComponent<Map01Story>().TryInteract());yield return WaitGameSeconds(1.1f);mission.GetComponent<Map01StoryDialogue>().Close(true);yield return null;
Assert.AreEqual(Map01Quest.ExtractionStage,quest.Stage);Assert.IsFalse(mission.Cinematic);
}else quest.RestoreStage(Map01Quest.ExtractionStage);
var extraction=mission.GetComponentInChildren<Map01Extraction>();extraction.autoContinueToMap2=true;
yield return WaitGameSeconds(.3f);Assert.IsTrue(extraction.Prepared);
foreach(var enemy in mission.Enemies)enemy.GetComponent<Health>().TakeDamage(99999,enemy.transform.position,null);
// Keep both rifles so the spare appears before the equipped gun in the item totals.
var bag=mission.GetComponent<Map01Inventory>();
bag.Add(Map01M16.Id,1);
string primary=gameViewOnly?Map01M16.Id:"rifle_standard";
Assert.IsTrue(bag.EquipItem(primary));
mission.Skills.Restore(new SkillProgress{shooting=137,stealth=83,engineering=52});
var run=mission.player.GetComponent<SkillCampaignPersistence>().RunId;
Assert.IsNotEmpty(run);
mission.ModernHealth.RestoreHealth(72);mission.ModernCombat.RestoreMagazine(17);
var cc=mission.player.GetComponent<CharacterController>();cc.enabled=false;mission.player.position=extraction.approach;cc.enabled=true;
var camera=mission.gameCamera;var hull=extraction.BoatRoot.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Moored wooden sampan");
var pump=camera.gameObject.AddComponent<ExtractionCapturePump>();
// Simulate stale renderer registrations being invalidated by Map 1 unload.
// Destination renderers must be created after this cleanup, not just before it.
if(gameViewOnly)SceneManager.sceneUnloaded+=InvalidateSourceBoatRendering;
// Per-frame PNG recording is opt-in: synchronous disk I/O must not determine gameplay regression timing.
bool recordFrames=UnityEditor.SessionState.GetBool("ShadowVale.Map02.RecordTransferFrames",false);
var entries=new System.Collections.Generic.List<string>();int frame=0;float next=0,start=Time.realtimeSinceStartup,deadline=start+180;
bool complete=false,checkedArrivalDrivers=false;Map02Arrival arrival=null;
LogAssert.Expect(LogType.Log,"Map 2 arrival complete. Party on dry bank; inventory, health and magazine retained.");
while(Time.realtimeSinceStartup<deadline) {
arrival=Object.FindFirstObjectByType<Map02Arrival>();
if(arrival!=null&&arrival.CurrentPhase==Map02Arrival.Phase.Gameplay)break;
if(extraction!=null&&extraction.HasDeparted&&!complete){complete=true;Assert.AreEqual(Map01Quest.CompleteStage,mission.GetComponent<Map01Quest>().Stage);Assert.NotNull(ForestSaveSlots.Read(ForestSaveSlots.AutoSlot));}
if(arrival!=null&&arrival.CurrentPhase!=Map02Arrival.Phase.Loading) {
if(!checkedArrivalDrivers){AssertMap1WeaponDriversStopped(arrival);checkedArrivalDrivers=true;}
hull=arrival.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name=="Moored wooden sampan");
Assert.IsTrue(hull.gameObject.activeInHierarchy&&hull.enabled&&!hull.forceRenderingOff,"Hull must survive scene unload cleanup.");
Assert.IsTrue(hull.HasPropertyBlock(),"Moving boat must use its own draw properties after transfer.");
Assert.Less(hull.GetComponent<MeshFilter>().sharedMesh.bounds.center.magnitude,.001f);
Assert.Less(Vector3.Distance(hull.transform.position,arrival.transform.position),.5f,"Hull pivot must travel with its actual geometry.");
}
if(recordFrames&&Time.realtimeSinceStartup>=next) {
next=Time.realtimeSinceStartup+.5f;bool rendered=false;System.Exception failure=null;
string phase=arrival==null?extraction.CurrentPhase.ToString():"Map2-"+arrival.CurrentPhase;
float elapsed=Time.realtimeSinceStartup-start;int number=frame++;
pump.draw=()=>{try{if(gameViewOnly)ScreenCapture.CaptureScreenshot(folder+"/frames/"+number.ToString("D4")+".png");else Capture(camera,folder+"/frames/"+number.ToString("D4")+".png");entries.Add(number+","+elapsed+","+phase+","+hull.enabled+","+hull.forceRenderingOff+","+hull.bounds.center+","+hull.transform.position+","+hull.GetComponent<MeshFilter>().sharedMesh.name);}catch(System.Exception e){failure=e;}rendered=true;};
yield return new WaitUntil(()=>rendered||Time.realtimeSinceStartup>=deadline);if(failure!=null)throw failure;
}else yield return null;
}
if(recordFrames)File.WriteAllLines(folder+"/frames.csv",entries);
SceneManager.sceneUnloaded-=InvalidateSourceBoatRendering;
Assert.IsTrue(complete,"The full departure must finish without skipping.");Assert.IsTrue(checkedArrivalDrivers);Assert.NotNull(arrival);Assert.AreEqual(Map02Arrival.Phase.Gameplay,arrival.CurrentPhase);
AssertDryPartySpawn(arrival);VerifyGameplayRifle(arrival.Passengers[0]);Assert.AreEqual(72,arrival.Passengers[0].GetComponent<Health>().Current);Assert.AreEqual(17,arrival.Passengers[0].GetComponent<PlayerCombat>().RoundsInMagazine);
var session=Object.FindFirstObjectByType<Map02Mission>();
float bindDeadline=Time.realtimeSinceStartup+10;
while(session!=null&&!session.Ready&&Time.realtimeSinceStartup<bindDeadline)yield return null;
Assert.NotNull(session);Assert.IsTrue(session.Ready);Assert.Greater(session.AvailableObjectiveCount,0);Assert.IsTrue(session.HasCheckpoint);
// The village's own Nam takes over from the boat's and is handed what he carried (26/11/2026).
Assert.IsTrue(session.PlaysVillageNam);Assert.AreNotSame(arrival.Passengers[0],session.Player);Assert.IsFalse(arrival.Passengers[0].gameObject.activeInHierarchy);
Assert.AreEqual(72,session.Player.GetComponent<Health>().Current);Assert.AreEqual(17,session.Player.GetComponent<PlayerCombat>().RoundsInMagazine);
Assert.AreEqual(primary,session.Bag.SlotItem(Map01Inventory.Slot.Primary));
var rifle=session.Player.GetComponent<PlayerCombat>().WeaponFor(WeaponKind.Rifle);
Assert.AreEqual(primary,rifle.GetComponent<Map01RifleVisual>().ItemId);
Assert.AreEqual(session.Bag.PrimaryAmmo,session.RifleAmmo);
Assert.AreEqual(run,session.Player.GetComponent<SkillCampaignPersistence>().RunId);
var xp=session.Skills.Capture();
Assert.AreEqual(137,xp.shooting);
Assert.AreEqual(83,xp.stealth);
Assert.AreEqual(52,xp.engineering);
AssertCarriedAnimationDriversReady(arrival);
if(gameViewOnly){ScreenCapture.CaptureScreenshot(folder+"/gameplay.png");yield return WaitGameSeconds(.3f);}else Capture(camera,folder+"/gameplay.png");
}
static void InvalidateSourceBoatRendering(Scene scene) {
if(scene.name!="Map 1")return;
var arrival=Object.FindFirstObjectByType<Map02Arrival>();if(arrival==null)return;
foreach(var mesh in arrival.GetComponentsInChildren<MeshFilter>(true))
if(mesh.name.StartsWith("Map 1 source "))mesh.gameObject.SetActive(false);
foreach(var renderer in arrival.GetComponentsInChildren<MeshRenderer>(true))
if(renderer.name=="Moored wooden sampan"||renderer.name=="Boat bench"||renderer.name.StartsWith("Oar ")) {
renderer.enabled=false;renderer.forceRenderingOff=true;renderer.gameObject.SetActive(false);
}
}
static void AssertMap1WeaponDriversStopped(Map02Arrival arrival) {
var carried=arrival.Passengers[0];
var mosin=carried.GetComponent<Map01Mosin>();var pistol=carried.GetComponent<Map01Pistol>();
Assert.NotNull(mosin);Assert.NotNull(pistol);
Assert.IsFalse(mosin.enabled,"Mosin cannot keep querying the unloaded Map 1 mission.");
Assert.IsFalse(pistol.enabled,"Map 1 pistol pose must release the arrival cinematic.");
Assert.IsFalse(mosin.Scoped);Assert.IsTrue(carried.GetComponent<PlayerCombat>().GunPresentationReady);
}
static void AssertCarriedAnimationDriversReady(Map02Arrival arrival) {
var mission=Object.FindFirstObjectByType<Map02Mission>();
Assert.IsTrue(mission?.Ready==true);
// The Nam who plays Map 2: the village's own once he has taken over from the boat's, else the carried one.
var carried=mission.PlaysVillageNam?mission.Player:arrival.Passengers[0];
foreach(var driver in new MonoBehaviour[]{carried.GetComponent<Map01Pistol>(),carried.GetComponent<Map01Mosin>(),carried.GetComponent<Map01NamActions>(),carried.GetComponent<NamProneMotion>()}) {
Assert.NotNull(driver);Assert.IsTrue(driver.enabled,driver.GetType().Name);
var session=(CharacterHudSession)driver.GetType().GetField("mission",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(driver);
Assert.AreSame(mission,session.MapTwo,driver.GetType().Name+" must use the receiving mission on the carried actor.");
}
}
[TearDown]public void ClearTransferFaultInjection()=>SceneManager.sceneUnloaded-=InvalidateSourceBoatRendering;
[UnityTest]public IEnumerator CompletedCheckpointTransfersVisibleBoatAndKeepsRowersHandsFree() {
EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;
var mission=Object.FindFirstObjectByType<Map01Mission>();
string storage=Path.GetFullPath("Logs/Map02/saves/"+System.Guid.NewGuid().ToString("N"));Directory.CreateDirectory(storage);
typeof(ForestSaveSlots).GetField("storageRoot",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,storage);
// A completed checkpoint has not played StartDeparture: Prepare creates the
// seated guards with rifles. Arrival must establish its own prop state.
mission.GetComponent<Map01Quest>().RestoreStage(Map01Quest.CompleteStage);
var extraction=Map01Extraction.Get(mission);extraction.autoContinueToMap2=false;
typeof(Map01Extraction).GetMethod("Prepare",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(extraction,null);
var originalHull=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(r=>r.name=="Moored wooden sampan");
originalHull.enabled=false;originalHull.forceRenderingOff=true;originalHull.gameObject.SetActive(false);
extraction.ContinueToMap2();
float deadline=Time.realtimeSinceStartup+90;
while(SceneManager.GetActiveScene().name!="Map 2"&&Time.realtimeSinceStartup<deadline)yield return null;
var arrival=Object.FindFirstObjectByType<Map02Arrival>();Assert.NotNull(arrival);
while(arrival.CurrentPhase==Map02Arrival.Phase.Loading&&Time.realtimeSinceStartup<deadline)yield return null;
Assert.AreEqual(Map02Arrival.Phase.Approaching,arrival.CurrentPhase);
AssertMap1WeaponDriversStopped(arrival);
yield return WaitGameSeconds(.3f);
Directory.CreateDirectory("Logs/Map02/Checkpoint");Capture(Camera.main,"Logs/Map02/Checkpoint/approach.png");
var hull=arrival.GetComponentsInChildren<MeshFilter>(true).Single(m=>m.name=="Moored wooden sampan");
var renderer=hull.GetComponent<MeshRenderer>();
Assert.IsTrue(renderer.enabled&&renderer.gameObject.activeInHierarchy&&!renderer.forceRenderingOff);
Assert.IsFalse(renderer.isPartOfStaticBatch);Assert.AreNotSame(originalHull,renderer);
Assert.IsFalse(originalHull.enabled,"Do not draw duplicate source geometry.");
Assert.AreEqual(3,arrival.GetComponentsInChildren<MeshRenderer>().Count(r=>r.name=="Boat bench"&&r.enabled));
Assert.Less(Vector3.Distance(renderer.bounds.center,arrival.transform.position),1,"The visible hull must move with its passengers.");
Assert.IsFalse(arrival.Passengers[2].GetComponentsInChildren<Weapon>(true).Any(w=>w.IsGun&&w.gameObject.activeInHierarchy),"Hung supports his injured arm, even after loading a completed checkpoint.");
LogAssert.Expect(LogType.Log,"Map 2 arrival complete. Party on dry bank; inventory, health and magazine retained.");arrival.Skip();
yield return WaitGameSeconds(.2f);yield return AssertDryPartyAfterLateUpdate(arrival);
// The bank briefing now starts automatically on this checkpoint path too. Its pose deliberately stows the rifle;
// check its grounded actors above, then verify the gameplay grip after it hands control back, as in the skip test.
var chapter=Object.FindFirstObjectByType<Map02Mission>()?.Chapter;
if(chapter?.CurrentScene?.id=="D1_01"){
typeof(Map02ChapterDirector).GetMethod("EndScene",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(chapter,null);
Assert.IsFalse(chapter.State.Done("D1_01"),"The bank briefing must not complete contact with Lực.");yield return WaitGameSeconds(.2f);}
VerifyGameplayRifle(Object.FindFirstObjectByType<Map02Mission>()?.Player??arrival.Passengers[0]);   // the village's Nam once he has taken over
Capture(Camera.main,"Logs/Map02/Checkpoint/gameplay.png");yield return new ExitPlayMode();
}
[Test]public void StairContactsGatherBothFeetAndKeepSupportPlanted() {
for(int side=0;side<2;side++) {
Assert.Less(Vector2.Distance(Map02Arrival.StairContact(0,side),new Vector2(0,-.15f)),.001f);
Assert.Less(Vector2.Distance(Map02Arrival.StairContact(1,side),new Vector2(-2.35f,1.01f)),.001f);
}
for(int step=0;step<8;step++) {
int support=1-step%2;
Assert.Less(Vector2.Distance(Map02Arrival.StairContact((step+.1f)/8,support),Map02Arrival.StairContact((step+.9f)/8,support)),.001f);
}
foreach(var who in new[]{"Nam","Hung"})foreach(var take in new[]{"Arrival_Row_Loop","Arrival_Travel","Boat_Stand","Boat_Turn","Oar_Stow","Standing_Guard"}) {
var clip=Resources.Load<AnimationClip>("Cutscenes/Map02/"+who+"_"+take);Assert.NotNull(clip);Assert.IsTrue(clip.humanMotion);Assert.AreEqual(30,clip.frameRate);
}
}
[Test] public void ShoreAndStairClipsContainLegMovement() {
foreach(var who in new[]{"Nam","Hung"})foreach(var suffix in new[]{"Walk_Ashore","Jetty_StepUp"}) {
var clip=Resources.Load<AnimationClip>("Cutscenes/Map02/"+who+"_"+suffix);Assert.NotNull(clip);
var bindings=UnityEditor.AnimationUtility.GetCurveBindings(clip);
var legs=bindings.Where(b=>b.propertyName.Contains("Leg Front-Back"));
Assert.IsTrue(legs.Any(b=>{var keys=UnityEditor.AnimationUtility.GetEditorCurve(clip,b).keys;return keys.Max(k=>k.value)-keys.Min(k=>k.value)>.1f;}),who+" "+suffix+" must move the legs, not repeat a frozen retarget pose.");
if(suffix=="Walk_Ashore")Assert.IsTrue(clip.isLooping);
}
}
[UnityTest,Timeout(300000)] public IEnumerator NaturalArrivalPreservesPartyAndEquipment() {
EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;
Directory.CreateDirectory("Logs/Map02/frames");
// Reproduce the normal editor setting; arrival itself must guard shader compilation.
UnityEditor.EditorSettings.asyncShaderCompilation=true;UnityEditor.ShaderUtil.allowAsyncCompilation=true;
string storage=Path.GetFullPath("Logs/Map02/saves/"+System.Guid.NewGuid().ToString("N"));Directory.CreateDirectory(storage);
typeof(ForestSaveSlots).GetField("storageRoot",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,storage);
var mission=Object.FindFirstObjectByType<Map01Mission>();
mission.GetComponent<Map01Quest>().RestoreStage(Map01Quest.ExtractionStage);
var extraction=mission.GetComponentInChildren<Map01Extraction>();extraction.autoContinueToMap2=false;
foreach(var enemy in mission.Enemies)enemy.GetComponent<Health>().TakeDamage(99999,enemy.transform.position,null);
var originalPlayer=mission.player;var originalHung=mission.hung;
var cc=mission.player.GetComponent<CharacterController>();cc.enabled=false;mission.player.position=extraction.approach;cc.enabled=true;
yield return WaitGameSeconds(.3f);extraction.Skip();
mission.GetComponent<Map01Inventory>().Add("ammo_rifle",123);
mission.GetComponent<Map01Inventory>().Add("cloth",4);
mission.ModernCombat.RestoreMagazine(17);mission.ModernHealth.RestoreHealth(72);
int ammo=mission.ModernCombat.RoundsInMagazine;float hp=mission.ModernHealth.Current;
int reserve=mission.GetComponent<Map01Inventory>().Count("ammo_rifle");
extraction.autoContinueToMap2=true;
yield return WaitGameSeconds(2);
Assert.AreEqual("Map 1",SceneManager.GetActiveScene().name,"Completion screen must remain visible before transfer.");
Assert.IsFalse(Cursor.visible,"The keyboard-only departure screen must not expose a pointer.");
float timeout=Time.realtimeSinceStartup+90;
while(SceneManager.GetActiveScene().name!="Map 2" && Time.realtimeSinceStartup<timeout)yield return null;
var arrival=Object.FindFirstObjectByType<Map02Arrival>();Assert.NotNull(arrival);
while(arrival.CurrentPhase==Map02Arrival.Phase.Loading && Time.realtimeSinceStartup<timeout)yield return null;
Assert.AreEqual(Map02Arrival.Phase.Approaching,arrival.CurrentPhase);
Assert.IsFalse(Cursor.visible,"The boat camera keeps the pointer hidden during arrival.");
Assert.IsFalse(UnityEditor.EditorSettings.asyncShaderCompilation);
Assert.AreSame(originalPlayer,arrival.Passengers[0]);Assert.AreSame(originalHung,arrival.Passengers[2]);
Assert.IsNull(originalPlayer.GetComponent<PlayerCombat>().SlotPressed,"Unloading Map 1 must release the old bag's number-key handler.");
LogAssert.Expect(LogType.Log,"Map 2 arrival complete. Party on dry bank; inventory, health and magazine retained.");
yield return RecordArrival(arrival);
Assert.AreEqual(Map02Arrival.Phase.Gameplay,arrival.CurrentPhase);
Assert.IsTrue(UnityEditor.EditorSettings.asyncShaderCompilation,"Restore the editor preference after arrival.");
var session=Object.FindFirstObjectByType<Map02Mission>();float bindDeadline=Time.realtimeSinceStartup+10;
while(session!=null&&!session.Ready&&Time.realtimeSinceStartup<bindDeadline)yield return null;
Assert.IsTrue(session!=null&&session.Ready);Assert.IsTrue(session.PlaysVillageNam,"The village's own Nam takes over from the boat's.");
Assert.IsFalse(Cursor.visible,"Handing camera control to the village must not reveal the pointer.");
var nam=session.Player;Assert.AreNotSame(originalPlayer,nam);Assert.IsFalse(originalPlayer.gameObject.activeInHierarchy,"Map 1's Nam is retired on the bank.");
// As in SkippedArrivalUsesSameDrySpawn: the arrival leads into Thành's bank briefing, with the rifle stowed; finish it first.
if(session.Chapter?.CurrentScene?.id=="D1_01"){typeof(Map02ChapterDirector).GetMethod("EndScene",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(session.Chapter,null);yield return WaitGameSeconds(.2f);}
VerifyGameplayRifle(nam);
Assert.AreEqual(ammo,nam.GetComponent<PlayerCombat>().RoundsInMagazine,"The magazine he arrived with.");
Assert.AreEqual(hp,nam.GetComponent<Health>().Current,"The health he arrived with.");
Assert.AreEqual(reserve,arrival.Inventory["ammo_rifle"]);
Assert.AreEqual(4,arrival.Inventory["cloth"]);
Assert.AreEqual(1,Object.FindObjectsByType<Map02Arrival>(FindObjectsSortMode.None).Length);
AssertDryPartySpawn(arrival);
Assert.IsTrue(nam.GetComponent<CharacterController>().enabled);
ShotTracerLifecycleTests.FireAfterArrival(nam.GetComponent<PlayerCombat>());
yield return WaitGameSeconds(.5f);AssertCarriedAnimationDriversReady(arrival);Capture(Camera.main,"Logs/Map02/gameplay.png");yield return new ExitPlayMode();
}
[UnityTest]public IEnumerator SkippedArrivalUsesSameDrySpawn() {
EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");yield return new EnterPlayMode();yield return null;
var mission=Object.FindFirstObjectByType<Map01Mission>();mission.GetComponent<Map01Quest>().RestoreStage(Map01Quest.ExtractionStage);
var extraction=mission.GetComponentInChildren<Map01Extraction>();extraction.autoContinueToMap2=false;
mission.player.GetComponent<CharacterController>().enabled=false;mission.player.position=extraction.approach;mission.player.GetComponent<CharacterController>().enabled=true;
yield return WaitGameSeconds(.3f);extraction.Skip();extraction.ContinueToMap2();
while(SceneManager.GetActiveScene().name!="Map 2")yield return null;
var arrival=Object.FindFirstObjectByType<Map02Arrival>();while(arrival.CurrentPhase==Map02Arrival.Phase.Loading)yield return null;
AssertMap1WeaponDriversStopped(arrival);
var routing=RouteInputToGame();var mouse=InputSystem.AddDevice<Mouse>();
InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right));InputSystem.Update();
Assert.IsFalse(arrival.Passengers[0].GetComponent<PlayerCombat>().IsAiming,"Arrival keeps gameplay aim inactive before handing back controls.");
LogAssert.Expect(LogType.Log,"Map 2 arrival complete. Party on dry bank; inventory, health and magazine retained.");
arrival.Skip();arrival.Skip();
yield return WaitGameSeconds(.2f);
Transform Nam()=>Object.FindFirstObjectByType<Map02Mission>()?.Player??arrival.Passengers[0];   // the village's Nam once he has taken over
Assert.IsTrue(Nam().GetComponent<PlayerCombat>().IsAiming,"After handoff, aim follows the held right mouse button.");
InputSystem.QueueStateEvent(mouse,new MouseState());InputSystem.Update();yield return WaitGameSeconds(.2f);
Assert.IsFalse(Nam().GetComponent<PlayerCombat>().IsAiming);
// Arrival now leads directly into Thành's bank briefing. Finish that
// scene before checking the restored gameplay rifle, not while it is stowed.
var chapter=Object.FindFirstObjectByType<Map02Mission>()?.Chapter;
if(chapter?.CurrentScene?.id=="D1_01"){
 typeof(Map02ChapterDirector).GetMethod("EndScene",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(chapter,null);
 Assert.IsFalse(chapter.State.Done("D1_01"),"Bank briefing must not complete contact with Lực.");
 yield return WaitGameSeconds(.2f);
}
Assert.IsFalse(Cursor.visible,"Skipping the boat journey and finishing the bank briefing must restore mouse capture.");
VerifyGameplayRifle(Nam());
InputSystem.RemoveDevice(mouse);RestoreInputRouting(routing);
Assert.AreEqual(Map02Arrival.Phase.Gameplay,arrival.CurrentPhase);AssertCarriedAnimationDriversReady(arrival);
yield return AssertDryPartyAfterLateUpdate(arrival);
AssertGameplayCameraDirections(Nam());
ShotTracerLifecycleTests.FireAfterArrival(Nam().GetComponent<PlayerCombat>());
yield return new ExitPlayMode();
}
static void AssertGameplayCameraDirections(Transform nam) {
var rig=Camera.main.GetComponent<ThirdPersonCamera>();
var movement=nam.GetComponent<PlayerController>();
var toCameraSpace=typeof(PlayerController).GetMethod("ToCameraSpace",BindingFlags.Instance|BindingFlags.NonPublic);
var aimRig=typeof(PlayerCombat).GetField("cameraRig",BindingFlags.Instance|BindingFlags.NonPublic);
Assert.AreSame(rig,aimRig.GetValue(nam.GetComponent<PlayerCombat>()));
var previous=rig.transform.rotation;
try {
foreach(float yaw in new[]{0f,90f}) {
rig.RestoreLook(Quaternion.Euler(20,yaw,0));
var forward=Vector3.ProjectOnPlane(rig.transform.forward,Vector3.up).normalized;
var right=Vector3.ProjectOnPlane(rig.transform.right,Vector3.up).normalized;
foreach(var (key,input,expected) in new[]{(Key.W,Vector2.up,forward),(Key.S,Vector2.down,-forward),
    (Key.A,Vector2.left,-right),(Key.D,Vector2.right,right)}) {
var actual=(Vector3)toCameraSpace.Invoke(movement,new object[]{input});
Assert.That(Vector3.Dot(actual,expected),Is.GreaterThan(.99f),$"{key} must follow the active camera at yaw {yaw}°.");
}
}
} finally { rig.RestoreLook(previous); }
}
static IEnumerator AssertDryPartyAfterLateUpdate(Map02Arrival arrival) {
// A coroutine resumes before LateUpdate. Sample the same final pose the camera renders, including the
// arrival/chapter's grounding, instead of observing the transient pose between their updates.
var pump=arrival.gameObject.AddComponent<ExtractionCapturePump>();bool captured=false;System.Exception failure=null;
pump.draw=()=>{try{DumpCheckpointSoles(arrival);AssertDryPartySpawn(arrival);}catch(System.Exception error){failure=error;}captured=true;};
float until=Time.realtimeSinceStartup+10;while(!captured&&Time.realtimeSinceStartup<until)yield return null;
Object.Destroy(pump);Assert.IsTrue(captured,"The handed-over party must have a rendered pose.");if(failure!=null)throw failure;
}
static void DumpCheckpointSoles(Map02Arrival arrival) {
var lines=new System.Collections.Generic.List<string>();var mission=Object.FindFirstObjectByType<Map02Mission>();
var remaining=typeof(Map02Arrival).GetField("groundHandoffRemaining",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(arrival);
lines.Add($"missionReady={mission?.Ready} chapter={mission?.Chapter!=null} scene={mission?.Chapter?.CurrentScene?.id} remaining={remaining} speed={arrival.Passengers[0].GetComponent<ShadowVale.Gameplay.Player.PlayerController>().PlanarSpeed} controllerVelocity={arrival.Passengers[0].GetComponent<CharacterController>().velocity}");
var party=mission!=null&&mission.PlaysVillageNam&&mission.Chapter!=null
     ?new[]{mission.Player,mission.Chapter.Actor("Anh Thành").transform,mission.Chapter.Actor("Hùng").transform}
     :arrival.Passengers;
 for(int i=0;i<3;i++){
     var actor=party[i];
     float sole=RenderedSoleHeight(actor);
     var animator=actor.GetComponentInChildren<Animator>();
     lines.Add($"actor={i} sole={sole:F5} spawn={arrival.SpawnPoints[i]} root={actor.position} visual={animator.transform.position} hips={animator.GetBoneTransform(HumanBodyBones.Hips).position} slot={actor.parent?.position}");
 }
 Directory.CreateDirectory("Logs/Map02/Checkpoint");File.WriteAllLines("Logs/Map02/Checkpoint/sole-contacts.txt",lines);
}
static void AssertDryPartySpawn(Map02Arrival arrival) {
// Once Map 2 has taken over, the party on the bank is the village's own Nam, Thành and Hùng (26/11/2026).
var session=Object.FindFirstObjectByType<Map02Mission>();
if(session!=null&&session.PlaysVillageNam&&session.Chapter!=null) {
var party=new[]{session.Player,session.Chapter.Actor("Anh Thành").transform,session.Chapter.Actor("Hùng").transform};
for(int i=0;i<3;i++) {
Assert.Less(Vector3.ProjectOnPlane(party[i].position-arrival.SpawnPoints[i],Vector3.up).magnitude,.6f,"Village actor "+i+" stands where the boat party stood.");
Assert.Greater(party[i].position.y,.5f);
Assert.Less(Mathf.Abs(RenderedSoleHeight(party[i])-arrival.SpawnPoints[i].y),.06f,"Village actor "+i+" stands on the bank, not in or above it.");
}
return;
}
for(int i=0;i<3;i++) {
Assert.Less(Vector3.ProjectOnPlane(arrival.Passengers[i].position-arrival.SpawnPoints[i],Vector3.up).magnitude,.1f);
Assert.Greater(arrival.Passengers[i].position.y,.5f);
// Animator roots differ between Nam and Hung. Check actual shoe soles rather
// than assuming every actor's transform origin is at the ground surface.
float sole=RenderedSoleHeight(arrival.Passengers[i]);
Assert.Less(Mathf.Abs(sole-arrival.SpawnPoints[i].y),.02f,"Shoe soles must be grounded after arrival, actor "+i);
}
}
static float RenderedSoleHeight(Transform passenger)
{
    var actor = passenger.GetComponentInChildren<Animator>();
    var replacement = actor.transform.Find("Nam_AoBaBa_Visual");
    var body = replacement != null ? replacement : actor.transform;
    var lowest = float.PositiveInfinity;
    var mesh = new Mesh();
    try
    {
        foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled && !r.forceRenderingOff))
        {
            // With scale for everyone: Hùng's V119 body mesh sits on a node scaled 100x (06/12).
            skin.BakeMesh(mesh, true);
            foreach (var vertex in mesh.vertices)
                lowest = Mathf.Min(lowest, skin.transform.TransformPoint(vertex).y);
        }
        return lowest;
    }
    finally { Object.Destroy(mesh); }
}
static void VerifyGameplayRifle(Transform root) {
var combat=root.GetComponent<PlayerCombat>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
var anchor=(Transform)typeof(PlayerCombat).GetField("handAnchor",flags).GetValue(combat);
var config=(WeaponGripConfig)typeof(PlayerCombat).GetField("gripConfig",flags).GetValue(combat);
var gun=root.GetComponentsInChildren<Weapon>().Single(w=>w.IsGun);
Assert.AreSame(anchor,gun.transform.parent,"Cinematic grip must return to gameplay hand anchor.");
Assert.IsTrue(config.TryGetOffset(WeaponKind.Rifle,out var offset));
Assert.Less(Vector3.Distance(gun.transform.localScale,Vector3.one*WeaponGripConfig.EffectiveScale(offset)),.001f);
var animator=root.GetComponentInChildren<Animator>();
var info=animator.GetCurrentAnimatorStateInfo(0);var clips=animator.GetCurrentAnimatorClipInfo(0);var sessionInfo=Object.FindFirstObjectByType<Map02Mission>();
Assert.IsTrue(info.IsName(PlayerCombat.RifleLocomotionState),$"state hash {info.shortNameHash} clip {(clips.Length>0?clips[0].clip.name:"-")} transition {animator.IsInTransition(0)} equipped {combat.EquippedKind} hands {combat.HandsOccupied} controller {animator.runtimeAnimatorController?.name} scene {sessionInfo?.Chapter?.CurrentScene?.id} nam {root.name}");
Assert.Less(animator.GetLayerWeight(animator.GetLayerIndex("UpperBody")),.01f);
}
static IEnumerator RecordArrival(Map02Arrival arrival) {
float limit=Time.realtimeSinceStartup+180;
var camera=arrival.GetComponentInChildren<Camera>();
Assert.NotNull(camera);
var captureHost=arrival.gameObject;
var pump=captureHost.AddComponent<ExtractionCapturePump>();
Assert.NotNull(pump);
var waters=Object.FindObjectsByType<RiverWater>(FindObjectsSortMode.None).Where(w=>w.leftBank.Length>=2&&w.rightBank.Length>=2).ToArray();
Assert.IsNotEmpty(waters,"The dev village uses a bounded physical river, not the legacy canal mesh.");
var events=new System.Collections.Generic.List<string>();int frame=0;
var metrics=new System.Collections.Generic.List<string>{"time,actor,head_angle,stair_foot_error,shoe_riser_penetration,walking_foot_pitch"};
var actors=arrival.Passengers.Select(p=>p.GetComponentInChildren<Animator>()).ToArray();
var neutralHeads=actors.Select(a=>Quaternion.Inverse(a.transform.rotation)*a.GetBoneTransform(HumanBodyBones.Head).rotation).ToArray();
var ankle=(float[,])typeof(Map02Arrival).GetField("ankleOffsets",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(arrival);
while(arrival.IsPlaying && Time.realtimeSinceStartup<limit) {
bool rendered=false;System.Exception captureFailure=null;var phase=arrival.CurrentPhase;float time=arrival.CinematicTime;
pump.draw=()=>{try {
if(arrival.IsPlaying)Assert.IsFalse(arrival.Passengers[2].GetComponentsInChildren<Weapon>(true).Any(w=>w.IsGun&&w.gameObject.activeInHierarchy),"Hung supports his injured arm throughout arrival and disembarking.");
if(phase==Map02Arrival.Phase.Approaching)foreach(var x in new[]{-.7f,.7f})foreach(var z in new[]{-2.7f,2.7f})
Assert.IsTrue(waters.Any(w=>w.TrySample(arrival.transform.TransformPoint(new Vector3(x,0,z)),Time.time,out _)),"Hull must stay inside the actual river banks.");
Assert.Greater(arrival.transform.TransformPoint(new Vector3(0,-.15f,0)).y,.07f,"Interior floor must stay clear of the canal water.");
float sampled=arrival.CinematicTime;
for(int i=0;i<3;i++) {
// C1 (the misstep at the top of the stairs): those contacts and the looks are authored on mocap; Map02ArrivalMisstepTests checks them.
if(arrival.MisstepOwns(i))continue;
float headAngle=Quaternion.Angle(neutralHeads[i],Quaternion.Inverse(actors[i].transform.rotation)*actors[i].GetBoneTransform(HumanBodyBones.Head).rotation);
Assert.Less(headAngle,35,"Arrival gaze must stay restrained, actor "+i+" time "+sampled);
float footError=0,shoePenetration=0,walkingPitch=0;string penetrationDetail="";
float localTime=sampled-16-i*3,start=i==0?3:5.4f;
if(arrival.CurrentPhase==Map02Arrival.Phase.Disembarking && localTime>=start && localTime<start+4.4f) {
for(int side=0;side<2;side++) {
var upper=actors[i].GetBoneTransform(side==0?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg);
var hips=actors[i].GetBoneTransform(HumanBodyBones.Hips);
float lateral=Mathf.Sign(Vector3.Dot(upper.position-hips.position,arrival.transform.forward))*.13f;
var expected=Map02Arrival.StairContact((localTime-start)/4.4f,side);
var target=arrival.transform.TransformPoint(new Vector3(expected.x,expected.y+ankle[i,side],arrival.LaneOf(i)+lateral));
var foot=actors[i].GetBoneTransform(side==0?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
footError=Mathf.Max(footError,Vector3.Distance(foot.position,target));
}
Assert.Less(footError,.02f,"Foot contact must stay within 2 cm, actor "+i+" time "+sampled);
// Check the soles against the real timber collider volumes as well as
// checking ankle targets. An ankle-only test misses toes sweeping a riser.
var contacts=(System.Collections.Generic.List<(Transform bone,Vector3 point)>[])typeof(Map02Arrival).GetField("shoeContacts",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(arrival);
foreach(var tread in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(c=>c.name.StartsWith("Arrival tread "))) {
foreach(var contact in contacts[i]) {
var point=tread.transform.InverseTransformPoint(contact.bone.TransformPoint(contact.point));
var half=tread.size*.5f;point-=tread.center;
if(Mathf.Abs(point.x)<half.x-.01f&&Mathf.Abs(point.z)<half.z-.01f&&point.y<half.y&&point.y>-half.y) {
float depth=(half.y-point.y)*tread.transform.lossyScale.y;
if(depth>shoePenetration){shoePenetration=depth;penetrationDetail=tread.name+" "+contact.bone.name+" hull point "+arrival.transform.InverseTransformPoint(contact.bone.TransformPoint(contact.point));}
}
}
}
Assert.Less(shoePenetration,.02f,"The shoe must clear the stair riser, actor "+i+" time "+sampled+" "+penetrationDetail);
}
if(arrival.CurrentPhase==Map02Arrival.Phase.Disembarking&&localTime>start+4.4f&&localTime<start+13.4f) {
for(int side=0;side<2;side++) {
var foot=actors[i].GetBoneTransform(side==0?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
var sole=(System.ValueTuple<Transform,Vector3>[,,])typeof(Map02Arrival).GetField("solePlane",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(arrival);
var heel=sole[i,side,0];var toe=sole[i,side,1];
var hit=Physics.RaycastAll(foot.position+Vector3.up*1.5f,Vector3.down,3,~0,QueryTriggerInteraction.Ignore)
    .Where(h=>h.point.y>.5f&&h.normal.y>.5f&&!h.transform.IsChildOf(arrival.transform)&&!arrival.Passengers.Any(p=>h.transform.IsChildOf(p)))
    .OrderBy(h=>h.distance).FirstOrDefault();
var normal=hit.collider!=null?hit.normal:Vector3.up;
walkingPitch=Mathf.Max(walkingPitch,Mathf.Abs(90-Vector3.Angle(toe.Item1.TransformPoint(toe.Item2)-heel.Item1.TransformPoint(heel.Item2),normal)));
}
Assert.Less(walkingPitch,6,"Both swinging and planted feet must stay level with the walking surface, actor "+i+" time "+sampled);
}
metrics.Add(sampled+","+i+","+headAngle+","+footError+","+shoePenetration+","+walkingPitch);
}
Capture(camera,"Logs/Map02/frames/"+frame.ToString("D4")+".png");
if(frame%2==0 && time>12 && time<34) {
var oldPosition=camera.transform.position;var oldRotation=camera.transform.rotation;float fov=camera.fieldOfView;
int index=time<16?2:time<19?0:time<22?1:2;
for(int i=0;i<3;i++) {float local=time-16-i*3,start=i==0?3:5.4f;if(local>=start&&local<start+4.4f){index=i;break;}}
var target=arrival.Passengers[index].position+Vector3.up*.85f;
var eye=target+arrival.transform.rotation*new Vector3(3.2f,1.4f,-2.6f);
camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));camera.fieldOfView=48;
Capture(camera,"Logs/Map02/close-"+frame.ToString("D4")+".png");
camera.transform.SetPositionAndRotation(oldPosition,oldRotation);camera.fieldOfView=fov;
}
if(frame%8==0&&time>23.4f&&time<40.8f) {
int index=time<32.4f?0:time<37.8f?1:2;
var oldPosition=camera.transform.position;var oldRotation=camera.transform.rotation;float fov=camera.fieldOfView;
var target=arrival.Passengers[index].position+Vector3.up*.35f;
var eye=target+arrival.Passengers[index].rotation*new Vector3(1.8f,.35f,-2.2f);
camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));camera.fieldOfView=38;
Capture(camera,"Logs/Map02/feet-"+frame.ToString("D4")+".png");
camera.transform.SetPositionAndRotation(oldPosition,oldRotation);camera.fieldOfView=fov;
}
rendered=true;}catch(System.Exception exception){captureFailure=exception;rendered=true;}};
yield return new WaitUntil(()=>rendered || Time.realtimeSinceStartup>=limit);
pump.draw=null;if(captureFailure!=null){File.WriteAllText("Logs/Map02/foot-contact-failure.txt",captureFailure.ToString());throw captureFailure;}
events.Add(frame+","+time+","+phase+","+arrival.Passengers[0].position+","+arrival.Passengers[2].position);frame++;
// Capture every rendered frame so the review shows the transitions, not a slideshow.
}
File.WriteAllLines("Logs/Map02/frames.csv",events);
File.WriteAllLines("Logs/Map02/pose-metrics.csv",metrics);
}
static bool InWater(Vector3 point,Vector3[] vertices,int[] triangles) {
var p=new Vector2(point.x,point.z);
for(int i=0;i<triangles.Length;i+=3) {
var av=vertices[triangles[i]];var bv=vertices[triangles[i+1]];var cv=vertices[triangles[i+2]];
var a=new Vector2(av.x,av.z);var b=new Vector2(bv.x,bv.z);var c=new Vector2(cv.x,cv.z);
var v=b-a;var w=c-a;var q=p-a;float det=v.x*w.y-v.y*w.x;
if(Mathf.Abs(det)<.000001f)continue;
float u=(q.x*w.y-q.y*w.x)/det,t=(v.x*q.y-v.y*q.x)/det;
if(u>=-.001f && t>=-.001f && u+t<=1.001f)return true;
}return false;
}
static void Capture(Camera camera,string path){var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(960,540,24);var image=new Texture2D(960,540,TextureFormat.RGB24,false);try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}finally{camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.Destroy(image);}}
}}
