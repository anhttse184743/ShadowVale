using System.Collections.Generic;
using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>
    /// Wild greens to pick along the river (Map01ForageSiteData). Each bush is an ordinary loot
    /// <see cref="ForestPoint"/>: [E] puts its bundles of greens in the bag, the prompt and the save (which
    /// bushes are picked, how long until they regrow) work as for any loot. A picked bush is cut low and
    /// grows back to full over <see cref="Map01ForageSiteData.regrowSeconds"/>, when it has greens again.
    /// </summary>
    public sealed class Map01ForageSites : MonoBehaviour
    {
        public const string IdPrefix = "forage_", Item = "wild_greens", Label = "Hái rau dại";
        /// <summary>How tall (of its full height) a bush stands straight after picking.</summary>
        public const float PickedHeight = .4f;

        private sealed class Site
        {
            public ForestPoint point;
            public Transform bush;
            public int greens;
            public bool wasUsed;
        }

        private readonly List<Site> sites = new List<Site>();
        private readonly Dictionary<ForestPoint, Site> byPoint = new Dictionary<ForestPoint, Site>();
        private Map01Mission mission;

        public int Count => sites.Count;
        /// <summary>The bush's point, in the order of the data asset.</summary>
        public ForestPoint Point(int index) => sites[index].point;
        /// <summary>How tall the bush stands now, 1 = full.</summary>
        public float Height(ForestPoint point) => byPoint[point].bush.localScale.y;

        /// <summary>
        /// Plants the bushes. Called while the mission sets itself up, before anything asks for its points:
        /// a save restored a moment later finds them already there to mark as picked.
        /// </summary>
        public static Map01ForageSites Attach(Map01Mission owner)
        {
            var existing = owner.GetComponent<Map01ForageSites>();
            if (existing != null) return existing;
            var data = Resources.Load<Map01ForageSiteData>(Map01ForageSiteData.ResourcePath);
            if (data == null || data.sites.Length == 0) return null;
            var added = owner.gameObject.AddComponent<Map01ForageSites>();
            added.mission = owner;
            added.Spawn(data);
            return added;
        }

        private void Spawn(Map01ForageSiteData data)
        {
            var root = new GameObject("Forage sites").transform;
            var terrain = Map01PickupGround.FindTerrain(mission.gameObject.scene);
            for (int i = 0; i < data.sites.Length; i++)
            {
                var entry = data.sites[i];
                var site = new GameObject($"Forage site {i:00}");
                site.transform.SetParent(root, false);
                Vector3 at = entry.position;
                if (Map01PickupGround.TryTerrain(terrain, at, out var hit) || Map01PickupGround.TrySupport(at + Vector3.up * .5f, out hit, 30f)) at = hit.point;
                site.transform.SetPositionAndRotation(at, Quaternion.Euler(0, entry.yaw, 0));

                Transform bush;
                var model = data.bushes.Length > 0 ? data.bushes[Mathf.Abs(entry.style) % data.bushes.Length] : null;
                if (model != null)
                {
                    bush = Instantiate(model, site.transform, false).transform;
                    foreach (var collider in bush.GetComponentsInChildren<Collider>()) Destroy(collider);
                }
                else
                {
                    // No models assigned: a green lump where the bush would be.
                    var lump = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(lump.GetComponent<Collider>());
                    lump.transform.SetParent(site.transform, false);
                    lump.transform.localPosition = Vector3.up * .1f; lump.transform.localScale = new Vector3(.5f, .25f, .5f);
                    lump.GetComponent<Renderer>().material.color = new Color(.12f, .3f, .08f);
                    bush = new GameObject("Bush").transform; bush.SetParent(site.transform, false); lump.transform.SetParent(bush, true);
                }
                bush.name = "Bush";
                // The roots sit a little in the ground, so a slope does not show daylight under one side.
                bush.localPosition = Vector3.down * .02f;

                var point = site.AddComponent<ForestPoint>();
                point.id = IdPrefix + i.ToString("00");
                point.kind = ForestPointKind.Loot;
                point.label = Label;
                point.radius = 1.6f;
                point.items = new[] { new ForestIngredient { item_id = Item, count = Mathf.Max(1, entry.greens) } };
                point.restockSeconds = data.regrowSeconds;

                var record = new Site { point = point, bush = bush, greens = Mathf.Max(1, entry.greens) };
                sites.Add(record);
                byPoint[point] = record;
                mission.RegisterPoint(point);
            }
        }

        /// <summary>The nearest bush with greens on it within <paramref name="within"/> metres; null if none.</summary>
        public ForestPoint Nearest(Vector3 from, float within)
        {
            ForestPoint nearest = null;
            float best = within;
            foreach (var site in sites)
            {
                if (site.point.used) continue;
                float distance = Vector3.Distance(from, site.point.transform.position);
                if (distance < best) { best = distance; nearest = site.point; }
            }
            return nearest;
        }

        private void Update()
        {
            foreach (var site in sites)
            {
                var point = site.point;
                if (point == null) continue; // The map is being unloaded.
                // Grown back, or a save from before it was picked: the same bundles as at the start.
                if (site.wasUsed && !point.used) point.items = new[] { new ForestIngredient { item_id = Item, count = site.greens } };
                site.wasUsed = point.used;
                float height = 1f;
                if (point.used)
                {
                    float left = point.restockSeconds > 0 ? Mathf.Clamp01((point.restockAt - Time.time) / point.restockSeconds) : 1f;
                    height = Mathf.Lerp(1f, PickedHeight, left);
                }
                var size = new Vector3(Mathf.Lerp(.8f, 1f, height), height, Mathf.Lerp(.8f, 1f, height));
                if (site.bush.localScale != size) site.bush.localScale = size;
            }
        }
    }
}
