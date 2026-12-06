using UnityEngine;

namespace Prismbloom
{
    /// <summary>
    /// Makes Play work from any scene: if the open scene has no GameApp when play mode
    /// starts, one is created. In Main.unity the existing GameApp is used instead.
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnPlayStart()
        {
            if (Application.isPlaying) EnsureGame();
        }

        /// <summary>Creates a GameApp if the loaded scenes contain none. Idempotent.</summary>
        public static void EnsureGame()
        {
            if (Object.FindFirstObjectByType<GameApp>() != null) return;
            var go = new GameObject("Prismbloom");
            go.AddComponent<GameApp>();
        }
    }
}
