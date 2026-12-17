using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowVale.Map01
{
    /// <summary>
    /// Where an empty flask fills: in or at the edge of a <see cref="RiverWater"/>. Both maps' rivers run in from
    /// the sea, so what comes up is salt water (water_flask_salt). He fills standing in the shallows, or on the bank
    /// with the water within <see cref="Reach"/> of his feet and not far below them.
    /// </summary>
    public static class SurvivalWater
    {
        /// <summary>How far from his feet the water may be, across and down.</summary>
        public const float Reach = 1.6f, Drop = 1.4f;
        private static RiverWater[] rivers;
        private static Scene riversOf;
        private static readonly Vector3[] Around =
        {
            Vector3.zero, Vector3.forward, Vector3.back, Vector3.left, Vector3.right,
            new Vector3(.7f, 0, .7f), new Vector3(-.7f, 0, .7f), new Vector3(.7f, 0, -.7f), new Vector3(-.7f, 0, -.7f),
        };

        /// <summary>True when <paramref name="feet"/> stand in or beside one of the scene's rivers.</summary>
        public static bool Near(Vector3 feet)
        {
            var scene = SceneManager.GetActiveScene();
            if (rivers == null || riversOf != scene || System.Array.Exists(rivers, r => r == null))
            {
                rivers = Object.FindObjectsByType<RiverWater>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                riversOf = scene;
            }
            foreach (var river in rivers)
            {
                if (river == null || !river.isActiveAndEnabled) continue;
                foreach (var offset in Around)
                    if (river.TrySample(feet + offset * Reach, river.Clock, out var sample)
                        && sample.height > feet.y - Drop && sample.height < feet.y + 1.2f)
                        return true;
            }
            return false;
        }

        /// <summary>Forgets the cached rivers (a test that builds its own).</summary>
        public static void Forget() => rivers = null;
    }
}
