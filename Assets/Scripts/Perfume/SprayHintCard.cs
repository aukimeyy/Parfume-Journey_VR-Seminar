using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume
{
    /// <summary>
    /// The spray hint (2026-12-21): "Press the top with your thumb to spray on the strip." It shows while the visit's
    /// bottle is held in one hand and the world's test strip in the other, and hides when the bottle sprays, when either
    /// is let go, or when the world ends. After a spray it stays hidden until both have been let go of and taken again.
    /// It follows the bottle like the ingredient card (above it, upright, facing the head, smoothed), fades in and out in
    /// 0.25 s, and is off (not drawn) while hidden. The same card in every world; no sound, no log, nothing to touch.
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
        bool m_SprayedWhileHeld;

        public bool Showing { get; private set; }
        public float Alpha => m_Alpha;
        public string Text => m_Text != null ? m_Text.text : "";

        /// <summary>Two different hands: by their tracked hands when known, else by the interactors themselves.</summary>
        public static bool DifferentHands(IXRSelectInteractor bottle, TrackedHand bottleHand, IXRSelectInteractor paper, TrackedHand paperHand)
        {
            if (bottle == null || paper == null)
                return false;
            if (bottleHand != null && paperHand != null)
                return bottleHand != paperHand;
            return bottle != paper;
        }

        /// <summary>The rule: in the world, bottle in one hand, strip in the other, and no spray since they were both taken.</summary>
        public static bool ShouldShow(bool inWorld, bool bottleHeld, bool paperHeld, bool differentHands, bool sprayedSinceBothHeld) =>
            inWorld && bottleHeld && paperHeld && differentHands && !sprayedSinceBothHeld;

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
            if (BothHeld())
                m_SprayedWhileHeld = true;
        }

        PerfumeBottle Bottle => m_Session != null ? m_Session.Active : null;

        bool BothHeld() => Read(out _, out _, out var different) && different;

        /// <summary>Who holds what: true if both the bottle and the strip are known.</summary>
        bool Read(out bool bottleHeld, out bool paperHeld, out bool differentHands)
        {
            var bottle = Bottle;
            var bottleBy = bottle != null ? bottle.HeldBy : null;
            var paperBy = m_Paper != null ? m_Paper.HeldBy : null;
            bottleHeld = bottleBy != null;
            paperHeld = paperBy != null;
            differentHands = DifferentHands(bottleBy, TrackedHand.Of(bottleBy), paperBy, TrackedHand.Of(paperBy));
            return bottle != null && m_Paper != null;
        }

        void LateUpdate()
        {
            var inWorld = m_Session != null && m_Session.Entered && m_Session.Worlds != null && m_Session.Worlds.Current == PerfumeWorldManager.State.InWorld;
            Read(out var bottleHeld, out var paperHeld, out var different);
            // Letting go of either one ends this round: the next time both are taken, the card may show again.
            if (!(bottleHeld && paperHeld && different))
                m_SprayedWhileHeld = false;
            var show = ShouldShow(inWorld, bottleHeld, paperHeld, different, m_SprayedWhileHeld);

            var wasHidden = m_Alpha <= 0f;
            Showing = show;
            var target = show ? 1f : 0f;
            if (m_Alpha != target)
                SetAlpha(Mathf.MoveTowards(m_Alpha, target, Time.deltaTime / Mathf.Max(0.01f, m_FadeSeconds)));
            if (m_Alpha > 0f && Bottle != null)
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
