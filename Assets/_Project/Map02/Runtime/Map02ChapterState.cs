using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>
    /// One task of the chapter as Map02ChapterDefinition lists it: id, title, kind, site and scene, the phase it
    /// belongs to, and how many times or how long it takes.
    /// </summary>
    [Serializable] public sealed class Map02ChapterTask
    {
        public string id,title,kind,site,scene,purpose;
        public int phase,count=1;
        public float seconds=3;
        public string[] requires;
    }
    [Serializable] public sealed class Map02ChapterDefinition
    {
        public int version;
        public Map02ChapterTask[] tasks;
        public Map02DialogueCatalog.Entry[] entries;
        static Map02ChapterDefinition cached;
        public static Map02ChapterDefinition Load()=>cached??=JsonUtility.FromJson<Map02ChapterDefinition>(Resources.Load<TextAsset>("Story/Map02Chapter").text);
        public Map02ChapterTask Find(string id)=>tasks.FirstOrDefault(t=>t.id==id);
        public Map02DialogueCatalog.Entry[] Lines(string scene)=>entries.Where(e=>e.conversation=="m2v3_"+scene).ToArray();
    }
    [Serializable] public sealed class Map02ChapterState
    {
        public Map02DayOneState dayOne=new Map02DayOneState();
        public int version=3,phase,evacuation,patrolWarnings,storedRounds;
        public bool scoutPistolIssued,scoutWarningHeard;
        public bool scoutExtraMagazineIssued;
        public int scoutAmbushSpawned,scoutAmbushPlanVersion;
        public bool scoutAmbushPassedBridge;
        public bool scoutRescueOriginSet,scoutAmbushStarted;
        public Vector3 scoutRescueOrigin;
        public List<Vector3> scoutAmbushPoints=new List<Vector3>();
        public bool TryStartScoutAmbush(Vector3 position)
        {
            if(!scoutRescueOriginSet)return false;
            if(Vector3.ProjectOnPlane(position-scoutRescueOrigin,Vector3.up).sqrMagnitude>=16)scoutAmbushStarted=true;
            return scoutAmbushStarted;
        }
        // Additive version 3 fields: older completed tasks stay completed.
        public int wireStage; // 0 in store, 1 carried, 2 delivered
        public float patrolScanSeconds;
        public int nightPatrolSeed,nightPatrolCycle;
        public float patrolFocusSeconds;
        public bool patrolWarningHidden;
        public Vector3 patrolFocusDirection;
        public int night2GuidanceStage;
        /// <summary>The day or night (phase) whose supplies Nam last took from the bench by the straw cart; -1 none yet.
        /// One lot a phase, never saved up.</summary>
        public int supplyPhase=-1;
        public bool night2ChainCuePlayed;
        public bool night2HatchOpen,night2InsideStore;
        public bool night2ReachedStore;
        public bool night2ObservationCheckpointReached;
        public bool night2StoreLootInitialized;
        public int night2StoreLootOrder,night2StoreLootMask;
        // A defeated unit may not be part of the checkpoint's wave yet.
        public List<string> collectedDrops = new List<string>();
        public void RememberDrop(string id)
        {
            collectedDrops ??= new List<string>();
            if (!string.IsNullOrEmpty(id) && !collectedDrops.Contains(id)) collectedDrops.Add(id);
        }
        public int StoreLootKind(int box)
        {
            if(box<0||box>=3)throw new System.ArgumentOutOfRangeException(nameof(box));
            return (night2StoreLootOrder%3+(night2StoreLootOrder>=3?3-box:box))%3;
        }
        public bool StoreLootTaken(int box)=>box>=0&&box<3&&(night2StoreLootMask&(1<<box))!=0;
        public bool TryClaimStoreLoot(int box)
        {
            if(!night2StoreLootInitialized||box<0||box>=3||StoreLootTaken(box))return false;
            night2StoreLootMask|=1<<box;return true;
        }
        public int nightPatrolHealthVersion;
        public float villageDaySeconds; public bool villagePlanePlayed;
        public List<string> night2RouteVisited=new List<string>();
        // 0: choosing; 1: field; 2: river; 3: village. Old four-stop saves start at the new briefing.
        public bool night2EvacuationStarted,night2FieldObserved;
        public int night2EvacuationChoice,night2RejectedRoutes;
        public float night2EvacuationPatrolClock;
        public float night2EvacuationSideSweepSeconds;
        public bool night2EvacuationPatrolAtEnd;
        public bool night2EvacuationPatrolTriggered;
        public int night2EvacuationPatrolVersion,night2EvacuationPatrolDirection=1;
        public bool SelectEvacuationRoute(int choice)
        {
            if(!Available(Map02ChapterDefinition.Load().Find("N2_04"))||!night2EvacuationStarted||choice<1||choice>3||
                (night2RejectedRoutes&(1<<(choice-1)))!=0)return false;
            night2EvacuationChoice=choice;return true;
        }
        public bool CanReportEvacuationRoute=>Available(Map02ChapterDefinition.Load().Find("N2_04"))&&night2EvacuationStarted&&
            night2EvacuationChoice>=1&&night2EvacuationChoice<=3&&(night2EvacuationChoice!=1||night2FieldObserved);
        public bool ResolveEvacuationReport()
        {
            if(!CanReportEvacuationRoute)return false;
            if(night2EvacuationChoice==3)return Complete("N2_04");
            night2RejectedRoutes|=1<<(night2EvacuationChoice-1);night2EvacuationChoice=0;return true;
        }
        public bool PatrolRouteActive=>phase==3&&Done("N2_02")&&!Done("N2_05");
        public bool TakeWire()
        {
            if(!Available(Map02ChapterDefinition.Load().Find("D2_05"))||wireStage!=0||!string.IsNullOrEmpty(carry))return false;
            wireStage=1;activeTask=trackedTask=carry="D2_05";return true;
        }
        public bool DeliverWire()
        {
            if(wireStage!=1||carry!="D2_05"||activeTask!="D2_05")return false;
            return Complete("D2_05");
        }
        public void ResetPatrolRoute()
        {
            if(!PatrolRouteActive)return;
            completed.RemoveAll(id=>id=="N2_03"||id=="N2_04");
            introduced.RemoveAll(id=>id=="N2_03"||id=="N2_04"||id=="N2_05");
            activeTask=carry=null;trackedTask="N2_03";taskProgress=0;workCount=0;
            patrolWarnings=0;patrolScanSeconds=patrolFocusSeconds=0;patrolFocusDirection=Vector3.zero;night2GuidanceStage=1;night2ChainCuePlayed=false;night2HatchOpen=night2InsideStore=night2ReachedStore=false;night2RouteVisited.Clear();
            patrolWarningHidden=false;
            night2EvacuationStarted=night2FieldObserved=false;night2EvacuationChoice=night2RejectedRoutes=0;night2EvacuationPatrolClock=0;
            night2EvacuationPatrolAtEnd=false;
            night2EvacuationPatrolTriggered=false;night2EvacuationPatrolVersion=0;night2EvacuationPatrolDirection=1;
            night2EvacuationSideSweepSeconds=0;
        }
        public List<string> introduced=new List<string>();
        public List<string> completed=new List<string>();
        public List<Counter> counts=new List<Counter>();
        [Serializable] public sealed class Counter {public string id;public int count;}
        public int Count(string id)=>counts.FirstOrDefault(c=>c.id==id)?.count??0;
        public int Increment(string id){var c=counts.FirstOrDefault(x=>x.id==id);if(c==null){c=new Counter{id=id};counts.Add(c);}return ++c.count;}
        public List<string> combatGroups=new List<string>();
        public List<UnitSnapshot> enemies=new List<UnitSnapshot>();
        public string activeTask,carry,trackedTask;
        [Serializable] public sealed class ActorSnapshot {public string role;public Vector3 position;}
        public List<ActorSnapshot> actors=new List<ActorSnapshot>();
        public Map02ChapterTask TrackedTask
        {
            get
            {
                var def=Map02ChapterDefinition.Load();var active=def.Find(activeTask);
                if(Available(active)&&(!string.IsNullOrEmpty(carry)||active.kind=="defend"||active.kind=="coverFire"||active.kind=="escortHung"||active.kind=="escortScout"||active.kind=="patrolHung"||active.kind.StartsWith("rescue")))return active;
                var tracked=def.Find(trackedTask);if(Available(tracked))return tracked;
                tracked=AvailableTasks.FirstOrDefault();trackedTask=tracked?.id;return tracked;
            }
        }
        public bool Track(string id){var task=Map02ChapterDefinition.Load().Find(id);if(!Available(task))return false;var active=Map02ChapterDefinition.Load().Find(activeTask);if(Available(active)&&active.id!=id&&(!string.IsNullOrEmpty(carry)||active.kind=="defend"||active.kind=="coverFire"||active.kind=="escortHung"||active.kind=="escortScout"||active.kind=="patrolHung"||active.kind.StartsWith("rescue")))return false;trackedTask=id;return true;}
        public float taskProgress;
        /// <summary>Seconds of the cover fire (N3_08) so far; taskProgress is then Hùng's share of the ditch.</summary>
        public float coverClock;
        /// <summary>Waves of the tank's escort Nam has cleared in the cover fire (N3_08).</summary>
        public int coverWave;
        public int workCount;
        public bool wounded,hungDead,radioTransferred,tankDestroyed,artilleryFired,finished,gearStored;
        /// <summary>Nam's shoulder has been dressed with a medkit: it no longer bleeds.</summary>
        public bool bandaged;
        [Serializable] public sealed class UnitSnapshot {public string id,group;public Vector3 position;public float health;public bool looted;}
        public bool Done(string id)=>completed.Contains(id);
        public bool Available(Map02ChapterTask t)=>t!=null&&!finished&&t.phase==phase&&!Done(t.id)&&(t.requires??Array.Empty<string>()).All(Done);
        public IEnumerable<Map02ChapterTask> AvailableTasks=>Map02ChapterDefinition.Load().tasks.Where(Available);
        public bool Complete(string id)
        {
            var t=Map02ChapterDefinition.Load().Find(id);
            if(!Available(t))return false;
            completed.Add(id);activeTask=null;taskProgress=0;coverClock=0;coverWave=0;workCount=0;carry=null;
            if(id=="D2_05")wireStage=2;
            if(id=="N3_04")evacuation=60;
            if(id=="N3_05A")evacuation=70;if(id=="N3_05B")evacuation=80;if(id=="N3_05C")evacuation=90;
            if(id=="N3_WOUND")wounded=true;
            if(id=="N3_07")radioTransferred=true;
            if(id=="N3_09"){hungDead=tankDestroyed=artilleryFired=true;evacuation=100;}
            if(id=="DAWN")finished=true;
            while(phase<6&&Map02ChapterDefinition.Load().tasks.Where(q=>q.phase==phase).All(q=>Done(q.id)))phase++;
            return true;
        }
        public void Validate()
        {
            dayOne??=new Map02DayOneState();dayOne.Validate();
            var def=Map02ChapterDefinition.Load();
            if(completed==null||enemies==null||combatGroups==null)throw new System.IO.InvalidDataException("Dữ liệu Map 2 bị thiếu.");
            actors??=new List<ActorSnapshot>();
            if(scoutAmbushSpawned<0||scoutAmbushSpawned>5)throw new System.IO.InvalidDataException("Tốp phục kích dìu Tâm không hợp lệ.");
            scoutAmbushPoints??=new List<Vector3>();
            if((scoutAmbushPoints.Count!=0&&scoutAmbushPoints.Count!=5)||scoutAmbushPoints.Any(p=>!float.IsFinite(p.x)||!float.IsFinite(p.y)||!float.IsFinite(p.z)))throw new System.IO.InvalidDataException("Các điểm phục kích dìu Tâm không hợp lệ.");
            if(!float.IsFinite(scoutRescueOrigin.x)||!float.IsFinite(scoutRescueOrigin.y)||!float.IsFinite(scoutRescueOrigin.z))throw new System.IO.InvalidDataException("Điểm đón Tâm không hợp lệ.");
            night2RouteVisited??=new List<string>();
            if(!float.IsFinite(night2EvacuationSideSweepSeconds)||night2EvacuationSideSweepSeconds<0||night2EvacuationSideSweepSeconds>6.01f)
                throw new System.IO.InvalidDataException("Nhịp quét bên hông đường ruộng không hợp lệ.");
            if(night2EvacuationPatrolVersion<0||night2EvacuationPatrolVersion>1||
                night2EvacuationPatrolVersion==1&&(night2EvacuationPatrolDirection!=1&&night2EvacuationPatrolDirection!=-1||night2EvacuationPatrolClock>3.01f))
                throw new System.IO.InvalidDataException("Trạng thái tuần tra qua lại đường ruộng không hợp lệ.");
            if(night2EvacuationChoice<0||night2EvacuationChoice>3||night2RejectedRoutes<0||night2RejectedRoutes>3||
                !float.IsFinite(night2EvacuationPatrolClock)||night2EvacuationPatrolClock<0||
                night2EvacuationStarted&&!Done("N2_03")||!night2EvacuationStarted&&(night2EvacuationChoice!=0||night2RejectedRoutes!=0||night2FieldObserved)||
                night2EvacuationChoice>0&&(night2RejectedRoutes&(1<<(night2EvacuationChoice-1)))!=0)
                throw new System.IO.InvalidDataException("Trạng thái chọn đường sơ tán Đêm 2 không hợp lệ.");
            if(night2StoreLootOrder<0||night2StoreLootOrder>=6||night2StoreLootMask<0||night2StoreLootMask>7||!night2StoreLootInitialized&&night2StoreLootMask!=0)
                throw new System.IO.InvalidDataException("Trạng thái hộp vật tư trong hầm kho không hợp lệ.");
            if(night2InsideStore&&(!night2HatchOpen||!Done("N2_02")))throw new System.IO.InvalidDataException("Trạng thái vào hầm không khớp nắp hầm và nhiệm vụ quan sát.");
            if(night2GuidanceStage<0||night2GuidanceStage>7||!float.IsFinite(patrolFocusSeconds)||patrolFocusSeconds<0||patrolFocusSeconds>3.01f||
                !float.IsFinite(patrolFocusDirection.x)||!float.IsFinite(patrolFocusDirection.y)||!float.IsFinite(patrolFocusDirection.z))
                throw new System.IO.InvalidDataException("Trạng thái đèn và hướng dẫn bộ đàm Đêm 2 không hợp lệ.");
            if(Done("N2_02")&&night2GuidanceStage==0)night2GuidanceStage=night2ChainCuePlayed?7:1;
            if(wireStage<0||wireStage>2||patrolWarnings<0||patrolWarnings>2||!float.IsFinite(patrolScanSeconds)||patrolScanSeconds<0||
                night2RouteVisited.Any(string.IsNullOrWhiteSpace)||night2RouteVisited.Distinct().Count()!=night2RouteVisited.Count)
                throw new System.IO.InvalidDataException("Trạng thái tuyến Ngày 2 / Đêm 2 không hợp lệ.");
            if(Done("D2_05"))wireStage=2; // Missing fields in old version 3 saves.
            else if(wireStage==2||wireStage==1&&(activeTask!="D2_05"||carry!="D2_05"||!Available(def.Find("D2_05"))))
                throw new System.IO.InvalidDataException("Cuộn dây ăng-ten không khớp tiến trình.");
            if(actors.Any(a=>a==null||string.IsNullOrEmpty(a.role)||!float.IsFinite(a.position.x)||!float.IsFinite(a.position.y)||!float.IsFinite(a.position.z))||actors.Select(a=>a.role).Distinct().Count()!=actors.Count)throw new System.IO.InvalidDataException("Vị trí nhân vật Map 2 không hợp lệ.");
            if(counts==null||counts.Any(c=>c==null||def.Find(c.id)==null||c.count<0||c.count>def.Find(c.id).count)||counts.Select(c=>c.id).Distinct().Count()!=counts.Count)throw new System.IO.InvalidDataException("Số lượt thao tác Map 2 không hợp lệ.");
            if(completed.Any(id=>def.Find(id)==null))throw new System.IO.InvalidDataException("Nhiệm vụ Map 2 không tồn tại.");
            if(def.tasks.Any(t=>t.phase<phase&&!Done(t.id))||completed.Any(id=>def.Find(id).phase>phase))throw new System.IO.InvalidDataException("Ngày đêm không khớp các nhiệm vụ đã làm.");
            if(version!=3||phase<0||phase>6||completed==null||enemies==null||combatGroups==null||completed.Distinct().Count()!=completed.Count||
                completed.Any(id=>def.Find(id)==null)||completed.Any(id=>(def.Find(id).requires??Array.Empty<string>()).Any(pre=>!Done(pre)))||
                enemies.Any(e=>e==null||string.IsNullOrEmpty(e.id)||e.health<0||!float.IsFinite(e.health))||enemies.Select(e=>e.id).Distinct().Count()!=enemies.Count||
                workCount<0||!float.IsFinite(taskProgress)||taskProgress<0||!float.IsFinite(coverClock)||coverClock<0||coverWave<0||evacuation<0||evacuation>100||
                (hungDead&&!Done("N3_09"))||(finished&&!Done("DAWN")))throw new System.IO.InvalidDataException("Tiến trình ba ngày đêm Map 2 không hợp lệ.");
        }
        public static string PhaseName(int p)=>new[]{"NGÀY 1 · CÓ CHỖ NGHỈ CHÂN","ĐÊM 1 · BUỔI TRỰC CHUNG","NGÀY 2 · NGƯỜI CHƯA TRỞ VỀ","ĐÊM 2 · GIỮ MỘT KHOẢNG YÊN","NGÀY 3 · LO CHO NGƯỜI Ở LẠI","ĐÊM 3 · KHÔNG KỊP TRỞ TAY","BÌNH MINH · CHỖ TRỰC CÒN TRỐNG"}[Mathf.Clamp(p,0,6)];
        public string Objective=>finished?"Ta giữ được làng. Người dân an toàn. Một chỗ trực bên Nam còn trống.":string.Join("\n",AvailableTasks.Select(t=>"• "+t.title));
        // Old saves preserve the player's chapter position rather than restarting their inventory.
        public static Map02ChapterState Migrate(Map02WorldState old)
        {
            var s=new Map02ChapterState();int last=old.story.stage switch {
                Map02Stage.Contact=>-1,Map02Stage.VillageHelp=>0,Map02Stage.MissingScout=>9,
                Map02Stage.QuietPreparation=>21,Map02Stage.Encirclement=>27,Map02Stage.HoldLanes=>30,
                Map02Stage.RescueFamilies=>31,Map02Stage.Breakout=>35,Map02Stage.Departure=>41,
                Map02Stage.Reception=>41,Map02Stage.Complete=>42,_=>-1};
            foreach(var t in Map02ChapterDefinition.Load().tasks.Take(last+1))s.Complete(t.id);
            return s;
        }
    }
}
