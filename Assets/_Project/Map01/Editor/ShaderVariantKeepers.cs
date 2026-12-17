using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ShadowVale.Map01.Editor
{
    /// <summary>
    /// Keeps in the player the shader variants that only runtime code asks for. Some materials are changed at runtime
    /// (foliage turning see-through, the matte Night 1 characters, the Fx smoke and fire, the glowing lamps) into
    /// keyword sets that no material in the build uses. The editor compiles any variant on demand, but the player only
    /// ships variants that build materials use, so those materials drew differently (or not at all) in the build.
    /// Before every build this rebuilds each such material with the same runtime code, from every material the
    /// build uses, and saves one Resources material per new shader and keyword set.
    /// </summary>
    public sealed class ShaderVariantKeepers : IPreprocessBuildWithReport
    {
        public const string Folder = "Assets/_Project/Resources/ShaderVariantKeepers";
        public int callbackOrder => -100;

        public void OnPreprocessBuild(BuildReport report) => Refresh();

        [MenuItem("ShadowVale/Build/Refresh shader variant keepers")]
        static void RefreshFromMenu() => Refresh();

        /// <summary>Adds missing keepers, rewrites changed ones and removes stale ones. Returns how many keepers it changed.</summary>
        public static int Refresh()
        {
            var sources = BuildMaterials();
            var shipped = new HashSet<string>(sources.Select(Key));
            var wanted = new SortedDictionary<string, Material>();
            void Want(Material runtime)
            {
                if (runtime == null || runtime.shader == null) return;
                var key = Key(runtime);
                if (shipped.Contains(key) || wanted.ContainsKey(key)) { Object.DestroyImmediate(runtime); return; }
                wanted.Add(key, runtime);
            }
            foreach (var source in sources)
            {
                Want(Map01FoliageReveal.RevealMaterial(source));        // any hiding plant, in both maps
                Want(Map02ChapterDirector.NightMatteMaterial(source));  // every character on Night 1
            }
            foreach (var fx in Map01Fx.FreshForShaderVariants()) Want(fx);
            // Lamp flame, wick and chimney: a plain URP/Lit material with emission turned on.
            var glow = Map02ChapterDirector.NightRestMaterial("Lamp glow", Color.white);
            glow.EnableKeyword("_EMISSION"); Want(glow);

            if (!AssetDatabase.IsValidFolder(Folder)) { Directory.CreateDirectory(Folder); AssetDatabase.Refresh(); }
            int changed = 0;
            var keep = new Dictionary<string, string>();
            foreach (var pair in wanted)
            {
                var path = Folder + "/Keep_" + Hash(pair.Key) + ".mat";
                keep.Add(path, pair.Key);
                var asset = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (asset != null && Key(asset) == pair.Key) { Object.DestroyImmediate(pair.Value); continue; }
                if (asset == null)
                {
                    asset = new Material(pair.Value) { name = Path.GetFileNameWithoutExtension(path) };
                    AssetDatabase.CreateAsset(asset, path);
                    asset = AssetDatabase.LoadAssetAtPath<Material>(path);
                }
                else asset.CopyPropertiesFromMaterial(pair.Value);
                // URP validates a new material from its properties, which can add keywords the runtime copy left off
                // (premultiplied alpha, fading): put back exactly the runtime keyword set.
                asset.shader = pair.Value.shader;
                asset.shaderKeywords = pair.Value.shaderKeywords;
                asset.enableInstancing = pair.Value.enableInstancing;
                EditorUtility.SetDirty(asset);
                Object.DestroyImmediate(pair.Value);
                changed++;
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { Folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!keep.ContainsKey(path)) { AssetDatabase.DeleteAsset(path); changed++; }
            }
            AssetDatabase.SaveAssets();
            foreach (var pair in keep)
            {
                var asset = AssetDatabase.LoadAssetAtPath<Material>(pair.Key);
                if (asset == null || Key(asset) != pair.Value)
                    throw new BuildFailedException("Shader variant keeper " + pair.Key + " does not hold " + pair.Value + ".");
            }
            Debug.Log($"[ShaderVariantKeepers] {wanted.Count} runtime-only shader variants kept in {Folder} ({changed} changed).");
            return changed;
        }

        /// <summary>Every material the build ships: what the enabled scenes and the Resources folders use.</summary>
        static List<Material> BuildMaterials()
        {
            var roots = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
            var resources = AssetDatabase.GetAllAssetPaths()
                .Where(p => p.StartsWith("Assets/") && p.Contains("/Resources/") && !p.Contains("/Editor/") && !p.StartsWith(Folder + "/") &&
                    !AssetDatabase.IsValidFolder(p));
            roots.AddRange(resources);
            var result = new List<Material>();
            var seen = new HashSet<Material>();
            foreach (var path in AssetDatabase.GetDependencies(roots.ToArray(), true))
            {
                if (path.StartsWith(Folder + "/")) continue;
                IEnumerable<Material> found = path.EndsWith(".mat")
                    ? new[] { AssetDatabase.LoadAssetAtPath<Material>(path) }
                    : AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(GameObject) && !path.EndsWith(".prefab")
                        ? AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>()   // materials inside a model file
                        : Enumerable.Empty<Material>();
                foreach (var m in found) if (m != null && m.shader != null && seen.Add(m)) result.Add(m);
            }
            return result;
        }

        /// <summary>What picks the shader variant: the shader, its valid keywords and GPU instancing.</summary>
        static string Key(Material m) =>
            m.shader.name + "|" + string.Join(" ", m.enabledKeywords.Select(k => k.name).OrderBy(k => k, System.StringComparer.Ordinal)) +
            (m.enableInstancing ? "|instancing" : "");

        static string Hash(string key)
        {
            using var md5 = MD5.Create();
            return string.Concat(md5.ComputeHash(Encoding.UTF8.GetBytes(key)).Take(6).Select(b => b.ToString("x2")));
        }
    }
}
