using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume
{
    /// <summary>
    /// One grabbable bottle. Hands and controllers count as holding it; its own socket does not.
    /// Hover glows and preloads the world, pick-up clinks, the trigger sprays from the actuator.
    /// Dropped, it waits a second and floats back to its place; seated there, the session is told.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class PerfumeBottle : MonoBehaviour
    {
        static readonly int s_EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] PerfumeProfile m_Profile;
        [SerializeField] PerfumeSession m_Session;
        [SerializeField, Tooltip("The socket this bottle lives in on the table (mirrored by the world's return rock).")]
        XRSocketInteractor m_HomeSocket;
        [SerializeField] PerfumeCap m_Cap;
        [SerializeField, Tooltip("Spray only works with the cap off.")] bool m_SprayRequiresCapOff;

        [Header("Feedback")]
        [SerializeField] Renderer[] m_GlowRenderers;
        [SerializeField] Color m_GlowColor = new Color(0.25f, 0.22f, 0.18f);
        [SerializeField] AudioSource m_Audio;
        [SerializeField] AudioClip m_Clink;
        [SerializeField] AudioClip m_Hiss;
        [SerializeField] ParticleSystem m_Mist;
        [SerializeField, Range(1, 150)] int m_MistParticles = 110;

        [Header("Return when dropped")]
        [SerializeField] float m_ReturnDelay = 1f;
        [SerializeField] float m_ReturnSeconds = 0.9f;

        XRGrabInteractable m_Grab;
        Rigidbody m_Body;
        MaterialPropertyBlock m_Block;
        int m_Holds;
        Coroutine m_PendingRelease;
        Coroutine m_Return;

        public PerfumeProfile Profile => m_Profile;
        public bool IsHeld => m_Holds > 0;
        public bool IsHome => m_HomeSocket != null && m_Grab.isSelected && m_Grab.firstInteractorSelecting == (IXRSelectInteractor)m_HomeSocket;
        public bool IsReturning => m_Return != null;
        public XRSocketInteractor HomeSocket => m_HomeSocket;
        public bool SprayRequiresCapOff { get => m_SprayRequiresCapOff; set => m_SprayRequiresCapOff = value; }
        public PerfumeCap Cap => m_Cap;

        void Awake()
        {
            m_Grab = GetComponent<XRGrabInteractable>();
            m_Body = GetComponent<Rigidbody>();
            m_Block = new MaterialPropertyBlock();
        }

        void OnEnable()
        {
            m_Grab.hoverEntered.AddListener(OnHoverChanged);
            m_Grab.hoverExited.AddListener(OnHoverChanged);
            m_Grab.selectEntered.AddListener(OnSelectEntered);
            m_Grab.selectExited.AddListener(OnSelectExited);
            m_Grab.activated.AddListener(OnActivated);
            SetGlow(false);
        }

        void OnDisable()
        {
            m_Grab.hoverEntered.RemoveListener(OnHoverChanged);
            m_Grab.hoverExited.RemoveListener(OnHoverChanged);
            m_Grab.selectEntered.RemoveListener(OnSelectEntered);
            m_Grab.selectExited.RemoveListener(OnSelectExited);
            m_Grab.activated.RemoveListener(OnActivated);
            m_PendingRelease = null;
            m_Return = null;
        }

        static bool IsSocket(object interactor) => interactor is XRSocketInteractor;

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
            if (hovered && m_Session != null)
                m_Session.OnHovered(this);
        }

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (IsSocket(args.interactorObject))
            {
                if (args.interactorObject == (IXRSelectInteractor)m_HomeSocket && m_Session != null)
                    m_Session.OnReturnedHome(this);
                return;
            }

            CancelReturn();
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
            if (!m_Grab.isSelected && m_HomeSocket != null)
                m_Return = StartCoroutine(ReturnHome());
        }

        /// <summary>Waits, then floats the bottle to its socket and seats it there.</summary>
        IEnumerator ReturnHome()
        {
            var wait = 0f;
            while (wait < m_ReturnDelay)
            {
                if (IsHeld || m_Grab.isSelected)
                {
                    m_Return = null;
                    yield break;
                }

                wait += Time.deltaTime;
                yield return null;
            }

            var target = m_HomeSocket.attachTransform != null ? m_HomeSocket.attachTransform : m_HomeSocket.transform;
            var attach = m_Grab.attachTransform != null ? m_Grab.attachTransform : transform;
            var startPos = transform.position;
            var startRot = transform.rotation;
            var endRot = target.rotation * Quaternion.Inverse(Quaternion.Inverse(transform.rotation) * attach.rotation);
            var endPos = target.position - endRot * transform.InverseTransformVector(attach.position - transform.position);
            if (m_Body != null)
            {
                m_Body.isKinematic = true;
                m_Body.linearVelocity = Vector3.zero;
                m_Body.angularVelocity = Vector3.zero;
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
            if (!m_Grab.isSelected && m_HomeSocket.interactionManager != null)
                m_HomeSocket.interactionManager.SelectEnter((IXRSelectInteractor)m_HomeSocket, (IXRSelectInteractable)m_Grab);
        }

        void CancelReturn()
        {
            if (m_Return == null)
                return;
            StopCoroutine(m_Return);
            m_Return = null;
            if (m_Body != null)
                m_Body.isKinematic = false;
        }

        void OnActivated(ActivateEventArgs args) => Spray();

        /// <summary>Sprays if held (and, with the flag set, only with the cap off).</summary>
        public bool Spray()
        {
            if (!IsHeld)
                return false;
            if (m_SprayRequiresCapOff && m_Cap != null && m_Cap.IsOn)
                return false;

            if (m_Mist != null)
                m_Mist.Emit(m_MistParticles);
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
