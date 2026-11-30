using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>
    /// 30/11: coming down from a jump on the move with the keys let go. The body stops almost at once, the legs were a stride apart: the foot
    /// that lands stays where it landed while the knees and hips give over it, the other foot steps on to its place in the stance, then the
    /// landing foot comes back with a step of its own. Still running, the steps go to where he will have stopped, not along with the body. Plays over the landing take (pelvis, trunk and arms stay the take's); no foot slides.
    /// </summary>
    public sealed class NamLandingSteps
    {
        const float TrailSeconds=.2f,LeadStart=.18f,LeadSeconds=.24f,PlantSeconds=.07f,ShiftShare=.38f,MaxShift=.1f,MaxDrop=.14f,Behind=.3f;
        struct Side { public Transform up,leg,foot,toe; public Vector3 lastLocal,lastWorld,restLocal,from,target,speed,fromSpeed; public Quaternion lastLocalRot,lastWorldRot,restLocalRot,fromRot,targetRot; public float start,length; }
        readonly Side[] sides=new Side[2];
        readonly Transform root,hips;
        readonly System.Collections.Generic.Dictionary<int,(Vector3 l,Vector3 r,Quaternion lq,Quaternion rq)> stands=new();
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
        /// <param name="touchDown">the feet come down with the body this frame; else they stand, and hold from where they were.</param>
        public void Begin(int landing,bool touchDown)
        {
            if(!Ready)return;
            float dy=sides[0].lastLocal.y-sides[1].lastLocal.y;
            lead=landing>=0?landing:Mathf.Abs(dy)>.05f?dy<0?0:1:sides[0].lastLocal.z>=sides[1].lastLocal.z?0:1;
            if(!touchDown&&Mathf.Min(sides[0].lastLocal.y,sides[1].lastLocal.y)>.14f)lead=sides[0].lastLocal.z<sides[1].lastLocal.z?0:1; // between two strides: the front foot comes down first
            began=Time.time;weight=1;
            for(int i=0;i<2;i++)
            {
                sides[i].from=touchDown?root.TransformPoint(sides[i].lastLocal):sides[i].lastWorld;sides[i].fromRot=touchDown?root.rotation*sides[i].lastLocalRot:sides[i].lastWorldRot;
                sides[i].fromSpeed=Vector3.ClampMagnitude(sides[i].speed,7);
                sides[i].start=i==lead?LeadStart:0;sides[i].length=i==lead?LeadSeconds:TrailSeconds;
                if(i==lead&&!touchDown&&sides[i].lastLocal.y>.14f){sides[i].start=0;sides[i].length=LeadStart+LeadSeconds*.7f;} // it has pushed off already
            }
        }
        public void Cancel()=>began=-1;
        /// <summary>The Animator's own feet this frame, before the take is written over them: where he will stand with a long gun or bare hands.</summary>
        /// <param name="standing">not 0: he stands still now with that weapon; its stance is kept (braking, the Animator's legs still run).</param>
        public void ReadAnimator(int standing){if(!Ready)return;for(int i=0;i<2;i++){sides[i].restLocal=root.InverseTransformPoint(sides[i].foot.position);sides[i].restLocalRot=Quaternion.Inverse(root.rotation)*sides[i].foot.rotation;}if(standing!=0)stands[standing]=(sides[0].restLocal,sides[1].restLocal,sides[0].restLocalRot,sides[1].restLocalRot);}
        /// <param name="stance">0: he stands as the take does; else the weapon whose Animator stance he comes to.</param>
        /// <param name="travel">the ground the body still covers before it stops</param>
        public void Apply(bool moving,int stance,Vector3 travel)
        {
            if(!Ready)return;
            float t=Time.time-began;
            if(Active&&(t>LeadStart+LeadSeconds||(weight=Mathf.MoveTowards(weight,moving?0:1,Time.deltaTime/.12f))<=0))began=-1;
            if(Active)
            {
                for(int i=0;i<2;i++){sides[i].target=sides[i].foot.position;sides[i].targetRot=sides[i].foot.rotation;}
                if(stance!=0)
                {
                    if(stands.TryGetValue(stance,out var s))
                    {
                        float live=Mathf.SmoothStep(0,1,(t-LeadStart-LeadSeconds+.12f)/.12f);
                        sides[0].restLocal=Vector3.Lerp(s.l,sides[0].restLocal,live);sides[1].restLocal=Vector3.Lerp(s.r,sides[1].restLocal,live);
                        sides[0].restLocalRot=Quaternion.Slerp(s.lq,sides[0].restLocalRot,live);sides[1].restLocalRot=Quaternion.Slerp(s.rq,sides[1].restLocalRot,live);
                    }
                    for(int i=0;i<2;i++)
                    {
                    Vector3 rest=root.TransformPoint(sides[i].restLocal);rest.y=Mathf.Min(rest.y,sides[i].target.y);sides[i].target=rest;
                    sides[i].targetRot=Quaternion.Slerp(sides[i].targetRot,root.rotation*sides[i].restLocalRot,Mathf.SmoothStep(0,1,t/.2f));
                    }
                }
                for(int i=0;i<2;i++)sides[i].target+=travel;
                // run past: the foot that holds lets go before the leg is drawn out behind him
                Vector3 past=hips.position-sides[lead].from;past.y=0;
                if(sides[lead].start>t&&travel.sqrMagnitude>.0025f&&Vector3.Dot(past,travel.normalized)>Behind)sides[lead].start=Mathf.Max(t,.001f);
                // the weight goes over the foot that landed, and back as that foot comes in
                Vector3 off=sides[lead].from-(sides[lead].target-travel);off.y=0;off=Vector3.ClampMagnitude(off,MaxShift/ShiftShare);
                hips.position+=off*(ShiftShare*weight*Mathf.SmoothStep(0,1,t/.1f)*(1-Mathf.SmoothStep(0,1,(t-LeadStart)/LeadSeconds)));
                for(int i=0;i<2;i++)Place(ref sides[i],t);
                for(int i=0;i<2;i++)RaiseHeel(ref sides[i]);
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
            for(int i=0;i<2;i++){sides[i].lastLocal=root.InverseTransformPoint(sides[i].foot.position);sides[i].lastLocalRot=Quaternion.Inverse(root.rotation)*sides[i].foot.rotation;Vector3 went=sides[i].foot.position-sides[i].lastWorld;went.y=0;sides[i].speed=Time.deltaTime>0?went/Time.deltaTime:Vector3.zero;sides[i].lastWorld=sides[i].foot.position;sides[i].lastWorldRot=sides[i].foot.rotation;}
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
            Vector3 apart=planted-to;apart.y=0;float lift=apart.magnitude<.02f?0:Mathf.Clamp(.02f+.12f*apart.magnitude,.02f,.14f);
            Vector3 p=Vector3.Lerp(planted,to,e);bool high=s.start<=0&&s.from.y-to.y>=.08f;if(high)p.y=Mathf.Lerp(planted.y,to.y,e*e);
            if(s.start<=0)p+=s.fromSpeed*(s.length*u*(1-u)*(1-u)); // a foot in the air goes on as fast as it was going, it does not stop there first
            p.y+=lift*(high?.35f:1)*Mathf.Sin(Mathf.PI*u);
            s.target=Vector3.Lerp(to,p,weight);s.targetRot=Quaternion.Slerp(toRot,Quaternion.Slerp(plantedRot,toRot,e),weight);
        }
        /// <summary>The body has gone past the foot: the heel comes up over the toes, as far as the leg asks for.</summary>
        static void RaiseHeel(ref Side s)
        {
            float reach=((s.leg.position-s.up.position).magnitude+(s.foot.position-s.leg.position).magnitude)*.985f;
            Vector3 fwd=s.up.position-s.target;fwd.y=0;Vector3 toe=s.targetRot*(Quaternion.Inverse(s.foot.rotation)*(s.toe.position-s.foot.position)),flat=toe;flat.y=0;
            if(Vector3.Dot(fwd,flat)<=0||flat.sqrMagnitude<1e-5f)return;
            Vector3 axis=Vector3.Cross(Vector3.up,flat).normalized,at=s.target+toe;Quaternion raise=Quaternion.identity;
            for(int deg=3;deg<=48&&(s.up.position-(at-raise*toe)).magnitude>reach;deg+=3)raise=Quaternion.AngleAxis(deg,axis);
            s.target=at-raise*toe;s.targetRot=raise*s.targetRot;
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
