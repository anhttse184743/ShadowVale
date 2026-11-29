using UnityEngine;
namespace ShadowVale.Map01
{
    /// <summary>Source rigs and authored motion for the landing cutscene.</summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(false, sourceAssembly: "ShadowVale.Map01")]
    public sealed class Map02ArrivalC1Data:ScriptableObject
    {
        public GameObject nam,hung;
        public AnimationClip namMotion,hungMotion;
        public Mesh backpackMesh;
        public TextAsset pack,travel,reviewPoses;
        public string sourceSha256;
        public AnimationClip hungCurrentMotion,namCurrentMotion;
        public TextAsset hungCurrentTravel,namCurrentTravel;
        public string hungCurrentSourceSha256;
    }
}
