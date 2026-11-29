using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object=UnityEngine.Object;
namespace ShadowVale.Map01.Tests
{
    public sealed class CurrentC1BlenderTests
    {
        const string Source="SourceArt/Map02_C1_CurrentCast_20261128/";
        [Serializable]class Take{public float runtimeScale,runtimeOffset;public Bone[] bones;public Frame[] frames;public float[] hung;public Surface[] surfaces;public Contact[] contacts;}
        [Serializable]class Bone{public string name;}
        [Serializable]class Frame{public float time;public float[] positions;}
        [Serializable]class Surface{public float t,floor,min;public string part;}
        [Serializable]class Contact{public int frame;public float[] Hips,Head,LeftHand,RightHand,LeftLeg,RightLeg,LeftFoot,RightFoot;}
        static Vector3 V(float[] a,int i=0)=>new(a[i],a[i+1],a[i+2]);
        static Vector3 Convert(Vector3 p)=>new(-p.x,p.z,-p.y);
        [TestCase("Hung"),TestCase("Nam")]
        public void DirectTakeMatchesTheBlenderJointsWithoutRetargeting(string role)
        {
            var data=Resources.Load<Map02ArrivalC1Data>("Map02ArrivalC1/Approved");var clip=role=="Hung"?data.hungCurrentMotion:data.namCurrentMotion;Assert.NotNull(clip);Assert.True(clip.legacy);Assert.AreEqual(8.7f,clip.length,.001f);
            var take=JsonUtility.FromJson<Take>(File.ReadAllText(Source+role+"_C1_CurrentCast_v5.json"));
            var prefab=role=="Hung"?Resources.Load<Map01HungVisual>("Characters/HungVisual").gameObject:UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab");
            var go=Object.Instantiate(prefab);var actor=role=="Hung"?go.GetComponent<Map01HungVisual>().actor:go.GetComponentInChildren<Animator>();
            try{
                var boneNames=take.bones.Select(b=>b.name).ToHashSet();var nodes=actor.GetComponentsInChildren<Transform>(true).Where(t=>boneNames.Contains(t.name)).ToDictionary(t=>t.name);float scale=role=="Hung"?take.runtimeScale:1;
                foreach(int frameIndex in new[]{0,16,31,48,81,94,106,126,159,261}){
                    var frame=take.frames[frameIndex];clip.SampleAnimation(actor.gameObject,frame.time);
                    foreach(string name in new[]{"Hips","Head","LeftArm","LeftForeArm","LeftHand","RightArm","RightForeArm","RightHand","LeftLeg","RightLeg","LeftFoot","RightFoot"}){
                        int i=Array.FindIndex(take.bones,b=>b.name==name);var expected=Convert(V(frame.positions,i*3))/scale;var actual=actor.transform.InverseTransformPoint(nodes[name].position);
                        if(Vector3.Distance(expected,actual)>.003f){
                            Directory.CreateDirectory("Logs/C1CurrentPoseChecks");var lines=new System.Collections.Generic.List<string>{role+" "+frameIndex+" "+name+" expected="+expected.ToString("F6")+" actual="+actual.ToString("F6")};
                            var skin=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(r=>r.sharedMesh.vertexCount).First();var meshToActor=actor.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix;var binds=skin.sharedMesh.bindposes;
                            for(var node=nodes[name];node!=actor.transform;node=node.parent){int joint=Array.IndexOf(skin.bones,node);var bm=joint>=0?meshToActor*binds[joint].inverse:Matrix4x4.identity;string path=UnityEditor.AnimationUtility.CalculateTransformPath(node,actor.transform);
                                lines.Add(node.name+" localP="+node.localPosition.ToString("F6")+" localS="+node.localScale.ToString("F6")+" actualWorldS="+(actor.transform.worldToLocalMatrix*node.localToWorldMatrix).lossyScale.ToString("F6")+" bindS="+bm.lossyScale.ToString("F6"));
                                foreach(var binding in UnityEditor.AnimationUtility.GetCurveBindings(clip).Where(b=>b.path==path))lines.Add("  "+binding.propertyName+"="+UnityEditor.AnimationUtility.GetEditorCurve(clip,binding).Evaluate(frame.time));
                            }
                            File.AppendAllLines("Logs/C1CurrentPoseChecks/differences.txt",lines);
                        }
                        Assert.Less(Vector3.Distance(expected,actual),.003f,role+" frame "+frameIndex+" "+name+" must reproduce Blender within 3 mm.");
                    }
                }
            }finally{Object.DestroyImmediate(go);}
        }
        [Serializable]class SkinReference{public SkinRow[] rows;}
        [Serializable]class SkinRow{public int frame;public string side;public float[] min,max;}
        [Test]public void HungShoesMatchTheAuthoredSkinThroughoutTheRise()
        {
            var reference=JsonUtility.FromJson<SkinReference>(File.ReadAllText(Source+"SkinFootBounds.json"));
            var go=Object.Instantiate(Resources.Load<Map01HungVisual>("Characters/HungVisual"));var actor=go.actor;
            var baked=new Mesh();
            try{
                var skin=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(r=>r.sharedMesh.vertexCount).First();
                var weights=skin.sharedMesh.boneWeights;var clip=Resources.Load<Map02ArrivalC1Data>("Map02ArrivalC1/Approved").hungCurrentMotion;
                var report=new System.Collections.Generic.List<string>();float worst=0;
                foreach(var row in reference.rows){
                    clip.SampleAnimation(actor.gameObject,(row.frame-1)/30f);
                    int foot=Array.FindIndex(skin.bones,b=>b.name==row.side+"Foot"),toe=Array.FindIndex(skin.bones,b=>b.name==row.side+"ToeBase");
                    Assert.GreaterOrEqual(foot,0);Assert.GreaterOrEqual(toe,0);
                    // Use the same bind matrices as GPU skinning. BakeMesh's scale flag is ambiguous
                    // on this imported hierarchy (renderer scale and armature scale differ).
                    var points=skin.sharedMesh.vertices;var binds=skin.sharedMesh.bindposes;var matrices=new Matrix4x4[skin.bones.Length];
                    for(int b=0;b<matrices.Length;b++)matrices[b]=actor.transform.worldToLocalMatrix*skin.bones[b].localToWorldMatrix*binds[b];
                    Bounds bounds=default;int count=0;
                    for(int i=0;i<points.Length;i++){
                        var w=weights[i];float sum=0;
                        if(w.boneIndex0==foot||w.boneIndex0==toe)sum+=w.weight0;if(w.boneIndex1==foot||w.boneIndex1==toe)sum+=w.weight1;
                        if(w.boneIndex2==foot||w.boneIndex2==toe)sum+=w.weight2;if(w.boneIndex3==foot||w.boneIndex3==toe)sum+=w.weight3;
                        if(sum<=.45f)continue;var point=matrices[w.boneIndex0].MultiplyPoint3x4(points[i])*w.weight0+matrices[w.boneIndex1].MultiplyPoint3x4(points[i])*w.weight1+matrices[w.boneIndex2].MultiplyPoint3x4(points[i])*w.weight2+matrices[w.boneIndex3].MultiplyPoint3x4(points[i])*w.weight3;if(count++==0)bounds=new Bounds(point,Vector3.zero);else bounds.Encapsulate(point);
                    }
                    Assert.Greater(count,20);
                    float error=Mathf.Max(Vector3.Distance(bounds.min,V(row.min)),Vector3.Distance(bounds.max,V(row.max)));worst=Mathf.Max(worst,error);
                    report.Add(row.frame+" "+row.side+" min="+bounds.min.ToString("F5")+" max="+bounds.max.ToString("F5")+" expectedMin="+V(row.min).ToString("F5")+" expectedMax="+V(row.max).ToString("F5")+" error="+error);

                }
                Directory.CreateDirectory("Logs/C1CurrentPoseChecks");File.WriteAllLines("Logs/C1CurrentPoseChecks/shoe-bounds.txt",report);
                Assert.Less(worst,.015f,"The Unity shoe shape must match the Blender source; see shoe-bounds.txt.");
            }finally{Object.DestroyImmediate(baked);Object.DestroyImmediate(go.gameObject);}
        }
        [Test]public void DirectTakeRestoresTheSkeletonBeforeWalkingResumes()
        {
            var go=Object.Instantiate(Resources.Load<Map01HungVisual>("Characters/HungVisual"));var actor=go.actor;
            try{
                var names=actor.avatar.humanDescription.skeleton.Select(b=>b.name).ToHashSet();var bones=actor.GetComponentsInChildren<Transform>(true).Where(b=>b!=actor.transform&&names.Contains(b.name)).ToArray();
                var positions=bones.Select(b=>b.localPosition).ToArray();var rotations=bones.Select(b=>b.localRotation).ToArray();var scales=bones.Select(b=>b.localScale).ToArray();
                var type=typeof(Map02Arrival).GetNestedType("LandingPose",System.Reflection.BindingFlags.NonPublic);
                var owner=Activator.CreateInstance(type,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public,null,new object[]{actor},null);
                type.GetMethod("Sample").Invoke(owner,new object[]{Resources.Load<Map02ArrivalC1Data>("Map02ArrivalC1/Approved").hungCurrentMotion,4.2f,null});
                ((IDisposable)owner).Dispose();
                for(int i=0;i<bones.Length;i++){
                    Assert.Less(Vector3.Distance(positions[i],bones[i].localPosition),.00001f,bones[i].name+" position on handover");
                    Assert.Less(Quaternion.Angle(rotations[i],bones[i].localRotation),.01f,bones[i].name+" rotation on handover");
                    Assert.Less(Vector3.Distance(scales[i],bones[i].localScale),.00001f,bones[i].name+" scale on handover");
                }
            }finally{Object.DestroyImmediate(go.gameObject);}
        }
        [Test]public void CurrentTakeUsesTheLiveScaleAndHasSurfaceContacts()
        {
            var take=JsonUtility.FromJson<Take>(File.ReadAllText(Source+"Hung_C1_CurrentCast_v5.json"));var calibration=Map01ActorAssets.Load();
            Assert.AreEqual(calibration.namHeight/calibration.hungHeight,take.runtimeScale,.00001f);Assert.AreEqual(-calibration.hungSole*take.runtimeScale,take.runtimeOffset,.00001f);
            foreach(var surface in take.surfaces.Where(s=>s.t>=1&&s.t<=2.8))Assert.Less(Mathf.Abs(surface.min-surface.floor),.012f,surface.part+" must rest on the authored landing at "+surface.t);
            foreach(var contact in take.contacts.Where(c=>c.frame>=32&&c.frame<=81)){
                Assert.That(contact.RightLeg[2],Is.InRange(.035f,.14f),"Supporting knee is over the landing.");Assert.Greater(contact.Head[2],.35f,"No head-first collapse into the boards.");
                Assert.Greater(Vector3.Distance(V(contact.LeftHand),V(contact.LeftFoot)),.14f,"The supporting palm must clear the planted foot.");
            }
        }
    }
}
