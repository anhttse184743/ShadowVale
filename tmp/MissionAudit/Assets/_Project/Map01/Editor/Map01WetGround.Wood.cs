using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace ShadowVale.Map01.Editor
{
    public static partial class Map01WetGround
    {
        // Bake only visual meshes. Navigation, ground collision and gameplay markers stay untouched.
        public static void DressForestFloor()
        {
            const string path = Folder + "Forest floor.asset";
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorSceneManager.GetActiveScene().isDirty ||
                AssetDatabase.LoadAssetAtPath<Mesh>(path))
                throw new InvalidOperationException("Expected the saved, undressed wet forest.");
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var all = scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            var ground = all.Single(t=>t.name.StartsWith("Continuous hills")).GetComponent<MeshCollider>();
            var river = all.Single(t=>t.name=="Winding river").GetComponent<RiverWater>();
            var layout = all.Select(t=>t.GetComponent<Map01RescueLayout>()).Single(v=>v);
            var trees = all.Where(t=>t.name=="Mangrove visuals").ToArray();
            var markers = layout.GetComponentsInChildren<Transform>(true);
            var keep = markers.Concat(all.Where(t=>t.name.StartsWith("B_") || t.name.StartsWith("Termite mound") ||
                t.GetComponent<NavMeshAgent>())).Select(t=>Xz(t.position)).Concat(
                AssetDatabase.LoadAssetAtPath<Map01StoneSiteData>(Map01StoneSitesBuilder.AssetPath)
                    .sites.Select(s=>Xz(s.position))).ToArray();
            Physics.SyncTransforms();
            ground.transform.parent.GetComponent<Unity.AI.Navigation.NavMeshSurface>().AddData();
            VerifyPatrols(layout,new RootClearance(trees,markers));
            var paths = Map01StoneSitesBuilder.WalkingRoutes();
            var rng = new System.Random(8471);
            var models = new[] {"RootMat","Driftwood"}.SelectMany(prefix=>Enumerable.Range(0,3)
                .Select(i=>AssetDatabase.LoadAssetAtPath<GameObject>(Folder+prefix+i+".fbx")
                    .GetComponentInChildren<MeshFilter>().sharedMesh)).ToArray();
            var duoc = AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Duoc.prefab");
            var anchors = trees.Where(t=>PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject)==duoc)
                .OrderBy(t=>rng.Next()).ToArray();
            var tiles = new Dictionary<Vector2Int,List<Mesh>>();
            var logs = new List<Vector3>();
            int roots = 0;

            bool Place(Vector3 p, float scale, bool log)
            {
                var source = models[(log?3:0)+rng.Next(3)];
                var rotation = Quaternion.Euler(0,Next(rng,0,360),0);
                var vertices = source.vertices;
                float reach = vertices.Max(v=>Xz(v).magnitude)*scale;
                if (OpenGround(river,p)<.85f || keep.Any(v=>Vector2.Distance(Xz(p),v)<reach+1.4f) ||
                    paths.Any(route=>Map01StoneSitesBuilder.NearWay(route,p,reach+.85f))) return false;
                if (log && (logs.Any(v=>Vector3.Distance(v,p)<9) ||
                    Physics.OverlapCapsule(p+rotation*Vector3.left*reach,p+rotation*Vector3.right*reach,.52f)
                        .Any(c=>c!=ground && !c.isTrigger))) return false;
                var tile = new Vector2Int(Mathf.RoundToInt(p.x/18),Mathf.RoundToInt(p.z/18));
                var center = new Vector3(tile.x*18,0,tile.y*18);
                float min = float.MaxValue, max = float.MinValue;
                for (int i=0;i<vertices.Length;i++)
                {
                    var v = p + rotation*vertices[i]*scale;
                    if (!TryGround(ground,v,out float y) || OpenGround(river,v)<.5f) return false;
                    min = Mathf.Min(min,y);
                    max = Mathf.Max(max,y);
                    v.y = y + vertices[i].y * scale;
                    vertices[i] = v-center;
                }
                // Avoid bending a rigid fallen trunk over the steep bank of a pool.
                if (max-min > (log?.14f:.34f)) return false;
                var piece = Object.Instantiate(source);
                piece.vertices = vertices;
                piece.normals = source.normals.Select(n=>rotation*n).ToArray();
                piece.RecalculateTangents();
                piece.RecalculateBounds();
                if (!tiles.ContainsKey(tile)) tiles[tile] = new List<Mesh>();
                tiles[tile].Add(piece);
                return true;
            }

            foreach (var tree in anchors)
                if (Place(tree.position,Mathf.Clamp(tree.lossyScale.x,.76f,1.08f),false)) roots++;
            for (int i=0;i<6000 && logs.Count<48;i++)
            {
                var p = anchors[rng.Next(anchors.Length)].position;
                p += Quaternion.Euler(0,Next(rng,0,360),0)*Vector3.forward*Next(rng,2,5);
                if (TryGround(ground,p,out p.y) && Place(p,Next(rng,.77f,1.13f),true)) logs.Add(p);
            }
            Debug.Log($"BARK {roots} root mats, {logs.Count} fallen trees, {tiles.Count} tiles");
            if(roots<80 || logs.Count<32) throw new InvalidOperationException("Insufficient forest sites.");
            var importer = (TextureImporter)AssetImporter.GetAtPath(Folder+"MangroveRelief.png");
            importer.textureType = TextureImporterType.NormalMap;
            importer.sRGBTexture = false;
            importer.SaveAndReimport();
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Folder+"Mangroves.mat");
            mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"MangroveRelief.png"));
            mat.SetFloat("_BumpScale",.88f);
            mat.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(mat);

            var parent = new GameObject("Mangrove forest floor").transform;
            bool first = true;
            foreach(var tile in tiles)
            {
                var mesh = new Mesh {name = $"Wood {tile.Key.x} {tile.Key.y}"};
                mesh.CombineMeshes(tile.Value.Select(m=>new CombineInstance{mesh=m}).ToArray(),true,false);
                foreach(var piece in tile.Value) Object.DestroyImmediate(piece);
                if(first) AssetDatabase.CreateAsset(mesh,path);
                else AssetDatabase.AddObjectToAsset(mesh,path);
                first=false;
                var go = new GameObject(mesh.name);
                go.transform.SetParent(parent,false);
                go.transform.position=new Vector3(tile.Key.x*18,0,tile.Key.y*18);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=mat;
                var lod=go.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.19f,new Renderer[]{renderer})});
                lod.RecalculateBounds();
                lod.size=13;
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException(ScenePath);
            System.IO.File.WriteAllLines("Library/fallen-sites.txt",logs.Select(p=>p.ToString("F3")));
        }
    }
}
