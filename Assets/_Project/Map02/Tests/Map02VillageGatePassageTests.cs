using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using ShadowVale.Gameplay.Player;
using Object=UnityEngine.Object;
namespace ShadowVale.Map01.Tests
{
    /// <summary>The village gates may only block where something is seen: no barrier stands behind a trimmed bamboo wing, and
    /// outside Night 1 the leaf is swung clear so Nam walks straight through (Night 2 report: Nam stuck at the east gate).</summary>
    public sealed class Map02VillageGatePassageTests:ForestSceneTestBase
    {
        const float NamRadius=.32f;
        static void Mute(){AudioListener.volume=0;AudioListener.pause=true;}
        [UnityTest,Timeout(300000)]public IEnumerator GatesHaveNoInvisibleBarriersAndStayPassableOutsideNightOne()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 2.unity");SetPreviewResolution(1280,720);yield return new EnterPlayMode();
            Map02Mission mission=null;float deadline=Time.realtimeSinceStartup+120;
            while(Time.realtimeSinceStartup<deadline){mission=Object.FindFirstObjectByType<Map02Mission>();Object.FindFirstObjectByType<Map02Arrival>()?.Skip();if(mission?.Ready==true&&mission.Chapter!=null)break;yield return null;}
            Assert.NotNull(mission?.Chapter);var chapter=mission.Chapter;chapter.Cancel();Mute();
            foreach(string first in new[]{"D1_01","D2_01","N2_01","N3_00"}){
                var save=mission.Capture();save.chapter=new Map02ChapterState();
                foreach(var task in Map02ChapterDefinition.Load().tasks){if(task.id==first)break;save.chapter.Complete(task.id);}
                save.chapter.dayOne.arrivalSeen=true;mission.Restore(save);chapter.Cancel();Mute();
                yield return WaitGameSeconds(1.5f);Physics.SyncTransforms();
                var gates=Object.FindObjectsByType<Map02NightWatchVisual>(FindObjectsSortMode.None).Where(v=>v.gate).ToArray();
                Assert.AreEqual(2,gates.Length,first+": east and north gate");
                foreach(var visual in gates){
                    var gate=visual.transform;string where=first+" gate at "+gate.position;
                    Assert.AreEqual(90,visual.LeafAngle,.5f,where+": leaf swung right back outside Night 1");
                    float Side(Vector3 world)=>Mathf.Sign(gate.InverseTransformPoint(world).x);
                    var visibleWings=gate.GetComponentsInChildren<Transform>().Where(t=>t.name=="FenceWingLeft"||t.name=="FenceWingRight")
                        .Select(t=>t.GetComponentsInChildren<Renderer>()).Where(r=>r.Length>0)
                        .Select(r=>{var b=r[0].bounds;foreach(var m in r)b.Encapsulate(m.bounds);return Side(b.center);}).ToArray();
                    // 1. Every wing barrier stands behind bamboo the player can see.
                    foreach(var barrier in gate.GetComponentsInChildren<Collider>().Where(c=>c.name=="Village boundary fence"))
                        Assert.Contains(Side(barrier.transform.position),visibleWings,where+": invisible wing barrier at "+barrier.transform.position);
                    // 2. Nam's capsule crosses the gateway and every trimmed wing span without touching the gate.
                    var lanes=new System.Collections.Generic.List<(string name,float x)>{("gateway",0)};
                    foreach(float side in new[]{-1f,1f})if(!visibleWings.Contains(side))lanes.Add(("trimmed wing",side*2.87f));
                    foreach(var (name,x) in lanes){
                        var bottom=gate.TransformPoint(new Vector3(x,0,0))-gate.forward*2.5f+Vector3.up*(NamRadius+.05f);
                        var hit=Physics.CapsuleCastAll(bottom,bottom+Vector3.up*1.1f,NamRadius,gate.forward,5,~0,QueryTriggerInteraction.Ignore)
                            .FirstOrDefault(h=>h.collider!=null&&h.collider.transform.IsChildOf(gate));
                        Assert.IsNull(hit.collider,where+": "+name+" blocked by "+(hit.collider!=null?hit.collider.name+" at "+hit.point:""));
                    }
                }
            }
            yield return new ExitPlayMode();
        }
        [UnityTest,Timeout(600000),Explicit("Record Nam walking through the east gate to the Night 2 bridge pin with real WASD input.")]
        public IEnumerator RecordNightTwoWalkThroughEastGate()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 2.unity");SetPreviewResolution(1280,720);yield return new EnterPlayMode();
            Map02Mission m=null;float until=Time.realtimeSinceStartup+120;
            while(Time.realtimeSinceStartup<until){m=Object.FindFirstObjectByType<Map02Mission>();Object.FindFirstObjectByType<Map02Arrival>()?.Skip();if(m?.Ready==true&&m.Chapter!=null)break;yield return null;}
            Assert.NotNull(m?.Chapter);var c=m.Chapter;c.Cancel();
            var save=m.Capture();save.chapter=new Map02ChapterState();
            foreach(var task in Map02ChapterDefinition.Load().tasks){if(task.id=="N2_01")break;save.chapter.Complete(task.id);}
            save.chapter.dayOne.arrivalSeen=true;m.Restore(save);c.Cancel();Mute();yield return WaitGameSeconds(1.5f);
            var gate=Object.FindObjectsByType<Map02NightWatchVisual>(FindObjectsSortMode.None).Where(v=>v.gate)
                .OrderBy(v=>Vector3.Distance(v.transform.position,new Vector3(-55.8f,1,9.4f))).First().transform;
            Assert.True(NavMesh.SamplePosition(gate.position-gate.forward*12,out var inside,3,NavMesh.AllAreas),"Plaza point inside the east gate");
            var goal=c.NightObservationSpawn;var cc=m.Player.GetComponent<CharacterController>();
            cc.enabled=false;m.Player.position=inside.position+Vector3.up*.05f;cc.enabled=true;Physics.SyncTransforms();
            var path=new NavMeshPath();Assert.True(NavMesh.CalculatePath(inside.position,goal,NavMesh.AllAreas,path));Assert.AreEqual(NavMeshPathStatus.PathComplete,path.status);
            var rig=m.GameCamera.GetComponent<ThirdPersonCamera>();var routing=RouteInputToGame();
            var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();void Keys(params Key[] k)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(k));
            IEnumerator Film(float seconds){float stop=Time.time+seconds;while(Time.time<stop){Mute();yield return null;}}
            void Shot(Vector3 eye,Vector3 focus,float fov)=>rig.SetCinematicView(eye,Quaternion.LookRotation(focus-eye),fov,1);
            Time.captureFramerate=24;Time.timeScale=1;
            var capture=new GameObject("Night 2 gate recording").AddComponent<DockMovieCapture>();capture.Folder="Logs/GatePassageDemo_20261213";
            var caption=capture.gameObject.AddComponent<ReviewDemoCaption>();
            try{
                var hinge=gate.position+Vector3.up*.9f;
                Shot(gate.position-gate.forward*7+gate.right*2.5f+Vector3.up*3,hinge,55);yield return Film(.3f);capture.Begin();
                caption.text="MAP 2 · ĐÊM 2 · Cổng đông mở hẳn 90°, khe giữa hai trụ trống";yield return Film(4);
                caption.text="Chỗ cánh rào tre đã gỡ: không còn tường vô hình";
                for(float t=0;t<4;t+=Time.deltaTime){Shot(Vector3.Lerp(gate.position+gate.forward*6-gate.right*3+Vector3.up*2.5f,gate.position+gate.forward*6+gate.right*3+Vector3.up*2.5f,t/4),hinge,58);Mute();yield return null;}
                caption.text="Nam đi bằng phím WASD: sân làng → cổng đông → ghim quan sát ở đầu cầu";
                int corner=1;float deadline=Time.time+120;bool passedGate=false;
                while(!c.State.night2ObservationCheckpointReached&&Vector3.ProjectOnPlane(m.Player.position-goal,Vector3.up).magnitude>1.5f){
                    Assert.Less(Time.time,deadline,"Nam must walk from the plaza through the east gate to the bridge pin");
                    while(corner<path.corners.Length-1&&Vector3.ProjectOnPlane(path.corners[corner]-m.Player.position,Vector3.up).magnitude<.75f)corner++;
                    var delta=Vector3.ProjectOnPlane(path.corners[Mathf.Min(corner,path.corners.Length-1)]-m.Player.position,Vector3.up).normalized;
                    Shot(m.Player.position-delta*6.5f+Vector3.up*3.4f,m.Player.position+delta*2+Vector3.up,60);
                    var forward=Vector3.ProjectOnPlane(m.GameCamera.transform.forward,Vector3.up).normalized;var right=Vector3.Cross(Vector3.up,forward);var keys=new System.Collections.Generic.List<Key>();
                    float f=Vector3.Dot(delta,forward),r=Vector3.Dot(delta,right);if(f>.3f)keys.Add(Key.W);if(f<-.3f)keys.Add(Key.S);if(r>.3f)keys.Add(Key.D);if(r<-.3f)keys.Add(Key.A);
                    capture.input=keys.Count>0?"PHÍM "+string.Join("+",keys):"";Keys(keys.ToArray());Mute();
                    if(!passedGate&&gate.InverseTransformPoint(m.Player.position).z>1.5f){passedGate=true;caption.text="Đã qua cổng đông · đi tiếp ra đầu cầu";}
                    yield return null;
                }
                Keys();capture.input="";Assert.True(passedGate,"The route to the bridge pin runs through the east gate");
                yield return Film(.5f);c.TryReachNightObservationCheckpoint(m.Player.position);
                caption.text="Tới ghim quan sát ở đầu cầu · bước tiếp: giữ [F] nhìn tổ tuần tra 2 giây";yield return Film(4);
                capture.End();
            }finally{capture.End();Object.Destroy(capture.gameObject);Keys();InputSystem.RemoveDevice(keyboard);Time.captureFramerate=0;rig.ClearCinematicView();c.Cancel();RestoreInputRouting(routing);}
            yield return new ExitPlayMode();
        }
    }
}
