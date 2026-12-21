using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Perfume
{
    /// <summary>
    /// The test paper (a 12 x 1 cm white strip on a small stone rest, the same spot in every world). A puff that
    /// reaches it (<see cref="SprayHit"/>) leaves it damp with a short shimmer. Picked up with a pinch and brought
    /// to the nose (<see cref="SmellMoment"/>), it writes <c>key_moment,test_paper</c> to the session file, the world
    /// swells a little, and the strip glows while it is at the face so the cast view shows the moment. Let go, it
    /// hangs still a moment (2 s if the hand lost tracking) and floats back to its rest.
    /// Spray flow (2026-12-21): when the visit's bottle loses its cap, a resting strip flies (about 1 s, eased) to the
    /// bottle's aim point (<see cref="PerfumeBottle.StripAim"/>) and stays there, following the bottle, until a hand takes
    /// it. The cap going back on, or the bottle being put down, sends it home (<see cref="StripFlight"/>). A hand taking it
    /// mid-flight stops the flight; a strip already in a hand does not fly.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class TestPaper : MonoBehaviour
    {
        static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int s_EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Renderer m_Renderer;
        [SerializeField, Tooltip("Half the strip's length, along its local up.")] float m_HalfLength = 0.06f;
        [SerializeField] float m_ReturnDelay = 1f;
        [SerializeField, Tooltip("Seconds the strip hangs still when the holding hand lost tracking.")] float m_LostHandSeconds = 2f;
        [SerializeField] float m_ReturnSeconds = 0.8f;
        [SerializeField] Color m_Dry = new Color(0.97f, 0.96f, 0.93f);
        [SerializeField] Color m_Damp = new Color(0.9f, 0.86f, 0.78f);
        [SerializeField] Color m_Glow = new Color(0.55f, 0.42f, 0.25f);
        [SerializeField] float m_ShimmerSeconds = 0.7f;
        [SerializeField, Tooltip("Seconds of the flight to the bottle's aim point when the cap comes off.")] float m_FlySeconds = 1f;
        [SerializeField, Tooltip("Smoothing (s) while the strip waits at the aim point and the bottle moves.")] float m_FollowSeconds = 0.08f;
        [SerializeField, Tooltip("Seconds the strip waits at the aim point after the bottle is put down, before it floats home.")] float m_PutDownDelay = 1f;

        readonly SmellMoment m_Moment = new SmellMoment();
        XRGrabInteractable m_Grab;
        PerfumeSession m_Session;
        SessionLogger m_Log;
        WorldRig m_Rig;
        Transform m_Head;
        Vector3 m_RestPosition;
        Quaternion m_RestRotation;
        TrackedHand m_Holder;
        Coroutine m_Return;
        MaterialPropertyBlock m_Block;
        float m_ShimmerAt = float.NegativeInfinity;
        float m_GlowNow;
        Coroutine m_Fly;
        PerfumeBottle m_Watched;
        PerfumeBottle m_AimBottle;
        bool m_LastCapOn = true;
        bool m_LastBottleHeld;
        Vector3 m_FollowVelocity;

        public bool IsHeld => m_Grab != null && m_Grab.isSelected;

        /// <summary>What holds the strip now (null when nothing does).</summary>
        public UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor HeldBy => IsHeld ? m_Grab.firstInteractorSelecting : null;
        public bool IsSprayed => m_Moment.Sprayed;
        public bool IsAtRest { get; private set; } = true;

        /// <summary>Flying from its rest to the bottle's aim point (cap just came off).</summary>
        public bool IsFlying { get; private set; }

        /// <summary>Waiting at the bottle's aim point, following the bottle.</summary>
        public bool IsParked { get; private set; }

        /// <summary>At or on its way to the aim point.</summary>
        public bool AtAim => IsFlying || IsParked;

        /// <summary>Flights to the aim point so far (one per cap removal that moved the strip).</summary>
        public int Flights { get; private set; }
        public bool IsFrozen { get; private set; }
        public bool IsGlowing => m_GlowNow > 0.01f;
        public int KeyMoments { get; private set; }
        public SmellMoment Moment => m_Moment;

        /// <summary>The strip's two ends, in world space.</summary>
        public Vector3 EndA => transform.TransformPoint(Vector3.down * m_HalfLength);
        public Vector3 EndB => transform.TransformPoint(Vector3.up * m_HalfLength);

        void Awake()
        {
            m_Grab = GetComponent<XRGrabInteractable>();
            m_RestPosition = transform.localPosition;
            m_RestRotation = transform.localRotation;
            m_Block = new MaterialPropertyBlock();
            m_Rig = GetComponentInParent<WorldRig>();
            ApplyLook(0f);
        }

        void OnEnable()
        {
            m_Grab.selectEntered.AddListener(OnGrabbed);
            m_Grab.selectExited.AddListener(OnReleased);
            m_Session = FindFirstObjectByType<PerfumeSession>();
            m_Log = FindFirstObjectByType<SessionLogger>();
            if (m_Session != null)
                m_Session.Sprayed += OnSprayed;
        }

        void OnDisable()
        {
            m_Grab.selectEntered.RemoveListener(OnGrabbed);
            m_Grab.selectExited.RemoveListener(OnReleased);
            if (m_Session != null)
                m_Session.Sprayed -= OnSprayed;
            m_Holder?.SetHolding(false);
            m_Holder = null;
            StopFlight();
            m_Watched = null;
        }

        void OnSprayed(PerfumeBottle bottle, Transform nozzle)
        {
            if (nozzle == null)
                return;
            // Judged at the bottle's aim point, along the mist's direction (the mist transform's forward, as the puff uses).
            var aim = bottle != null ? bottle.StripAim : null;
            var hit = aim != null ? SprayHit.HitsAround(nozzle.position, nozzle.forward, aim.position, EndA, EndB) : SprayHit.Hits(nozzle.position, nozzle.forward, EndA, EndB);
            if (!hit)
                return;
            m_Moment.Spray();
            m_ShimmerAt = Time.time;
        }

        /// <summary>Distance from the eyes to the nearest point of the strip.</summary>
        public float HeadDistance()
        {
            if (m_Head == null)
            {
                var camera = Camera.main;
                if (camera == null)
                    return float.PositiveInfinity;
                m_Head = camera.transform;
            }

            var a = EndA;
            var ab = EndB - a;
            var t = Mathf.Clamp01(Vector3.Dot(m_Head.position - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return Vector3.Distance(m_Head.position, a + ab * t);
        }

        void Update()
        {
            WatchBottle();
            if (IsParked && !IsHeld && m_AimBottle != null && m_AimBottle.StripAim != null)
            {
                transform.position = Vector3.SmoothDamp(transform.position, m_AimBottle.StripAim.position, ref m_FollowVelocity, m_FollowSeconds);
                transform.rotation = RestWorldRotation;
            }

            var distance = HeadDistance();
            if (m_Moment.Step(Time.time, IsHeld, distance))
            {
                KeyMoments++;
                if (m_Log != null)
                    m_Log.WriteKeyMoment("test_paper");
                if (m_Rig != null)
                    m_Rig.Swell(transform.position);
            }

            var target = IsHeld && m_Moment.Sprayed && distance <= m_Moment.Near * 1.5f ? 1f : 0f;
            var shimmer = Time.time - m_ShimmerAt;
            if (shimmer >= 0f && shimmer < m_ShimmerSeconds)
                target = Mathf.Max(target, Mathf.Sin(shimmer / m_ShimmerSeconds * Mathf.PI) * 0.8f);
            m_GlowNow = Mathf.MoveTowards(m_GlowNow, target, Time.deltaTime * 4f);
            ApplyLook(m_GlowNow);
        }

        void ApplyLook(float glow)
        {
            if (m_Renderer == null)
                return;
            m_Renderer.GetPropertyBlock(m_Block);
            m_Block.SetColor(s_BaseColor, m_Moment.Sprayed ? m_Damp : m_Dry);
            m_Block.SetColor(s_EmissionColor, m_Glow * glow);
            m_Renderer.SetPropertyBlock(m_Block);
        }

        /// <summary>The cap of the visit's bottle came off or went on, or the bottle was put down: fly or go home.</summary>
        void WatchBottle()
        {
            var bottle = m_Session != null ? m_Session.Active : null;
            var capOn = bottle == null || bottle.Cap == null || bottle.Cap.IsOn;
            var held = bottle != null && bottle.IsHeld;
            if (bottle != m_Watched)
            {
                m_Watched = bottle;
                m_LastCapOn = capOn;
                m_LastBottleHeld = held;
                return;
            }

            if (bottle == null)
                return;
            var capCameOff = m_LastCapOn && !capOn;
            var capWentOn = !m_LastCapOn && capOn;
            var putDown = m_LastBottleHeld && !held;
            m_LastCapOn = capOn;
            m_LastBottleHeld = held;

            if (capCameOff && StripFlight.ShouldFly(IsAtRest, IsHeld, bottle.StripAim != null))
                m_Fly = StartCoroutine(FlyTo(bottle));
            else if ((capWentOn || putDown) && StripFlight.ShouldGoHome(AtAim, IsHeld))
                GoHome(capWentOn ? 0f : m_PutDownDelay);
        }

        Quaternion RestWorldRotation => transform.parent != null ? transform.parent.rotation * m_RestRotation : m_RestRotation;

        IEnumerator FlyTo(PerfumeBottle bottle)
        {
            if (m_Return != null)
                StopCoroutine(m_Return);
            m_Return = null;
            m_AimBottle = bottle;
            IsAtRest = false;
            IsFrozen = false;
            IsFlying = true;
            Flights++;
            var fromPosition = transform.position;
            var fromRotation = transform.rotation;
            for (var t = 0f; t < 1f;)
            {
                if (IsHeld || bottle == null || bottle.StripAim == null)
                {
                    IsFlying = false;
                    m_Fly = null;
                    yield break;
                }

                t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.05f, m_FlySeconds));
                var e = Mathf.SmoothStep(0f, 1f, t);
                // The aim point moves with the bottle in the hand: aim at where it is now.
                transform.position = Vector3.Lerp(fromPosition, bottle.StripAim.position, e);
                transform.rotation = Quaternion.Slerp(fromRotation, RestWorldRotation, e);
                yield return null;
            }

            IsFlying = false;
            IsParked = true;
            m_FollowVelocity = Vector3.zero;
            m_Fly = null;
        }

        void StopFlight()
        {
            if (m_Fly != null)
                StopCoroutine(m_Fly);
            m_Fly = null;
            IsFlying = false;
            IsParked = false;
        }

        void GoHome(float wait)
        {
            StopFlight();
            if (m_Return != null)
                StopCoroutine(m_Return);
            m_Return = StartCoroutine(ReturnHome(wait));
        }

        void OnGrabbed(SelectEnterEventArgs args)
        {
            StopFlight();
            if (m_Return != null)
                StopCoroutine(m_Return);
            m_Return = null;
            IsFrozen = false;
            IsAtRest = false;
            m_Holder = TrackedHand.Of(args.interactorObject);
            m_Holder?.SetHolding(true);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            var hand = TrackedHand.Of(args.interactorObject);
            hand?.SetHolding(false);
            if (hand == m_Holder)
                m_Holder = null;
            // Unloading the world cancels the grab while the strip is already inactive: nothing to float home then.
            if (!enabled || !gameObject.activeInHierarchy)
                return;
            var lost = hand != null && hand.LostWithin(0.25f);
            m_Return = StartCoroutine(ReturnHome(lost ? m_LostHandSeconds : m_ReturnDelay));
        }

        IEnumerator ReturnHome(float wait)
        {
            // The strip is kinematic: let go, it stays where the fingers left it.
            IsFrozen = true;
            yield return new WaitForSeconds(wait);
            IsFrozen = false;
            if (IsHeld)
                yield break;

            // XRI put the strip back under its rest's parent on release, so local space is the rest's space.
            var fromPosition = transform.localPosition;
            var fromRotation = transform.localRotation;
            for (var t = 0f; t < 1f;)
            {
                if (IsHeld)
                    yield break;
                t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.05f, m_ReturnSeconds));
                var e = Mathf.SmoothStep(0f, 1f, t);
                transform.localPosition = Vector3.Lerp(fromPosition, m_RestPosition, e);
                transform.localRotation = Quaternion.Slerp(fromRotation, m_RestRotation, e);
                yield return null;
            }

            IsAtRest = true;
            m_Return = null;
        }
    }

    /// <summary>The strip's flight rules for the spray flow (2026-12-21).</summary>
    public static class StripFlight
    {
        /// <summary>The cap just came off: fly to the aim point only from the rest, not from a hand.</summary>
        public static bool ShouldFly(bool atRest, bool held, bool hasAim) => atRest && !held && hasAim;

        /// <summary>The cap went back on or the bottle was put down: home only from the aim point, not from a hand.</summary>
        public static bool ShouldGoHome(bool atAim, bool held) => atAim && !held;
    }
}
