using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perfume
{
    /// <summary>
    /// Runs one visit from the start panel to the end: checks the ID, opens the session file,
    /// brings in the showroom (the assigned world then loads behind it), counts the time inside the world and
    /// ends it when the visitor goes back to the boutique, or takes them back when the time is up (a running smell or an
    /// opening flower may finish first, <see cref="MaxExtraSeconds"/> at most); the post-survey opens there.
    /// The same for all four worlds; only the registry entry differs. Lives in Core.
    /// </summary>
    public class SessionManager : MonoBehaviour
    {
        public const string ScenePath = "Assets/Scenes/Core.unity";

        [SerializeField] WorldRegistry m_Registry;
        [SerializeField] PerfumeWorldManager m_Worlds;
        [SerializeField] PerfumeSession m_Session;
        [SerializeField] SessionLogger m_Log;
        [SerializeField] PostSurveyPanel m_Survey;
        [SerializeField, Tooltip("Seconds a visitor spends inside the world, the same for every world.")] float m_WorldSeconds = 240f;
        [SerializeField, Tooltip("The worlds' shaders, prepared while the visitor is in the showroom. Made by 6a Build Core.")] ShaderVariantCollection m_Shaders;

        /// <summary>Seconds a running smell or an opening flower may go on after the time is up, at most.</summary>
        public const float MaxExtraSeconds = 5f;

        bool m_WorldStarted;
        bool m_Finishing;

        public static SessionManager Instance { get; private set; }
        public WorldRegistry Registry { get => m_Registry; set => m_Registry = value; }
        public float WorldSeconds { get => m_WorldSeconds; set => m_WorldSeconds = value; }
        /// <summary>Seconds spent inside the world so far.</summary>
        public float WorldTime { get; private set; }
        public WorldEntry World { get; private set; }
        public bool Running => World != null;
        /// <summary>The visit has started; the start panel closes.</summary>
        public event System.Action Started;
        public bool Ended => m_Session.Ended;

        void Awake()
        {
            Instance = this;
            ParticipantSession.Reset();
        }

        void OnEnable() => m_Session.Logged += OnSessionLogged;

        void OnDisable() => m_Session.Logged -= OnSessionLogged;

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>Starts the visit in the one world that is ready in this build.</summary>
        public bool Begin(string id, out string message)
        {
            var world = m_Registry.OnlyReady(out message);
            return world != null && Begin(id, world.code, out message);
        }

        /// <summary>
        /// Starts the visit. Returns false with a message for the panel if something is wrong; nothing has
        /// happened then. Consent is given in the pre-survey, before the headset.
        /// </summary>
        public bool Begin(string id, int code, out string message)
        {
            message = string.Empty;
            if (Running)
                return false;
            var world = m_Registry.Choose(code, out message);
            if (world == null)
                return false;
            if (!ParticipantSession.IsValid(id))
            {
                message = "The ID needs 1 letter and 2 numbers, e.g. P01";
                return false;
            }

            if (!m_Log.Open(id, code))
            {
                message = "The data file could not be created. Check the headset's storage";
                return false;
            }

            World = world;
            ParticipantSession.Begin(id);
            m_Log.Write("session_start", world.fragranceName, System.DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture));
            m_Session.AssignedWorld = world.scenePath;
            m_Worlds.Open(world.scenePath);
            StartCoroutine(WarmUpShaders());
            Started?.Invoke();
            return true;
        }

        /// <summary>Prepares one shader variant per frame during the tutorial, so the world's first frames do not stutter.</summary>
        IEnumerator WarmUpShaders()
        {
            while (m_Worlds.Current != PerfumeWorldManager.State.Entrance)
                yield return null;
            while (m_Shaders != null && !m_Shaders.WarmUpProgressively(1))
                yield return null;
        }

        void Update()
        {
            if (!Running || Ended || m_Worlds.Current != PerfumeWorldManager.State.InWorld || !m_Session.Entered)
                return;
            if (!m_WorldStarted)
            {
                m_WorldStarted = true;
                m_Log.Write("world_start", World.fragranceName);
            }

            WorldTime += Time.deltaTime;
            if (WorldTime < m_WorldSeconds)
                return;
            var mayFinish = WorldTime < m_WorldSeconds + MaxExtraSeconds && m_Worlds.Rig != null && m_Worlds.Rig.IsMomentRunning;
            if (!mayFinish)
                m_Session.Leave();
        }

        /// <summary>Leaving the world, by the back button or because the time is up, ends the visit; nothing leads back in.</summary>
        void OnSessionLogged(string evt, PerfumeBottle bottle, int layer, float holdSeconds)
        {
            if (evt != "leave" || !Running || Ended)
                return;
            m_Log.Write("world_end", World.fragranceName, WorldTime.ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            m_Session.End();
            StartCoroutine(OpenSurveyInTheBoutique());
        }

        IEnumerator OpenSurveyInTheBoutique()
        {
            while (m_Worlds.Current != PerfumeWorldManager.State.Entrance)
                yield return null;
            m_Survey.Open();
        }

        /// <summary>The researcher's button after the survey: closes the file and goes back to the start panel for the next visitor.</summary>
        public void Finish()
        {
            if (!Ended || m_Finishing)
                return;
            m_Finishing = true;
            m_Log.Close("finished");
            WorldLoader.Begin(ScenePath, LoadSceneMode.Single);
        }
    }
}
