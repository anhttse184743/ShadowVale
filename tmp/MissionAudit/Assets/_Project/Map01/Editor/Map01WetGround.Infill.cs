using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Basin = ShadowVale.Map01.Map01ShallowWater.Basin;

namespace ShadowVale.Map01.Editor
{
    public static partial class Map01WetGround
    {
        // Second bake on the existing wet forest. Keep the earlier placements intact.
        public static void Infill()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorSceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save and exit Play Mode first.");
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            if (all.Any(t => t.name == "Mangrove infill"))
                throw new InvalidOperationException("Already planted.");
            var ground = all.Single(t => t.name.StartsWith("Continuous hills")).GetComponent<MeshCollider>();
            var river = all.Single(t => t.name == "Winding river").GetComponent<RiverWater>();
            var shallow = all.Select(t => t.GetComponent<Map01ShallowWater>()).Single(v => v);
            var layout = all.Select(t => t.GetComponent<Map01RescueLayout>()).Single(v => v);
            var reserved = layout.GetComponentsInChildren<Transform>(true)
                .Concat(all.Where(t => t.name.StartsWith("Termite mound") || t.name.StartsWith("B_")
                    || t.GetComponent<UnityEngine.AI.NavMeshAgent>())).ToArray();
            pickupPositions = AssetDatabase.LoadAssetAtPath<Map01StoneSiteData>(Map01StoneSitesBuilder.AssetPath)
                .sites.Select(s => Xz(s.position)).ToArray();
            var trees = all.Where(t => t.name == "Mangrove visuals").ToList();
            var nav = ground.transform.parent.GetComponent<NavMeshSurface>();
            Physics.SyncTransforms();
            nav.AddData();
            var routes = MissionRoutes(all);
            FitRoof(all.Single(t => t.name == "Ground roof surface"), ground);
            var random = new System.Random(81467);
            var pools = shallow.Basins.ToList();
            int previous = pools.Count;
            for (int i = 0; i < 8000 && pools.Count < previous + 18; i++)
            {
                float angle = Next(random, 0, Mathf.PI * 2);
                var b = new Basin {
                    center = new Vector2(Next(random,-97,97), Next(random,-87,87)),
                    direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)),
                    radius = new Vector2(Next(random,6,10), Next(random,1.05f,1.55f)),
                    depth = Next(random,.085f,.12f), phase = Next(random,0,6), bend = Next(random,.5f,1.1f)
                };
                if (reserved.Any(t => Near(b,t.position,2)) ||
                    pickupPositions.Any(p => Near(b,new Vector3(p.x,0,p.y),2))) continue;
                if (TryBasin(b,pools,ground,river,reserved,out var ready)) pools.Add(ready);
            }
            if (pools.Count != previous + 18) throw new InvalidOperationException("Insufficient channel sites.");
            var channels = pools.Skip(previous).ToList();
            var mesh = ShapeGround(ground,river,channels,false);
            ground.sharedMesh = null;
            ground.sharedMesh = ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            Physics.SyncTransforms();
            var water = MakeWater(all.Single(t => t.name == "Shallow forest water").gameObject,ground,river,pools);
            shallow.Configure(ground,water,pools.ToArray());
            EditorUtility.SetDirty(shallow);
            foreach (var tree in trees.Where(t => channels.Any(b => Near(b,t.position,.5f))))
            {
                var p = tree.position;
                if (!TryGround(ground,p,out p.y)) continue;
                tree.position = p;
                PrefabUtility.RecordPrefabInstancePropertyModifications(tree);
            }
            // Independent planting seed preserves coverage by the 36 existing pickup sites.
            PlantGaps(ground,river,trees,reserved,pools,new System.Random(6));
            Physics.SyncTransforms();
            RebuildNavigation(nav);
            VerifyPatrols(layout,new RootClearance(trees.ToArray(),reserved));
            var after = MissionRoutes(all);
            if (routes.Any(pair => pair.Value && !after[pair.Key]))
                throw new InvalidOperationException("A mission route was lost.");
            foreach (var b in pools)
            {
                var p = new Vector3(b.center.x,0,b.center.y);
                if (!TryGround(ground,p,out p.y) || !shallow.TryGetSurface(p,out _))
                    throw new InvalidOperationException("Dry basin at " + p);
            }
            Debug.Log($"INFILL {pools.Count} wet centers, {after.Values.Count(v=>v)} routes.");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException(ScenePath);
            AssetDatabase.SaveAssets();
            Map01MinimapSurveySetup.Bake();
            Map01TacticalGraphBake.BakeHeadless();
        }
        private static void FitRoof(Transform roof, MeshCollider ground)
        {
            var renderer = roof.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = ground.GetComponent<MeshRenderer>().sharedMaterial;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            float top = roof.parent.Find("Earth covered roof").GetComponent<Collider>().bounds.max.y;
            var bounds = renderer.bounds;
            float gap = Mathf.Abs(top-bounds.max.y);
            int checkedPoints = 0;
            for (int edge = 0; edge < 4; edge++)
            for (int k = 1; k < 64; k++)
            {
                float side = edge%2 == 0 ? -1 : 1;
                float along = k/32f-1;
                var p = bounds.center + (edge < 2
                    ? new Vector3(side*8.01f,0,along*7)
                    : new Vector3(along*8,0,side*7.01f));
                // At the open stairwell there is no adjacent ground at roof level.
                if (edge == 2 && Mathf.Abs(p.x-bounds.center.x) < 3) continue;
                if (!TryGround(ground,p,out float y)) throw new InvalidOperationException("Missing roof bank at " + p);
                gap = Mathf.Max(gap,Mathf.Abs(y-top));
                checkedPoints++;
            }
            Debug.Log($"INFILL roof: {checkedPoints} samples, max gap {gap} m.");
            if (checkedPoints < 200 || gap > .01f) throw new InvalidOperationException("Roof seam mismatch.");
        }

        private static void PlantGaps(MeshCollider ground, RiverWater river, List<Transform> trees,
            Transform[] reserved, List<Basin> pools, System.Random random)
        {
            var paths = Map01StoneSitesBuilder.WalkingRoutes();
            var existing = trees.Select(t => Xz(t.position)).ToArray();
            int baseline = existing.Count(p => Mathf.Abs(p.x)<110 && Mathf.Abs(p.y)<100);
            int target = Mathf.RoundToInt(baseline*.1f);
            var group = new GameObject("Mangrove infill").transform;
            group.SetParent(ground.transform.parent, false);
            var candidates = new List<(Vector3 point,float score)>();
            for (int i = 0; i < 9000; i++)
            {
                var p = new Vector3(Next(random,-102,102),0,Next(random,-91,91));
                if (OpenGround(river,p)<.9f || !TryGround(ground,p,out p.y)) continue;
                var xz = Xz(p);
                if (reserved.Any(t=>Vector2.Distance(xz,Xz(t.position))<4.5f) ||
                    pickupPositions.Any(v=>Vector2.Distance(xz,v)<3.4f) ||
                    pools.Any(b=>b.RadiusAt(p)<1.16f) ||
                    Physics.OverlapCapsule(p+Vector3.up,p+Vector3.up*4,2.2f)
                        .Any(c=>c!=ground && !c.isTrigger)) continue;
                float distance = existing.Min(v=>Vector2.Distance(v,xz));
                if (distance>=3.7f) candidates.Add((p,Mathf.Min(distance,8)+Next(random,0,1.3f)));
            }
            var planted = new List<Vector3>();
            foreach (var candidate in candidates.OrderByDescending(c=>c.score))
            {
                var p = candidate.point;
                if (planted.Any(v=>Vector3.Distance(v,p)<6) ||
                    paths.Any(path=>Map01StoneSitesBuilder.NearWay(path,p,3.5f))) continue;
                int row = Mathf.RoundToInt((p.z+100)*2);
                float bank = Mathf.Max(river.leftBank[row].x-p.x,p.x-river.rightBank[row].x);
                string species = bank<13 ? (random.Next(4)==0 ? "DuaNuoc" : "Ban") : "Duoc";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder+species+".prefab");
                var plant = ((GameObject)PrefabUtility.InstantiatePrefab(prefab,group)).transform;
                plant.name = "Mangrove visuals";
                plant.SetPositionAndRotation(p,Quaternion.Euler(0,Next(random,0,360),0));
                plant.localScale = Vector3.one * Next(random,.76f,1.12f);
                var trunk = plant.gameObject.AddComponent<CapsuleCollider>();
                trunk.radius = .23f;
                trunk.height = species=="DuaNuoc" ? 1.1f : 4f;
                trunk.center = Vector3.up*(trunk.height*.5f-.12f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(plant.gameObject);
                PrefabUtility.RecordPrefabInstancePropertyModifications(plant);
                trees.Add(plant);
                planted.Add(p);
                if (planted.Count==target) break;
            }
            Debug.Log($"INFILL {baseline} playable trees + {planted.Count}/{target}");
            if (planted.Count!=target) throw new InvalidOperationException("Insufficient forest gaps.");
        }
    }
}
