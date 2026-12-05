using System;
using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>Real, shallow water surfaces cut into the playable mud mesh.</summary>
    public sealed class Map01ShallowWater : MonoBehaviour
    {
        [Serializable]
        public struct Basin
        {
            public Vector2 center, direction, radius;
            public float level, phase, depth, bend;

            public float BendAt(float along) => bend * Mathf.Sin(along * 4.8f);

            public float RadiusAt(Vector3 point)
            {
                var delta = new Vector2(point.x, point.z) - center;
                float along = Vector2.Dot(delta, direction) / radius.x;
                var cross = new Vector2(-direction.y, direction.x);
                float lateral = Vector2.Dot(delta, cross) / radius.y;
                lateral -= Mathf.Sin(along * 4f + phase) * .16f + BendAt(along);
                float irregular = 1 + .1f * Mathf.Sin(along * 11f + phase)
                    + .07f * Mathf.Cos(lateral * 6f - phase);
                return new Vector2(along, lateral).magnitude / irregular;
            }
        }

        [SerializeField] private MeshCollider ground;
        [SerializeField] private RiverWater ripples;
        [SerializeField] private Basin[] basins = Array.Empty<Basin>();

        public System.Collections.Generic.IReadOnlyList<Basin> Basins => basins;

        public void Configure(MeshCollider terrain, RiverWater water, Basin[] shapes)
        {
            ground = terrain;
            ripples = water;
            basins = shapes;
        }

        public bool TryGetSurface(Vector3 foot, out float elevation)
        {
            elevation = 0;
            foreach (var basin in basins)
            {
                if (foot.y > basin.level + .018f || foot.y < basin.level - basin.depth - .18f ||
                    (new Vector2(foot.x, foot.z) - basin.center).sqrMagnitude > basin.radius.x * basin.radius.x * 1.6f ||
                    basin.RadiusAt(foot) > 1.12f)
                    continue;
                if (Map01PickupGround.TryTerrain(ground, foot, out var bed) &&
                    bed.point.y < basin.level - .009f && Mathf.Abs(bed.point.y - foot.y) < .18f)
                {
                    elevation = basin.level;
                    return true;
                }
            }
            return false;
        }

        public void Step(Vector3 foot, bool landing)
        {
            if (ripples != null && TryGetSurface(foot, out float level))
                ripples.AddSurfaceRipple(new Vector3(foot.x, level, foot.z), landing ? .65f : .34f);
        }
    }
}
