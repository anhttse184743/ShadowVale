using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShadowVale.Map01.Editor
{
    /// <summary>
    /// 09/12: the tutorial is Hùng's scouting run along the escort trail Tài cleared through the new mangrove Map 1
    /// (Map01RescueLayout.escortTrail, jetty → shelter), walked the other way: shelter door → wooden jetty. Lessons sit at
    /// metres along that trail (tutorial_layout.json), so a reshaped trail moves the tutorial with it. The boundary fence
    /// and the NavMesh exclusion follow the trail as a bent corridor instead of one straight rectangle.
    /// </summary>
    public static class TutorialTrailRoute
    {
        /// <summary>Shelter door first, then the escort trail reversed (it is stored jetty → shelter).</summary>
        public static Vector3[] FromScene()
        {
            var rescue = Object.FindFirstObjectByType<Map01RescueLayout>();
            if (rescue == null || rescue.escortTrail == null || rescue.escortTrail.Length < 2 || rescue.shelterDoor == null)
                throw new InvalidOperationException("Map 1 has no escort trail (Map01RescueLayout.escortTrail): run Tài's escort trail bake first.");
            var route = new List<Vector3> { rescue.shelterDoor.position };
            foreach (var p in rescue.escortTrail.Reverse())
                if (Vector3.Distance(route[route.Count - 1], p) > .05f) route.Add(p);
            return route.ToArray();
        }

        public static float Length(Vector3[] route) { float d = 0; for (int i = 1; i < route.Length; i++) d += Flat(route[i] - route[i - 1]).magnitude; return d; }

        public static Vector3 At(Vector3[] route, float distance)
        {
            for (int i = 1; i < route.Length; i++) {
                float s = Flat(route[i] - route[i - 1]).magnitude;
                if (distance <= s) return Vector3.Lerp(route[i - 1], route[i], s > 1e-4f ? distance / s : 0);
                distance -= s;
            }
            return route[route.Length - 1];
        }

        /// <summary>Heading at a distance, averaged over ±window metres so the trail's small zigzags do not swing it.</summary>
        public static Vector3 Forward(Vector3[] route, float distance, float window = 4)
        {
            float total = Length(route);
            var d = Flat(At(route, Mathf.Min(total, distance + window)) - At(route, Mathf.Max(0, distance - window)));
            return d.sqrMagnitude > 1e-6f ? d.normalized : Flat(route[route.Length - 1] - route[0]).normalized;
        }

        /// <summary>Distance along the route of the closest route point, and how far off the route p lies.</summary>
        public static float Project(Vector3[] route, Vector3 p, out float offset)
        {
            float best = float.PositiveInfinity, along = 0, walked = 0;
            for (int i = 1; i < route.Length; i++) {
                Vector2 a = Xz(route[i - 1]), b = Xz(route[i]), q = Xz(p), ab = b - a;
                float t = ab.sqrMagnitude < 1e-6f ? 0 : Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                float dist = Vector2.Distance(q, a + ab * t);
                if (dist < best) { best = dist; along = walked + t * ab.magnitude; }
                walked += ab.magnitude;
            }
            offset = best; return along;
        }

        /// <summary>Lessons 0–7 and the land actors from metres along the route; the jetty lessons keep their deck spots.</summary>
        public static void Resolve(TutorialSceneSetup.Layout l, Vector3[] route)
        {
            if (l.lessonAt == null || l.lessonAt.Length != 8) throw new InvalidOperationException("tutorial_layout.json needs 8 lessonAt distances (lessons 0–7).");
            float total = Length(route);
            if (l.lessonAt.Concat(new[] { l.knifeGuardAt, l.shootingGuardAt }).Concat(l.squadAt).Any(d => d < 0 || d > total))
                throw new InvalidOperationException($"A tutorial distance lies beyond the {total:F1} m escort trail.");
            l.trail = route;
            l.routeStart = route[0]; l.routeEnd = route[route.Length - 1];
            for (int i = 0; i < 8; i++) l.starts[i] = At(route, l.lessonAt[i]);
            // Knife lesson: the guard stands on the trail, his back to where the lesson starts; the bush is straight behind
            // him on that line, so "out of the bush, one step, knife" holds however the trail bends.
            var lessonStart = l.starts[4]; var guard = At(route, l.knifeGuardAt);
            var away = Flat(guard - lessonStart).normalized;
            l.knifeGuard = guard; l.knifeGuardYaw = Quaternion.LookRotation(away).eulerAngles.y;
            l.knifeBush = guard - away * l.knifeBushBack;
            // The shooting target and the squad face the lesson start they are seen from.
            var shot = At(route, l.shootingGuardAt) + Right(route, l.shootingGuardAt) * l.shootingGuardSide;
            l.shootingGuard = shot; l.shootingGuardYaw = Quaternion.LookRotation(Flat(l.starts[5] - shot)).eulerAngles.y;
            l.squad = l.squadAt.Select((d, i) => At(route, d) + Right(route, d) * l.squadSide[i]).ToArray();
            var all = route.Concat(l.starts).Concat(l.patrol).Append(l.supply).ToArray();
            l.playMin = new Vector2(all.Min(p => p.x), all.Min(p => p.z)) - Vector2.one * (l.routeHalfWidth + 6);
            l.playMax = new Vector2(all.Max(p => p.x), all.Max(p => p.z)) + Vector2.one * (l.routeHalfWidth + 6);
        }

        public static Vector3 Right(Vector3[] route, float distance) => Vector3.Cross(Vector3.up, Forward(route, distance));

        /// <summary>Fence and invisible walls on both sides of the trail, closed behind the start and past the jetty.</summary>
        public static void Boundary(Transform parent, TutorialSceneSetup.Layout l, Action<Transform, Vector3, Vector3> fence)
        {
            var route = l.trail; float total = Length(route), step = Mathf.Max(2, l.corridorStep);
            var left = new List<Vector3>(); var right = new List<Vector3>();
            for (float d = 0; ; d += step) {
                d = Mathf.Min(d, total);
                var c = At(route, d); var side = Right(route, d, 8) * l.routeHalfWidth;
                left.Add(c - side); right.Add(c + side);
                if (d >= total) break;
            }
            // Caps: 3.5 m behind the shelter door (clear of the doorway), 6 m past the jetty end.
            var back = Forward(route, 0) * 3.5f; var ahead = Forward(route, total) * 6;
            left[0] -= back; right[0] -= back; left[left.Count - 1] += ahead; right[right.Count - 1] += ahead;
            // On the inside of a tight bend the offset line folds back over the trail: drop those posts, the chord between the
            // posts either side runs further inside the bend, clear of the trail.
            bool Clear(Vector3 p) { Project(route, p, out float off); return off >= l.routeHalfWidth - 1.5f; }
            left = left.Where((p, i) => i == 0 || i == left.Count - 1 || Clear(p)).ToList();
            right = right.Where((p, i) => i == 0 || i == right.Count - 1 || Clear(p)).ToList();
            void Box(Vector3 a, Vector3 b, float bottom)
            {
                const float top = 23;
                var go = new GameObject("Tutorial boundary", typeof(BoxCollider)); go.transform.SetParent(parent);
                go.transform.SetPositionAndRotation(new Vector3((a.x + b.x) / 2, (bottom + top) / 2, (a.z + b.z) / 2), Quaternion.LookRotation(Flat(b - a)));
                go.GetComponent<BoxCollider>().size = new Vector3(.5f, top - bottom, Flat(b - a).magnitude + .5f);
            }
            // 11/12 (mission 0): the corridor's west wall crosses the underground shelter. Over the shelter's rooms the wall
            // starts just above their ceiling, so Hùng can walk from the briefing table to the door; above ground it still closes.
            void Wall(Vector3 a, Vector3 b)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(Flat(b - a).magnitude / .5f));
                int runStart = 0; float? runCeiling = CeilingOver(Vector3.Lerp(a, b, .5f / n));
                for (int i = 1; i <= n; i++) {
                    float? c = i < n ? CeilingOver(Vector3.Lerp(a, b, (i + .5f) / n)) : null;
                    if (i < n && c.HasValue == runCeiling.HasValue) { if (c.HasValue) runCeiling = Mathf.Max(runCeiling.Value, c.Value); continue; }
                    Box(Vector3.Lerp(a, b, runStart / (float)n), Vector3.Lerp(a, b, i / (float)n), runCeiling.HasValue ? runCeiling.Value + .05f : -7);
                    runStart = i; runCeiling = c;
                }
                fence(parent, a, b);
            }
            for (int i = 1; i < left.Count; i++) { Wall(left[i - 1], left[i]); Wall(right[i - 1], right[i]); }
            Wall(left[0], right[0]); Wall(left[left.Count - 1], right[right.Count - 1]);
            ExcludeOutside(parent, l, left, right);
        }

        /// <summary>The shelter ceiling height above p when p lies over one of the shelter's rooms (floor at the commander's
        /// level, roof of the shelter overhead), else null.</summary>
        static float? CeilingOver(Vector3 p)
        {
            var post = Object.FindFirstObjectByType<Map01Mission>()?.alliedCommanderPost;
            if (post == null || post.parent == null) return null;
            var shelter = post.parent; var origin = new Vector3(p.x, post.position.y + .8f, p.z);
            bool Mine(RaycastHit h) => h.collider.transform.IsChildOf(shelter);
            var floor = Physics.RaycastAll(origin, Vector3.down, 1.4f, ~0, QueryTriggerInteraction.Ignore).Where(Mine).ToArray();
            var roof = Physics.RaycastAll(origin, Vector3.up, 4f, ~0, QueryTriggerInteraction.Ignore).Where(Mine).ToArray();
            if (floor.Length == 0 || roof.Length == 0) return null;
            return roof.Min(h => h.point.y);
        }

        static Vector3 Right(Vector3[] route, float distance, float window) => Vector3.Cross(Vector3.up, Forward(route, distance, window));

        /// <summary>
        /// Not-walkable strips just outside each fence segment, so the NavMesh ends at the fence. A strip that would eat more
        /// than 2.5 m into the corridor (on the inside of a bend) is left out; the fence alone still closes the corridor there.
        /// </summary>
        static void ExcludeOutside(Transform parent, TutorialSceneSetup.Layout l, List<Vector3> left, List<Vector3> right)
        {
            const float width = 10;
            var samples = Enumerable.Range(0, Mathf.CeilToInt(Length(l.trail))).Select(d => At(l.trail, d)).ToArray();
            void Strip(Vector3 a, Vector3 b, float outward)
            {
                var along = Flat(b - a); if (along.sqrMagnitude < .01f) return;
                var normal = Vector3.Cross(Vector3.up, along.normalized) * outward;
                var center = (a + b) / 2 + normal * (width / 2 + .4f);
                var rotation = Quaternion.LookRotation(along.normalized);
                var size = new Vector3(width, 80, along.magnitude + 1);
                foreach (var p in samples) {
                    var local = Quaternion.Inverse(rotation) * Flat(p - center);
                    if (Mathf.Abs(local.x) < size.x / 2 + l.routeHalfWidth - 2.5f && Mathf.Abs(local.z) < size.z / 2 + 1) return;
                }
                var go = new GameObject("Tutorial nav exclusion", typeof(NavMeshModifierVolume)); go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(new Vector3(center.x, 15, center.z), rotation);
                var volume = go.GetComponent<NavMeshModifierVolume>(); volume.size = size; volume.area = 1;
            }
            for (int i = 1; i < left.Count; i++) { Strip(left[i - 1], left[i], -1); Strip(right[i - 1], right[i], 1); }
        }

        static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
        static Vector2 Xz(Vector3 v) => new(v.x, v.z);
    }
}
