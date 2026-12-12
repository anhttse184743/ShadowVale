using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>Clip references for the tutorial film, separate from map geometry and actor prefabs.</summary>
    public sealed class TutorialCaptureAssets : ScriptableObject
    {
        [System.Serializable]
        public sealed class FootVertex
        {
            public int vertexIndex;
            public int[] boneIndices;
            public Vector3[] boneLocalPoints;
            public Vector4 weights;
        }
        [System.Serializable]
        public sealed class FootMesh
        {
            public string rendererPath;
            public int vertexCount;
            public FootVertex[] left, right;
        }
        public AnimationClip run, hit, idle, startled, enemyRun, enemyAim, enemyFire, enemyWalk, unarmedWalk;
        /// <summary>Soldier takes built for this film in Blender (10/12, `chuyen_dong\Dich_Linh_TanThu_10-12.blend`).</summary>
        public AnimationClip guardIdle, enemyShove, enemySmash, enemyRunStop, enemyDrag;
        // 11/12 round 3 (Blender): the gunman raises, aims and fires (TT_NgamBan); Hùng runs clutching the shot arm (HT_ChayOmTay).
        public AnimationClip enemyAimFire, hitRun;
        /// <summary>Mission 0 (11/12): the allied commander at the briefing table, Map 1's opening clips.</summary>
        public AnimationClip commanderIdle, commanderTalk, commanderPoint;
        /// <summary>Mission 0 (11/12): Hùng stands at ease (rifle lowered across the body, muzzle down-left) while the
        /// commander talks — Nam's clip Nam_Rifle_AtEase, built in Blender (`chuyen_dong\Nam_NghiSung_11-12.blend`).</summary>
        public AnimationClip hungAtEase;
        /// <summary>Mission 0 (12/12): "Rõ." — he straightens up and nods once, at ease with the rifle (Nam_Rifle_AtEase_Nod).</summary>
        public AnimationClip hungNod;
        public UnityEngine.Rendering.VolumeProfile concussionProfile;
        public FootMesh[] footMeshes;
        public static TutorialCaptureAssets Load() => Resources.Load<TutorialCaptureAssets>("TutorialCapture");
    }
}
