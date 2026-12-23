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
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class TestPaper : MonoBehaviour
    {
        static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int s_EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Renderer m_Renderer;
        [SerializeField, Tooltip("Half the strip's length, along its local up.")] float m_HalfLength = 0.06f;
        [SerializeField, Tooltip("The strip is thin: fingers within this box (m) round it take it. Not a collider, so it pushes nothing.")]
        Vector3 m_GrabZone = new Vector3(0.05f, 0.16f, 0.05f);
        [SerializeField] float m_ReturnDelay = 1f;
        [SerializeField] float m_ReturnSeconds = 0.8f;
        [SerializeField] Color m_Dry = new Color(0.97f, 0.96f, 0.93f);
        [SerializeField] Color m_Damp = new Color(0.9f, 0.86f, 0.78f);
        [SerializeField] Color m_Glow = new Color(0.55f, 0.42f, 0.25f);
        [SerializeField] float m_ShimmerSeconds = 0.7f;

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

        public bool IsHeld => m_Grab != null && m_Grab.isSelected;

        /// <summary>What holds the strip now (null when nothing does).</summary>
        public UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor HeldBy => IsHeld ? m_Grab.firstInteractorSelecting : null;
        public bool IsSprayed => m_Moment.Sprayed;
        public bool IsAtRest { get; private set; } = true;
        public bool IsFrozen { get; private set; }
        public bool IsGlowing => m_GlowNow > 0.01f;
        /// <summary>The damp strip is held at the nose now (a little farther out than where the smell moment starts).</summary>
        public bool IsAtNose => AtNose(HeadDistance());
        public int KeyMoments { get; private set; }
        public SmellMoment Moment => m_Moment;

        /// <summary>A point where a hand takes the strip (<see cref="HandReach"/>): 5 x 5 cm round it, 2 cm past each end.</summary>
        public bool InGrabZone(Vector3 point)
        {
            var at = transform.InverseTransformPoint(point);
            return Mathf.Abs(at.x) <= m_GrabZone.x * 0.5f && Mathf.Abs(at.y) <= m_GrabZone.y * 0.5f && Mathf.Abs(at.z) <= m_GrabZone.z * 0.5f;
        }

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
        }

        void OnSprayed(PerfumeBottle bottle, Transform nozzle)
        {
            if (nozzle == null)
                return;
            // Spray flow revised (2026-12-21): judged from the nozzle (the mist's start, just outside the hole) along the
            // mist's direction, 10 degrees up and away from the visitor: the mist transform's forward, as the puff uses.
            // The strip stays on its stone; the visitor brings the nozzle within range and aims.
            if (!SprayHit.Hits(nozzle.position, nozzle.forward, EndA, EndB))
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

        bool AtNose(float distance) => IsHeld && m_Moment.Sprayed && distance <= m_Moment.Near * 1.5f;

        void Update()
        {
            var distance = HeadDistance();
            if (m_Moment.Step(Time.time, IsHeld, distance))
            {
                KeyMoments++;
                if (m_Log != null)
                    m_Log.WriteKeyMoment("test_paper");
                if (m_Rig != null)
                    m_Rig.Swell(transform.position);
            }

            var target = AtNose(distance) ? 1f : 0f;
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

        void OnGrabbed(SelectEnterEventArgs args)
        {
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
            m_Return = StartCoroutine(ReturnHome(TrackedHand.WaitAfter(hand, m_ReturnDelay)));
        }

        /// <summary>
        /// Back on its stone at once (the return to the showroom): any hold cancelled, any float-back stopped. The strip
        /// keeps whether it was sprayed; it unloads with the world.
        /// </summary>
        public void ResetToRest()
        {
            if (IsHeld && m_Grab.interactionManager != null)
                m_Grab.interactionManager.CancelInteractableSelection((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)m_Grab);
            if (m_Return != null)
                StopCoroutine(m_Return);
            m_Return = null;
            IsFrozen = false;
            transform.localPosition = m_RestPosition;
            transform.localRotation = m_RestRotation;
            IsAtRest = true;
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
}
