using System.Linq;
using ShadowVale.Gameplay.Combat;
using UnityEngine;
namespace ShadowVale.Map01
{
    public sealed partial class Map02ChapterDirector
    {
        public Map02ChapterTask TrackedTask=>State.TrackedTask;
        public Map02ObjectiveObject TrackedMarker=>TrackedTask!=null&&markers.TryGetValue(TrackedTask.id,out var mark)?mark:null;
        public bool Track(string id)=>State.Track(id);
        public string RequiredObservationReminder=>State.phase==3&&!State.Done("N2_01")
            ?!State.night2ObservationCheckpointReached?"CẦN TRINH SÁT BẰNG ỐNG NHÒM · Tới ghim quan sát ở đầu cầu, sau đó giữ [F] nhìn tổ tuần tra đủ 2 giây."
            :"CẦN TRINH SÁT BẰNG ỐNG NHÒM · Giữ [F], nhìn rõ tổ tuần tra trong 40 m đủ 2 giây. Quan sát và báo bộ đàm xong mới vào kho."
            :null;
        void DrawRequiredObservationReminder()
        {
            var text=RequiredObservationReminder;
            if(string.IsNullOrEmpty(text)||binocular||Busy||Mission.Panel!=0||ForestMenu.Visible)return;
            int split=text.IndexOf(" · ");if(split>=0)text=text.Substring(split+3);
            float h=HudNotice.Height(720,text);int depth=GUI.depth;GUI.depth=-20;
            HudNotice.Card(new Rect(440,116,720,h),HudNotice.Tone.Info,"QUAN SÁT TỔ TUẦN TRA",text,"GIỮ F");GUI.depth=depth;
        }
        public string Purpose=>TrackedTask?.purpose??"";
        public string Instruction
        {
            get
            {
                var t=TrackedTask;if(t==null)return State.Objective;
                EnsureDayState();var dayText=DayInstruction(t);if(dayText!=null)return dayText;
                int n=State.Count(t.id);
                if(t.id=="D1_01")return "Tới chốt đầu làng gặp anh Lực, nhấn E đối mật khẩu. Ghim vàng chỉ đúng người cần gặp.";
                if(t.id=="D1_03")return "Đến nhà chị Lành, nhấn E trao thuốc cho ông Sáu. Việc này, cất thùng và sửa bến có thể làm theo thứ tự tùy ý.";
                if(t.id=="D1_06")return "Ba việc đã xong. Gặp anh Thành và nhấn E báo cáo để chuyển sang Đêm 1.";
                if(t.id=="N1_01")return "Tới hiên nhà chị Lành, nhấn E ngồi ăn cùng Hùng. Sau bữa cơm mới bắt đầu ca gác.";
                if(t.id=="N1_04")return "Tới chiếu nghỉ, nhấn E đổi ca. Cảnh nghỉ kết thúc mới sang Ngày 2.";
                if(t.id=="N2_01")return !State.night2ObservationCheckpointReached?"Đi qua ghim quan sát ở đầu cầu trước. Sau đó chọn chỗ nhìn tổ tuần tra trong bán kính 40 m, giữ F quan sát đủ 2 giây. Chưa quan sát xong sẽ chưa thực hiện được nhiệm vụ tiếp theo.":$"Đã qua checkpoint. Chọn vị trí bất kỳ cách tổ tuần tra tối đa 40 m, giữ F và nhìn rõ tổ tuần tra đủ 2 giây ({Mathf.Clamp01(observed/t.seconds)*100:0}%). Z nằm tránh đèn quét. Quan sát và báo bộ đàm xong mới vào kho.";
                if(t.id=="N2_02")return "Tại đầu cầu, nhấn E báo bộ đàm rồi men bờ mương phía ruộng đến kho.";
                if(t.id=="N2_03"&&NightPatrolScriptedApproach)return "Men bờ mương tới nắp hầm. Súng và đòn dao bị khóa. Nhấn Z nằm khi thấy dấu ?; tổ tuần tra chỉ cảnh báo một lần.";
                if(t.id=="N2_03")return UndergroundStore?.Inside==true?"Tới kệ vật tư ở ghim vàng, nhấn E kiểm tra kho. Tới chân thang, Space bám thang · W lên / S xuống.":"Men bờ mương tới nắp hầm. E mở nắp, tới điểm cạnh miệng hầm và nhấn Ctrl bám thang xuống · Space bám thang lên · W lên / S xuống. Không thể nhảy xuống.";
                if(t.kind=="inspectRoute")return EvacuationInstruction;
                if(t.id=="D2_03")return "Theo lối lúa bị giẫm từ cầu tới khoảng trống. Tâm nằm bị thương tại ghim vàng; đến gần, nhấn E để giúp.";
                if(t.kind=="inspectDoor")return "Tới ghim trước nắp hầm kho kín, nhìn vào chốt rồi nhấn E kiểm tra. Đến gần thôi chưa tính hoàn tất.";
                if(t.kind=="wire")return State.wireStage==1?"Đang mang cuộn dây và ăng-ten. Tới trạm ở ghim vàng, nhấn E giao cho Hùng.":"Tới kho kín ở ghim vàng, nhấn E lấy cuộn dây và ăng-ten.";
                if(t.kind=="carry")return !string.IsNullOrEmpty(State.carry)?$"Đang mang thùng {n+1}/{t.count}. Tới ghim vàng rồi nhấn E để đặt.":$"Đã chuyển {n}/{t.count}. Tới ghim vàng, nhấn E nhận thùng tiếp theo.";
                if(ScoutEscortActive)
                {
                    if(!State.scoutAmbushStarted)return $"Dìu Tâm về chốt · 1,8 m/s · K54 · H hồi máu. Đi ra ngoài bán kính 4 m quanh điểm đón Tâm (còn {Mathf.Max(0,4-Vector3.ProjectOnPlane(Mission.Player.position-State.scoutRescueOrigin,Vector3.up).magnitude):0.0} m).";
                    if(State.scoutAmbushPassedBridge)return "Đã lên cầu. Dìu Tâm về gặp anh Thành tại chốt · H hồi máu.";
                    return $"Dìu Tâm về chốt · 1,8 m/s · K54 · H hồi máu. Còn {Mathf.Max(0,ScoutAmbushRemaining)}/5 địch ở hai bờ ruộng trước cầu.";
                }
                if(escort!=null)
                {
                    var person=Companion;float distance=Vector3.Distance(person.transform.position,Mission.Player.position);
                    return $"Dẫn {(secondaryEscort!=null?"ông Sáu và chị Lành":escort.role)} tới ghim vàng. Người đi cùng đang theo sau, cách {distance:0} m.";
                }
                if(t.kind=="escortHung"||t.kind=="escortScout"||t.kind=="patrolHung"||t.kind.StartsWith("rescue"))return "Tới ghim vàng, nhấn E đón người trước khi dẫn tới nơi an toàn.";
                if(t.kind=="families")return $"Đã dặn {n}/{t.count} hộ. Tới nhà được đánh dấu, nhấn E nói chuyện.";
                if(t.kind=="binocular")return $"Tới đầu cầu, nhìn về NAM rồi chếch trái ra cánh đồng: tổ 3 lính ở xa cầu khoảng {Vector3.Distance(sites["bridge"].position,NightPatrolPosition):0} m. Giữ F, nhìn người cầm đèn 2 giây. Một vòng quét {Layout.patrolSweepSeconds:0} giây. Tiến độ {Mathf.Clamp01(observed/t.seconds)*100:0}%.";
                if(t.kind=="crawl")return "Đi khom tới chỗ nấp của anh Lực ở ghim vàng. Không cần nhấn E.";
                if(t.kind=="defend")
                {
                    if(State.activeTask!=t.id)return "Tới khu vực ghim vàng để giữ ngõ cho dân qua.";
                    int pressing=SoldiersPressing(t.id);
                    if(!State.combatGroups.Contains(t.id))return $"Sơ tán {Evacuation}% · Địch đang tiến vào ngõ. Giữ khu vực ghim vàng.";
                    if(Vector3.Distance(Mission.Player.position,markers[t.id].transform.position)>12)return $"Sơ tán {Evacuation}% · Trở lại ngõ để che cho dân.";
                    if(pressing>0)return $"Sơ tán {Evacuation}% · Còn {pressing} lính chặn ngõ. Dân đi chậm khi còn địch.";
                    if(State.taskProgress>=1)return $"Sơ tán {Evacuation}% · Đợt địch tiếp theo đang tới.";
                    return $"Sơ tán {Evacuation}% · Ngõ đang trống. Giữ vị trí cho dân qua.";
                }
                if(t.kind=="coverFire")
                {
                    if(State.activeTask!=t.id)return "Tới bờ đất, nhấn E để yểm trợ Hùng.";
                    return CoverFocusActive?$"Hạ {EscortStanding} lính viền đỏ · còn {CoverFocusLeft:0.0} giây.":$"Hùng đang bò tới xe tăng · {Mathf.Clamp01(State.taskProgress)*100:0}% quãng đường. Giữ vị trí, bật ngắm và chờ lính nhô ra sau xe tăng.";
                }
                if(IsPatch(t))return $"E bắt đầu vá · đã xong {n}/{t.count} thuyền. Bấm chuột vào chỗ rò khi vòng ngoài thu khít; càng chuẩn càng nhanh xong.";
                if(t.kind=="repair")return $"E bắt đầu sửa · đã xong {n}/{t.count} phần. Nhấn Space đúng nhịp; sai được thử lại.";
                if(t.kind=="antenna")return "E leo thang lên cây dừa · W lên / S xuống · A/D chỉnh hướng · giữ Space cột ăng-ten sau khi tín hiệu ổn định 2 giây.";
                if(t.kind=="demolition")return CrateInstruction(t);
                if(t.kind=="clear")return "E bắt đầu · giữ Space để thao tác, Esc hủy.";
                if(t.kind=="reach")return "Đi tới ghim vàng. Tự xác nhận khi vào đúng khu vực.";
                if(t.id=="N3_07")return "Về bờ đất cạnh bến, chỗ Hùng giữ máy.";
                return "Tới ghim vàng, nhấn E để nói chuyện hoặc tương tác.";
            }
        }
        public Map02ChapterActor Companion=>escort==null&&State.activeTask=="N3_08"?roles["Hùng"]:secondaryEscort!=null&&escort!=null&&Vector3.Distance(secondaryEscort.transform.position,Mission.Player.position)>Vector3.Distance(escort.transform.position,Mission.Player.position)?secondaryEscort:escort;
        // Tâm's paired escort keeps the K54 available; Hùng's earlier escort occupies both hands; covering Hùng (N3_08) is shooting.
        public bool CompanionLocksGear=>ScoutEscortActive||Companion!=null&&Companion.role!="Tâm"&&!CoverFireActive;
        bool LeadingWounded=>escort!=null&&State.phase<4&&escort.role!="Tâm";
        public bool ShowInteractPrompt(Map02ObjectiveObject marker)
        {
            var task=Map02ChapterDefinition.Load().Find(marker.chapterId);if(task==null)return true;
            if(task.kind=="reach"||task.kind=="crawl"||task.kind=="binocular")return false;
            if(task.kind=="inspectRoute")return evacuationConfigured&&UndergroundStore?.Inside!=true&&State.night2EvacuationChoice!=1;
            if(task.id=="N3_WOUND"||task.id=="N3_07"||task.id=="N3_09"||task.kind=="defend")return false; // Run on their own.
            return State.activeTask!=task.id||!(escort!=null||task.kind=="defend"||task.kind=="coverFire");
        }
        bool ObservationVisible(Camera cam,Vector3 target)
        {
            foreach(var point in new[]{target,target+Vector3.right*2,target+Vector3.left*2})
            {
                var ray=point-cam.transform.position;
                if(!Physics.RaycastAll(cam.transform.position,ray.normalized,ray.magnitude-.2f,~0,QueryTriggerInteraction.Ignore).Any(h=>!h.transform.IsChildOf(Mission.Player)&&h.transform!=Mission.Player&&h.collider.GetComponentInParent<Health>()==null))return true;
            }
            return false;
        }
        public string Prompt(Map02ChapterTask t)
        {
            int n=State.Count(t.id);
            if(t.kind=="inspectRoute")return EvacuationPrompt;
            if(t.id=="N2_03")return UndergroundStore?.Inside==true?"Kiểm tra kệ vật tư trong hầm":"Mở nắp hầm kho · Ctrl để xuống";
            if(t.id=="D2_03")return "Giúp Tâm — trinh sát bị thương";
            if(t.id=="D1_04"&&n>=3)return "Sắp xếp ba thùng vào kho kín";
            if(t.kind=="inspectDoor")return "Kiểm tra chốt cửa hầm còn kín";
            if(t.kind=="wire")return State.wireStage==1?"Giao cuộn dây và ăng-ten cho Hùng":"Lấy cuộn dây và ăng-ten trong kho kín";
            if(t.kind=="carry")return !string.IsNullOrEmpty(State.carry)&&State.activeTask==t.id?$"Đặt thùng {n+1}/{t.count} tại {(t.id=="D1_04"?"kho kín":"chỗ trú bến nam")}":$"Nhận thùng {n+1}/{t.count} tại {(t.id=="D1_04"?"bến cập":"kho kín")}";
            if(t.kind=="families")return $"Dặn dò hộ dân {n+1}/{t.count}";
            if(t.kind=="demolition")return CratePrompt(t);
            if(escort!=null&&State.activeTask==t.id)return $"Dẫn {escort.role} tới {(t.kind.StartsWith("rescue")?"bến nam":t.kind=="escortScout"?"chỗ anh Thành":t.kind=="escortHung"?"nhà chị Lành":t.site=="gate"?"chốt đầu làng":t.site=="rest"?"chỗ nghỉ":"chốt bờ tre")}";
            return t.title;
        }
    }
}
