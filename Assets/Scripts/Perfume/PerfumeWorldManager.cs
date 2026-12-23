using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perfume
{
    /// <summary>
    /// The dissolve between the showroom and a perfume's world. Lives in Core, next to the rig. The user never
    /// moves: both scenes share Core's origin. Entering brings in the preloaded world, makes it the active
    /// scene, dissolves the showroom away and unloads it; going back does the same the other way round. Never
    /// two worlds at once. Hands and the visitor's bottle are in Core and are never dissolved: only materials
    /// using the Perfume shaders react to the transition.
    /// </summary>
    public class PerfumeWorldManager : MonoBehaviour
    {
        /// <summary>Closed: only Core is loaded (start panel). Exiting: the showroom is coming in, at the start or after a world.</summary>
        public enum State { Closed, Entrance, Loading, Entering, InWorld, Exiting }

        static readonly int s_Dissolve = Shader.PropertyToID("_PerfumeDissolve");
        static readonly int s_Reveal = Shader.PropertyToID("_PerfumeReveal");
        static readonly int s_HazeColor = Shader.PropertyToID("_PerfumeHazeColor");
        static readonly int s_Bloom = Shader.PropertyToID("_PerfumeBloom");
        static readonly int s_Head = Shader.PropertyToID("_PerfumeHead");

        [SerializeField] WorldLoader m_Loader;

        [Header("Codes T1, T2: transitions")]
        [SerializeField, Tooltip("T1: seconds to dissolve into a world.")] float m_EnterSeconds = 1.6f;
        [SerializeField, Tooltip("T2: seconds to dissolve back to the entrance.")] float m_ExitSeconds = 1.6f;
        [SerializeField, Range(0f, 0.8f), Tooltip("Peak of the white haze; kept at or below 80 % brightness.")] float m_HazePeak = 0.55f;
        [SerializeField] Color m_HazeColor = new Color(0.86f, 0.81f, 0.72f);
        [SerializeField, Tooltip("Seconds for a layer's spawn group to fade in.")] float m_RevealSeconds = 1.5f;
        [SerializeField, Tooltip("Seconds for the ghost flowers to open when the top layer starts.")] float m_BloomSeconds = 2.2f;
        [SerializeField, Tooltip("M1: seconds to blend between times of day.")] float m_LayerBlendSeconds = 2.5f;

        Transform m_Head;
        Showroom m_Room;
        string m_AssignedWorld;
        PerfumeProfile m_Pending;
        bool m_ExitRequested;
        Coroutine m_Routine;
        Vector4 m_RevealValue;
        Vector4 m_RevealTarget;
        float m_BloomValue;
        float m_BloomTarget;
        int m_Layer = -1;

        public State Current { get; private set; } = State.Closed;
        public PerfumeProfile ActiveProfile { get; private set; }
        public WorldRig Rig { get; private set; }
        public Scene LoadedWorld { get; private set; }
        public WorldLoader Loader => m_Loader;
        public float EnterSeconds => m_EnterSeconds;
        public float ExitSeconds => m_ExitSeconds;

        /// <summary>The highest number of world scenes ever loaded at the same time (for tests).</summary>
        public int MaxWorldsLoaded { get; private set; }

        /// <summary>The showroom scene has just loaded, still faded out.</summary>
        public event Action<Showroom> ShowroomLoaded;

        void Awake()
        {
            var head = Camera.main;
            m_Head = head != null ? head.transform : null;
            UpdateHead();
            m_RevealValue = m_RevealTarget = Vector4.zero;
            SetDissolve(1f, 1f, 0f);
            Shader.SetGlobalVector(s_Reveal, m_RevealValue);
            Shader.SetGlobalColor(s_HazeColor, m_HazeColor);
            Shader.SetGlobalFloat(s_Bloom, 0f);
        }

        /// <summary>Starts a visit: the showroom comes in, then the assigned world preloads behind it.</summary>
        public void Open(string assignedWorld)
        {
            if (Current != State.Closed || m_Routine != null)
                return;
            m_AssignedWorld = assignedWorld;
            m_Routine = StartCoroutine(Run());
        }

        /// <summary>Enters this perfume's world; from another world it returns to the entrance first.</summary>
        public void Enter(PerfumeProfile profile)
        {
            if (profile == null || !profile.HasWorld || Current == State.Closed)
                return;
            m_ExitRequested = false;
            if ((Current == State.InWorld || Current == State.Entering || Current == State.Loading) && ActiveProfile == profile)
                return;
            m_Pending = profile;
            if (m_Routine == null)
                m_Routine = StartCoroutine(Run());
        }

        /// <summary>Returns to the showroom; after the last time the world is not loaded again.</summary>
        public void Exit(bool last = false)
        {
            if (last)
                m_AssignedWorld = null;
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
            Rig.SetLayer(ActiveProfile.World(layer), layer, seconds);
            // Earlier layers stay: the world fills up as the scent develops.
            for (var i = 0; i < 3; i++)
                m_RevealTarget[i] = i <= layer ? 1f : 0f;
            if (layer >= 0)
                m_BloomTarget = 1f;
        }

        /// <summary>Hides or shows the bottles on display; the visitor's own bottle is not among them once a world is entered.</summary>
        public void ShowDisplayBottles(bool shown)
        {
            foreach (var bottle in m_Room != null ? m_Room.Bottles : Array.Empty<PerfumeBottle>())
            {
                if (bottle != null && bottle.DisplayOnly)
                    bottle.SetShown(shown);
            }
        }

        /// <summary>Hides or shows the empty risers in the boutique.</summary>
        public void ShowRisers(bool shown)
        {
            if (m_Room != null)
                m_Room.ShowRisers(shown);
        }

        IEnumerator Run()
        {
            while (true)
            {
                if (Current == State.Closed)
                {
                    yield return ShowroomRoutine();
                    if (m_Room == null)
                        break;
                    continue;
                }

                if (Current == State.InWorld && (m_ExitRequested || (m_Pending != null && m_Pending != ActiveProfile)))
                {
                    yield return ShowroomRoutine();
                    m_ExitRequested = false;
                    if (m_Room == null)
                        break;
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
            var path = profile.worldScenePath;
            yield return m_Loader.Activate(path);

            LoadedWorld = SceneManager.GetSceneByPath(path);
            if (!LoadedWorld.IsValid() || !LoadedWorld.isLoaded)
            {
                Debug.LogError($"[Perfume] World scene '{path}' could not be loaded; is it in the build profile's scene list?");
                Current = State.Entrance;
                ActiveProfile = null;
                yield break;
            }

            MaxWorldsLoaded = Mathf.Max(MaxWorldsLoaded, CountLoadedWorlds());
            Rig = WorldLoader.FindIn<WorldRig>(path);
            if (Rig == null)
                Debug.LogError($"[Perfume] '{path}' has no WorldRig.");

            // From here the world's own sky and lighting settings count.
            WorldLoader.MakeActive(path);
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
                SetDissolve(e, 1f - e, Mathf.Sin(t * Mathf.PI) * m_HazePeak);
                m_Room.SetVisible(1f - e);
                if (!switched && t >= 0.5f)
                {
                    // At the haze peak: the world's fog model, and the showroom's room tone stops.
                    RenderSettings.fogMode = FogMode.Linear;
                    m_Room.Mood.Quiet(true);
                    switched = true;
                }

                yield return null;
            }

            m_Room = null;
            Current = State.InWorld;
            yield return m_Loader.Unload(Showroom.ScenePath);
        }

        /// <summary>Brings the showroom in: from nothing at the start, or behind a world that dissolves away and is unloaded.</summary>
        IEnumerator ShowroomRoutine()
        {
            Current = State.Exiting;
            yield return m_Loader.Load(Showroom.ScenePath);
            m_Room = WorldLoader.FindIn<Showroom>(Showroom.ScenePath);
            if (m_Room == null)
            {
                Debug.LogError($"[Perfume] The showroom scene '{Showroom.ScenePath}' could not be loaded, or has no Showroom component.");
                yield break;
            }

            m_Room.ShowCards = m_AssignedWorld != null;
            m_Room.ShowBottles(false);
            ShowroomLoaded?.Invoke(m_Room);
            var switched = false;
            for (var t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.05f, m_ExitSeconds));
                var e = Mathf.SmoothStep(0f, 1f, t);
                SetDissolve(1f - e, e, Mathf.Sin(t * Mathf.PI) * m_HazePeak);
                m_Room.SetVisible(e);
                if (Rig != null)
                    Rig.FadeOut(e);
                if (!switched && (Rig == null || t >= 0.5f))
                {
                    WorldLoader.MakeActive(Showroom.ScenePath);
                    m_Room.Mood.Quiet(false);
                    m_Room.Mood.ApplyNow();
                    m_Room.ShowBottles(true);
                    switched = true;
                }

                yield return null;
            }

            var world = LoadedWorld;
            Rig = null;
            if (world.IsValid() && world.isLoaded)
                yield return m_Loader.Unload(world.path);
            LoadedWorld = default;
            ActiveProfile = null;
            m_Layer = -1;
            m_RevealValue = m_RevealTarget = Vector4.zero;
            m_BloomValue = m_BloomTarget = 0f;
            Shader.SetGlobalVector(s_Reveal, m_RevealValue);
            Shader.SetGlobalFloat(s_Bloom, 0f);
            Current = State.Entrance;
            if (m_Pending == null && m_AssignedWorld != null)
                m_Loader.Preload(m_AssignedWorld);
        }

        /// <summary>x: showroom dissolved, y: world dissolved (0 visible, 1 gone), z: haze.</summary>
        static void SetDissolve(float showroom, float world, float haze) => Shader.SetGlobalVector(s_Dissolve, new Vector4(showroom, world, haze, 0f));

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
