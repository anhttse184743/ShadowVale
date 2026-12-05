using UnityEngine;
namespace ShadowVale.Map01
{
    public sealed partial class Map02Arrival
    {
        // The old C1 rig folds this arm behind the new torso when its muscle pose is retargeted.
        // Keep the injured arm across the live body's abdomen; the left arm still owns the authored brace/help.
        static void SupportMisstepInjuredArm(Animator body,Quaternion wristRest)
        {
            var hips=body.GetBoneTransform(HumanBodyBones.Hips);
            var chest=body.GetBoneTransform(HumanBodyBones.Chest);
            var wrist=body.GetBoneTransform(HumanBodyBones.RightHand);
            var lower=body.GetBoneTransform(HumanBodyBones.RightLowerArm);
            var right=(body.GetBoneTransform(HumanBodyBones.RightUpperArm).position-body.GetBoneTransform(HumanBodyBones.LeftUpperArm).position).normalized;
            var up=(body.GetBoneTransform(HumanBodyBones.Neck).position-hips.position).normalized;
            var front=Vector3.Cross(right,up).normalized;
            var at=Vector3.Lerp(hips.position,chest.position,.38f)+front*.19f-right*.045f;
            var elbow=chest.position+right*.29f-up*.29f+front*.08f;
            wrist.localRotation=wristRest;
            Map01ArmContact.Reach(body,false,at,elbow,1);
            var finger=body.GetBoneTransform(HumanBodyBones.RightMiddleProximal)??body.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            if(finger==null)return;
            var fingers=finger.position-wrist.position;var forearm=wrist.position-lower.position;
            float bend=Vector3.Angle(fingers,forearm);
            if(bend>25)wrist.rotation=Quaternion.Slerp(wrist.rotation,Quaternion.FromToRotation(fingers,forearm)*wrist.rotation,(bend-25)/bend);
        }
    }
}
