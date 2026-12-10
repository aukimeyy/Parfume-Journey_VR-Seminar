using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perfume
{
    /// <summary>
    /// Loads a perfume's world around the user and dissolves the entrance away, then back. The user never
    /// moves: world scenes share the entrance's origin. Only one world is loaded at a time; switching
    /// bottles first returns to the entrance. Hands, controllers and bottles are never dissolved: only
    /// materials using the Perfume shaders react to the transition.
    /// </summary>
    public class PerfumeWorldManager : MonoBehaviour
    {
        public enum State { Entrance, Loading, Entering, InWorld, Exiting }

        static readonly int s_Dissolve = Shader.PropertyToID("_PerfumeDissolve");
        static readonly int s_Reveal = Shader.PropertyToID("_PerfumeReveal");
        static readonly int s_HazeColor = Shader.PropertyToID("_PerfumeHazeColor");
        static readonly int s_Bloom = Shader.PropertyToID("_PerfumeBloom");
        static readonly int s_Head = Shader.PropertyToID("_PerfumeHead");

        [Tooltip("Roots of everything that belongs to the entrance (room, table, ingredients, card).")]
        [SerializeField] Transform[] m_EntranceRoots;
        [SerializeField] Light[] m_EntranceLights;
        [SerializeField] CanvasGroup[] m_EntranceCanvases;
        [SerializeField] MoodController m_Mood;

        [Header("Codes T1, T2: transitions")]
        [SerializeField, Tooltip("T1: seconds to dissolve into a world.")] float m_EnterSeconds = 1.6f;
        [SerializeField, Tooltip("T2: seconds to dissolve back to the entrance.")] float m_ExitSeconds = 1.6f;
        [SerializeField, Range(0f, 0.8f), Tooltip("Peak of the white haze; kept at or below 80 % brightness.")] float m_HazePeak = 0.55f;
        [SerializeField] Color m_HazeColor = new Color(0.8f, 0.79f, 0.76f);
        [SerializeField, Tooltip("Seconds for a layer's spawn group to fade in.")] float m_RevealSeconds = 1.5f;
        [SerializeField, Tooltip("Seconds for the ghost flowers to open when the top layer starts.")] float m_BloomSeconds = 2.2f;
        [SerializeField, Tooltip("M1: seconds to blend between times of day.")] float m_LayerBlendSeconds = 2.5f;

        readonly List<Renderer> m_EntranceRenderers = new List<Renderer>();
        readonly List<Collider> m_EntranceColliders = new List<Collider>();
        readonly List<CanvasGroup> m_Canvases = new List<CanvasGroup>();
        Transform m_Head;
        float[] m_LightIntensity;

        AsyncOperation m_Preload;
        PerfumeProfile m_PreloadProfile;
        PerfumeProfile m_Pending;
        bool m_ExitRequested;
        Coroutine m_Routine;
        Vector4 m_DissolveValue;
        Vector4 m_RevealValue;
        Vector4 m_RevealTarget;
        float m_BloomValue;
        float m_BloomTarget;
        int m_Layer = -1;

        public static PerfumeWorldManager Instance { get; private set; }
        public State Current { get; private set; } = State.Entrance;
        public PerfumeProfile ActiveProfile { get; private set; }
        public WorldRig Rig { get; private set; }
        public Scene LoadedWorld { get; private set; }
        public int Layer => m_Layer;
        public float EnterSeconds { get => m_EnterSeconds; set => m_EnterSeconds = value; }
        public float ExitSeconds { get => m_ExitSeconds; set => m_ExitSeconds = value; }

        /// <summary>The highest number of world scenes ever loaded at the same time (for tests).</summary>
        public int MaxWorldsLoaded { get; private set; }

        void Awake()
        {
            Instance = this;
            foreach (var root in m_EntranceRoots)
            {
                if (root == null)
                    continue;
                m_EntranceRenderers.AddRange(root.GetComponentsInChildren<Renderer>(true));
                foreach (var c in root.GetComponentsInChildren<Collider>(true))
                {
                    if (!c.isTrigger)
                        m_EntranceColliders.Add(c);
                }
            }

            // Every world-space canvas under the entrance (spec card, coaster labels) fades and hides with it.
            m_Canvases.AddRange(m_EntranceCanvases.Where(g => g != null));
            foreach (var root in m_EntranceRoots)
            {
                if (root == null)
                    continue;
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                {
                    var group = canvas.GetComponent<CanvasGroup>();
                    if (group == null)
                        group = canvas.gameObject.AddComponent<CanvasGroup>();
                    if (!m_Canvases.Contains(group))
                        m_Canvases.Add(group);
                }
            }

            var head = Camera.main;
            m_Head = head != null ? head.transform : null;
            UpdateHead();

            m_LightIntensity = new float[m_EntranceLights.Length];
            for (var i = 0; i < m_EntranceLights.Length; i++)
                m_LightIntensity[i] = m_EntranceLights[i] != null ? m_EntranceLights[i].intensity : 0f;

            m_DissolveValue = new Vector4(0f, 1f, 0f, 0f);
            m_RevealValue = m_RevealTarget = Vector4.zero;
            Shader.SetGlobalVector(s_Dissolve, m_DissolveValue);
            Shader.SetGlobalVector(s_Reveal, m_RevealValue);
            Shader.SetGlobalColor(s_HazeColor, m_HazeColor);
            Shader.SetGlobalFloat(s_Bloom, 0f);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

        }

        /// <summary>
        /// Loads a world scene additively. In the Editor it loads by path, so Play mode and the tests work even
        /// when the perfume build profile is not the active one (a fresh clone); builds use the profile's list,
        /// which the scan checks.
        /// </summary>
        static AsyncOperation LoadWorldScene(string path)
        {
#if UNITY_EDITOR
            return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive));
#else
            return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
#endif
        }

        /// <summary>
        /// Lets a preload that is held back (bottle hovered, Enter not pressed) finish, then unloads it. A held-back
        /// load blocks every later scene load, so the tests call this before they reload the room.
        /// </summary>
        public IEnumerator DropPreload()
        {
            if (m_Preload == null || Current != State.Entrance)
                yield break;
            var load = m_Preload;
            var path = m_PreloadProfile.worldScenePath;
            m_Preload = null;
            m_PreloadProfile = null;
            load.allowSceneActivation = true;
            yield return load;
            var scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid() && scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(scene);
        }

        /// <summary>Starts loading a world in the background (bottle hovered), so the dissolve can start at once.</summary>
        public void Preload(PerfumeProfile profile)
        {
            if (Current != State.Entrance || profile == null || !profile.HasWorld || m_Preload != null)
                return;
            m_Preload = LoadWorldScene(profile.worldScenePath);
            if (m_Preload == null)
                return;
            m_Preload.allowSceneActivation = false;
            m_PreloadProfile = profile;
        }

        /// <summary>Enters this perfume's world; from another world it returns to the entrance first.</summary>
        public void Enter(PerfumeProfile profile)
        {
            if (profile == null || !profile.HasWorld)
                return;
            m_ExitRequested = false;
            if ((Current == State.InWorld || Current == State.Entering || Current == State.Loading) && ActiveProfile == profile)
                return;
            m_Pending = profile;
            if (m_Routine == null)
                m_Routine = StartCoroutine(Run());
        }

        /// <summary>Returns to the entrance (bottle back on its place, or dropped and floated back).</summary>
        public void Exit()
        {
            m_Pending = null;
            m_ExitRequested = true;
            if (m_Routine == null && Current == State.InWorld)
                m_Routine = StartCoroutine(Run());
        }

        /// <summary>Starts a time of day: blends sky and light (M1) and fades in that layer's spawn group.</summary>
        public void SetLayer(int layer)
        {
            m_Layer = layer;
            if (Current != State.InWorld && Current != State.Entering)
                return;
            ApplyLayer(layer, m_LayerBlendSeconds);
        }

        void ApplyLayer(int layer, float seconds)
        {
            if (ActiveProfile == null || Rig == null)
                return;
            Rig.SetLayer(ActiveProfile.World(layer), seconds);
            // Earlier layers stay: the world fills up as the scent develops.
            for (var i = 0; i < 3; i++)
                m_RevealTarget[i] = i <= layer ? 1f : 0f;
            if (layer >= 0)
                m_BloomTarget = 1f;
        }

        IEnumerator Run()
        {
            while (true)
            {
                if (Current == State.InWorld && (m_ExitRequested || (m_Pending != null && m_Pending != ActiveProfile)))
                {
                    yield return ExitRoutine();
                    m_ExitRequested = false;
                    continue;
                }

                if (Current == State.Entrance && m_Pending != null)
                {
                    var next = m_Pending;
                    m_Pending = null;
                    yield return EnterRoutine(next);
                    continue;
                }

                break;
            }

            m_Routine = null;
        }

        IEnumerator EnterRoutine(PerfumeProfile profile)
        {
            Current = State.Loading;
            ActiveProfile = profile;
            m_DissolveValue = new Vector4(0f, 1f, 0f, 0f);
            Shader.SetGlobalVector(s_Dissolve, m_DissolveValue);

            // A preload for another perfume must finish and go before this one loads.
            if (m_Preload != null && m_PreloadProfile != profile)
            {
                m_Preload.allowSceneActivation = true;
                yield return m_Preload;
                var stale = SceneManager.GetSceneByPath(m_PreloadProfile.worldScenePath);
                m_Preload = null;
                if (stale.IsValid() && stale.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(stale);
            }

            var load = m_Preload ?? LoadWorldScene(profile.worldScenePath);
            m_Preload = null;
            m_PreloadProfile = null;
            if (load == null)
            {
                Debug.LogError($"[Perfume] World scene '{profile.worldScenePath}' could not be loaded; is it in the build profile's scene list?");
                Current = State.Entrance;
                ActiveProfile = null;
                yield break;
            }

            load.allowSceneActivation = true;
            while (!load.isDone)
                yield return null;

            LoadedWorld = SceneManager.GetSceneByPath(profile.worldScenePath);
            MaxWorldsLoaded = Mathf.Max(MaxWorldsLoaded, CountLoadedWorlds());
            Rig = null;
            foreach (var root in LoadedWorld.GetRootGameObjects())
            {
                Rig = root.GetComponentInChildren<WorldRig>(true);
                if (Rig != null)
                    break;
            }

            if (Rig == null)
                Debug.LogError($"[Perfume] '{profile.worldScenePath}' has no WorldRig.");

            Current = State.Entering;
            m_RevealValue = m_RevealTarget = Vector4.zero;
            m_BloomValue = m_BloomTarget = 0f;
            Shader.SetGlobalVector(s_Reveal, m_RevealValue);
            Shader.SetGlobalFloat(s_Bloom, 0f);
            ApplyLayer(Mathf.Max(0, m_Layer), m_EnterSeconds);

            var switched = false;
            for (var t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.05f, m_EnterSeconds));
                var e = Mathf.SmoothStep(0f, 1f, t);
                m_DissolveValue = new Vector4(e, 1f - e, Mathf.Sin(t * Mathf.PI) * m_HazePeak, 0f);
                Shader.SetGlobalVector(s_Dissolve, m_DissolveValue);
                SetEntranceFade(1f - e);
                if (!switched && t >= 0.5f)
                {
                    // At the haze peak: the world's fog model and the entrance's quiet room tone.
                    RenderSettings.fogMode = FogMode.Linear;
                    if (m_Mood != null)
                        m_Mood.Quiet(true);
                    switched = true;
                }

                yield return null;
            }

            SetEntranceVisible(false);
            Current = State.InWorld;
        }

        IEnumerator ExitRoutine()
        {
            Current = State.Exiting;
            SetEntranceVisible(true);
            SetEntranceFade(0f);
            var switched = false;
            for (var t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.05f, m_ExitSeconds));
                var e = Mathf.SmoothStep(0f, 1f, t);
                m_DissolveValue = new Vector4(1f - e, e, Mathf.Sin(t * Mathf.PI) * m_HazePeak, 0f);
                Shader.SetGlobalVector(s_Dissolve, m_DissolveValue);
                SetEntranceFade(e);
                if (Rig != null)
                    Rig.FadeOut(e);
                if (!switched && t >= 0.5f)
                {
                    if (m_Mood != null)
                    {
                        m_Mood.Quiet(false);
                        m_Mood.ApplyNow();
                    }

                    switched = true;
                }

                yield return null;
            }

            var world = LoadedWorld;
            Rig = null;
            if (world.IsValid() && world.isLoaded)
                yield return SceneManager.UnloadSceneAsync(world);
            yield return Resources.UnloadUnusedAssets();
            LoadedWorld = default;
            ActiveProfile = null;
            m_Layer = -1;
            m_RevealValue = m_RevealTarget = Vector4.zero;
            m_BloomValue = m_BloomTarget = 0f;
            Shader.SetGlobalVector(s_Reveal, m_RevealValue);
            Shader.SetGlobalFloat(s_Bloom, 0f);
            m_DissolveValue = new Vector4(0f, 1f, 0f, 0f);
            Shader.SetGlobalVector(s_Dissolve, m_DissolveValue);
            Current = State.Entrance;
        }

        void UpdateHead()
        {
            if (m_Head != null)
                Shader.SetGlobalVector(s_Head, m_Head.position);
        }

        void Update()
        {
            UpdateHead();
            if (m_RevealValue != m_RevealTarget)
            {
                var step = Time.deltaTime / Mathf.Max(0.05f, m_RevealSeconds);
                for (var i = 0; i < 3; i++)
                    m_RevealValue[i] = Mathf.MoveTowards(m_RevealValue[i], m_RevealTarget[i], step);
                Shader.SetGlobalVector(s_Reveal, m_RevealValue);
            }

            if (!Mathf.Approximately(m_BloomValue, m_BloomTarget))
            {
                m_BloomValue = Mathf.MoveTowards(m_BloomValue, m_BloomTarget, Time.deltaTime / Mathf.Max(0.05f, m_BloomSeconds));
                Shader.SetGlobalFloat(s_Bloom, Mathf.SmoothStep(0f, 1f, m_BloomValue));
            }
        }

        void SetEntranceFade(float visible)
        {
            for (var i = 0; i < m_EntranceLights.Length; i++)
            {
                if (m_EntranceLights[i] != null)
                    m_EntranceLights[i].intensity = m_LightIntensity[i] * visible;
            }

            foreach (var group in m_Canvases)
            {
                if (group != null)
                    group.alpha = visible;
            }
        }

        void SetEntranceVisible(bool visible)
        {
            foreach (var r in m_EntranceRenderers)
            {
                if (r != null)
                    r.enabled = visible;
            }

            foreach (var c in m_EntranceColliders)
            {
                if (c != null)
                    c.enabled = visible;
            }

            foreach (var l in m_EntranceLights)
            {
                if (l != null)
                    l.enabled = visible;
            }

            foreach (var group in m_Canvases)
            {
                if (group != null)
                    group.gameObject.SetActive(visible);
            }
        }

        /// <summary>Number of loaded scenes that hold a WorldRig.</summary>
        public static int CountLoadedWorlds()
        {
            var count = 0;
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                    continue;
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (root.GetComponentInChildren<WorldRig>(true) != null)
                    {
                        count++;
                        break;
                    }
                }
            }

            return count;
        }
    }
}
