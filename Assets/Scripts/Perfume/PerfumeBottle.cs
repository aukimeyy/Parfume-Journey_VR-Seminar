using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume
{
    /// <summary>
    /// One grabbable bottle. Hands and controllers count as holding it; sockets do not.
    /// Hover glows, pick-up clinks, the trigger sprays from the actuator. The bottle of this visit's world
    /// moves into Core, so it stays in the hand while scenes change; the others are for display only.
    /// Dropped, it waits a second and floats back to its place: the table socket, or while its world is
    /// showing, the world's rock (the "away" socket). Seated there, the session is told.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class PerfumeBottle : MonoBehaviour
    {
        static readonly int s_EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] PerfumeProfile m_Profile;
        [SerializeField, Tooltip("The socket this bottle lives in on the table.")]
        XRSocketInteractor m_HomeSocket;
        [SerializeField] PerfumeCap m_Cap;
        [SerializeField, Tooltip("Spray only works with the cap off: a press on the cap does nothing. On for every bottle (menu 4c).")] bool m_SprayRequiresCapOff = true;

        [Header("Feedback")]
        [SerializeField] Renderer[] m_GlowRenderers;
        [SerializeField] Color m_GlowColor = new Color(0.25f, 0.22f, 0.18f);
        [SerializeField] AudioSource m_Audio;
        [SerializeField] AudioClip m_Clink;
        [SerializeField] AudioClip m_Hiss;
        [SerializeField] ParticleSystem m_Mist;
        [SerializeField, Tooltip("Where a puff counts as reaching the test strip: about 12 cm out from the nozzle, a little below it, apart from where the visible mist goes (up and away from the face).")]
        Transform m_StripAim;

        [Header("Return when dropped")]
        [SerializeField] float m_ReturnDelay = 1f;
        [SerializeField] float m_ReturnSeconds = 0.9f;

        PerfumeSession m_Session;
        XRHoverFilterDelegate m_RiserHover;
        XRSelectFilterDelegate m_RiserSelect;
        XRGrabInteractable m_Grab;
        TrackedHand m_ReleasingHand;
        readonly System.Collections.Generic.List<TrackedHand> m_HoldingHands = new System.Collections.Generic.List<TrackedHand>();
        readonly SprayGuard m_Guard = new SprayGuard();
        Rigidbody m_Body;
        MaterialPropertyBlock m_Block;
        int m_Holds;
        Coroutine m_PendingRelease;
        Coroutine m_Return;
        XRSocketInteractor m_AwaySocket;
        Renderer[] m_Renderers;
        Collider[] m_Colliders;

        public PerfumeProfile Profile => m_Profile;
        public bool IsHeld => m_Holds > 0;

        /// <summary>The aim point for the test strip (null on an old bottle: then the mist's own direction is used).</summary>
        public Transform StripAim => m_StripAim;
        public bool IsHome => IsIn(m_HomeSocket);
        /// <summary>Resting on the rock of its world.</summary>
        public bool IsAway => m_AwaySocket != null && IsIn(m_AwaySocket);
        public bool IsShown { get; private set; } = true;
        /// <summary>Shows on the table only: no hand can take it.</summary>
        public bool DisplayOnly { get; private set; }
        public bool IsReturning => m_Return != null;
        public XRSocketInteractor HomeSocket => m_HomeSocket;
        public bool SprayRequiresCapOff { get => m_SprayRequiresCapOff; set => m_SprayRequiresCapOff = value; }
        public PerfumeCap Cap => m_Cap;

        /// <summary>
        /// Height of the surface the bottle stands on at its place: the rock while its world shows, else its riser on
        /// the table (the socket's attach point less the bottle's own attach height). NaN without a place.
        /// </summary>
        public float PlaceSurfaceHeight
        {
            get
            {
                var socket = m_AwaySocket != null ? m_AwaySocket : m_HomeSocket;
                if (socket == null)
                    return float.NaN;
                var at = socket.attachTransform != null ? socket.attachTransform : socket.transform;
                return at.position.y - AttachOffset.y * transform.lossyScale.y;
            }
        }
        /// <summary>The grab point relative to the bottle; a socket's attach point sits this far above its base.</summary>
        public Vector3 AttachOffset => m_Grab.attachTransform != null ? m_Grab.attachTransform.localPosition : Vector3.zero;

        void Awake()
        {
            m_Grab = GetComponent<XRGrabInteractable>();
            m_Body = GetComponent<Rigidbody>();
            m_Block = new MaterialPropertyBlock();
            m_Renderers = GetComponentsInChildren<Renderer>(true);
            m_Colliders = GetComponentsInChildren<Collider>(true);
            m_Puff = m_Mist != null ? m_Mist.GetComponent<SprayMist>() : null;

            // Each riser takes only its own bottle, so a bottle set down on another slot's riser floats to its
            // own place. Inside a world the riser takes nothing, so a drop always goes to the rock.
            m_RiserHover = new XRHoverFilterDelegate((_, interactable) => RiserTakes(interactable));
            m_RiserSelect = new XRSelectFilterDelegate((_, interactable) => RiserTakes(interactable));
            SetHome(m_HomeSocket);
            m_Grab.hoverFilters.Add(new XRHoverFilterDelegate((interactor, _) => !DisplayOnly || IsSocket(interactor)));
            m_Grab.selectFilters.Add(new XRSelectFilterDelegate((interactor, _) => !DisplayOnly || IsSocket(interactor)));
        }

        /// <summary>Connects the bottle to the session in Core. A display-only bottle stays on its riser; no hand can take it.</summary>
        public void Bind(PerfumeSession session, bool displayOnly)
        {
            m_Session = session;
            DisplayOnly = displayOnly;
        }

        /// <summary>Moves the bottle (and a cap that is off) to another scene, so it outlives the one it came from.</summary>
        public void MoveTo(Scene scene)
        {
            // Otherwise letting go would hand it back to its old parent, and it would unload with that scene.
            m_Grab.retainTransformParent = false;
            transform.SetParent(null, true);
            SceneManager.MoveGameObjectToScene(gameObject, scene);
            if (m_Cap != null && m_Cap.transform.parent == null)
                SceneManager.MoveGameObjectToScene(m_Cap.gameObject, scene);
        }

        /// <summary>
        /// The showroom was loaded again and brought a fresh copy of this bottle: take over the copy's riser and
        /// remove the copy.
        /// </summary>
        public void Replace(PerfumeBottle copy)
        {
            var riser = copy.m_HomeSocket;
            copy.SetHome(null);
            copy.m_Session = null;
            if (riser != null)
                riser.startingSelectedInteractable = null;
            copy.gameObject.SetActive(false);
            Destroy(copy.gameObject);
            SetHome(riser);
        }

        void SetHome(XRSocketInteractor riser)
        {
            if (m_HomeSocket != null)
            {
                m_HomeSocket.hoverFilters.Remove(m_RiserHover);
                m_HomeSocket.selectFilters.Remove(m_RiserSelect);
            }

            m_HomeSocket = riser;
            if (riser == null)
                return;
            riser.hoverFilters.Add(m_RiserHover);
            riser.selectFilters.Add(m_RiserSelect);
        }

        static readonly System.Collections.Generic.List<PerfumeBottle> s_Enabled = new System.Collections.Generic.List<PerfumeBottle>();

        /// <summary>What holds the bottle in a hand now (null when resting or in a socket).</summary>
        public IXRSelectInteractor HeldBy => IsHeld && m_Grab.isSelected ? m_Grab.firstInteractorSelecting : null;

        /// <summary>The middle of the nozzle's top in the world.</summary>
        public Vector3 NozzleTop => PressTarget != null ? transform.TransformPoint(PressTarget.NozzleTopLocal) : transform.position;

        /// <summary>The press target on the bottle's top.</summary>
        public PressToSpray PressTarget => m_PressTarget != null ? m_PressTarget : m_PressTarget = GetComponentInChildren<PressToSpray>(true);

        PressToSpray m_PressTarget;
        SprayMist m_Puff;

        /// <summary>Particles of a puff from a bottle whose Mist is a particle system without <see cref="SprayMist"/>.</summary>
        const int k_PlainMist = 110;

        /// <summary>True if <paramref name="hand"/> holds this bottle.</summary>
        public bool IsHeldBy(TrackedHand hand) => hand != null && m_HoldingHands.Contains(hand);

        /// <summary>True if <paramref name="hand"/> holds any bottle (for the thumb press).</summary>
        public static bool AnyHeldBy(TrackedHand hand) => HeldIn(hand) != null;

        /// <summary>The bottle <paramref name="hand"/> holds, or null.</summary>
        public static PerfumeBottle HeldIn(TrackedHand hand)
        {
            if (hand == null)
                return null;
            foreach (var bottle in s_Enabled)
            {
                if (bottle.IsHeldBy(hand))
                    return bottle;
            }

            return null;
        }

        void OnEnable()
        {
            s_Enabled.Add(this);
            m_Grab.hoverEntered.AddListener(OnHoverChanged);
            m_Grab.hoverExited.AddListener(OnHoverChanged);
            m_Grab.selectEntered.AddListener(OnSelectEntered);
            m_Grab.selectExited.AddListener(OnSelectExited);
            m_Grab.activated.AddListener(OnActivated);
            SetGlow(false);
        }

        void OnDisable()
        {
            s_Enabled.Remove(this);
            m_Grab.hoverEntered.RemoveListener(OnHoverChanged);
            m_Grab.hoverExited.RemoveListener(OnHoverChanged);
            m_Grab.selectEntered.RemoveListener(OnSelectEntered);
            m_Grab.selectExited.RemoveListener(OnSelectExited);
            m_Grab.activated.RemoveListener(OnActivated);
            m_PendingRelease = null;
            m_Return = null;
        }

        static bool IsSocket(object interactor) => interactor is XRSocketInteractor;

        bool RiserTakes(IXRInteractable interactable) => interactable == (IXRInteractable)m_Grab && m_AwaySocket == null;

        bool IsIn(XRSocketInteractor socket) => socket != null && m_Grab.isSelected && m_Grab.firstInteractorSelecting == (IXRSelectInteractor)socket;

        /// <summary>While its world is showing, a drop floats the bottle to this socket (the world's rock) instead of the table.</summary>
        public void SetAwaySocket(XRSocketInteractor socket) => m_AwaySocket = socket;

        /// <summary>Hides or shows the bottle and its colliders (other bottles hide while a world is showing).</summary>
        public void SetShown(bool shown)
        {
            IsShown = shown;
            foreach (var r in m_Renderers)
            {
                if (r != null && !(r is ParticleSystemRenderer))
                    r.enabled = shown;
            }

            foreach (var c in m_Colliders)
            {
                if (c != null)
                    c.enabled = shown;
            }

            if (shown && m_Cap != null)
                m_Cap.IgnoreBottleColliders();
        }

        /// <summary>
        /// The visitor pressed the return button (2026-12-21): the bottle no longer heads for the world's rock, a release
        /// under way is finished now (its release row is still logged), and a bottle that was in a hand hangs still where
        /// the hand left it until it floats to the table (<see cref="ReturnToTable"/>, once the showroom is in). The cap goes
        /// back on, the spray guard, the nozzle and the mist are reset, and the hover glow is off. A bottle on the rock
        /// stays seated there until then. Holds are cancelled before this (<see cref="PerfumeSession"/>).
        /// </summary>
        public void ResetForReturn()
        {
            m_AwaySocket = null;
            CancelReturn();
            if (m_PendingRelease != null)
            {
                StopCoroutine(m_PendingRelease);
                m_PendingRelease = null;
                if (m_Session != null)
                    m_Session.OnReleased(this);
            }

            if (!m_Grab.isSelected)
                Freeze();
            m_Guard.Reset();
            if (m_Puff != null)
                m_Puff.Clear();
            else if (m_Mist != null)
                m_Mist.Clear(true);
            foreach (var press in GetComponentsInChildren<PressToSpray>(true))
                press.ResetPress();
            SetGlow(false);
            if (m_Cap != null)
                m_Cap.PutBack();
        }

        /// <summary>Leaves the world's rock and floats back to the table socket (after the world has gone).</summary>
        public void ReturnToTable()
        {
            m_AwaySocket = null;
            if (IsHeld || IsHome || m_HomeSocket == null)
                return;
            if (m_Grab.isSelected && m_Grab.interactionManager != null)
                m_Grab.interactionManager.SelectExit(m_Grab.firstInteractorSelecting, m_Grab);
            CancelReturn();
            m_Return = StartCoroutine(ReturnHome(0f));
        }

        void OnHoverChanged(BaseInteractionEventArgs args)
        {
            var hovered = false;
            foreach (var interactor in m_Grab.interactorsHovering)
            {
                if (!IsSocket(interactor))
                {
                    hovered = true;
                    break;
                }
            }

            SetGlow(hovered && !IsHeld);
        }

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (IsSocket(args.interactorObject))
            {
                var seated = args.interactorObject == (IXRSelectInteractor)m_HomeSocket || (m_AwaySocket != null && args.interactorObject == (IXRSelectInteractor)m_AwaySocket);
                if (seated && m_Session != null)
                    m_Session.OnReturnedHome(this);
                return;
            }

            CancelReturn();
            m_Guard.Handled(Time.time);
            var hand = TrackedHand.Of(args.interactorObject);
            if (hand != null)
            {
                hand.SetHolding(true);
                m_HoldingHands.Add(hand);
            }

            var wasHeld = IsHeld;
            m_Holds++;
            SetGlow(false);
            if (m_PendingRelease != null)
            {
                // Passed from one hand to the other: still the same hold.
                StopCoroutine(m_PendingRelease);
                m_PendingRelease = null;
                return;
            }

            if (wasHeld)
                return;

            if (m_Audio != null && m_Clink != null)
                m_Audio.PlayOneShot(m_Clink);
            if (m_Session != null)
                m_Session.OnGrabbed(this);
        }

        void OnSelectExited(SelectExitEventArgs args)
        {
            if (IsSocket(args.interactorObject))
                return;

            m_Guard.Handled(Time.time);
            m_ReleasingHand = TrackedHand.Of(args.interactorObject);
            if (m_ReleasingHand != null)
            {
                m_ReleasingHand.SetHolding(false);
                m_HoldingHands.Remove(m_ReleasingHand);
            }

            m_Holds = Mathf.Max(0, m_Holds - 1);
            if (m_Holds > 0)
                return;

            // Wait a frame so a hand-to-hand pass does not count as a release; a bottle being switched
            // off (scene unload) cannot run a coroutine, so it releases at once.
            if (gameObject.activeInHierarchy && enabled)
                m_PendingRelease = StartCoroutine(ReleaseNextFrame());
            else if (m_Session != null)
                m_Session.OnReleased(this);
        }

        IEnumerator ReleaseNextFrame()
        {
            yield return null;
            m_PendingRelease = null;
            if (IsHeld)
                yield break;
            if (m_Session != null)
                m_Session.OnReleased(this);
            if (m_Grab.isSelected || (m_AwaySocket == null && m_HomeSocket == null))
                yield break;

            // The hand vanished rather than let go: keep the bottle where it was for a moment, then float it home.
            if (TrackedHand.Vanished(m_ReleasingHand))
                Freeze();
            else if (m_Body != null)
                m_Body.isKinematic = false;
            m_Return = StartCoroutine(ReturnHome(TrackedHand.WaitAfter(m_ReleasingHand, m_ReturnDelay)));
        }

        /// <summary>True while the bottle hangs still after its hand lost tracking.</summary>
        public bool IsFrozen { get; private set; }

        void Freeze()
        {
            IsFrozen = true;
            if (m_Body == null)
                return;
            // Still first, then kinematic (a kinematic body takes no velocity).
            if (!m_Body.isKinematic)
            {
                m_Body.linearVelocity = Vector3.zero;
                m_Body.angularVelocity = Vector3.zero;
            }
            m_Body.isKinematic = true;
        }

        /// <summary>Waits, then floats the bottle to its socket (the world's rock while away) and seats it there.</summary>
        IEnumerator ReturnHome(float delay)
        {
            var wait = 0f;
            while (wait < delay)
            {
                if (IsHeld || m_Grab.isSelected)
                {
                    m_Return = null;
                    IsFrozen = false;
                    yield break;
                }

                wait += Time.deltaTime;
                yield return null;
            }

            // The wait is over: from here on the bottle floats, it no longer hangs still.
            IsFrozen = false;
            var socket = m_AwaySocket != null ? m_AwaySocket : m_HomeSocket;
            var target = socket.attachTransform != null ? socket.attachTransform : socket.transform;
            var attach = m_Grab.attachTransform != null ? m_Grab.attachTransform : transform;
            var startPos = transform.position;
            var startRot = transform.rotation;
            var endRot = target.rotation * Quaternion.Inverse(Quaternion.Inverse(transform.rotation) * attach.rotation);
            var endPos = target.position - endRot * transform.InverseTransformVector(attach.position - transform.position);
            if (m_Body != null)
            {
                if (!m_Body.isKinematic)
                {
                    m_Body.linearVelocity = Vector3.zero;
                    m_Body.angularVelocity = Vector3.zero;
                }
                m_Body.isKinematic = true;
            }

            for (var t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.05f, m_ReturnSeconds));
                var e = Mathf.SmoothStep(0f, 1f, t);
                var lift = Mathf.Sin(t * Mathf.PI) * 0.08f;
                transform.SetPositionAndRotation(Vector3.Lerp(startPos, endPos, e) + Vector3.up * lift, Quaternion.Slerp(startRot, endRot, e));
                yield return null;
            }

            if (m_Body != null)
                m_Body.isKinematic = false;
            m_Return = null;
            if (!m_Grab.isSelected && socket.interactionManager != null)
                socket.interactionManager.SelectEnter((IXRSelectInteractor)socket, (IXRSelectInteractable)m_Grab);
        }

        void CancelReturn()
        {
            if (m_Return == null)
                return;
            StopCoroutine(m_Return);
            m_Return = null;
            IsFrozen = false;
            if (m_Body != null)
                m_Body.isKinematic = false;
        }

        /// <summary>Controller trigger, for development only: a tracked hand never sprays this way.</summary>
        void OnActivated(ActivateEventArgs args)
        {
            if (TrackedHand.Of(args.interactorObject) == null)
                Spray();
        }

        /// <summary>Controller trigger (development): sprays if held and the cap is off.</summary>
        public bool Spray() => IsHeld && SprayIfAllowed(null, SprayMethod.Controller, afterHandling: false);

        /// <summary>
        /// A fingertip pressed the bottle's top (<see cref="PressToSpray"/>), held or resting. A poke of the hand that holds
        /// the bottle never counts; its index presses as <see cref="SprayMethod.OneHand"/> (<see cref="OneHandPress"/>).
        /// Never with the cap on or just after a grab or release, at most once per 0.6 s.
        /// </summary>
        public bool Press(TrackedHand by, SprayMethod method = SprayMethod.OtherHand)
        {
            if (!DisplayOnly && IsShown)
                return SprayIfAllowed(by, method, afterHandling: true);
            LastRefusal = SprayRefusal.NotShown;
            return false;
        }

        /// <summary>What made the last puff.</summary>
        public SprayMethod LastSprayMethod { get; private set; }

        /// <summary>Why the last press did not spray (None if it did).</summary>
        public SprayRefusal LastRefusal { get; private set; }

        bool SprayIfAllowed(TrackedHand by, SprayMethod method, bool afterHandling)
        {
            LastRefusal = m_SprayRequiresCapOff && m_Cap != null && m_Cap.IsOn
                ? SprayRefusal.CapOn
                : m_Guard.TryPress(Time.time, method == SprayMethod.OtherHand && IsHeldBy(by), afterHandling);
            if (LastRefusal != SprayRefusal.None)
                return false;

            LastSprayMethod = method;
            if (m_Puff != null)
                m_Puff.Puff();
            else if (m_Mist != null)
                m_Mist.Emit(k_PlainMist);
            if (m_Audio != null && m_Hiss != null)
                m_Audio.PlayOneShot(m_Hiss);
            if (m_Session != null)
                m_Session.OnSprayed(this, m_Mist != null ? m_Mist.transform : transform);
            return true;
        }

        void SetGlow(bool on)
        {
            if (m_GlowRenderers == null)
                return;

            foreach (var renderer in m_GlowRenderers)
            {
                if (renderer == null)
                    continue;
                renderer.GetPropertyBlock(m_Block);
                m_Block.SetColor(s_EmissionColor, on ? m_GlowColor : Color.black);
                renderer.SetPropertyBlock(m_Block);
            }
        }
    }
}
