using TMPro;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// The spray hint (2026-12-21, spray flow): "Press the top with your free hand's index finger to spray on the strip."
    /// It shows in the world while the visit's bottle is held with its cap off and the test strip is at or flying to the
    /// bottle's aim point (<see cref="TestPaper.AtAim"/>). It hides when the bottle sprays (until the strip flies again, at
    /// the next cap removal), when the cap goes back on, when the bottle is let go (or the strip taken), and when the
    /// world ends. It follows the bottle like the ingredient card (above it, upright, facing the head, smoothed), fades in
    /// and out in 0.25 s, and is off (not drawn) while hidden. The same card in every world; no sound, no log, nothing to
    /// touch.
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(CanvasGroup))]
    public class SprayHintCard : MonoBehaviour
    {
        [SerializeField] TMP_Text m_Text;
        [SerializeField] float m_FadeSeconds = 0.25f;
        [SerializeField, Tooltip("Metres above the middle of the bottle.")] float m_Lift = 0.14f;
        [SerializeField, Tooltip("Metres from the bottle towards the head.")] float m_TowardsHead = 0.03f;
        [SerializeField] float m_FollowSeconds = 0.08f;

        Canvas m_Canvas;
        CanvasGroup m_Group;
        PerfumeSession m_Session;
        TestPaper m_Paper;
        Vector3 m_Velocity;
        float m_Alpha;
        int m_SprayedAtFlight = -1;

        public bool Showing { get; private set; }
        public float Alpha => m_Alpha;
        public string Text => m_Text != null ? m_Text.text : "";

        /// <summary>The rule: in the world, cap off, bottle held, strip at or flying to the aim point, no spray since it flew.</summary>
        public static bool ShouldShow(bool inWorld, bool capOff, bool bottleHeld, bool stripAtAim, bool sprayedSinceFlight) =>
            inWorld && capOff && bottleHeld && stripAtAim && !sprayedSinceFlight;

        void Awake()
        {
            m_Canvas = GetComponent<Canvas>();
            m_Group = GetComponent<CanvasGroup>();
            m_Group.interactable = false;
            m_Group.blocksRaycasts = false;
            m_Session = FindFirstObjectByType<PerfumeSession>();
            var rig = GetComponentInParent<WorldRig>();
            m_Paper = rig != null ? rig.GetComponentInChildren<TestPaper>(true) : null;
            SetAlpha(0f);
        }

        void OnEnable()
        {
            if (m_Session != null)
                m_Session.Sprayed += OnSprayed;
        }

        void OnDisable()
        {
            if (m_Session != null)
                m_Session.Sprayed -= OnSprayed;
        }

        void OnSprayed(PerfumeBottle bottle, Transform nozzle)
        {
            if (m_Paper != null && m_Paper.AtAim)
                m_SprayedAtFlight = m_Paper.Flights;
        }

        PerfumeBottle Bottle => m_Session != null ? m_Session.Active : null;

        void LateUpdate()
        {
            var inWorld = m_Session != null && m_Session.Entered && m_Session.Worlds != null && m_Session.Worlds.Current == PerfumeWorldManager.State.InWorld;
            var bottle = Bottle;
            var capOff = bottle != null && bottle.Cap != null && !bottle.Cap.IsOn;
            var bottleHeld = bottle != null && bottle.IsHeld;
            var atAim = m_Paper != null && m_Paper.AtAim;
            var sprayed = m_Paper != null && m_SprayedAtFlight == m_Paper.Flights;
            var show = ShouldShow(inWorld, capOff, bottleHeld, atAim, sprayed);

            var wasHidden = m_Alpha <= 0f;
            Showing = show;
            var target = show ? 1f : 0f;
            if (m_Alpha != target)
                SetAlpha(Mathf.MoveTowards(m_Alpha, target, Time.deltaTime / Mathf.Max(0.01f, m_FadeSeconds)));
            if (m_Alpha > 0f && bottle != null)
                Follow(wasHidden);
        }

        void SetAlpha(float alpha)
        {
            m_Alpha = alpha;
            m_Group.alpha = alpha;
            m_Canvas.enabled = alpha > 0f;
        }

        void Follow(bool snap)
        {
            var head = Camera.main;
            if (head == null)
                return;
            var pose = IngredientCard.Place(Bottle.transform.position + Vector3.up * 0.06f, head.transform.position, m_Lift, m_TowardsHead);
            if (snap)
            {
                m_Velocity = Vector3.zero;
                transform.SetPositionAndRotation(pose.position, pose.rotation);
                return;
            }

            var position = Vector3.SmoothDamp(transform.position, pose.position, ref m_Velocity, m_FollowSeconds);
            var rotation = Quaternion.Slerp(transform.rotation, pose.rotation, 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.01f, m_FollowSeconds)));
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
