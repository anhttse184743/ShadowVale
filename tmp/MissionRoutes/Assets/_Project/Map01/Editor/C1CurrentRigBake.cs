using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
namespace ShadowVale.Map01.Editor
{
    public static class C1CurrentRigBake
    {
        const string Source="SourceArt/Map02_C1_CurrentCast_20261128/";
        [Serializable]public class Rig{public string root;public float scale;public Bone[] bones;}
        [Serializable]public class Bone{public string name,path,parent;public Vector3 position;public Quaternion rotation;public Vector3 scale;}
        [Serializable]public class Take{public float fps;public Rest[] bones;public Frame[] frames;public float[] hung;}
        [Serializable]public class Rest{public string name,parent;public float[] position,rotation;}
        [Serializable]public class Frame{public float time;public float[] positions,rotations;}
        [Serializable]public class Travel{public float[] hung;}
        static Vector3 V(float[] a,int i=0)=>new(a[i],a[i+1],a[i+2]);
        static Quaternion Q(float[] a,int i=0)=>new Quaternion(a[i],a[i+1],a[i+2],a[i+3]).normalized;
        static Matrix4x4 R(Quaternion q)=>Matrix4x4.Rotate(q);
        public static void Dump()
        {
            var go=UnityEngine.Object.Instantiate(Resources.Load<Map01HungVisual>("Characters/HungVisual"));var actor=go.actor;
            try{
                var rig=new Rig{root=actor.name,scale=actor.humanScale,bones=actor.GetComponentsInChildren<Transform>(true).Where(t=>t!=actor.transform).Select(t=>new Bone{name=t.name,path=AnimationUtility.CalculateTransformPath(t,actor.transform),parent=t.parent.name,position=t.localPosition,rotation=t.localRotation,scale=t.localScale}).ToArray()};
                File.WriteAllText(Source+"unity-rig.json",JsonUtility.ToJson(rig,true));Debug.Log("C1_CURRENT_RIG "+actor.name+" scale="+actor.transform.lossyScale+" humanScale="+actor.humanScale+" bones="+rig.bones.Length);
            }finally{UnityEngine.Object.DestroyImmediate(go.gameObject);}
        }
        public static void Bake(){BakeActor(false);BakeActor(true);}
        static void BakeActor(bool nam)
        {
            string who=nam?"Nam":"Hung";
            var take=JsonUtility.FromJson<Take>(File.ReadAllText(Source+who+"_C1_CurrentCast_v5.json"));
            var go=nam?UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab")):UnityEngine.Object.Instantiate(Resources.Load<Map01HungVisual>("Characters/HungVisual")).gameObject;
            var actor=nam?go.GetComponentInChildren<Animator>():go.GetComponent<Map01HungVisual>().actor;
            try{
                var names=take.bones.ToDictionary(b=>b.name);var nodes=actor.GetComponentsInChildren<Transform>(true).Where(t=>names.ContainsKey(t.name)).ToDictionary(t=>t.name);
                if(nodes.Count!=take.bones.Length)throw new InvalidOperationException("The authored take must match every bone in the live cast.");
                var skin=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(s=>s.sharedMesh.vertexCount).First();
                var meshToActor=actor.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix;var bind=new Dictionary<string,Matrix4x4>();
                var bindposes=skin.sharedMesh.bindposes;for(int i=0;i<skin.bones.Length;i++)if(skin.bones[i]!=null)bind[skin.bones[i].name]=meshToActor*bindposes[i].inverse;
                Matrix4x4 Bind(Transform t){if(t==actor.transform)return Matrix4x4.identity;if(bind.TryGetValue(t.name,out var m))return m;return Bind(t.parent)*Matrix4x4.TRS(t.localPosition,t.localRotation,t.localScale);}
                Vector3 P(string name)=>Bind(nodes[name]).GetColumn(3);
                var c=Matrix4x4.zero;c.m00=-1;c.m12=1;c.m21=-1;c.m33=1;
                Vector3 S(string name)=>c.MultiplyPoint3x4(V(names[name].position));
                Quaternion Basis(Vector3 right,Vector3 up)=>Quaternion.LookRotation(Vector3.Cross(right,up).normalized,up.normalized);
                var fit=Basis(P("RightArm")-P("LeftArm"),P("Head")-P("Hips"))*Quaternion.Inverse(Basis(S("RightArm")-S("LeftArm"),S("Head")-S("Hips")));
                float scale=Vector3.Distance(P("Head"),P("Hips"))/Vector3.Distance(S("Head"),S("Hips"));
                var map=R(fit)*c;var unmap=map.inverse;var offset=P("Hips")-fit*S("Hips")*scale;
                float error=take.bones.Where(b=>bind.ContainsKey(b.name)).Max(b=>Vector3.Distance(P(b.name),map.MultiplyPoint3x4(V(b.position))*scale+offset));
                Debug.Log($"C1_CURRENT_BIND scale={scale:F6} fit={fit.eulerAngles:F3} offset={offset:F5} maxRestError={error:F6}");
                if(error>.015f)throw new InvalidOperationException("The Blender source differs from the live bind pose: "+error);
                var clip=new AnimationClip{name=who+"_C1_CurrentCast_v5",legacy=true,frameRate=take.fps,wrapMode=WrapMode.ClampForever};
                for(int bi=0;bi<take.bones.Length;bi++){
                    var bone=take.bones[bi];var node=nodes[bone.name];string path=AnimationUtility.CalculateTransformPath(node,actor.transform);
                    var local=Bind(node.parent).inverse*Bind(node);var pos=(Vector3)local.GetColumn(3);var keys=new List<Keyframe>[7];for(int k=0;k<7;k++)keys[k]=new List<Keyframe>();Quaternion previous=Quaternion.identity;
                    foreach(var frame in take.frames){
                        Quaternion World(string name){int index=Array.FindIndex(take.bones,b=>b.name==name);var delta=map*R(Q(frame.rotations,index*4))*R(Q(names[name].rotation)).inverse*unmap;return delta.rotation*Bind(nodes[name]).rotation;}
                        var world=World(bone.name);var parent=names.ContainsKey(node.parent.name)?World(node.parent.name):Bind(node.parent).rotation;
                        var rotation=Quaternion.Inverse(parent)*world;if(keys[0].Count>0&&Quaternion.Dot(previous,rotation)<0)rotation=new Quaternion(-rotation.x,-rotation.y,-rotation.z,-rotation.w);previous=rotation;
                        Vector3 Position(string name){int index=Array.FindIndex(take.bones,b=>b.name==name);return map.MultiplyPoint3x4(V(frame.positions,index*3))*scale+offset;}
                        var parentPosition=names.ContainsKey(node.parent.name)?Position(node.parent.name):(Vector3)Bind(node.parent).GetColumn(3);
                        var parentMatrix=Matrix4x4.TRS(parentPosition,parent,Bind(node.parent).lossyScale);var position=parentMatrix.inverse.MultiplyPoint3x4(Position(bone.name));
                        float[] values={rotation.x,rotation.y,rotation.z,rotation.w,position.x,position.y,position.z};for(int k=0;k<7;k++)keys[k].Add(new Keyframe(frame.time,values[k]));
                    }
                    for(int k=0;k<7;k++){
                        var reduced=keys[k];var curve=new AnimationCurve(reduced.ToArray());
                        for(int i=0;i<curve.length;i++){AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.Linear);}
                        clip.SetCurve(path,typeof(Transform),(k<4?"localRotation.":"localPosition.")+"xyzw"[k<4?k:k-4],curve);
                    }
                }
                clip.EnsureQuaternionContinuity();string pathClip="Assets/Resources/Map02ArrivalC1/"+who+"_CurrentCast_v5.anim";
                var old=AssetDatabase.LoadAssetAtPath<AnimationClip>(pathClip);if(old==null)AssetDatabase.CreateAsset(clip,pathClip);else{EditorUtility.CopySerialized(clip,old);UnityEngine.Object.DestroyImmediate(clip);clip=old;}
                string travelPath="Assets/Resources/Map02ArrivalC1/C1"+who+"CurrentTravel.json";File.WriteAllText(travelPath,JsonUtility.ToJson(new Travel{hung=take.hung}));AssetDatabase.ImportAsset(travelPath,ImportAssetOptions.ForceSynchronousImport);
                var data=Resources.Load<Map02ArrivalC1Data>("Map02ArrivalC1/Approved");if(nam){data.namCurrentMotion=clip;data.namCurrentTravel=AssetDatabase.LoadAssetAtPath<TextAsset>(travelPath);}else{data.hungCurrentMotion=clip;data.hungCurrentTravel=AssetDatabase.LoadAssetAtPath<TextAsset>(travelPath);}
                using(var sha=SHA256.Create())data.hungCurrentSourceSha256=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(Source+"Hung_C1_CurrentCast_v5.blend"))).Replace("-","").ToLowerInvariant();
                EditorUtility.SetDirty(data);EditorUtility.SetDirty(clip);AssetDatabase.SaveAssets();Debug.Log("C1_CURRENT_BAKE_PASS "+clip.length+" seconds / "+take.bones.Length+" bones");
            }finally{UnityEngine.Object.DestroyImmediate(go);}
        }
        static List<Keyframe> Reduce(List<Keyframe> keys,float tolerance)
        {
            var keep=new SortedSet<int>{0,keys.Count-1};void Visit(int a,int b){if(b-a<2)return;float worst=tolerance;int at=-1;for(int i=a+1;i<b;i++){float expected=Mathf.Lerp(keys[a].value,keys[b].value,(keys[i].time-keys[a].time)/(keys[b].time-keys[a].time));float error=Mathf.Abs(keys[i].value-expected);if(error>worst){worst=error;at=i;}}if(at<0)return;keep.Add(at);Visit(a,at);Visit(at,b);}Visit(0,keys.Count-1);return keep.Select(i=>keys[i]).ToList();
        }
    }
}
