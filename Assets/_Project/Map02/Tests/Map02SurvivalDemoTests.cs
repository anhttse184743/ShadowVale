using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using ShadowVale.Gameplay.Player;
using ShadowVale.Gameplay.Combat;
using Object=UnityEngine.Object;

namespace ShadowVale.Map01.Tests
{
    /// <summary>
    /// A recorded play-through of hunger and thirst in Map 2, played with the keyboard as a player would
    /// (WASD, Shift, Tab, E): the bars and running, the low warning and the blur with HP loss, eating and drinking
    /// from the bag, filling an empty flask at the river, salt water, picking wild greens, the supplies and the
    /// fresh-water recipe at the bench by the straw cart, and supper. Each step is also checked.
    /// Frames go to Logs/SurvivalDemo_20261217 (DockMovieCapture) for ffmpeg.
    /// </summary>
    /// <summary>The film's caption, along the top so the HUD's [E] prompts and bars stay in sight.</summary>
    public sealed class SurvivalDemoCaption:MonoBehaviour
    {
        public string text;
        void OnGUI(){if(string.IsNullOrEmpty(text))return;GUI.depth=-1100;var r=new Rect(240,58,Screen.width-260,40);GUI.color=new Color(0,0,0,.8f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;GUI.Label(new Rect(r.x+12,r.y+5,r.width-24,32),text,new GUIStyle(GUI.skin.label){fontSize=19,wordWrap=true,normal={textColor=new Color(1,.88f,.55f)}});}
    }
    public sealed class Map02SurvivalDemoTests:ForestSceneTestBase
    {
        const string Folder="Logs/SurvivalDemo_20261217";
        DockMovieCapture capture;SurvivalDemoCaption caption;Keyboard keyboard;Map02Mission m;ThirdPersonCamera rig;
        IEnumerator Film(float seconds){float until=Time.time+seconds;while(Time.time<until){Follow();yield return null;}}
        void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
        IEnumerator Tap(Key key){Keys(key);yield return Film(.12f);Keys();yield return Film(.25f);}
        Vector3 lookDir=Vector3.forward;
        Vector3? heldEye,heldFocus;
        void Follow(){if(m?.Player==null||rig==null)return;if(heldEye!=null){rig.SetCinematicView(heldEye.Value,Quaternion.LookRotation(heldFocus.Value-heldEye.Value),50,1);return;}var d=lookDir;rig.SetCinematicView(m.Player.position-d*4.6f+Vector3.up*2.6f,Quaternion.LookRotation(m.Player.position+d*1.5f+Vector3.up*.9f-(m.Player.position-d*4.6f+Vector3.up*2.6f)),58,1);}
        void Log(string what)=>Debug.Log($"[SurvivalDemo] {what} | no {m.Vitals.Model.Hunger:0.0} nước {m.Vitals.Model.Thirst:0.0} HP {Hp.Current:0} | lương khô {m.Bag.Count("ration_dry")} rau {m.Bag.Count("wild_greens")} rỗng {m.Bag.Count(ForestInventory.EmptyFlask)} mặn {m.Bag.Count(ForestInventory.SaltFlask)} ngọt {m.Bag.Count(ForestInventory.FreshFlask)}");
        Health Hp=>m.Player.GetComponent<Health>();
        /// <summary>True while no gun is drawn on Nam (put away for a move that needs both hands).</summary>
        bool GunAway=>m.Player.GetComponentsInChildren<Weapon>(true).SelectMany(w=>w.GetComponentsInChildren<Renderer>(true)).Where(r=>r.gameObject.activeInHierarchy).All(r=>r.forceRenderingOff);
        bool GunInHand=>m.Player.GetComponentsInChildren<Weapon>(true).SelectMany(w=>w.GetComponentsInChildren<Renderer>(true)).Any(r=>r.gameObject.activeInHierarchy&&!r.forceRenderingOff);

        void Place(Vector3 at,Vector3 face)
        {
            var cc=m.Player.GetComponent<CharacterController>();cc.enabled=false;
            var flat=Vector3.ProjectOnPlane(face-at,Vector3.up);if(flat.sqrMagnitude<.01f)flat=Vector3.forward;
            m.Player.SetPositionAndRotation(at,Quaternion.LookRotation(flat));cc.enabled=true;
            m.Player.GetComponent<PlayerController>()?.RestoreMotion(false);Physics.SyncTransforms();lookDir=flat.normalized;
        }
        /// <summary>Walks (or runs) Nam to <paramref name="goal"/> with the movement keys along the NavMesh path.</summary>
        IEnumerator Walk(Vector3 goal,bool run,float stop=.9f,float limit=40)
        {
            var path=new NavMeshPath();Assert.True(NavMesh.CalculatePath(m.Player.position,goal,NavMesh.AllAreas,path),"a path to "+goal);
            int corner=1;float deadline=Time.time+limit;
            var body=m.Player.GetComponent<PlayerController>();
            if(run&&body!=null&&!body.IsSprinting){Keys(Key.LeftShift);yield return null;Keys();yield return null;}   // Shift toggles sprint
            while(Vector3.ProjectOnPlane(m.Player.position-goal,Vector3.up).magnitude>stop)
            {
                Assert.Less(Time.time,deadline,"Nam reaches "+goal+" from "+m.Player.position);
                while(corner<path.corners.Length-1&&Vector3.ProjectOnPlane(path.corners[corner]-m.Player.position,Vector3.up).magnitude<.75f)corner++;
                var delta=Vector3.ProjectOnPlane(path.corners[Mathf.Min(corner,path.corners.Length-1)]-m.Player.position,Vector3.up).normalized;
                lookDir=Vector3.Slerp(lookDir,delta,.12f).normalized;Follow();
                var forward=Vector3.ProjectOnPlane(m.GameCamera.transform.forward,Vector3.up).normalized;var right=Vector3.Cross(Vector3.up,forward);var keys=new List<Key>();
                float f=Vector3.Dot(delta,forward),r=Vector3.Dot(delta,right);if(f>.3f)keys.Add(Key.W);if(f<-.3f)keys.Add(Key.S);if(r>.3f)keys.Add(Key.D);if(r<-.3f)keys.Add(Key.A);
                Keys(keys.ToArray());yield return null;
            }
            Keys();yield return null;
            if(body!=null&&body.IsSprinting){Keys(Key.LeftShift);yield return null;Keys();}
            yield return Film(.4f);
        }
        static Vector3 Ground(Vector3 near,float radius=2){Assert.True(NavMesh.SamplePosition(near,out var hit,radius,NavMesh.AllAreas),"walkable ground near "+near);return hit.position;}
        /// <summary>A walkable spot <paramref name="distance"/> m from <paramref name="goal"/> with a path to it.</summary>
        static Vector3 Approach(Vector3 goal,float distance)
        {
            for(int i=0;i<16;i++)
            {
                var dir=Quaternion.Euler(0,i*22.5f,0)*Vector3.forward;
                if(!NavMesh.SamplePosition(goal+dir*distance,out var hit,1.5f,NavMesh.AllAreas))continue;
                var path=new NavMeshPath();if(NavMesh.CalculatePath(hit.position,goal,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete)return hit.position;
            }
            return Ground(goal);
        }
        /// <summary>The walkable river edge nearest <paramref name="from"/> where an empty flask fills.</summary>
        static Vector3 RiverEdge(Vector3 from)
        {
            var best=Vector3.zero;float bestDistance=float.MaxValue;
            foreach(var river in Object.FindObjectsByType<RiverWater>(FindObjectsSortMode.None))
            {
                int count=Mathf.Min(river.leftBank.Length,river.rightBank.Length);
                for(int i=0;i<count;i++)for(int side=0;side<2;side++)
                {
                    var bank=side==0?river.leftBank[i]:river.rightBank[i];var across=side==0?river.rightBank[i]:river.leftBank[i];
                    var outward=Vector3.ProjectOnPlane(bank-across,Vector3.up).normalized;
                    foreach(float step in new[]{.4f,.9f,1.4f})
                    {
                        if(!NavMesh.SamplePosition(bank+outward*step,out var hit,.8f,NavMesh.AllAreas))continue;
                        if(!SurvivalWater.Near(hit.position))continue;
                        float d=Vector3.Distance(hit.position,from);if(d<bestDistance){bestDistance=d;best=hit.position;}
                        break;
                    }
                }
            }
            Assert.Less(bestDistance,float.MaxValue,"a walkable river edge where flasks fill");
            return best;
        }

        [UnityTest,Timeout(900000),Explicit("Records the hunger/thirst play-through of Map 2 for review.")]
        public IEnumerator RecordSurvivalPlayThrough()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 2.unity");SetPreviewResolution(1280,720);yield return new EnterPlayMode();
            float wait=Time.realtimeSinceStartup+120;
            while(Time.realtimeSinceStartup<wait){m=Object.FindFirstObjectByType<Map02Mission>();Object.FindFirstObjectByType<Map02Arrival>()?.Skip();if(m?.Ready==true&&m.Chapter!=null)break;yield return null;}
            Assert.NotNull(m?.Chapter);var c=m.Chapter;c.Cancel();
            var save=m.Capture();save.chapter=new Map02ChapterState();save.chapter.dayOne.arrivalSeen=true;m.Restore(save);c.Cancel();
            float settle=Time.time+1;while(Time.time<settle)yield return null;
            rig=m.GameCamera.GetComponent<ThirdPersonCamera>();Assert.NotNull(rig);
            var routing=RouteInputToGame();
            keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();Time.captureFramerate=24;Time.timeScale=1;
            var bench=c.Workbench;Assert.NotNull(bench,"the bench by the straw cart");
            foreach(var id in new[]{"ration_dry",ForestInventory.FreshFlask,ForestInventory.SaltFlask,ForestInventory.EmptyFlask,"wild_greens"}){int n=m.Bag.Count(id);if(n>0)m.Bag.Spend(id,n);}
            m.Bag.Receive(ForestInventory.EmptyFlask,1);
            UnityEditor.SessionState.EraseBool(PlayerVitals.NeedsOffKey);   // the test base holds hunger and thirst still; this film shows them falling
            Hp.CinematicInvulnerable=false;Hp.RestoreHealth(Hp.Max);
            try{
                capture=new GameObject("Survival demo recording").AddComponent<DockMovieCapture>();capture.Folder=Folder;caption=capture.gameObject.AddComponent<SurvivalDemoCaption>();

                // 1. The bars, and running.
                m.Vitals.Model.Restore(new VitalsState{stamina=m.Vitals.Model.StaminaMax,hunger=72,thirst=64});
                var benchFront=Ground(bench.position-bench.forward*1.3f);
                var start=Approach(benchFront,24);Place(start,benchFront);yield return Film(.3f);
                capture.Begin();
                caption.text="MAP 2 · Thanh NO và NƯỚC trên thanh công cụ · Chạy (Shift) thì tụt nhanh gấp 5 lần đi bộ";
                yield return Film(2.5f);
                float thirstBefore=m.Vitals.Model.Thirst;Assert.IsTrue(m.Vitals.NeedsRunning,"hunger and thirst run in this film");
                yield return Walk(benchFront,true);
                Log("chạy tới bàn");Assert.Less(m.Vitals.Model.Thirst,thirstBefore,"running drains thirst");

                // 2. Supplies on the bench.
                lookDir=Vector3.ProjectOnPlane(bench.position-m.Player.position,Vector3.up).normalized;
                caption.text="Bàn chế tạo cạnh xe rơm · Mỗi ngày/đêm có 1 phần vật tư trên bàn · [E] để nhận";
                Assert.IsTrue(m.SupplyWaiting);yield return Film(2.5f);
                int rations=m.Bag.Count("ration_dry"),fresh=m.Bag.Count(ForestInventory.FreshFlask);
                yield return Tap(Key.E);yield return Film(2.5f);
                Log("nhận vật tư");Assert.Greater(m.Bag.Count("ration_dry"),rations,"[E] takes the ration");Assert.Greater(m.Bag.Count(ForestInventory.FreshFlask),fresh,"…and the fresh water");Assert.IsFalse(m.SupplyWaiting);

                // 3. Running low, then empty: the warning, the blur, HP loss.
                caption.text="Còn ≤ 20: thanh nhấp nháy cảnh báo";
                m.Vitals.Model.Restore(new VitalsState{stamina=m.Vitals.Model.StaminaMax,hunger=55,thirst=14});yield return Film(3);
                caption.text="Hết nước: mắt mờ theo nhịp 3–5 giây và mất 4 HP/giây";
                m.Vitals.Model.Restore(new VitalsState{stamina=m.Vitals.Model.StaminaMax,hunger=55,thirst=0});float hp=Hp.Current;yield return Film(6);
                Log("hết nước");Assert.Less(Hp.Current,hp-15,"thirst at 0 takes HP");

                // 4. Eat and drink from the bag.
                caption.text="[Tab] mở túi · Chuột phải → Uống: bi đông nước ngọt +45 nước, còn lại bi đông rỗng";
                yield return Tap(Key.Tab);Assert.AreEqual(1,m.Panel,"Tab opens the bag");yield return Film(1.5f);
                int empty=m.Bag.Count(ForestInventory.EmptyFlask);
                Assert.IsTrue(m.Bag.UseItem(ForestInventory.FreshFlask),"drinks fresh water");yield return Film(2.5f);
                Log("uống nước ngọt");Assert.AreEqual(45,m.Vitals.Model.Thirst,1.5f);Assert.AreEqual(empty+1,m.Bag.Count(ForestInventory.EmptyFlask),"the flask comes back empty");
                caption.text="Chuột phải → Ăn: lương khô +35 no, −5 nước";
                Assert.IsTrue(m.Bag.UseItem("ration_dry"),"eats a ration");yield return Film(2.5f);
                Log("ăn lương khô");Assert.AreEqual(90,m.Vitals.Model.Hunger,1.5f);
                yield return Tap(Key.Tab);Assert.AreEqual(0,m.Panel);
                Hp.RestoreHealth(Hp.Max);

                // 5. Fill the empty flasks at the river.
                var edge=RiverEdge(bench.position);
                Place(Approach(edge,10),edge);yield return Film(.3f);
                caption.text="Ra mép sông với bi đông rỗng";
                yield return Walk(edge,false,.5f);
                lookDir=Vector3.ProjectOnPlane(edge-m.Player.position,Vector3.up).sqrMagnitude>.01f?Vector3.ProjectOnPlane(edge-m.Player.position,Vector3.up).normalized:lookDir;
                Assert.IsTrue(m.Bag.CanFillFlask,"at the river with an empty flask");
                caption.text="Mép sông: HUD gợi ý [E] Múc nước sông · Sông Map 2 thông ra biển nên là nước mặn";yield return Film(2.5f);
                int filling=m.Bag.Count(ForestInventory.EmptyFlask);
                Assert.IsTrue(GunInHand,"the rifle is in his hands before");
                caption.text="[E]: Nam cất súng, cúi múc nước vào bi đông, xong thì cầm súng lại";
                yield return Tap(Key.E);yield return Film(1.2f);Assert.IsTrue(GunAway,"the gun is put away to fill the flask");
                yield return Film(3.3f);yield return Film(.6f);Assert.IsTrue(GunInHand,"…and back in hand afterwards");
                Log("múc nước");Assert.AreEqual(0,m.Bag.Count(ForestInventory.EmptyFlask));Assert.AreEqual(filling,m.Bag.Count(ForestInventory.SaltFlask),"every empty flask comes up salt");

                // 6. Salt water: a little, then thirst drains faster.
                caption.text="Uống nước mặn: +15 nước nhưng 2 phút sau khát nhanh gấp 2";
                float t0=m.Vitals.Model.Thirst;Assert.IsTrue(m.Bag.UseItem(ForestInventory.SaltFlask));yield return Film(3);
                Log("uống nước mặn");Assert.AreEqual(t0+15,m.Vitals.Model.Thirst,1.5f);Assert.Greater(m.Vitals.Model.SaltSeconds,100f,"salt makes thirst drain faster for a while");

                // 7. Wild greens along the river.
                Assert.Greater(m.RiverBushCount,0);
                var bush=m.RiverBushPositions.OrderBy(p=>Vector3.Distance(p,m.Player.position)).First();
                var bushFoot=Ground(bush+Vector3.ProjectOnPlane(m.Player.position-bush,Vector3.up).normalized*1.1f);
                Place(Approach(bushFoot,8),bush);yield return Film(.3f);
                caption.text="Bụi rau dại mọc ven sông · [E] Hái rau dại";
                yield return Walk(bushFoot,false,.4f);lookDir=Vector3.ProjectOnPlane(bush-m.Player.position,Vector3.up).normalized;
                var side=Vector3.Cross(Vector3.up,lookDir);heldEye=Vector3.Lerp(m.Player.position,bush,.5f)+side*3.2f-lookDir*.6f+Vector3.up*1.7f;heldFocus=Vector3.Lerp(m.Player.position,bush,.65f)+Vector3.up*.45f;   // from the side: Nam and the bush
                yield return Film(2);
                int greens=m.Bag.Count("wild_greens");caption.text="[E]: cất súng rồi hái rau dại";yield return Tap(Key.E);yield return Film(1.2f);Assert.IsTrue(GunAway,"the gun is put away to pick greens");yield return Film(3.6f);
                Log("hái rau");Assert.Greater(m.Bag.Count("wild_greens"),greens,"[E] picks greens");
                caption.text="Bụi đã hái thấp xuống rồi mọc lại sau 4 phút · Rau dại +10 no, +8 nước";yield return Film(2.5f);
                heldEye=heldFocus=null;

                // 8. Filter salt water at the bench.
                Place(Approach(benchFront,7),benchFront);yield return Film(.3f);
                caption.text="Về bàn chế tạo lọc nước mặn thành nước ngọt";
                yield return Walk(benchFront,false);lookDir=Vector3.ProjectOnPlane(bench.position-m.Player.position,Vector3.up).normalized;
                yield return Tap(Key.E);Assert.AreEqual(4,m.Panel,"[E] opens the bench");
                m.CharacterHud.SelectBenchRecipe(Map01Inventory.FreshWaterRecipe);
                caption.text="Công thức “Lọc nước ngọt”: 1 bi đông nước mặn → 1 bi đông nước ngọt, 5 giây ở bàn";yield return Film(2.5f);
                int freshBefore=m.Bag.Count(ForestInventory.FreshFlask);
                Assert.IsTrue(m.Bag.TryCraft(Map01Inventory.FreshWaterRecipe),"the bench filters salt water");yield return Film(6.5f);
                Log("lọc nước");Assert.AreEqual(freshBefore+1,m.Bag.Count(ForestInventory.FreshFlask),"one fresh flask out");
                m.CloseGameplayPanel();yield return Film(.5f);

                // 9. Supper.
                caption.text="Bữa cơm với gia đình chị Lành (đêm 1): hồi đầy no và nước";
                m.Vitals.Model.Restore(new VitalsState{stamina=m.Vitals.Model.StaminaMax,hunger=18,thirst=22});yield return Film(2);
                typeof(Map02Mission).GetMethod("OnSurvivalTask",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(m,new object[]{Map02Mission.SupperTask});yield return Film(3);
                Log("bữa cơm");Assert.AreEqual(m.Vitals.Model.HungerMax,m.Vitals.Model.Hunger,1);Assert.AreEqual(m.Vitals.Model.ThirstMax,m.Vitals.Model.Thirst,1);
                caption.text="Hết demo";yield return Film(1);
                capture.End();
            }
            finally
            {
                capture?.End();if(capture!=null)Object.Destroy(capture.gameObject);
                if(keyboard!=null){Keys();InputSystem.RemoveDevice(keyboard);}
                Time.captureFramerate=0;rig?.ClearCinematicView();c.Cancel();RestoreInputRouting(routing);
            }
            yield return new ExitPlayMode();
        }
    }
}
