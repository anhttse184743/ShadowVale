using UnityEngine;
namespace ShadowVale.Map01
{
    public sealed partial class Map02ChapterDirector
    {
        // N1_04 "đổi ca" (plan P10, group B, 2026-10-25): chuyen_dong/blender_scripts/map2_doica_mixamo.py, on mocap.
        // Later in the night (a fade in, no walk): Hùng lies on his back on the watch mat along the veranda, eyes open, his
        // hurt forearm across his belly; Nam sits on the boards out toward the yard, back to the house, one knee up, and at
        // 9 s looks back at him. Seen from inside the house, through the doorway, 12 s. Both takes are in place.
        const float ShiftMatOut=.62f,ShiftMatAlong=.29f,ShiftHungAlong=-.387f,ShiftNamAlong=.75f;
        bool ShiftMocap=>DayClip("HungDoiCa")!=null&&DayClip("NamDoiCa")!=null;
        Vector3 ShiftMat=>porchDoor+porchOut*ShiftMatOut+porchAlong*ShiftMatAlong;
        /// <summary>Nam's place on the boards: 1.1–1.6 m out past the mat, short of the veranda's edge.</summary>
        Vector3 ShiftNam{get{float deck=PorchDepth();float out_=Mathf.Clamp(deck>.3f?deck-.5f:ShiftMatOut+1.3f,ShiftMatOut+1.1f,ShiftMatOut+1.6f);return porchDoor+porchOut*out_+porchAlong*(ShiftMatAlong+ShiftNamAlong);}}
        Vector3 shiftNamAt;
        void PlaceRestMat(){if(restMat==null)return;FindPorch();restMat.SetPositionAndRotation(ShiftMat,Quaternion.LookRotation(porchAlong));}   // along the veranda, in front of the doorway
        void StageShift()
        {
            sleepTorsoDepth=0;dayApproachDuration=0;PlaceRestMat();HungNativeBody(true);shiftNamAt=ShiftNam;
            var hung=roles["Hùng"];hung.StopAt(ShiftMat+porchAlong*ShiftHungAlong);hung.transform.rotation=Quaternion.LookRotation(-porchAlong);
            if(dayNamAnimator!=null)   // on his place at once, under the fade (BeginScene locks him where he stands now)
            {
                AlignBody(Mission.Player,dayNamAnimator.transform,shiftNamAt,Quaternion.LookRotation(porchOut),out var np,out var nr);
                var cc=Mission.Player.GetComponent<CharacterController>();if(cc!=null)cc.enabled=false;Mission.Player.SetPositionAndRotation(np,nr);if(cc!=null)cc.enabled=true;
            }
        }
        void SampleShift()
        {
            var hung=roles["Hùng"];float t=sceneClock;
            hung.SamplePerformance(DayClip("HungDoiCa"),t,false);namPose?.Sample(DayClip("NamDoiCa"),t,false);
            AlignBody(hung.transform,hung.Animator.transform,ShiftMat+porchAlong*ShiftHungAlong,Quaternion.LookRotation(-porchAlong),out var hp,out var hr);hung.transform.SetPositionAndRotation(hp,hr);
            if(dayNamAnimator!=null)AlignBody(Mission.Player,dayNamAnimator.transform,shiftNamAt,Quaternion.LookRotation(porchOut),out lockedPosition,out lockedRotation);
            AlignShiftHeadWithPillow(hung);
            CorrectShiftArms();
        }
        // Align the sampled live body, rather than an origin offset measured on the retired character.
        void AlignShiftHeadWithPillow(Map02ChapterActor hung)
        {
            var pillow=restMat!=null?restMat.Find("Folded pillow"):null;
            var body=hung.Animator;if(pillow==null||body==null)return;
            var head=body.GetBoneTransform(HumanBodyBones.Head);var hips=body.GetBoneTransform(HumanBodyBones.Hips);
            var along=head.position-hips.position;
            var bodyRight=body.GetBoneTransform(HumanBodyBones.RightUpperArm).position-body.GetBoneTransform(HumanBodyBones.LeftUpperArm).position;
            var bodyFront=Vector3.Cross(bodyRight,along).normalized;
            if(along.sqrMagnitude>.001f){
                var resting=restMat.forward*Mathf.Sqrt(Mathf.Max(.01f,along.sqrMagnitude-.06f*.06f))+Vector3.up*.06f;
                hips.rotation=Quaternion.LookRotation(resting,Vector3.up)*Quaternion.Inverse(Quaternion.LookRotation(along,bodyFront))*hips.rotation;
            }
            // The head joint is inside the skull; leave its back resting on the cushion, not buried in it.
            var skullCentre=pillow.position+Vector3.up*(pillow.lossyScale.y*.5f+.075f);
            hung.transform.position+=skullCentre-head.position;
            SettleShiftLeg(body,true);SettleShiftLeg(body,false);
        }
        void SettleShiftLeg(Animator body,bool left)
        {
            var thigh=body.GetBoneTransform(left?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg);
            var knee=body.GetBoneTransform(left?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg);
            var foot=body.GetBoneTransform(left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
            float reach=Vector3.Distance(thigh.position,knee.position)+Vector3.Distance(knee.position,foot.position);
            var side=(body.GetBoneTransform(HumanBodyBones.RightUpperArm).position-body.GetBoneTransform(HumanBodyBones.LeftUpperArm).position).normalized*(left?-1:1);
            var at=thigh.position-restMat.forward*(reach*.94f);at.y=restMat.position.y+.115f;
            var hint=thigh.position-restMat.forward*(reach*.45f)+Vector3.up*.16f+side*.035f;
            var facing=foot.rotation;
            Map01ArmContact.ReachLimb(thigh,knee,foot,at,hint,-restMat.forward,Vector3.up,1);
            foot.rotation=facing;
        }
        void ShiftShot(out Vector3 eye,out Vector3 focus)
        {
            eye=porchDoor-porchOut*1.2f+porchAlong*.25f+Vector3.up*1.3f;   // from inside the house, low, out through the doorway
            focus=ShiftMat+porchOut*.65f+porchAlong*.2f+Vector3.up*.3f;
        }
        /// <summary>A fade up from black: it is later in the night.</summary>
        float ShiftFade=>sceneTask?.id=="N1_04"&&ShiftMocap?Mathf.Clamp01(1-sceneClock/.8f):0;
    }
}
