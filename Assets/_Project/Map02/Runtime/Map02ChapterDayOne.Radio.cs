using System.Linq;
using UnityEngine;
namespace ShadowVale.Map01
{
    /// <summary>Hùng is the signaller: the set rides on his back through Day 1 and the night patrol (Tí stares at it; "vác máy").
    /// The manpack (12/12, chuyen_dong\hung_dai_deo_12-12\dung_dai.py) was fitted on his own body and is skinned to his own bones, so the
    /// case stays on its pad and the shoulder straps follow the shirt in every pose.</summary>
    public sealed partial class Map02ChapterDirector
    {
        const string RadioAsset="Map02DayOne/HungRadio",RadioBone="Spine01";
        Transform hungRadio,radioWearer,radioSpine;SkinnedMeshRenderer radioSkin;string[] radioBones;Vector3 radioCentre;
        void BuildHungRadio()
        {
            hungRadio=Group("Hùng's radio set — Day 1 to Night 1",Vector3.zero);hungRadio.gameObject.SetActive(false);
            var model=Resources.Load<GameObject>(RadioAsset);if(model==null){Debug.LogError("Missing "+RadioAsset);return;}
            var source=model.GetComponentInChildren<SkinnedMeshRenderer>(true);radioBones=source.bones.Select(b=>b.name).ToArray();
            var parts=model.GetComponentsInChildren<Transform>(true);
            radioCentre=parts.First(t=>t.name==RadioBone).InverseTransformPoint(parts.First(t=>t.name=="CaseCentre").position);
            var set=new GameObject("Set");set.transform.SetParent(hungRadio,false);radioSkin=set.AddComponent<SkinnedMeshRenderer>();
            radioSkin.sharedMesh=source.sharedMesh;radioSkin.sharedMaterial=Resources.Load<Material>(RadioAsset);radioSkin.updateWhenOffscreen=true;
        }
        void UpdateHungRadio()
        {
            if(radioSkin==null)return;var hung=roles["Hùng"];
            bool worn=State.phase<=1&&sceneTask?.id!="N1_01"&&sceneTask?.id!="N1_04"&&hung.visual!=null&&hung.visual.gameObject.activeInHierarchy&&StrapRadio(hung.visual);   // off for supper and for sleep
            if(hungRadio.gameObject.activeSelf!=worn)hungRadio.gameObject.SetActive(worn);if(!worn)return;
            hungRadio.SetPositionAndRotation(radioSpine.TransformPoint(radioCentre),Quaternion.LookRotation(BodyForward(hung.Animator,hung.transform)));
        }
        /// <summary>Hangs the set on this body's bones, once per body.</summary>
        bool StrapRadio(Transform wearer)
        {
            if(radioWearer==wearer)return radioSpine!=null;
            // The bones his own skin hangs on: other transforms of the model may carry the same names.
            var body=wearer.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(r=>r.sharedMesh.vertexCount).SelectMany(r=>r.bones).Where(b=>b!=null).GroupBy(b=>b.name).ToDictionary(g=>g.Key,g=>g.First());
            radioWearer=wearer;radioSpine=null;
            if(radioBones.Any(b=>!body.ContainsKey(b))){Debug.LogError("Hùng's radio: his body has no "+radioBones.First(b=>!body.ContainsKey(b)));return false;}
            radioSkin.bones=radioBones.Select(b=>body[b]).ToArray();radioSkin.rootBone=radioSpine=body[RadioBone];return true;
        }
    }
}
