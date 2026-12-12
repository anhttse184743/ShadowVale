using UnityEngine;
namespace ShadowVale.Map01
{
    public sealed partial class Map02ChapterDirector
    {
        // D1_03 (plan P5, group B, 2026-10-25): chuyen_dong/blender_scripts/map2_ongsau_nhanthuoc_mixamo.py. Ông Sáu coughs
        // and speaks from the inner room; Nam, turned to chị Lành 0.70 m off, holds the packet out at his chest in both hands
        // as he answers, she takes it from under with both hands and draws it in. The hand-over clock starts with Nam's line.
        const float HandOverLetGo=3.3f,HandOverEnd=4.6f,HandOverGap=.70f,PacketWidth=.15f,PacketHeight=.09f;
        float medicineStart=-1;
        bool HandOverMocap=>DayClip("NamTraoThuoc")!=null&&DayClip("LanhNhanThuoc")!=null;
        bool MedicineHolding=>sceneTask?.id=="D1_03"&&HandOverMocap&&(medicineStart<0||sceneClock<medicineStart+HandOverEnd);
        void StageHandOver()
        {
            medicineStart=-1;if(!HandOverMocap)return;var lanh=roles["Chị Lành"];var nam=Mission.Player;
            var toward=Vector3.ProjectOnPlane(lanh.transform.position-nam.position,Vector3.up);if(toward.sqrMagnitude<.01f)toward=nam.forward;toward.Normalize();
            nam.rotation=Quaternion.LookRotation(toward);lanh.StopAt(nam.position+toward*HandOverGap);lanh.transform.rotation=Quaternion.LookRotation(-toward);
        }
        /// <summary>Side on to the two of them as he holds it out and she takes it.</summary>
        void HandOverShot(out Vector3 eye,out Vector3 focus)
        {
            var nam=Mission.Player;var mid=(nam.position+roles["Chị Lành"].transform.position)*.5f;focus=mid+Vector3.up*1.2f;eye=focus+nam.right*2.3f+Vector3.up*.25f;
        }
        void SampleHandOver()
        {
            var lanh=roles["Chị Lành"];if(medicineStart<0&&lines!=null&&lines[lineIndex].speaker=="Nam")medicineStart=sceneClock;
            float t=medicineStart<0?0:sceneClock-medicineStart;
            namPose?.Sample(medicineStart<0?namCalmIdle:DayClip("NamTraoThuoc"),t,false);lanh.SamplePerformance(DayClip("LanhNhanThuoc"),t,false);lanh.GroundPerformance(lanh.transform.position.y);
            // Unity's humanoid retarget leaves the hands some centimetres off where Blender had them, and the take has no finger keys,
            // so the packet leads (0.44 m before him at 1.34 m, as low as her short arms reach, then in to her chest) and both pairs of hands are put on it by the
            // palm: his flat against either end with the fingers round it, hers open underneath.
            var nam=Mission.Player;var across=nam.right;var packet=nam.position+nam.forward*.44f+Vector3.up*1.34f;
            float give=Mathf.SmoothStep(0,1,(t-.3f)/.9f)*(1-Mathf.SmoothStep(0,1,(t-HandOverLetGo)/.8f)),hold=Mathf.SmoothStep(0,1,(t-1f)/.8f)*(1-Mathf.SmoothStep(0,1,(t-HandOverEnd)/.6f));
            var at=packet;var facing=Quaternion.LookRotation(nam.forward);var her=lanh.Animator;
            if(t>=HandOverLetGo&&her!=null&&her.isHuman)at=Vector3.Lerp(packet,her.GetBoneTransform(HumanBodyBones.Chest).position-nam.forward*.26f+Vector3.up*.06f,Mathf.SmoothStep(0,1,(t-HandOverLetGo)/.9f));   // hers now
            HoldOutPacket(packet,give,t<1.2f,ref at,ref facing);
            if(her!=null&&her.isHuman)
            {
                var chest=her.GetBoneTransform(HumanBodyBones.Chest).position;
                foreach(bool left in new[]{true,false}){float side=left?1:-1;PalmOn(her,left,at+across*(side*.06f)-Vector3.up*(PacketHeight*.5f+.03f)+nam.forward*.01f,-nam.forward-across*(side*.12f),Vector3.up,chest+across*(side*.34f)-Vector3.up*.35f,hold);}
            }
            bool shown=medicineStart>=0&&t>=.3f&&t<HandOverEnd;medicineArt.gameObject.SetActive(shown);
            if(shown)medicineArt.SetPositionAndRotation(at,facing);
            if(medicineStart>=0&&t>=HandOverLetGo)Day.GiveMedicine(0);
        }
        /// <summary>Nam holds the packet out in both hands; while it is <paramref name="coming"/> it leads from his right side pocket in
        /// the right hand, the left joining it at the hold.</summary>
        void HoldOutPacket(Vector3 packet,float give,bool coming,ref Vector3 at,ref Quaternion facing)
        {
            var body=dayNamAnimator;if(body==null||!body.isHuman)return;
            var nam=Mission.Player;var across=nam.right;var chest=body.GetBoneTransform(HumanBodyBones.Chest).position;
            foreach(bool left in new[]{true,false})
            {
                float side=left?-1:1;RelaxSceneFingers(body,left);
                PalmOn(body,left,packet+across*(side*(PacketWidth*.5f+.018f))-nam.forward*.035f,nam.forward-across*(side*.15f),-across*side,chest+across*(side*.36f)-Vector3.up*.35f,give);
                ThumbOn(body,left,packet+across*(side*(PacketWidth*.5f-.028f))+Vector3.up*(PacketHeight*.5f+.012f)+nam.forward*.012f,give);
            }
            if(!coming)return;
            PalmFrame(body,false,out var palm,out var fingers,out var inward);
            at=Vector3.Lerp(palm+inward*(PacketWidth*.5f+.018f)+fingers*.035f,packet,give);facing=Quaternion.Slerp(Quaternion.LookRotation(fingers,Vector3.Cross(fingers,-inward)),facing,give);
        }
        /// <summary>N1_03, the night post's share: held out the same way, then given (3.3 s).</summary>
        void SamplePostMedicine()
        {
            float t=sceneClock;var nam=Mission.Player;var packet=nam.position+nam.forward*.44f+Vector3.up*1.26f;var at=packet;var facing=Quaternion.LookRotation(nam.forward);
            HoldOutPacket(packet,Mathf.SmoothStep(0,1,(t-.7f)/.9f)*(1-Mathf.SmoothStep(0,1,(t-HandOverLetGo)/.8f)),t<1.6f,ref at,ref facing);
            bool shown=t>=.7f&&t<HandOverLetGo;medicineArt.gameObject.SetActive(shown);if(shown)medicineArt.SetPositionAndRotation(at,facing);
        }
        /// <summary>The palm's centre, the way its fingers point and the way it faces.</summary>
        static void PalmFrame(Animator body,bool left,out Vector3 palm,out Vector3 fingers,out Vector3 facing)
        {
            var hand=body.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand).position;
            var index=SceneFinger(body,left?HumanBodyBones.LeftIndexProximal:HumanBodyBones.RightIndexProximal).position-hand;var little=SceneFinger(body,left?HumanBodyBones.LeftLittleProximal:HumanBodyBones.RightLittleProximal).position-hand;
            palm=ScenePalm(body,left);fingers=(SceneMiddle(body,left).position-hand).normalized;facing=Vector3.ProjectOnPlane(Vector3.Cross(index,little)*(left?1:-1),fingers).normalized;
        }
        /// <summary>Lays the thumb on a point from its root joint; RelaxSceneFingers sets the joint back each frame.</summary>
        static void ThumbOn(Animator body,bool left,Vector3 point,float weight)
        {
            var root=SceneFinger(body,left?HumanBodyBones.LeftThumbProximal:HumanBodyBones.RightThumbProximal);var end=SceneFinger(body,left?HumanBodyBones.LeftThumbDistal:HumanBodyBones.RightThumbDistal);
            if(root==null||end==null||weight<=0)return;
            var lay=Quaternion.FromToRotation(end.position-root.position,point-root.position);
            root.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.RotateTowards(Quaternion.identity,lay,50),weight)*root.rotation;
        }
        /// <summary>Lays a palm on a point, fingers and palm turned the given ways (ScenePalm is .05 m out from the wrist).</summary>
        static void PalmOn(Animator body,bool left,Vector3 palm,Vector3 fingers,Vector3 facing,Vector3 elbow,float weight)
        {
            if(weight<=0)return;var hand=body.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
            if(SceneFinger(body,left?HumanBodyBones.LeftIndexProximal:HumanBodyBones.RightIndexProximal)==null||SceneFinger(body,left?HumanBodyBones.LeftLittleProximal:HumanBodyBones.RightLittleProximal)==null)
            {   // chị Lành's hand is a single bone: her take already turns the palm up, so it is only carried to the point
                var turned=hand.rotation;var out_=hand.childCount>0?(hand.GetChild(0).position-hand.position).normalized:fingers.normalized;
                Map01ArmContact.Reach(body,left,palm-out_*.08f,elbow,weight);hand.rotation=Quaternion.Slerp(hand.rotation,turned,weight);return;
            }
            fingers.Normalize();Map01ArmContact.Reach(body,left,palm-fingers*.05f,elbow,weight);
            PalmFrame(body,left,out _,out var along,out var now);
            hand.rotation=Quaternion.Slerp(hand.rotation,Quaternion.LookRotation(fingers,facing)*Quaternion.Inverse(Quaternion.LookRotation(along,now))*hand.rotation,weight);
        }
    }
}
