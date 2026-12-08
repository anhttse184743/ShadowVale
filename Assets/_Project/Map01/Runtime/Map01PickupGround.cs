using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowVale.Map01
{
    /// <summary>Support for pickups, including bare terrain and walkable floors under cover.</summary>
    internal static class Map01PickupGround
    {
        internal static MeshCollider FindTerrain(Scene scene) =>
            scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MeshCollider>())
                .FirstOrDefault(collider => collider.name.StartsWith("Continuous hills", System.StringComparison.Ordinal));

        internal static bool TryTerrain(MeshCollider terrain, Vector3 at, out RaycastHit hit)
        {
            hit = default;
            if (terrain == null)
                return false;
            float top = terrain.bounds.max.y + 1f;
            return terrain.Raycast(new Ray(new Vector3(at.x, top, at.z), Vector3.down), out hit, terrain.bounds.size.y + 2f);
        }

        internal static bool TrySupport(Vector3 at, out RaycastHit support, float drop = 6f)
        {
            // A ray starting high can select the roof instead of the room underneath.
            var hits = Physics.RaycastAll(at + Vector3.up * .15f, Vector3.down, drop + .15f, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            support = default;
            foreach (var hit in hits)
            {
                if (hit.distance >= nearest || hit.normal.y < .4f || hit.collider.attachedRigidbody != null ||
                    hit.collider is CharacterController || hit.collider.GetComponentInParent<Animator>() != null)
                    continue;
                nearest = hit.distance;
                support = hit;
            }
            return support.collider != null;
        }

        internal static void Rest(GameObject view, float height, float heightFraction = 0f)
        {
            var renderers = view.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return;
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            view.transform.position += Vector3.up * (height - bounds.min.y + bounds.size.y * heightFraction);
        }
    }
}
