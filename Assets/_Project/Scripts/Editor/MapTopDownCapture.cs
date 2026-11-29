using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShadowVale.Editor
{
    /// <summary>
    /// Renders each map straight down with an orthographic camera, for the web's difficulty heat map. The frame is the
    /// map's tactical graph (the nav_graph the bundle carries) plus a margin, so the picture lines up with the heat map's
    /// world X/Z cells. Writes &lt;map code&gt;.jpg and &lt;map code&gt;.json (the world bounds of the picture) to
    /// Library/MapCaptures, or to the folder given by -mapCaptureOut when run in batch mode:
    /// Unity.exe -batchmode -projectPath . -executeMethod ShadowVale.Editor.MapTopDownCapture.CaptureAll -mapCaptureOut &lt;dir&gt; -quit
    /// (not -nographics: the camera has to render).
    /// </summary>
    public static class MapTopDownCapture
    {
        private const float Margin = 15f;
        private const int LongSide = 1600;

        // Map code (telemetry, bundle) -> scene; the graph file is Resources/TacticalGraphs/<scene>.nav_graph.json
        private static readonly (string Code, string Scene)[] Maps =
        {
            ("map00_tutorial", "Map00_Tutorial"),
            ("map01", "Map 1"),
            ("map02", "Map 2"),
        };

        [MenuItem("ShadowVale/Telemetry/Capture Map Images For Web")]
        public static void CaptureFromMenu()
        {
            var dir = CaptureEach(DefaultOut());
            EditorUtility.RevealInFinder(dir);
        }

        public static void CaptureAll()
        {
            var args = Environment.GetCommandLineArgs();
            var i = Array.IndexOf(args, "-mapCaptureOut");
            var only = Array.IndexOf(args, "-mapCaptureOnly");
            CaptureEach(i >= 0 && i + 1 < args.Length ? args[i + 1] : DefaultOut(), only >= 0 && only + 1 < args.Length ? args[only + 1] : null);
        }

        private static string DefaultOut() => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "MapCaptures"));

        private static string CaptureEach(string outDir, string only = null)
        {
            Directory.CreateDirectory(outDir);
            foreach (var (code, scene) in Maps)
            {
                if (only != null && only != code) continue;
                Capture(code, scene, outDir);
            }
            return outDir;
        }

        private static void Capture(string code, string scene, string outDir)
        {
            var graphPath = Path.Combine(Application.dataPath, "_Project", "Resources", "TacticalGraphs", scene + ".nav_graph.json");
            var nodes = (JArray)JObject.Parse(File.ReadAllText(graphPath))["nav_graph_nodes"];
            float minX = nodes.Min(n => (float)n["x"]) - Margin, maxX = nodes.Max(n => (float)n["x"]) + Margin;
            float minZ = nodes.Min(n => (float)n["z"]) - Margin, maxZ = nodes.Max(n => (float)n["z"]) + Margin;
            float topY = nodes.Max(n => (float)n["y"]);

            EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Maps/{scene}.unity", OpenSceneMode.Single);

            float width = maxX - minX, depth = maxZ - minZ;
            int pxW = width >= depth ? LongSide : Mathf.RoundToInt(LongSide * width / depth);
            int pxH = width >= depth ? Mathf.RoundToInt(LongSide * depth / width) : LongSide;

            var fog = RenderSettings.fog;
            RenderSettings.fog = false;
            var go = new GameObject("MapTopDownCapture");
            var rt = new RenderTexture(pxW, pxH, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = depth / 2f;
                cam.aspect = width / depth;
                // Above everything, looking straight down; +Z is up in the picture, +X right (as on the heat map)
                cam.transform.SetPositionAndRotation(new Vector3((minX + maxX) / 2f, topY + 300f, (minZ + maxZ) / 2f), Quaternion.Euler(90f, 0f, 0f));
                cam.nearClipPlane = 1f;
                cam.farClipPlane = 1000f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.12f, 0.13f, 0.11f);
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture.active = rt;
                var tex = new Texture2D(pxW, pxH, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, pxW, pxH), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, code + ".jpg"), tex.EncodeToJPG(75));
                UnityEngine.Object.DestroyImmediate(tex);

                var bounds = string.Format(CultureInfo.InvariantCulture,
                    "{{\"mapCode\":\"{0}\",\"minX\":{1:0.##},\"maxX\":{2:0.##},\"minZ\":{3:0.##},\"maxZ\":{4:0.##},\"width\":{5},\"height\":{6}}}",
                    code, minX, maxX, minZ, maxZ, pxW, pxH);
                File.WriteAllText(Path.Combine(outDir, code + ".json"), bounds);
                Debug.Log($"[MapCapture] {code}: {pxW}x{pxH} px, X {minX:0.#}..{maxX:0.#}, Z {minZ:0.#}..{maxZ:0.#}");
            }
            finally
            {
                RenderTexture.active = null;
                RenderSettings.fog = fog;
                UnityEngine.Object.DestroyImmediate(go);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }
    }
}
