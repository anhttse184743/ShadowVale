using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>
    /// 30/11: coming down from a jump on the move with the keys let go. The body stops almost at once, the legs were a stride apart: the foot
    /// that lands stays where it landed while the knees and hips give over it, the other foot steps on to its place in the stance, then the
    /// landing foot comes back with a step of its own. Plays over the landing take (pelvis, trunk and arms stay the take's); no foot slides.
    /// </summary>
    public sealed class NamLandingSteps
    {
        const float TrailSeconds=.2f,LeadStart=.18f,LeadSeconds=.24f,PlantSeconds=.07f,ShiftShare=.38f,MaxDrop=.14f;
        struct Side { public Transform up,leg,foot,toe; public Vector3 lastLocal,restLocal,from,target; public Quaternion lastLocalRot,restLocalRot,fromRot,targetRot; public float start,length; }
        readonly Side[] sides=new Side[2];
        readonly Transform root,hips;
        float began=-1,weight;int lead;
        public bool Active => began>=0;
        public NamLandingSteps(Animator actor,Transform body)
        {
            root=body;hips=actor.GetBoneTransform(HumanBodyBones.Hips);
            for(int i=0;i<2;i++)
            {
                bool l=i==0;sides[i].up=actor.GetBoneTransform(l?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg);sides[i].leg=actor.GetBoneTransform(l?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg);
                sides[i].foot=actor.GetBoneTransform(l?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);sides[i].toe=actor.GetBoneTransform(l?HumanBodyBones.LeftToes:HumanBodyBones.RightToes);
            }
        }
        bool Ready => hips!=null&&sides[0].foot!=null&&sides[1].foot!=null&&sides[0].toe!=null&&sides[1].toe!=null;
        /// <param name="landing">0 left, 1 right: the foot that landed; -1: the lower one, or of two on the ground the front one.</param>
        public void Begin(int landing)
        {
            if(!Ready)return;
            float dy=sides[0].lastLocal.y-sides[1].lastLocal.y;
            lead=landing>=0?landing:Mathf.Abs(dy)>.05f?dy<0?0:1:sides[0].lastLocal.z>=sides[1].lastLocal.z?0:1;
            began=Time.time;weight=1;
            for(int i=0;i<2;i++)
            {
                sides[i].from=root.TransformPoint(sides[i].lastLocal);sides[i].fromRot=root.rotation*sides[i].lastLocalRot;
                sides[i].start=i==lead?LeadStart:0;sides[i].length=i==lead?LeadSeconds:TrailSeconds;
            }
        }
        public void Cancel()=>began=-1;
        /// <summary>The Animator's own feet this frame, before the take is written over them: where he will stand with a long gun or bare hands.</summary>
        public void ReadAnimator(){if(Ready)for(int i=0;i<2;i++){sides[i].restLocal=root.InverseTransformPoint(sides[i].foot.position);sides[i].restLocalRot=Quaternion.Inverse(root.rotation)*sides[i].foot.rotation;}}
        public void Apply(bool moving,bool toAnimator)
        {
            if(!Ready)return;
            float t=Time.time-began;
            if(Active&&(t>LeadStart+LeadSeconds||(weight=Mathf.MoveTowards(weight,moving?0:1,Time.deltaTime/.12f))<=0))began=-1;
            if(Active)
            {
                for(int i=0;i<2;i++){sides[i].target=sides[i].foot.position;sides[i].targetRot=sides[i].foot.rotation;}
                if(toAnimator)for(int i=0;i<2;i++)
                {
                    Vector3 rest=root.TransformPoint(sides[i].restLocal);rest.y=Mathf.Min(rest.y,sides[i].target.y);sides[i].target=rest;
                    sides[i].targetRot=Quaternion.Slerp(sides[i].targetRot,root.rotation*sides[i].restLocalRot,Mathf.SmoothStep(0,1,t/.2f));
                }
                // the weight goes over the foot that landed, and back as that foot comes in
                Vector3 off=sides[lead].from-sides[lead].target;off.y=0;
                hips.position+=off*(ShiftShare*weight*Mathf.SmoothStep(0,1,t/.1f)*(1-Mathf.SmoothStep(0,1,(t-LeadStart)/LeadSeconds)));
                for(int i=0;i<2;i++)Place(ref sides[i],t);
                float drop=0;
                for(int i=0;i<2;i++)
                {
                    float reach=((sides[i].leg.position-sides[i].up.position).magnitude+(sides[i].foot.position-sides[i].leg.position).magnitude)*.985f;
                    Vector3 d=sides[i].up.position-sides[i].target;float flat=new Vector2(d.x,d.z).magnitude;
                    drop=Mathf.Max(drop,d.y-Mathf.Sqrt(Mathf.Max(0,reach*reach-flat*flat)));
                }
                hips.position+=Vector3.down*Mathf.Clamp(drop,0,MaxDrop);
                for(int i=0;i<2;i++)Solve(sides[i]);
            }
            for(int i=0;i<2;i++){sides[i].lastLocal=root.InverseTransformPoint(sides[i].foot.position);sides[i].lastLocalRot=Quaternion.Inverse(root.rotation)*sides[i].foot.rotation;}
        }
        void Place(ref Side s,float t)
        {
            Vector3 to=s.target;Quaternion toRot=s.targetRot;float down=Mathf.SmoothStep(0,1,t/PlantSeconds);
            // flat on the ground where it landed, toes the way they came down (bones still stand in the take's pose here)
            Vector3 b=toRot*(Quaternion.Inverse(s.foot.rotation)*(s.toe.position-s.foot.position)),a=s.fromRot*Quaternion.Inverse(toRot)*b;a.y=b.y=0;
            Quaternion flat=Quaternion.AngleAxis(Vector3.SignedAngle(b,a,Vector3.up),Vector3.up)*toRot;
            Vector3 planted=s.from;Quaternion plantedRot=s.fromRot;
            if(s.start>0){planted.y=Mathf.Lerp(s.from.y,to.y,down);plantedRot=Quaternion.Slerp(s.fromRot,flat,down);}
            float u=Mathf.Clamp01((t-s.start)/s.length),e=Mathf.SmoothStep(0,1,u);
            Vector3 apart=planted-to;apart.y=0;float lift=apart.magnitude<.02f?0:Mathf.Clamp(.02f+.12f*apart.magnitude,.02f,.06f);
            Vector3 p=Vector3.Lerp(planted,to,e);if(s.start>0||s.from.y-to.y<.08f)p.y+=lift*Mathf.Sin(Mathf.PI*u);
            s.target=Vector3.Lerp(to,p,weight);s.targetRot=Quaternion.Slerp(toRot,Quaternion.Slerp(plantedRot,toRot,e),weight);
        }
        static void Solve(Side s)
        {
            Vector3 h=s.up.position,k=s.leg.position,a=s.foot.position,d=s.target-h;float l1=(k-h).magnitude,l2=(a-k).magnitude,D=Mathf.Clamp(d.magnitude,Mathf.Abs(l1-l2)+.01f,(l1+l2)*.998f);
            Vector3 u=d.normalized,pole=Vector3.ProjectOnPlane(k-h,u);if(pole.sqrMagnitude<1e-5f)return;pole.Normalize();
            float x=(l1*l1-l2*l2+D*D)/(2*D);Vector3 knee=h+u*x+pole*Mathf.Sqrt(Mathf.Max(0,l1*l1-x*x));
            s.up.rotation=Quaternion.FromToRotation(k-h,knee-h)*s.up.rotation;
            s.leg.rotation=Quaternion.FromToRotation(s.foot.position-s.leg.position,h+u*D-s.leg.position)*s.leg.rotation;
            s.foot.rotation=s.targetRot;
        }
    }
}
