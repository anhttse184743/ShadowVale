using System;
using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>
    /// Where the wild-greens bushes grow on Map 1, worked out from the map by the editor tool
    /// (ShadowVale > Map 1 > Đặt bụi rau dại) and spawned at run time by <see cref="Map01ForageSites"/>,
    /// so Map 1.unity itself is not touched. Run the tool again after moving camps, guards or the river.
    /// </summary>
    public sealed class Map01ForageSiteData : ScriptableObject
    {
        public const string ResourcePath = "Forage/Map01ForageSites";

        [Serializable]
        public struct Site
        {
            public Vector3 position;
            [Tooltip("Degrees about the vertical.")]
            public float yaw;
            [Tooltip("Which of the bush models (A, B, C).")]
            public int style;
            [Tooltip("Bundles of wild greens picked here at a time.")]
            public int greens;
        }

        public Site[] sites = Array.Empty<Site>();

        [Tooltip("Seconds until a picked bush has greens again.")]
        public float regrowSeconds = 240f;

        [Tooltip("The bush models, Forage_wild_greens_A/B/C.")]
        public GameObject[] bushes = Array.Empty<GameObject>();
    }
}
