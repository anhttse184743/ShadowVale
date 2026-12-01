using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShadowVale.Map01
{
    // Experimental sampler. The bind-space conversion follows NamMotionBuilder;
    // the copied runtime only uses upper-body rotations and never changes the avatar.
    internal sealed class V41ThrowLayer
    {
        const string Resource = "T005fV41_Throw";
        const int FrameCount = 16;
        readonly Transform[] target;
        readonly Quaternion[][] samples;
        static readonly string[] Upper = {
            "Spine", "Spine1", "Spine2", "Neck", "Head",
            "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
            "RightShoulder", "RightArm", "RightForeArm", "RightHand"
        };

        static Dictionary<string, Transform> Map(GameObject o) => o.GetComponentsInChildren<Transform>(true)
            .GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
        static int Depth(Transform t) { int n=0; while(t.parent!=null) { n++; t=t.parent; } return n; }
        static int Bind(GameObject go)
        {
            var mats = new Dictionary<Transform,Matrix4x4>();
            foreach(var skin in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
                if(skin.sharedMesh==null) continue;
                var binds=skin.sharedMesh.bindposes;
                for(int i=0;i<skin.bones.Length && i<binds.Length;i++)
                    if(skin.bones[i]!=null && !mats.ContainsKey(skin.bones[i]))
                        mats.Add(skin.bones[i],skin.transform.localToWorldMatrix*binds[i].inverse);
            }
            foreach(var entry in mats.OrderBy(x=>Depth(x.Key))) {
                if(entry.Key.parent==null) continue;
                var m=entry.Key.parent.worldToLocalMatrix*entry.Value;
                entry.Key.localPosition=m.GetColumn(3);entry.Key.localRotation=m.rotation;entry.Key.localScale=m.lossyScale;
            }
            return mats.Count;
        }
        static Matrix4x4 InHip(Transform hip, Transform bone)=>hip.worldToLocalMatrix*bone.localToWorldMatrix;
        static Quaternion Basis(Transform h, Dictionary<string,Transform> map)
        {
            Vector3 up=InHip(h,map["Neck"]).GetColumn(3);
            Vector3 right=(Vector3)InHip(h,map["RightArm"]).GetColumn(3)-(Vector3)InHip(h,map["LeftArm"]).GetColumn(3);
            if(up.sqrMagnitude<1e-8f||right.sqrMagnitude<1e-8f) throw new InvalidOperationException("V41 degenerate rest basis");
            return Quaternion.LookRotation(Vector3.Cross(right,up).normalized,up.normalized);
        }

        public V41ThrowLayer(Animator actor)
        {
            var model=Resources.Load<GameObject>(Resource);
            var allClips=Resources.LoadAll<AnimationClip>(Resource).Where(c=>c!=null && !c.name.StartsWith("__preview",StringComparison.Ordinal)).ToArray();
            if(model==null||allClips.Length!=1) throw new InvalidOperationException("V41 FBX or its single animation is missing");
            var clip=allClips[0];
            if(clip.length<.47f || clip.length>.56f) throw new InvalidOperationException("V41 unexpected clip duration: "+clip.length);
            var source=Object.Instantiate(model);source.name="V41 calibration source";
            var saved=actor.GetComponentsInChildren<Transform>(true).Select(t=>(t,t.localPosition,t.localRotation,t.localScale)).ToArray();
            try {
                foreach(var anim in source.GetComponentsInChildren<Animator>(true)) anim.enabled=false;
                foreach(var render in source.GetComponentsInChildren<Renderer>(true)) render.enabled=false;
                int sourceCount=Bind(source), targetCount=Bind(actor.gameObject);
                if(sourceCount<55||targetCount<55)throw new InvalidOperationException("V41 missing bind matrices: "+sourceCount+"/"+targetCount);
                var sm=Map(source);var tm=Map(actor.gameObject);
                var witness=source.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(x=>x.name=="EXPORT_BIND_WITNESS_DO_NOT_RENDER");
                var names=witness.bones.Select(b=>b.name).Distinct().Where(tm.ContainsKey).OrderBy(n=>Depth(tm[n])).ToArray();
                if(names.Length!=62 || Upper.Any(n=>!names.Contains(n)))throw new InvalidOperationException("V41 skeleton is not the 62-bone Nam rig");
                var sh=sm["Hips"];var th=tm["Hips"];
                float sourceForearm=Vector3.Distance(InHip(sh,sm["LeftForeArm"]).GetColumn(3),InHip(sh,sm["LeftHand"]).GetColumn(3));
                float targetForearm=Vector3.Distance(InHip(th,tm["LeftForeArm"]).GetColumn(3),InHip(th,tm["LeftHand"]).GetColumn(3));
                if(sourceForearm<1e-6f || targetForearm<1e-6f)throw new InvalidOperationException("V41 bad forearm scale");
                var units=Matrix4x4.Rotate(Basis(th,tm)*Quaternion.Inverse(Basis(sh,sm)))*Matrix4x4.Scale(Vector3.one*(targetForearm/sourceForearm));
                var sourceHipRest=sh.worldToLocalMatrix;var targetHipRest=th.localToWorldMatrix;
                var sr=names.ToDictionary(n=>n,n=>units*sourceHipRest*sm[n].localToWorldMatrix*units.inverse);
                var tr=names.ToDictionary(n=>n,n=>th.worldToLocalMatrix*tm[n].localToWorldMatrix);
                var parents=names.ToDictionary(n=>n,n=>tm[n].parent);
                var external=names.ToDictionary(n=>n,n=>tm[n].parent.localToWorldMatrix);
                target=Upper.Select(n=>tm[n]).ToArray();samples=new Quaternion[FrameCount][];
                for(int f=0;f<FrameCount;f++) {
                    clip.SampleAnimation(source,Mathf.Min(clip.length,f/30f));
                    var posed=names.ToDictionary(n=>n,n=>targetHipRest*units*sourceHipRest*sm[n].localToWorldMatrix*units.inverse*sr[n].inverse*tr[n]);
                    samples[f]=new Quaternion[Upper.Length];
                    for(int i=0;i<Upper.Length;i++) {
                        string n=Upper[i];var parent=parents[n];
                        var parentWorld=posed.TryGetValue(parent.name,out var p)?p:external[n];
                        samples[f][i]=(parentWorld.inverse*posed[n]).rotation;
                    }
                }
                Debug.Log("V41 mocap sampled on existing rig: "+clip.length+" s, "+names.Length+" bones");
            }
            finally {
                foreach(var entry in saved) if(entry.t!=null) {entry.t.localPosition=entry.localPosition;entry.t.localRotation=entry.localRotation;entry.t.localScale=entry.localScale;}
                Object.Destroy(source);
            }
        }
        public void Apply(float frame,float weight)
        {
            float x=Mathf.Clamp(frame-1f,0f,FrameCount-1);int lo=Mathf.FloorToInt(x),hi=Mathf.Min(FrameCount-1,lo+1);
            for(int i=0;i<target.Length;i++) {
                var q=Quaternion.Slerp(samples[lo][i],samples[hi][i],x-lo);
                target[i].localRotation=Quaternion.Slerp(target[i].localRotation,q,Mathf.Clamp01(weight));
            }
        }
    }
}
