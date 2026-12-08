using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShadowVale.Map01.Editor
{
    public static partial class Map01WetGround
    {
        private const string RiverbankBanGroup = "Riverbank sonneratia";
        private const float RiverbankPlantingWidth = 16f;

        public static void AddRiverbankSonneratia()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            if (all.Any(t => t.name == RiverbankBanGroup))
                throw new InvalidOperationException("The riverbank planting has already been baked.");
            var ground = all.Single(t => t.name.StartsWith("Continuous hills", StringComparison.Ordinal))
                .GetComponent<MeshCollider>();
            var river = all.Single(t => t.name == "Winding river").GetComponent<RiverWater>();
            var layout = all.Select(t => t.GetComponent<Map01RescueLayout>()).Single(t => t);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Ban.prefab");
            if (!prefab || prefab.GetComponentsInChildren<Collider>(true).Length != 0)
                throw new InvalidOperationException("Expected a decorative bần prefab.");

            var navigation = ground.transform.parent.GetComponent<NavMeshSurface>();
            navigation.RemoveData();
            navigation.AddData();
            Physics.SyncTransforms();
            var routes = Map01StoneSitesBuilder.WalkingRoutes().Append(layout.escortTrail)
                .Where(p => p != null && p.Length > 1).ToArray();
            var stones = AssetDatabase.LoadAssetAtPath<Map01StoneSiteData>(Map01StoneSitesBuilder.AssetPath)
                .sites.Select(s => Xz(s.position));
            var reserved = layout.guardPosts.Concat(layout.pursuitSites)
                .Concat(layout.patrolRoutes.Where(p => p).SelectMany(p => p.Cast<Transform>()))
                .Concat(all.Where(t => t.name.StartsWith("Termite mound", StringComparison.Ordinal)
                    || t.name.StartsWith("B_", StringComparison.Ordinal)))
                .Where(t => t).Select(t => Xz(t.position)).Concat(stones).ToArray();
            var trees = all.Where(t => t.name == "Mangrove visuals" && t.gameObject.activeInHierarchy).ToArray();
            var treePositions = trees.Select(t => Xz(t.position)).ToArray();
            int baseline = trees.Count(t => IsRiverbankSite(river,t.position) &&
                PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject) == prefab);
            if (baseline == 0) throw new InvalidOperationException("No existing bần trees on the riverbanks.");
            int target = Mathf.FloorToInt(baseline * .30f) + 1;

            var random = new System.Random(7017);
            var options = CandidateBankSites(ground,river,routes,reserved,treePositions,random);
            var planted = new List<Vector3>();
            // Alternate between stretches of the river on both banks. Choose a clear opening
            // first in each stretch so the additional trees don't crowd the same few places.
            var stretches = options.GroupBy(c => c.stretch).OrderBy(g => g.Key)
                .Select(g => new Queue<Vector3>(g.OrderByDescending(c => c.score).Select(c => c.position)))
                .ToArray();
            while (planted.Count < target)
            {
                int before = planted.Count;
                foreach (var stretch in stretches)
                {
                    while (stretch.Count != 0)
                    {
                        var position = stretch.Dequeue();
                        if (planted.Any(p => (Xz(p)-Xz(position)).sqrMagnitude < 3.35f*3.35f)) continue;
                        planted.Add(position);
                        break;
                    }
                    if (planted.Count == target) break;
                }
                if (planted.Count == before) break;
            }
            if (planted.Count != target)
                throw new InvalidOperationException($"Only {planted.Count}/{target} clear bần sites on the banks.");

            var parent = new GameObject(RiverbankBanGroup).transform;
            parent.SetParent(ground.transform.parent, false);
            foreach (var position in planted)
            {
                var tree = ((GameObject)PrefabUtility.InstantiatePrefab(prefab,parent)).transform;
                tree.name = "Mangrove visuals";
                tree.SetPositionAndRotation(position,Quaternion.Euler(0,Next(random,0,360),0));
                float spread = Next(random,.62f,.86f);
                tree.localScale = new Vector3(spread,Next(random,.57f,.88f),spread);
                PrefabUtility.RecordPrefabInstancePropertyModifications(tree.gameObject);
                PrefabUtility.RecordPrefabInstancePropertyModifications(tree);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
            Debug.Log($"RIVERBANK bần: {baseline} existing + {planted.Count} new = {baseline+planted.Count} " +
                $"({100f*planted.Count/baseline:F1}% growth across both banks).");
        }

        private static List<(Vector3 position, int stretch, float score)> CandidateBankSites(MeshCollider ground,
            RiverWater river, Vector3[][] routes, Vector2[] reserved, Vector2[] trees, System.Random random)
        {
            var options = new List<(Vector3, int, float)>();
            for (int side = -1; side <= 1; side += 2)
            for (float row = -93; row < 93; row += .85f)
            for (float offset = 1.15f; offset < RiverbankPlantingWidth-.25f; offset += .72f)
            {
                float z = row + Next(random,-.27f,.27f);
                GetBanks(river,z,out float left,out float right);
                var at = new Vector3((side < 0 ? left : right) + side*(offset+Next(random,-.21f,.21f)),0,z);
                var flat = Xz(at);
                if (Mathf.Abs(z-65) < 5.5f ||
                    DryAnchors.Where((p,i) => (p-flat).sqrMagnitude < DryRadii[i]*DryRadii[i]).Any() ||
                    reserved.Any(p => (p-flat).sqrMagnitude < 3.1f*3.1f) ||
                    routes.Any(p => Map01StoneSitesBuilder.NearWay(p,at,3.05f))) continue;
                float gap = Mathf.Sqrt(trees.Min(p => (p-flat).sqrMagnitude));
                if (gap < 2.65f || !TryGround(ground,at,out at.y)) continue;
                if (Physics.OverlapCapsule(at+Vector3.up*1.4f,at+Vector3.up*2.2f,1.05f,~0,
                    QueryTriggerInteraction.Ignore).Any(c => c != ground)) continue;
                if (!HasLevelRootBed(ground,at)) continue;
                options.Add((at, 2*Mathf.FloorToInt((z+94)/23.5f)+(side>0 ? 1 : 0),
                    Mathf.Min(gap,7) - offset*.065f + Next(random,0,.5f)));
            }
            return options;
        }

        private static bool HasLevelRootBed(MeshCollider ground, Vector3 at)
        {
            // Root tips from the bần prefab extend at most two metres at the new tree scale.
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                var probe = at + new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*1.9f;
                if (!TryGround(ground,probe,out float y) || Mathf.Abs(y-at.y) > .18f) return false;
            }
            return true;
        }

        private static bool IsRiverbankSite(RiverWater river, Vector3 p)
        {
            if (Mathf.Abs(p.z) > 95) return false;
            GetBanks(river,p.z,out float left,out float right);
            return Mathf.Max(left-p.x,p.x-right) is >= 0 and <= RiverbankPlantingWidth;
        }

        private static void GetBanks(RiverWater river, float z, out float left, out float right)
        {
            float row = Mathf.InverseLerp(river.leftBank[0].z,river.leftBank[^1].z,z) * (river.leftBank.Length-1);
            int i = Mathf.Min(Mathf.FloorToInt(row),river.leftBank.Length-2);
            left = Mathf.Lerp(river.leftBank[i].x,river.leftBank[i+1].x,row-i);
            right = Mathf.Lerp(river.rightBank[i].x,river.rightBank[i+1].x,row-i);
        }
    }
}
