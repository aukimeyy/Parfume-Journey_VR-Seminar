using UnityEngine;
using UnityEngine.XR.Hands;

namespace Perfume
{
    /// <summary>
    /// One tracked hand of the rig in Core (on the hand's root, above its interactors and visual). Knows whether
    /// the hand is tracked and when it was last lost, and fades the hand while it holds something, so the fingers
    /// never seem to cut into the bottle or the test paper. Held objects find it from the interactor holding them.
    /// </summary>
    public class TrackedHand : MonoBehaviour
    {
        static readonly int s_Alpha = Shader.PropertyToID("_Alpha");

        [SerializeField] XRHandTrackingEvents m_Tracking;
        [SerializeField] Renderer[] m_Renderers;
        [SerializeField, Range(0f, 1f)] float m_Alpha = 0.85f;
        [SerializeField, Range(0f, 1f), Tooltip("Opacity while the hand holds something.")] float m_HeldAlpha = 0.35f;
        [SerializeField] float m_FadeSeconds = 0.15f;

        MaterialPropertyBlock m_Block;
        float m_Shown;
        int m_Holding;
        bool m_Tracked = true;

        public bool IsTracked => m_Tracked;
        /// <summary>Time.time of the last loss of tracking; negative if it was never lost.</summary>
        public float LostAt { get; private set; } = -1f;
        public bool IsHolding => m_Holding > 0;
        /// <summary>The hand's current opacity (1 = as built).</summary>
        public float Opacity => m_Shown;

        /// <summary>The hand of an interactor, if it is a tracked hand (not a controller or a socket).</summary>
        public static TrackedHand Of(object interactor) => interactor is Component c ? c.GetComponentInParent<TrackedHand>(true) : null;

        /// <summary>The hand lost tracking now or within the last <paramref name="seconds"/>.</summary>
        public bool LostWithin(float seconds) => !m_Tracked || (LostAt >= 0f && Time.time - LostAt <= seconds);

        /// <summary>Seconds a held object hangs still where it was after its hand lost tracking, before it floats to its place.</summary>
        public const float LostHoldSeconds = 2f;

        /// <summary>
        /// The one rule for everything a hand can hold: the hold ended because <paramref name="released"/> vanished
        /// (tracking lost now or just before), not because it opened. Never for controllers and sockets (null).
        /// </summary>
        public static bool Vanished(TrackedHand released) => released != null && released.LostWithin(0.25f);

        /// <summary>Seconds an object let go by <paramref name="released"/> waits before it floats to its place: <paramref name="normal"/>, or <see cref="LostHoldSeconds"/> if the hand vanished.</summary>
        public static float WaitAfter(TrackedHand released, float normal) => Vanished(released) ? LostHoldSeconds : normal;

        void Awake()
        {
            m_Block = new MaterialPropertyBlock();
            m_Shown = m_Alpha;
        }

        void OnEnable()
        {
            if (m_Tracking != null)
            {
                m_Tracking.trackingChanged.AddListener(OnTrackingChanged);
                m_Tracked = m_Tracking.handIsTracked || m_Tracking.subsystem == null;
            }

            Apply();
        }

        void OnDisable()
        {
            if (m_Tracking != null)
                m_Tracking.trackingChanged.RemoveListener(OnTrackingChanged);
            m_Holding = 0;
        }

        /// <summary>Called by the hand's tracking events.</summary>
        public void OnTrackingChanged(bool tracked)
        {
            if (m_Tracked && !tracked)
                LostAt = Time.time;
            m_Tracked = tracked;
        }

        /// <summary>Something was picked up (true) or let go (false) by this hand.</summary>
        public void SetHolding(bool holding) => m_Holding = Mathf.Max(0, m_Holding + (holding ? 1 : -1));

        void Update()
        {
            var target = IsHolding ? m_HeldAlpha : m_Alpha;
            if (Mathf.Approximately(m_Shown, target))
                return;
            m_Shown = Mathf.MoveTowards(m_Shown, target, Mathf.Abs(m_Alpha - m_HeldAlpha) * Time.deltaTime / Mathf.Max(0.01f, m_FadeSeconds));
            Apply();
        }

        void Apply()
        {
            if (m_Renderers == null)
                return;
            m_Block.SetFloat(s_Alpha, m_Shown);
            foreach (var r in m_Renderers)
            {
                if (r != null)
                    r.SetPropertyBlock(m_Block);
            }
        }
    }
}
