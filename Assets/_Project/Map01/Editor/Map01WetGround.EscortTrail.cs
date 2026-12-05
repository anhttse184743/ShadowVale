using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace ShadowVale.Map01.Editor
{
    public static partial class Map01WetGround
    {
        private const float EscortTrailHalfWidth = 1.5f;

        public static void BakeEscortTrail()
        {
            const string meshPath = Folder + "Escort trail scenery.asset";
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var mission = all.Select(t => t.GetComponent<Map01Mission>()).Single(m => m);
            var layout = all.Select(t => t.GetComponent<Map01RescueLayout>()).Single(l => l);
            var ground = all.Single(t => t.name.StartsWith("Continuous hills")).GetComponent<MeshCollider>();
            var nav = ground.transform.parent.GetComponent<NavMeshSurface>();
            nav.RemoveData();
            nav.AddData();
            Physics.SyncTransforms();
            var original = Map01Rescue.Path(mission.hung.position, layout.shelterDoor.position);
            if (original.Length < 2 || AssetDatabase.LoadMainAssetAtPath(meshPath))
                throw new InvalidOperationException("Expected an unbaked Map 1 with an accessible shelter.");
            var corners = FindOpenEscortTrail(original, all);
            layout.escortTrail = corners;
            PrefabUtility.RecordPrefabInstancePropertyModifications(layout);
            EditorUtility.SetDirty(layout);

            // Only clear low vegetation. The existing walkable ground, trunks and their colliders remain valid.
            float cap = 1.9f;
            int shrubs = 0, trimmed = 0, pieces = 0;
            var hidingSpots = all.Select(t => t.GetComponent<ForestPoint>())
                .Where(point => point && point.kind == ForestPointKind.Hide && point.gameObject.activeInHierarchy)
                .ToHashSet();
            foreach (var shrub in all.Where(t => t.gameObject.activeInHierarchy &&
                IsTrailPlant(t) &&
                t.GetComponent<LODGroup>() && !t.GetComponentsInChildren<Collider>().Any(c => c.enabled && !c.isTrigger)))
            {
                var renderers = shrub.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) continue;
                var bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                var edge = NearestTrail(corners, bounds.center);
                float spread = Mathf.Max(bounds.extents.x, bounds.extents.z);
                if (Mathf.Abs(edge.y - bounds.min.y) > 1.3f ||
                    Vector2.Distance(Xz(edge), Xz(bounds.center)) > EscortTrailHalfWidth + spread*.82f) continue;
                // Slide cover to the side with its hide marker, keeping the corridor visible and usable.
                var old = shrub.position;
                var side = Xz(old - edge).normalized;
                if (side.sqrMagnitude < .05f) continue;
                var offset = new Vector3(side.x,0,side.y) * (EscortTrailHalfWidth + .45f + spread);
                var destination = new Vector3(edge.x,old.y,edge.z) + offset;
                if (Vector2.Distance(Xz(destination),Xz(NearestTrail(corners,destination))) < EscortTrailHalfWidth + spread ||
                    !TryGround(ground,destination,out float y) || Mathf.Abs(y-old.y) > .55f) continue;
                destination.y = y;
                shrub.position = destination;
                PrefabUtility.RecordPrefabInstancePropertyModifications(shrub);
                var point = hidingSpots.FirstOrDefault(spot => (spot.transform.position - old).sqrMagnitude < .25f);
                if (point)
                {
                    point.transform.position += destination - old;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(point.transform);
                    hidingSpots.Remove(point);
                }
                shrubs++;
            }

            bool first = true;
            var forestFloor = all.Single(t => t.name == "Mangrove forest floor");
            var trees = all.Where(t => t.name == "Mangrove visuals")
                .SelectMany(t => new[] {t.Find("LOD 0"),t.Find("LOD 1")}).Where(t => t);
            foreach (var t in trees.Concat(forestFloor.Cast<Transform>()))
            {
                var filter = t.GetComponent<MeshFilter>();
                var renderer = t.GetComponent<Renderer>();
                if (!filter || !renderer) continue;
                var bounds = renderer.bounds;
                if (Vector2.Distance(Xz(bounds.center), Xz(NearestTrail(corners, bounds.center))) >
                    new Vector2(bounds.extents.x,bounds.extents.z).magnitude + EscortTrailHalfWidth) continue;
                var mesh = TrimTrailMesh(filter, corners, cap, out int removed);
                if (!mesh) continue;
                mesh.name = t.parent.name + " " + t.name;
                if (first) AssetDatabase.CreateAsset(mesh,meshPath);
                else AssetDatabase.AddObjectToAsset(mesh,meshPath);
                first = false;
                filter.sharedMesh = mesh;
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                trimmed++;
                pieces += removed;
            }
            PaintEscortTrail(corners);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
            Debug.Log($"ESCORT {corners.Length} corners, {shrubs} shrubs cleared, {pieces} root or log pieces on {trimmed} meshes.");
        }

        private static bool IsTrailPlant(Transform t) =>
            t.name.StartsWith("CoverShrub") || t.name.StartsWith("Fern") || t.name.StartsWith("TallGrass");

        private static Vector3[] FindOpenEscortTrail(Vector3[] original, Transform[] all)
        {
            var plants = all.Where(t => t.gameObject.activeInHierarchy &&
                (t.name == "Mangrove visuals" || IsTrailPlant(t)))
                .Select(t => (at: Xz(t.position), radius: t.name == "Mangrove visuals" ? 2.3f : 1.55f))
                .ToArray();
            var samples = new List<Vector3> { original[0] };
            for (int i = 1; i < original.Length; i++)
            {
                int spans = Mathf.Max(1, Mathf.CeilToInt(Xz(original[i] - original[i-1]).magnitude / 2.8f));
                for (int j = 1; j <= spans; j++)
                    samples.Add(Vector3.Lerp(original[i-1], original[i], j/(float)spans));
            }

            // Evaluate connected alternatives near the original route. Turning around a tree should
            // prefer the open part of the forest when it can be reached without cutting a corner.
            var layers = new List<List<(Vector3 point, float cost, int previous)>>
                { new() { (original[0], 0, -1) } };
            for (int i = 1; i < samples.Count; i++)
            {
                var sample = samples[i];
                var neighbours = plants.Where(p => Vector2.Distance(p.at, Xz(sample)) < 5).ToArray();
                var tangent = Xz(samples[Mathf.Min(i+1, samples.Count-1)] - samples[i-1]).normalized;
                var side = new Vector3(-tangent.y,0,tangent.x);
                var layer = new List<(Vector3 point, float cost, int previous)>();
                int range = i == samples.Count-1 ? 0 : 4;
                for (int j = -range; j <= range; j++)
                {
                    var candidate = sample + side * (j*.65f);
                    if (!NavMesh.SamplePosition(candidate, out var hit, .85f, NavMesh.AllAreas) ||
                        Xz(hit.position-candidate).sqrMagnitude > .22f*.22f) continue;
                    float best = float.PositiveInfinity;
                    int from = -1;
                    float foliage = neighbours.Sum(p =>
                        Mathf.Pow(Mathf.Max(0,p.radius - Vector2.Distance(p.at,Xz(hit.position))),2));
                    var previous = layers[^1];
                    for (int k = 0; k < previous.Count; k++)
                    {
                        var old = previous[k];
                        float length = Vector3.Distance(old.point,hit.position);
                        float score = old.cost + length*.65f + foliage*1.75f + j*j*.045f;
                        if (score >= best || NavMesh.Raycast(old.point,hit.position,out _,NavMesh.AllAreas)) continue;
                        best = score;
                        from = k;
                    }
                    if (from >= 0) layer.Add((hit.position,best,from));
                }
                if (layer.Count == 0)
                    throw new InvalidOperationException($"No continuous escort trail at {sample:F2}.");
                layers.Add(layer);
            }
            var trail = new Vector3[layers.Count];
            int index = 0;
            for (int i = trail.Length-1; i >= 0; i--)
            {
                var step = layers[i][index];
                trail[i] = step.point;
                index = step.previous;
            }
            return trail.Where((p,i) => i == 0 || (p-trail[i-1]).sqrMagnitude > .16f*.16f).ToArray();
        }

        private static void PaintEscortTrail(Vector3[] trail)
        {
            const int size = 512;
            var mask = new Texture2D(size,size,TextureFormat.R8,true,true)
            {
                name = "Escort footpath", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new byte[size*size];
            for (int z = 0; z < size; z++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector3((x+.5f)*220/size-110,0,(z+.5f)*200/size-100);
                float distance = Xz(p-NearestTrail(trail,p)).magnitude;
                float edge = EscortTrailHalfWidth + .16f*(Mathf.PerlinNoise(p.x*.82f,p.z*.82f)-.5f);
                pixels[z*size+x] = (byte)Mathf.RoundToInt(255 * (1-Smooth(.77f,edge,distance)));
            }
            mask.SetPixelData(pixels,0);
            mask.Apply();
            Save(mask);
            AssetDatabase.SaveAssets();
            var mud = AssetDatabase.LoadAssetAtPath<Material>(Folder+"Tidal mud.mat");
            var savedMask = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Escort footpath.asset");
            if (!mud.HasProperty("_EscortFootpath") || !savedMask)
                throw new InvalidOperationException("The tidal mud shader or the footpath mask failed to import.");
            mud.SetTexture("_EscortFootpath",savedMask);
            EditorUtility.SetDirty(mud);
            AssetDatabase.SaveAssetIfDirty(mud);
        }

        private static Vector3 NearestTrail(Vector3[] path, Vector3 p)
        {
            float nearest = float.PositiveInfinity;
            Vector3 at = path[0];
            for (int i = 1; i < path.Length; i++)
            {
                var a = path[i-1];
                var d = path[i] - a;
                var direction = Xz(d);
                float along = direction.sqrMagnitude > .00001f
                    ? Mathf.Clamp01(Vector2.Dot(Xz(p-a),direction)/direction.sqrMagnitude) : 0;
                var projected = a + d * along;
                float distance = Xz(p-projected).sqrMagnitude;
                if (distance >= nearest) continue;
                at = projected;
                nearest = distance;
            }
            return at;
        }

        private static Mesh TrimTrailMesh(MeshFilter filter, Vector3[] path, float headHeight, out int removed)
        {
            var source = filter.sharedMesh;
            removed = 0;
            if (!source || source.subMeshCount != 1) return null;
            var points = source.vertices.Select(filter.transform.TransformPoint).ToArray();
            var triangles = source.triangles;
            // FBX UV splits duplicate vertices on the same branch. Weld by position for finding connected pieces.
            var parents = Enumerable.Range(0,points.Length).ToArray();
            int Root(int i)
            {
                while (parents[i] != i)
                {
                    parents[i] = parents[parents[i]];
                    i = parents[i];
                }
                return i;
            }
            var byPosition = new Dictionary<Vector3Int,int>();
            for (int i = 0; i < points.Length; i++)
            {
                var key = Vector3Int.RoundToInt(points[i] * 10000);
                if (byPosition.TryGetValue(key, out int first)) parents[Root(i)] = Root(first);
                else byPosition.Add(key,i);
            }
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int root = Root(triangles[i]);
                parents[Root(triangles[i+1])] = root;
                parents[Root(triangles[i+2])] = root;
            }

            bool InTrail(Vector3 p)
            {
                var at = NearestTrail(path,p);
                return p.y >= at.y-.35f && p.y < at.y+headHeight &&
                    Xz(p-at).sqrMagnitude < EscortTrailHalfWidth*EscortTrailHalfWidth;
            }
            var obstructing = new HashSet<int>();
            var highParts = new HashSet<int>();
            for (int i = 0; i < points.Length; i++)
            {
                int root = Root(i);
                if (filter.transform.parent.name == "Mangrove visuals" &&
                    points[i].y > filter.transform.parent.position.y + 3.1f)
                    highParts.Add(root);
                if (InTrail(points[i])) obstructing.Add(root);
            }
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int root = Root(triangles[i]);
                if (obstructing.Contains(root) || highParts.Contains(root)) continue;
                if (InTrail((points[triangles[i]] + points[triangles[i+1]] + points[triangles[i+2]]) / 3))
                    obstructing.Add(root);
            }
            obstructing.ExceptWith(highParts);
            removed = obstructing.Count;
            if (removed == 0) return null;
            var visible = new List<int>();
            for (int i = 0; i < triangles.Length; i += 3)
                if (!obstructing.Contains(Root(triangles[i])))
                {
                    visible.Add(triangles[i]);
                    visible.Add(triangles[i+1]);
                    visible.Add(triangles[i+2]);
                }
            var mesh = Object.Instantiate(source);
            mesh.SetTriangles(visible,0);
            return mesh;
        }
    }
}


