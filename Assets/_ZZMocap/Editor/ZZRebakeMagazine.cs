using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace ShadowVale.Editor
{
    // TAM (Claude 29/11): rerun the reload-magazine bakes after the arm proportion change. Delete after use.
    public static class ZZRebakeMagazine
    {
        public static void Run() { StoryAnimationSetup.SetUpReloadMagazine(); AssetDatabase.SaveAssets(); EditorApplication.Exit(0); }
        public static void RunM16()
        {
            const string P = "Assets/_Project/Map01/Resources/Weapons/M16Visual.prefab";
            var root = PrefabUtility.LoadPrefabContents(P);
            try
            {
                typeof(M16IntegrationSetup).GetMethod("CalibrateMagazine", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { root });
                PrefabUtility.SaveAsPrefabAsset(root, P); Debug.Log("ZZM16 calibrated");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets(); EditorApplication.Exit(0);
        }
    }
}
