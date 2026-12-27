using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Perfume
{
    /// <summary>
    /// The magnetic cap: while the bottle is held, the other hand can take it off, with a pinch or by closing round it (it lifts straight
    /// off, no thread). Let go within 2 cm of its seat and upright (within 25 degrees) it snaps back on. Let go otherwise at
    /// the nozzle or just above the bottle, it slides off beside it (the two never collide). Let go anywhere else, it becomes a
    /// normal physical object where the hand left it: it falls onto the table, rock or ground and stays there,
    /// and a pinch picks it up again from there, bottle held or not, however far the bottle is carried. If it meets the
    /// bottle on its way down, it slides off beside it too. When its hand vanishes (tracking lost) it hangs still for 2 s
    /// first, like everything else a hand holds. The one exception is a lost cap: one that fell off (below the surface the
    /// bottle stands on) floats back onto the bottle, so it cannot get lost in a world.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class PerfumeCap : MonoBehaviour
    {
        [SerializeField] PerfumeBottle m_Bottle;
        [SerializeField, Tooltip("Where the cap sits on the bottle (child of the bottle).")] Transform m_Seat;
        [SerializeField, Tooltip("A released cap snaps on only within this distance (m) of its seat...")] float m_SnapDistance = 0.02f;
        [SerializeField, Tooltip("...and only when its axis is within this angle (degrees) of the seat's. Released anywhere else it never reattaches.")]
        float m_SnapAngle = 25f;

        [Header("Slides off (let go at the bottle, but not on its seat)")]
        [SerializeField, Tooltip("Height (m) of the nozzle's top above the cap's seat.")] float m_NozzleHeight = 0.018f;
        [SerializeField, Tooltip("Let go within this distance (m) of the nozzle, it slides off beside the bottle...")] float m_SlideNear = 0.05f;
        [SerializeField, Tooltip("...and so it does over the glass, up to this height (m) above the nozzle.")] float m_SlideAbove = 0.15f;
        [SerializeField, Tooltip("Seconds it takes to slide off; then it falls.")] float m_SlideSeconds = 0.25f;

        [Header("Safety return (a loose cap that is lost)")]
        [SerializeField, Tooltip("A loose cap floats back to the bottle when it lies more than this (m) below the surface the bottle stands on at its place (the table, or the rock while the world shows): it fell off.")]
        float m_FallBelow = 0.4f;
        [SerializeField, Tooltip("Only while the bottle has no place (so no surface to fall below): a loose cap floats back when it is farther than this (m) from the bottle's seat.")]
        float m_MaxDistance = 1.5f;
        [SerializeField, Tooltip("Seconds a lost cap waits before it floats back.")] float m_ReturnDelay = 1.5f;
        [SerializeField, Tooltip("Seconds the float back takes.")] float m_ReturnSeconds = 0.6f;
        [SerializeField] AudioSource m_Audio;
        [SerializeField] AudioClip m_Click;

        /// <summary>Faster than this (m/s) downwards the cap falls; one that lies somewhere is left alone.</summary>
        const float k_Falling = 0.2f;
        /// <summary>A falling cap turns aside when it would reach the nozzle within this many seconds.</summary>
        const float k_LookAhead = 0.05f;

        XRGrabInteractable m_Grab;
        Rigidbody m_Body;
        Coroutine m_Return;
        Coroutine m_Slide;
        Coroutine m_Hang;
        Collider m_Box;

        public bool IsOn { get; private set; } = true;
        public Transform Seat => m_Seat;

        void Awake()
        {
            m_Grab = GetComponent<XRGrabInteractable>();
            m_Body = GetComponent<Rigidbody>();
            m_Box = GetComponent<Collider>();
            // The world's stone pushes nothing (it would knock the held bottle), except the cap, which must land on it.
            m_Box.includeLayers = 1 << StaysOnTop.SolidLayer;
            m_Box.layerOverridePriority = 1;
            gameObject.AddComponent<StaysOnTop>();
            IgnoreBottleColliders();
        }

        /// <summary>The seated cap's box overlaps the glass box; the two never push each other. Call again after re-enabling colliders.</summary>
        public void IgnoreBottleColliders()
        {
            if (m_Bottle == null)
                return;
            var mine = GetComponentsInChildren<Collider>(true);
            foreach (var other in m_Bottle.GetComponentsInChildren<Collider>(true))
            {
                foreach (var own in mine)
                {
                    if (other != own)
                        Physics.IgnoreCollision(own, other);
                }
            }
        }

        void OnEnable()
        {
            m_Grab.selectEntered.AddListener(OnGrabbed);
            m_Grab.selectExited.AddListener(OnReleased);
        }

        void OnDisable()
        {
            m_Grab.selectEntered.RemoveListener(OnGrabbed);
            m_Grab.selectExited.RemoveListener(OnReleased);
            var inTheAir = IsSliding || IsHanging;
            StopMoving();
            if (inTheAir)
                MakeLoose();
        }

        void Update()
        {
            // Only removable while the bottle is in a hand, so the first grab always takes the bottle.
            var canTake = !IsOn || (m_Bottle != null && m_Bottle.IsHeld);
            if (m_Grab.enabled != canTake && !m_Grab.isSelected)
                m_Grab.enabled = canTake;

            if (m_Return == null && IsLost)
                m_Return = StartCoroutine(ReturnLater());
            if (m_Return == null && IsLoose && m_Body.linearVelocity.y < -k_Falling)
                TrySlideOff(Mathf.Min(m_SlideAbove, k_LookAhead * -m_Body.linearVelocity.y));
        }

        float SurfaceHeight => m_Bottle != null ? m_Bottle.PlaceSurfaceHeight : float.NaN;

        /// <summary>The cap is loose and fell off, so it will float back.</summary>
        public bool IsLost => IsLoose && m_Seat != null && CapRules.IsLost(transform.position, m_Seat.position, SurfaceHeight, m_FallBelow, m_MaxDistance);

        /// <summary>The safety return is under way (waiting or floating).</summary>
        public bool IsReturning => m_Return != null;

        /// <summary>Let go at the bottle but not on its seat, the cap is on its way off to the side; then it falls.</summary>
        public bool IsSliding => m_Slide != null;

        /// <summary>Its hand vanished: it hangs still where the hand was, and can be taken again.</summary>
        public bool IsHanging => m_Hang != null;

        /// <summary>Stops a float-back, a slide or the hanging; the cap stays where it is.</summary>
        void StopMoving()
        {
            if (m_Return != null)
                StopCoroutine(m_Return);
            if (m_Slide != null)
                StopCoroutine(m_Slide);
            if (m_Hang != null)
                StopCoroutine(m_Hang);
            m_Return = null;
            m_Slide = null;
            m_Hang = null;
        }

        void OnGrabbed(SelectEnterEventArgs args)
        {
            StopMoving();
            IsOn = false;
            transform.SetParent(null, true);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            if (m_Seat == null)
                return;
            if (CapRules.CanSnap(transform.position, transform.rotation, m_Seat.position, m_Seat.rotation, m_SnapDistance, m_SnapAngle))
                SnapOn();
            else if (gameObject.activeInHierarchy && TrackedHand.Vanished(TrackedHand.Of(args.interactorObject)))
                m_Hang = StartCoroutine(HangThenFall());
            else if (!TrySlideOff(m_SlideAbove))
                Drop();
        }

        /// <summary>It hangs still, but a bottle that the other hand moves into it pushes it ahead.</summary>
        IEnumerator HangThenFall()
        {
            Freeze();
            var glass = m_Bottle != null ? m_Bottle.GetComponent<XRGrabInteractable>().colliders[0] : null;
            var allowed = glass != null ? InGlass(glass, out _) : 0f;
            for (var end = Time.time + TrackedHand.LostHoldSeconds; Time.time < end;)
            {
                yield return null;
                if (glass == null)
                    continue;
                var tooDeep = InGlass(glass, out var way) - allowed;
                if (tooDeep > 0f)
                    transform.position += way * tooDeep;
            }

            m_Hang = null;
            if (!TrySlideOff(m_SlideAbove))
                Drop();
        }

        /// <summary>Off and out of physics' hands: the cap stays exactly where it is shown now.</summary>
        void Freeze()
        {
            IsOn = false;
            transform.SetParent(null, true);
            var shown = new Pose(transform.position, transform.rotation);
            if (!m_Body.isKinematic)
            {
                m_Body.linearVelocity = Vector3.zero;
                m_Body.angularVelocity = Vector3.zero;
            }

            m_Body.isKinematic = true;
            m_Body.useGravity = false;
            m_Body.interpolation = RigidbodyInterpolation.None;
            // Without interpolation the body would jump ahead to its last physics step.
            transform.SetPositionAndRotation(shown.position, shown.rotation);
        }

        /// <summary>
        /// The cap is where it would fall through the bottle (up to <paramref name="above"/> over the nozzle): it goes up
        /// clear of the nozzle, then level to the side it is on or leans to, turning upright, and falls there. False when it
        /// is not in the way.
        /// </summary>
        bool TrySlideOff(float above)
        {
            if (m_Bottle == null || m_Body == null || !enabled || !gameObject.activeInHierarchy || !TryGetComponent<Renderer>(out var look) ||
                !m_Bottle.TryGetComponent<XRGrabInteractable>(out var bottle) || bottle.colliders.Count == 0 || !bottle.colliders[0].TryGetComponent<Renderer>(out var glassLook))
                return false;
            // The renderers' boxes, not the colliders': those lag behind a moving bottle until the next physics step.
            var glass = glassLook.bounds;
            var middle = look.localBounds.center;
            var cap = transform.TransformPoint(middle);
            var radius = look.localBounds.extents.magnitude * transform.lossyScale.y;
            var nozzle = m_Seat.position + m_Seat.up * m_NozzleHeight;
            if (!CapRules.InTheWay(cap, radius, nozzle, glass, m_SlideNear, above))
                return false;

            var direction = CapRules.SlideDirection(cap - glass.center, transform.up, -m_Bottle.transform.right);
            CapRules.SlidePath(cap, radius, nozzle, glass, direction, out var lift, out var across);
            if (lift + across <= 0f)
                return false;
            Freeze();
            StopMoving();
            m_Slide = StartCoroutine(SlideOff(bottle.colliders[0], cap - m_Bottle.transform.position, middle, direction, lift, across));
            return true;
        }

        /// <summary>
        /// The slide, relative to the bottle, so it stays beside a bottle that moves in the hand. If the bottle turns after
        /// it, the glass pushes it ahead: it never gets deeper into the glass than it was let go.
        /// </summary>
        IEnumerator SlideOff(Collider glass, Vector3 from, Vector3 middle, Vector3 direction, float lift, float across)
        {
            var turn = transform.rotation;
            var upright = Quaternion.FromToRotation(turn * Vector3.up, Vector3.up) * turn;
            var allowed = InGlass(glass, out _);
            for (var t = 0f; t < 1f;)
            {
                yield return null;
                t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.05f, m_SlideSeconds));
                var e = Mathf.SmoothStep(0f, 1f, t);
                var rotation = Quaternion.Slerp(turn, upright, e);
                var at = m_Bottle.transform.position + CapRules.SlideAt(from, direction, lift, across, e);
                transform.SetPositionAndRotation(at - rotation * Vector3.Scale(middle, transform.lossyScale), rotation);
                var tooDeep = InGlass(glass, out var way) - allowed * (1f - e);
                if (tooDeep > 0f)
                    transform.position += way * tooDeep;
            }

            m_Slide = null;
            Drop();
        }

        /// <summary>How deep (m) the cap is in the glass as both are shown now, and the shortest way out.</summary>
        float InGlass(Collider glass, out Vector3 way) =>
            Physics.ComputePenetration(m_Box, transform.position, transform.rotation, glass, glass.transform.position, glass.transform.rotation, out way, out var depth) ? depth : 0f;

        /// <summary>
        /// The cap is off and nobody holds it: a dynamic body with gravity, at the pose the hand left it (no parent,
        /// no snapping), so it falls onto whatever is below and stays where it lands.
        /// </summary>
        void Drop()
        {
            IsOn = false;
            transform.SetParent(null, true);
            if (m_Body != null)
                MakeLoose();
        }

        void MakeLoose()
        {
            m_Body.isKinematic = false;
            m_Body.useGravity = true;
            // Smooth while it moves on its own; never while seated, where it must ride exactly on the bottle.
            m_Body.interpolation = RigidbodyInterpolation.Interpolate;
            m_Body.linearVelocity = Vector3.zero;
            m_Body.angularVelocity = Vector3.zero;
            m_Body.WakeUp();
        }

        /// <summary>The cap is a falling, physical object (off and not held).</summary>
        public bool IsLoose => !IsOn && m_Body != null && !m_Body.isKinematic && !m_Grab.isSelected;

        /// <summary>Puts the cap back on its seat (also used by the float-back and by tests).</summary>
        public void SnapOn()
        {
            if (m_Seat == null)
                return;
            StopMoving();
            transform.SetParent(m_Seat.parent, true);
            transform.SetPositionAndRotation(m_Seat.position, m_Seat.rotation);
            if (m_Body != null)
            {
                if (!m_Body.isKinematic)
                {
                    m_Body.linearVelocity = Vector3.zero;
                    m_Body.angularVelocity = Vector3.zero;
                }

                m_Body.isKinematic = true;
                m_Body.useGravity = false;
                // An interpolated kinematic body lags behind a moving parent, so a seated cap has none.
                m_Body.interpolation = RigidbodyInterpolation.None;
            }

            IsOn = true;
            if (m_Audio != null && m_Click != null)
                m_Audio.PlayOneShot(m_Click);
        }

        /// <summary>
        /// Back on its seat at once, without the click (the return to the showroom): wherever it was, held (the hold is
        /// cancelled first) or lying anywhere, and any float-back or slide under way stops.
        /// </summary>
        public void PutBack()
        {
            if (m_Grab.isSelected && m_Grab.interactionManager != null)
                m_Grab.interactionManager.CancelInteractableSelection((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)m_Grab);
            var click = m_Click;
            m_Click = null;
            SnapOn();
            m_Click = click;
        }

        /// <summary>Takes the cap off by code (tests), as the second hand would, and lets go of it there.</summary>
        public void TakeOff(Vector3 offset)
        {
            StopMoving();
            transform.SetParent(null, true);
            transform.position += offset;
            Drop();
        }

        IEnumerator ReturnLater()
        {
            yield return new WaitForSeconds(m_ReturnDelay);
            if (!IsLost)
            {
                m_Return = null;
                yield break;
            }

            // Kinematic for the float, so physics does not pull it down on the way.
            m_Body.linearVelocity = Vector3.zero;
            m_Body.angularVelocity = Vector3.zero;
            m_Body.isKinematic = true;
            m_Body.useGravity = false;
            var from = transform.position;
            var fromRot = transform.rotation;
            for (var t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.01f, m_ReturnSeconds));
                var e = Mathf.SmoothStep(0f, 1f, t);
                transform.SetPositionAndRotation(Vector3.Lerp(from, m_Seat.position, e), Quaternion.Slerp(fromRot, m_Seat.rotation, e));
                yield return null;
            }

            m_Return = null;
            SnapOn();
        }
    }
}
