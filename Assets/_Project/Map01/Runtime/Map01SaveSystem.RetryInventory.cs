using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ShadowVale.Map01
{
    public sealed partial class Map01SaveSystem
    {
        // Optional in v7. An exhausted point has no stones left. The only partial pickups
        // are limited by the stone pocket. Player-created drops are persisted separately.
        [Serializable] private sealed class Pickup
        {
            public string id;
            public int stones;
            public float refill;
        }

        private readonly Dictionary<string, Pickup> pendingPickups = new(StringComparer.Ordinal);

        private static bool IsPickup(ForestPoint point) =>
            point != null && !string.IsNullOrEmpty(point.id) &&
            (point.kind is ForestPointKind.Loot or ForestPointKind.Chest or ForestPointKind.Stones) &&
            !point.id.StartsWith(Map01Drops.IdPrefix, StringComparison.Ordinal);

        private static void RememberPickup(ForestPoint p, Dictionary<string, Pickup> records)
        {
            if (!IsPickup(p) || !(p.used || p.partiallyTaken)) return;
            records[p.id] = new Pickup {
                id = p.id,
                stones = p.used ? 0 : p.items[0].count,
                refill = p.used && p.restockSeconds > 0 ? Mathf.Max(0, p.restockAt - Time.time) : 0
            };
        }

        internal void PickupRemoved(ForestPoint point) => RememberPickup(point, pendingPickups);

        private Pickup[] CapturePickups()
        {
            // Some sources won't exist until a character or a later wave spawns again.
            var records = new Dictionary<string, Pickup>(pendingPickups, StringComparer.Ordinal);
            foreach (var p in mission.Interactables) RememberPickup(p, records);
            return records.Values.OrderBy(p => p.id, StringComparer.Ordinal).ToArray();
        }

        private void RestorePickups(CheckpointData data)
        {
            pendingPickups.Clear();
            foreach (var record in data.pickups ?? Array.Empty<Pickup>())
                if (record != null && !string.IsNullOrEmpty(record.id)) pendingPickups[record.id] = record;
            // Old saves only list used points. Retain late spawns even before another save.
            foreach (var id in data.used)
                if (!string.IsNullOrEmpty(id) && (id.StartsWith("loot_", StringComparison.Ordinal)
                    || id.StartsWith(Map01Logistics.GunPointPrefix, StringComparison.Ordinal)))
                    pendingPickups.TryAdd(id, new Pickup { id = id });
            foreach (var p in mission.Interactables)
                if (IsPickup(p)) ApplyPendingPickup(p);
        }

        internal void ApplyPendingPickup(ForestPoint point)
        {
            if (pendingPickups.Count == 0 || !IsPickup(point) || !pendingPickups.TryGetValue(point.id, out var record)) return;
            pendingPickups.Remove(point.id);
            point.used = record.stones <= 0;
            point.partiallyTaken = !point.used;
            if (point.used)
                point.restockAt = Time.time + Mathf.Clamp(record.refill, 0, point.restockSeconds);
            else
            {
                point.items = new[] { new ForestIngredient { item_id = "stone", count = record.stones } };
                if (point.id.StartsWith(Map01RescueStones.IdPrefix, StringComparison.Ordinal))
                    point.label = $"Đá ném — {record.stones} viên";
            }
        }
    }
}
