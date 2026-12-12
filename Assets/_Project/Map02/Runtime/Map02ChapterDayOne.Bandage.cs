using UnityEngine;
namespace ShadowVale.Map01
{
    /// <summary>
    /// Day 1's bandage: Chị Lành dresses Hùng's upper arm by the stool. The dressing is measured to the sleeve it
    /// wraps and her hands keep contact with it while it is tied.
    /// </summary>
    public sealed partial class Map02ChapterDirector
    {
        static readonly Vector3 BandageStool=new Vector3(-.001f,0,-.026f);
        // 26/11/2026 (Khoa: she pressed into Hùng's arm): with the shared Hùng (V119) measured over the wrap, .20 forward keeps her
        // hands on the wrap best (1.8 cm) with her forearms clear of his upper arm; leaning less leaves her hands short of it.
        static readonly Vector3 BandageLanh=new Vector3(.56f,0,.20f);
        /// <summary>Most her spine may bend toward the wrap to bring her hands to it.</summary>
        const float BandageLean=24f;
        const float BandageRollIn=3.3f,BandageRollOut=19.9f,WrapStart=5f,WrapEnd=18.6f;
        Transform bandageSleeve;Vector3 bandageAt;Quaternion bandageFacing;
        float dressingRadius=.057f;bool dressingMeasured;
        const int WrapSteps=256,WrapRows=7,SleeveAround=48,SleeveAlong=30;
        const float WrapTurns=3.2f,WrapWidth=.048f,WrapFrom=.77f,WrapTo=.30f;   // elbow end and shoulder end, as shares of shoulder-elbow
        Mesh bandageMesh;SkinnedMeshRenderer bandageSkin,dressedBody;
        bool BandageMocap=>DayClip("HungThayBang")!=null&&DayClip("LanhThayBang")!=null;
        void StageBandage()
        {
            var hung=roles["Hùng"];var lanh=roles["Chị Lành"];
            bandageAt=hung.transform.position;bandageFacing=Quaternion.LookRotation(Vector3.ProjectOnPlane(hung.transform.forward,Vector3.up));
            sceneChair.SetPositionAndRotation(bandageAt+bandageFacing*BandageStool,bandageFacing);
            if(!BandageMocap)return;
            dressingMeasured=false;HungNativeBody(true);lanh.StopAt(bandageAt+bandageFacing*BandageLanh);lanh.transform.rotation=bandageFacing*Quaternion.LookRotation(Vector3.left);
            roles["Ông Sáu"].SetVisible(false);
            EnsureDressingArt();
            bandageSleeve.gameObject.SetActive(false);
        }
        void EnsureDressingArt()
        {
            if(bandageSleeve==null)
            {
                var gauze=DayMaterial("Clean bandage",new Color(.9f,.88f,.82f));gauze.SetFloat("_Cull",0);
                bandageSleeve=Group("Dressing on Hùng's injured right upper arm",Vector3.zero);
                bandageSkin=bandageSleeve.gameObject.AddComponent<SkinnedMeshRenderer>();bandageSkin.sharedMaterial=gauze;bandageSkin.updateWhenOffscreen=true;bandageSkin.allowOcclusionWhenDynamic=false;dressedBody=null;
                var props=new MaterialPropertyBlock();props.SetColor("_BaseColor",gauze.color);bandageSkin.SetPropertyBlock(props);
                if(bandageRoll!=null){bandageRoll.localScale=Vector3.one*.55f;var cotton=bandageRoll.Find("Cotton");if(cotton!=null)cotton.localScale=new Vector3(.075f,.045f,.075f);foreach(var r in bandageRoll.GetComponentsInChildren<Renderer>())r.sharedMaterial=gauze;}
            }
        }
        static Transform DressingFinger(Animator actor,bool left)
        {
            var finger=actor.GetBoneTransform(left?HumanBodyBones.LeftMiddleProximal:HumanBodyBones.RightMiddleProximal)??actor.GetBoneTransform(left?HumanBodyBones.LeftIndexProximal:HumanBodyBones.RightIndexProximal);
            var hand=actor.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
            return finger??(hand.childCount>0?hand.GetChild(0):null);
        }
        static Vector3 DressingPalm(Animator actor,bool left)
        {
            var hand=actor.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);var lower=actor.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
            var finger=DressingFinger(actor,left);var direction=finger!=null?finger.position-hand.position:hand.position-lower.position;
            return hand.position+direction.normalized*.05f;
        }
        static void DressingContact(Animator actor,bool left,Vector3 palm,float weight)
        {
            var upper=actor.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
            var lower=actor.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
            var hand=actor.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
            var forward=BodyForward(actor,actor.transform);var right=Vector3.Cross(Vector3.up,forward);
            var hint=upper.position+right*(left?-.3f:.3f)+forward*.15f-Vector3.up*.18f;
            for(int i=0;i<3;i++)
            {
                Map01ArmContact.Reach(actor,left,palm-(DressingPalm(actor,left)-hand.position),hint,weight);
                var finger=DressingFinger(actor,left);
                if(finger==null)continue;
                var along=(hand.position-lower.position).normalized;var direction=(finger.position-hand.position).normalized;
                float angle=Vector3.Angle(direction,along);
                if(angle>25)hand.rotation=Quaternion.Slerp(hand.rotation,Quaternion.FromToRotation(direction,along)*hand.rotation,weight*(angle-25)/angle);
            }
        }
        static Vector3 DressingReachDeficit(Animator actor, bool left, Vector3 target)
        {
            var shoulder = actor.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            var elbow = actor.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            var wrist = actor.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            var wristTarget = target - (DressingPalm(actor, left) - wrist.position);
            var reach = Vector3.Distance(shoulder.position, elbow.position) + Vector3.Distance(elbow.position, wrist.position);
            var delta = wristTarget - shoulder.position;
            return delta.normalized * Mathf.Max(0f, delta.magnitude - reach * .93f);
        }

        static void LeanIntoDressing(Animator actor, Vector3 rightTarget, Vector3 leftTarget, float contact)
        {
            if (contact <= 0) return;
            var spine = actor.GetBoneTransform(HumanBodyBones.Spine);
            if (spine == null) return;

            var left = actor.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var right = actor.GetBoneTransform(HumanBodyBones.RightUpperArm);
            var shoulders = (left.position + right.position) * .5f;
            var torso = shoulders - spine.position;
            var correction = DressingReachDeficit(actor, false, rightTarget) + DressingReachDeficit(actor, true, leftTarget);
            if (correction.sqrMagnitude < .0001f || torso.sqrMagnitude < .0001f) return;

            // Lean from the spine before reaching, keeping the authored lower-body pose and foot placement.
            var neck = actor.GetBoneTransform(HumanBodyBones.Neck);
            var authoredNeck = neck != null ? neck.rotation : Quaternion.identity;
            var lean = Quaternion.FromToRotation(torso, torso + correction);
            spine.rotation = Quaternion.RotateTowards(Quaternion.identity, lean, BandageLean * contact) * spine.rotation;
            // Counter the extra torso bend at the neck so the face keeps its authored direction toward the wound.
            if (neck != null)
                neck.rotation = Quaternion.RotateTowards(neck.rotation, authoredNeck, 18f * contact);
        }

        void MeasureDressingRadius()
        {
            if(dressingMeasured)return;dressingMeasured=true;
            var body=roles["Hùng"].Animator;var upper=body.GetBoneTransform(HumanBodyBones.RightUpperArm);var a=upper.position;var b=body.GetBoneTransform(HumanBodyBones.RightLowerArm).position;var axis=b-a;
            var radii=new System.Collections.Generic.List<float>();var baked=new Mesh();
            foreach(var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.BakeMesh(baked,true);   // with the renderer's scale: Hùng's mesh sits on a node scaled 100x
                // Measure the sleeve, not nearby chest/pouches caught by the same axial slice.
                var weights=skin.sharedMesh!=null&&skin.sharedMesh.isReadable?skin.sharedMesh.boneWeights:null;
                var bones=skin.bones;var armBones=new bool[bones.Length];
                for(int i=0;i<bones.Length;i++)armBones[i]=bones[i]!=null&&(bones[i]==upper||bones[i].IsChildOf(upper));
                var vertices=baked.vertices;
                for(int i=0;i<vertices.Length;i++){
                    if(weights!=null&&weights.Length==vertices.Length){var w=weights[i];
                        float influence=(armBones[w.boneIndex0]?w.weight0:0)+(armBones[w.boneIndex1]?w.weight1:0)+(armBones[w.boneIndex2]?w.weight2:0)+(armBones[w.boneIndex3]?w.weight3:0);
                        if(influence<.2f)continue;
                    }
                    var p=skin.transform.TransformPoint(vertices[i]);float along=Vector3.Dot(p-a,axis)/axis.sqrMagnitude;if(along<.3f||along>.8f)continue;
                    float radius=Vector3.Distance(p,a+axis*along);if(radius>.025f&&radius<.115f)radii.Add(radius);
                }
            }
            Destroy(baked);
            if(radii.Count>20){radii.Sort();dressingRadius=Mathf.Clamp(radii[(int)(radii.Count*.85f)]+.004f,.045f,Mathf.Clamp(axis.magnitude*.24f,.055f,.075f))/Mathf.Abs(body.transform.lossyScale.y);}
        }

        void DressingFrame(out Vector3 a,out Vector3 b,out Quaternion rotation,out float radius)
        {
            var body=roles["Hùng"].Animator;var shoulder=body.GetBoneTransform(HumanBodyBones.RightUpperArm).position;var elbow=body.GetBoneTransform(HumanBodyBones.RightLowerArm).position;
            a=Vector3.Lerp(shoulder,elbow,WrapFrom);b=Vector3.Lerp(shoulder,elbow,WrapTo);
            var up=(b-a).normalized;var outward=Vector3.ProjectOnPlane(BodyForward(body,roles["Hùng"].transform),up).normalized;
            rotation=Quaternion.LookRotation(outward,up);radius=dressingRadius*Mathf.Abs(body.transform.lossyScale.y);
        }
        void SampleBandage()
        {
            var hung=roles["Hùng"];var lanh=roles["Chị Lành"];float t=sceneClock;
            hung.transform.SetPositionAndRotation(bandageAt,bandageFacing);lanh.transform.SetPositionAndRotation(bandageAt+bandageFacing*BandageLanh,bandageFacing*Quaternion.LookRotation(Vector3.left));
            hung.BlendPerformance(DayClip("InjuredIdle"),DayClip("HungThayBang"),t,Mathf.SmoothStep(0,1,t/.4f));
            lanh.SamplePerformance(DayClip("LanhThayBang"),t,false);lanh.GroundPerformance(bandageAt.y);if(t>=4)MeasureDressingRadius();
            float contact=Mathf.SmoothStep(0,1,(t-3.3f)/1.7f)*(1-Mathf.SmoothStep(0,1,(t-20f)/2f));
            var body=hung.Animator;var hands=lanh.Animator;
            if(body!=null&&hands!=null&&body.isHuman&&hands.isHuman)
            {
                var elbow=body.GetBoneTransform(HumanBodyBones.RightLowerArm).position;var wrist=body.GetBoneTransform(HumanBodyBones.RightHand).position;
                DressingContact(body,true,Vector3.Lerp(elbow,wrist,.7f)+Vector3.down*.045f,contact);
                DressingFrame(out var a,out var b,out var rotation,out float radius);
                float wrapped=Mathf.Clamp01((t-WrapStart)/(WrapEnd-WrapStart));float phase=wrapped*WrapTurns;
                float cycle=Mathf.Repeat(phase,1),rightAngle=(cycle<.5f?cycle:1-cycle)*Mathf.PI*2;
                float leftAngle=(cycle<.5f?1-cycle:cycle)*Mathf.PI*2;
                var centre=Vector3.Lerp(a,b,wrapped);
                Vector3 Point(float angle)=>centre+rotation*new Vector3(Mathf.Cos(angle)*(radius+.014f),0,Mathf.Sin(angle)*(radius+.014f));
                var axis=(b-a).normalized;
                var rightTarget = Point(rightAngle) + axis * .025f;
                var leftTarget = Point(leftAngle) - axis * .025f;
                LeanIntoDressing(hands, rightTarget, leftTarget, contact);
                DressingContact(hands, false, rightTarget, contact);
                DressingContact(hands, true, leftTarget, contact);
                if(bandageRoll!=null)
                {
                    bool held=t>=BandageRollIn&&t<=BandageRollOut;bandageRoll.gameObject.SetActive(held);
                    if(held){bool left=cycle>=.5f;var palm=DressingPalm(hands,left);bandageRoll.SetPositionAndRotation(palm,rotation*Quaternion.Euler(0,phase*360,0));}
                }
            }
            DressUpperArm(Mathf.Clamp01((t-WrapStart)/(WrapEnd-WrapStart)),t>=WrapStart+.2f);
        }
        void DressUpperArm(float wrapped,bool shown)
        {
            if(bandageSleeve==null)return;var body=roles["Hùng"].Animator;
            if(!shown||body==null||!body.isHuman||!roles["Hùng"].visual.gameObject.activeInHierarchy||!WindDressing(body)){bandageSleeve.gameObject.SetActive(false);return;}
            DressingFrame(out var a,out _,out var rotation,out _);
            bandageSleeve.gameObject.SetActive(true);bandageSleeve.SetPositionAndRotation(a,rotation);   // where it is worn; the cloth itself follows the bones
            bandageMesh.SetSubMesh(0,new UnityEngine.Rendering.SubMeshDescriptor(0,Mathf.RoundToInt(wrapped*WrapSteps)*(WrapRows-1)*6),UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds|UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices);
        }
        /// <summary>
        /// Winds the cloth on the sleeve as it is modelled (bind pose) and hangs it on the sleeve's own bones with the sleeve's
        /// own weights, once per body. 12/12/2026: it was a round tube on the line shoulder-elbow with one radius; the sleeve is
        /// neither round nor centred on that line, so the tube stood open like a cup, worst in the seated poses.
        /// </summary>
        bool WindDressing(Animator body)
        {
            if(dressedBody!=null&&dressedBody.transform.IsChildOf(body.transform))return true;
            SkinnedMeshRenderer skin=null;foreach(var s in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(s.sharedMesh!=null&&s.sharedMesh.isReadable&&(skin==null||s.sharedMesh.vertexCount>skin.sharedMesh.vertexCount))skin=s;
            if(skin==null)return false;
            var upper=body.GetBoneTransform(HumanBodyBones.RightUpperArm);var lower=body.GetBoneTransform(HumanBodyBones.RightLowerArm);
            var bones=skin.bones;var binds=skin.sharedMesh.bindposes;int upperIndex=System.Array.IndexOf(bones,upper),lowerIndex=System.Array.IndexOf(bones,lower);
            if(upperIndex<0||lowerIndex<0)return false;
            var toMesh=binds[upperIndex].inverse;var shoulder=toMesh.MultiplyPoint3x4(Vector3.zero);var elbow=binds[lowerIndex].inverse.MultiplyPoint3x4(Vector3.zero);
            float metre=Vector3.Distance(shoulder,elbow)*Mathf.Abs(body.transform.lossyScale.y)/Vector3.Distance(upper.position,lower.position);   // mesh units in one metre of his native size
            var foot=Vector3.Lerp(shoulder,elbow,WrapFrom);var up=(shoulder-elbow).normalized;float length=Vector3.Distance(shoulder,elbow)*(WrapFrom-WrapTo),width=WrapWidth*metre;
            // The cloth starts on the side that faces forward as she begins, where her hands are.
            var outward=toMesh.MultiplyVector(upper.InverseTransformVector(BodyForward(body,roles["Hùng"].transform)));
            var rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(outward,up).normalized,up);

            // The sleeve round the arm: the outermost cloth and its bone weights in each cell of (angle, height).
            float bottom=-width*.6f,cell=(length+width*1.2f)/(SleeveAlong-1);
            var armBones=new bool[bones.Length];for(int i=0;i<bones.Length;i++)armBones[i]=bones[i]!=null&&(bones[i]==upper||bones[i].IsChildOf(upper));
            var vertices=skin.sharedMesh.vertices;var weights=skin.sharedMesh.boneWeights;var column=new System.Collections.Generic.Dictionary<int,int>();
            var sleeve=new System.Collections.Generic.List<(float angle,float height,float radius,BoneWeight weight)>();
            var armpit=new System.Collections.Generic.List<(float angle,float height,float radius,BoneWeight weight)>();
            for(int i=0;i<vertices.Length;i++)
            {
                var w=weights[i];float held=(armBones[w.boneIndex0]?w.weight0:0)+(armBones[w.boneIndex1]?w.weight1:0)+(armBones[w.boneIndex2]?w.weight2:0)+(armBones[w.boneIndex3]?w.weight3:0);if(held<.03f)continue;
                var p=Quaternion.Inverse(rotation)*(vertices[i]-foot);float height=(p.y-bottom)/cell,radius=new Vector2(p.x,p.z).magnitude;
                if(height<-1||height>SleeveAlong||radius>.115f*metre)continue;
                (held<.5f?armpit:sleeve).Add((Mathf.Repeat(Mathf.Atan2(p.z,p.x)/(Mathf.PI*2),1)*SleeveAround,height,radius,w));
                foreach(int b in new[]{w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3})if(!column.ContainsKey(b))column.Add(b,column.Count);
            }
            if(sleeve.Count<100)return false;
            int n=column.Count;var surface=new float[SleeveAround,SleeveAlong];var share=new float[SleeveAround,SleeveAlong,n];
            void Near(float angle,float height,System.Action<int,int> visit)
            {
                for(int x=Mathf.CeilToInt(angle-1.2f);x<=angle+1.2f;x++)for(int y=Mathf.Max(0,Mathf.CeilToInt(height-1.2f));y<=height+1.2f&&y<SleeveAlong;y++)visit((x+SleeveAround)%SleeveAround,y);
            }
            foreach(var v in sleeve)Near(v.angle,v.height,(x,y)=>surface[x,y]=Mathf.Max(surface[x,y],v.radius));
            // The sleeve's armpit side hangs mostly on the chest. The cloth goes over its folds, but not out to where it joins the trunk.
            var sleeveOnly=(float[,])surface.Clone();
            for(int pass=0;pass<SleeveAround;pass++)
            {
                bool gap=false;var known=(float[,])sleeveOnly.Clone();
                for(int x=0;x<SleeveAround;x++)for(int y=0;y<SleeveAlong;y++)
                {
                    if(known[x,y]>0)continue;gap=true;float sum=0;int count=0;
                    for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++){float near=known[(x+dx+SleeveAround)%SleeveAround,Mathf.Clamp(y+dy,0,SleeveAlong-1)];if(near>0){sum+=near;count++;}}
                    if(count>0)sleeveOnly[x,y]=sum/count;
                }
                if(!gap)break;
            }
            foreach(var v in armpit)Near(v.angle,v.height,(x,y)=>surface[x,y]=Mathf.Max(surface[x,y],Mathf.Min(v.radius,sleeveOnly[x,y]+.016f*metre)));
            sleeve.AddRange(armpit);   // and it moves with those folds
            foreach(var v in sleeve)Near(v.angle,v.height,(x,y)=>
            {
                if(v.radius<surface[x,y]-.012f*metre)return;   // the arm inside the sleeve
                share[x,y,column[v.weight.boneIndex0]]+=v.weight.weight0;share[x,y,column[v.weight.boneIndex1]]+=v.weight.weight1;share[x,y,column[v.weight.boneIndex2]]+=v.weight.weight2;share[x,y,column[v.weight.boneIndex3]]+=v.weight.weight3;
            });
            // Cloth pulled tight bridges the folds instead of sinking into them: never under the sleeve, smooth over it.
            var measured=(float[,])surface.Clone();
            for(int pass=0;pass<6;pass++)
            {
                var smooth=new float[SleeveAround,SleeveAlong];var blend=new float[SleeveAround,SleeveAlong,n];
                for(int x=0;x<SleeveAround;x++)for(int y=0;y<SleeveAlong;y++)
                {
                    float sum=0,count=0;
                    for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)
                    {
                        int nx=(x+dx+SleeveAround)%SleeveAround,ny=Mathf.Clamp(y+dy,0,SleeveAlong-1);if(surface[nx,ny]<=0)continue;
                        sum+=surface[nx,ny];count++;for(int k=0;k<n;k++)blend[x,y,k]+=share[nx,ny,k];
                    }
                    smooth[x,y]=count>0?Mathf.Max(measured[x,y],sum/count):0;
                }
                surface=smooth;share=blend;
            }

            int side=WrapRows;var cloth=new Vector3[(WrapSteps+1)*side];var clothWeights=new BoneWeight[cloth.Length];var uv=new Vector2[cloth.Length];var triangles=new int[WrapSteps*(side-1)*6];var mixed=new float[n];
            var boneOf=new int[n];foreach(var pair in column)boneOf[pair.Value]=pair.Key;
            for(int i=0,t=0;i<=WrapSteps;i++)for(int row=0;row<side;row++)
            {
                float fraction=i/(float)WrapSteps,angle=fraction*WrapTurns*Mathf.PI*2,across=row/(side-1f)*2-1,middle=fraction*length;
                // Trimmed level at both ends, each loose end tapering under its neighbour: no square tab stands out of the wrap.
                float trim=width*.15f,hidden=length/WrapTurns-width*.5f,open=Mathf.SmoothStep(0,1,fraction*WrapTurns/.35f),close=Mathf.SmoothStep(0,1,(1-fraction)*WrapTurns/.35f);
                float height=Mathf.Lerp(Mathf.Max(middle-width*.5f,Mathf.Lerp(hidden,trim,open)),Mathf.Min(middle+width*.5f,length-Mathf.Lerp(hidden,trim,close)),row/(side-1f));
                float gx=Mathf.Repeat(fraction*WrapTurns,1)*SleeveAround,gy=Mathf.Clamp((height-bottom)/cell,0,SleeveAlong-1.001f);int x0=(int)gx%SleeveAround,x1=(x0+1)%SleeveAround,y0=(int)gy;float fx=gx-Mathf.Floor(gx),fy=gy-y0;
                float Mix(float p,float q,float r,float s)=>Mathf.Lerp(Mathf.Lerp(p,q,fx),Mathf.Lerp(r,s,fx),fy);
                float radius=Mix(surface[x0,y0],surface[x1,y0],surface[x0,y0+1],surface[x1,y0+1])+Mathf.Lerp(.005f,.0015f,across*across*across*across)*metre;   // edges drawn in: each turn shows, and no open mouth at the ends
                float total=0;for(int k=0;k<n;k++)total+=mixed[k]=Mix(share[x0,y0,k],share[x1,y0,k],share[x0,y0+1,k],share[x1,y0+1,k]);
                int at=i*side+row;cloth[at]=foot+rotation*new Vector3(Mathf.Cos(angle)*radius,height,Mathf.Sin(angle)*radius);uv[at]=new Vector2(i/20f,row/(side-1f));clothWeights[at]=FourBones(mixed,boneOf,total);
                if(i==WrapSteps||row==side-1)continue;
                triangles[t++]=at;triangles[t++]=at+1;triangles[t++]=at+side;triangles[t++]=at+1;triangles[t++]=at+side+1;triangles[t++]=at+side;
            }
            if(bandageMesh==null){bandageMesh=new Mesh{name="Overlapping cloth turns — right upper arm"};bandageMesh.MarkDynamic();dayMeshes.Add(bandageMesh);}
            bandageMesh.Clear();bandageMesh.vertices=cloth;bandageMesh.uv=uv;bandageMesh.boneWeights=clothWeights;bandageMesh.bindposes=binds;bandageMesh.triangles=triangles;bandageMesh.RecalculateNormals();bandageMesh.RecalculateBounds();
            bandageSkin.sharedMesh=bandageMesh;bandageSkin.bones=bones;bandageSkin.rootBone=upper;dressedBody=skin;return true;
        }
        static BoneWeight FourBones(float[] mixed,int[] boneOf,float total)
        {
            var result=new BoneWeight();float kept=0;var top=new (int bone,float weight)[4];
            for(int slot=0;slot<4;slot++)
            {
                int best=0;for(int k=1;k<mixed.Length;k++)if(mixed[k]>mixed[best])best=k;
                if(mixed[best]<=total*.005f)break;top[slot]=(boneOf[best],mixed[best]);kept+=mixed[best];mixed[best]=0;
            }
            if(kept<=0)kept=1;
            result.boneIndex0=top[0].bone;result.weight0=top[0].weight/kept;result.boneIndex1=top[1].bone;result.weight1=top[1].weight/kept;
            result.boneIndex2=top[2].bone;result.weight2=top[2].weight/kept;result.boneIndex3=top[3].bone;result.weight3=top[3].weight/kept;return result;
        }
        void UpdateBandageSleeve()
        {
            if(sceneTask?.id=="D1_02")return;
            bool shown=State.phase<=1&&State.Done("D1_02")&&BandageMocap;
            if(shown)EnsureDressingArt();
            DressUpperArm(1,shown);
        }
    }
}
