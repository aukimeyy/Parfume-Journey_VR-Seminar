using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perfume
{
    /// <summary>
    /// Loads and unloads scenes next to Core, strictly one operation at a time: a request waits until the one
    /// before it is finished. A preloaded world is loaded but held back; because Unity blocks every later load
    /// and unload behind a held one, the preload keeps its turn until it is activated or dropped.
    /// </summary>
    public class WorldLoader : MonoBehaviour
    {
        AsyncOperation m_Held;
        string m_HeldPath;
        int m_LastTicket;
        int m_Serving = 1;

        /// <summary>The world being preloaded or held back, or null.</summary>
        public string HeldPath => m_HeldPath;
        /// <summary>The preloaded world is in memory and only waits for Enter.</summary>
        public bool IsPreloaded => m_Held != null && m_Held.progress >= 0.9f;

        IEnumerator WaitForTurn()
        {
            var ticket = ++m_LastTicket;
            while (m_Serving != ticket)
                yield return null;
        }

        void EndTurn() => m_Serving++;

        /// <summary>
        /// In the Editor scenes load by path, so Play mode and the tests work whatever build profile is active;
        /// builds use the profile's scene list, which the scan checks.
        /// </summary>
        public static AsyncOperation Begin(string path, LoadSceneMode mode)
        {
#if UNITY_EDITOR
            return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(mode));
#else
            return SceneManager.LoadSceneAsync(path, mode);
#endif
        }

        public IEnumerator Load(string path)
        {
            yield return WaitForTurn();
            var load = Begin(path, LoadSceneMode.Additive);
            while (load != null && !load.isDone)
                yield return null;
            EndTurn();
        }

        /// <summary>Loads a world in the background and holds it back until <see cref="Activate"/>.</summary>
        public void Preload(string path)
        {
            if (m_HeldPath == null && !string.IsNullOrEmpty(path))
                StartCoroutine(PreloadRoutine(path));
        }

        IEnumerator PreloadRoutine(string path)
        {
            m_HeldPath = path;
            yield return WaitForTurn();
            m_Held = Begin(path, LoadSceneMode.Additive);
            if (m_Held != null)
            {
                m_Held.allowSceneActivation = false;
                yield break;
            }

            m_HeldPath = null;
            EndTurn();
        }

        /// <summary>Brings a world in: the preloaded one if it is the same, otherwise loaded now (a different preload goes first).</summary>
        public IEnumerator Activate(string path)
        {
            if (m_HeldPath != null && m_HeldPath != path)
                yield return DropPreload();
            if (m_HeldPath == null)
            {
                yield return Load(path);
                yield break;
            }

            while (m_HeldPath != null && m_Held == null)
                yield return null;
            if (m_Held == null)
                yield break;
            m_Held.allowSceneActivation = true;
            while (!m_Held.isDone)
                yield return null;
            m_Held = null;
            m_HeldPath = null;
            EndTurn();
        }

        /// <summary>Lets a held-back world finish loading, then removes it, so other scenes can load again.</summary>
        public IEnumerator DropPreload()
        {
            if (m_HeldPath == null)
                yield break;
            var path = m_HeldPath;
            yield return Activate(path);
            yield return Unload(path);
        }

        /// <summary>Unloads a scene, then the assets only it used.</summary>
        public IEnumerator Unload(string path)
        {
            yield return WaitForTurn();
            var scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid() && scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(scene);
            LightProbes.TetrahedralizeAsync();
            yield return Resources.UnloadUnusedAssets();
            EndTurn();
        }

        /// <summary>
        /// Makes a loaded scene the active one, so its sky and lighting settings apply, and rebuilds the light
        /// probes. Fog and ambient light carry on from their present values, so the picture does not jump; the
        /// world or the showroom blends them on from there.
        /// </summary>
        public static void MakeActive(string path)
        {
            var scene = SceneManager.GetSceneByPath(path);
            if (!scene.IsValid() || !scene.isLoaded || scene == SceneManager.GetActiveScene())
                return;
            var fog = RenderSettings.fog;
            var mode = RenderSettings.fogMode;
            var color = RenderSettings.fogColor;
            var density = RenderSettings.fogDensity;
            var start = RenderSettings.fogStartDistance;
            var end = RenderSettings.fogEndDistance;
            var ambientMode = RenderSettings.ambientMode;
            var ambient = RenderSettings.ambientLight;

            SceneManager.SetActiveScene(scene);

            RenderSettings.fog = fog;
            RenderSettings.fogMode = mode;
            RenderSettings.fogColor = color;
            RenderSettings.fogDensity = density;
            RenderSettings.fogStartDistance = start;
            RenderSettings.fogEndDistance = end;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambient;
            LightProbes.TetrahedralizeAsync();
        }

        /// <summary>The first component of a type in a loaded scene, or null.</summary>
        public static T FindIn<T>(string path) where T : Component
        {
            var scene = SceneManager.GetSceneByPath(path);
            if (!scene.IsValid() || !scene.isLoaded)
                return null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>(true);
                if (found != null)
                    return found;
            }

            return null;
        }
    }
}
