using UnityEngine;

namespace ShadowVale.Debugging
{
    /// <summary>
    /// Adds the AI debug console (F8) and overlay (F7) to every play session, release builds included, so the
    /// solver's decisions can be shown from the built game. No scene edits needed.
    /// </summary>
    internal static class AiDebugBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (Object.FindFirstObjectByType<AiDebugConsole>() != null) return;
            var go = new GameObject("[AI Debug]") { hideFlags = HideFlags.DontSave };
            Object.DontDestroyOnLoad(go);
            go.AddComponent<AiDebugConsole>();
            go.AddComponent<AiDebugOverlay>();
        }
    }
}
