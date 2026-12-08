using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowVale.Map01.Editor
{
    public static partial class Map01WetGround
    {
        // The red outline in the overhead reference, aligned to the north bridge, the C3 fence
        // and the river bends. Coordinates are in world X/Z metres, clockwise from the north tip.
        private static readonly Vector2[] FloodOutline =
        {
            new(-1.3f,50.5f), new(4.9f,50.6f), new(17.3f,46.9f), new(21.1f,40.4f),
            new(22.4f,12.9f), new(18.6f,-8.3f), new(15.6f,-28.1f), new(13.8f,-47.8f),
            new(15.5f,-59.8f), new(17.9f,-83.7f), new(16.7f,-88.6f), new(-44.4f,-90.2f),
            new(-46.2f,-78), new(-49.5f,-61.3f), new(-52.4f,-34.1f), new(-51.7f,-25.9f),
            new(-47.4f,-7.1f), new(-42.5f,5.5f), new(-34.9f,23.1f), new(-27.7f,36),
            new(-23.8f,40.1f), new(-14,45.2f), new(-6.5f,49.6f)
        };

        public static void BakeTidalFlood()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            var ground = all.Single(t => t.name.StartsWith("Continuous hills", StringComparison.Ordinal))
                .GetComponent<MeshCollider>();
            var river = all.Single(t => t.name == "Winding river").GetComponent<RiverWater>();
            var shallow = all.Select(t => t.GetComponent<Map01ShallowWater>()).Single(w => w);
            var shader = Shader.Find("ShadowVale/Map 1 Tidal Flood");
            if (!shader || river.leftBank.Length < 2 || river.leftBank.Length != river.rightBank.Length)
                throw new InvalidOperationException("The tidal flood shader and river banks are required.");
            var mask = Save(BuildTidalMask(river, shallow));
            var material = new Material(shader) { name = "Tidal flood" };
            material.SetTexture("_FloodMask", mask);
            material.SetFloat("_FloodDepth", Map01ShallowWater.TidalDepth);
            material = Save(material);

            var surface = ground.transform.Find("Tidal flood surface");
            if (!surface)
            {
                var go = new GameObject("Tidal flood surface", typeof(MeshFilter), typeof(MeshRenderer), typeof(RiverWater));
                go.layer = LayerMask.NameToLayer("Water");
                surface = go.transform;
                surface.SetParent(ground.transform, false);
            }
            // Share the visible/physical terrain mesh and offset it in world Y. The water layer
            // inherits every bump in the mud without changing terrain collisions or navigation.
            surface.localPosition = ground.transform.InverseTransformVector(Vector3.up * Map01ShallowWater.TidalDepth);
            surface.GetComponent<MeshFilter>().sharedMesh = ground.sharedMesh;
            var renderer = surface.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var ripples = surface.GetComponent<RiverWater>();
            ripples.waveAmplitude = 0;
            ripples.flowSpeed = .055f;
            ripples.waterRenderer = renderer;
            shallow.ConfigureTidalFlood(mask, ripples);
            EditorUtility.SetDirty(shallow);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException(ScenePath);
            AssetDatabase.SaveAssets();
        }

        private static Texture2D BuildTidalMask(RiverWater river, Map01ShallowWater shallow)
        {
            const int size = 1024;
            var mask = new Texture2D(size, size, TextureFormat.R8, true, true)
            {
                name = "Tidal flood mask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new byte[size * size];
            for (int z = 0; z < size; z++)
            {
                float worldZ = (z + .5f) * 200 / size - 100;
                float riverRow = (worldZ + 100) * .005f * (river.leftBank.Length - 1);
                int row = Mathf.Clamp(Mathf.FloorToInt(riverRow), 0, river.leftBank.Length - 2);
                float left = Mathf.Lerp(river.leftBank[row].x, river.leftBank[row + 1].x, riverRow - row);
                float right = Mathf.Lerp(river.rightBank[row].x, river.rightBank[row + 1].x, riverRow - row);
                for (int x = 0; x < size; x++)
                {
                    float worldX = (x + .5f) * 220 / size - 110;
                    if (worldX < -53 || worldX > 23 || worldZ < -91 || worldZ > 52) continue;
                    var point = new Vector2(worldX, worldZ);
                    if (!InsideFloodOutline(point, out float edge)) continue;
                    float bankGap = Mathf.Max(left - worldX, worldX - right);
                    float spread = Mathf.Lerp(1.58f, 2.23f, Mathf.PerlinNoise(worldX*.38f,worldZ*.38f));
                    float coverage = Smooth(.12f, spread, edge) * Smooth(.06f,.72f,bankGap);
                    // Avoid drawing or sampling two water levels in the pools and channels already here.
                    foreach (var basin in shallow.Basins)
                    {
                        if ((basin.center - point).sqrMagnitude > basin.radius.x * basin.radius.x * 1.7f)
                            continue;
                        coverage *= Smooth(.99f, 1.23f, basin.RadiusAt(new Vector3(worldX,0,worldZ)));
                        if (coverage <= 0) break;
                    }
                    pixels[z * size + x] = (byte)Mathf.RoundToInt(255 * coverage);
                }
            }
            mask.SetPixelData(pixels, 0);
            mask.Apply();
            return mask;
        }

        private static bool InsideFloodOutline(Vector2 p, out float distance)
        {
            bool inside = false;
            float closest = float.PositiveInfinity;
            for (int i = 0, j = FloodOutline.Length - 1; i < FloodOutline.Length; j = i++)
            {
                var a = FloodOutline[i];
                var b = FloodOutline[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < a.x + (b.x - a.x) * (p.y - a.y) / (b.y - a.y))
                    inside = !inside;
                var segment = b - a;
                var nearest = a + segment * Mathf.Clamp01(Vector2.Dot(p - a, segment) / segment.sqrMagnitude);
                closest = Mathf.Min(closest, (p - nearest).sqrMagnitude);
            }
            distance = Mathf.Sqrt(closest);
            return inside;
        }
    }
}
