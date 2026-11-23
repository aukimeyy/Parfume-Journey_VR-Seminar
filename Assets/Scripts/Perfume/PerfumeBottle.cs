using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume
{
    /// <summary>
    /// One grabbable bottle. Hands and controllers count as holding it; its own socket does not.
    /// Hover glows (property block), pick-up clinks, the trigger sprays a short mist with a hiss.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class PerfumeBottle : MonoBehaviour
    {
        static readonly int s_EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] PerfumeProfile m_Profile;
        [SerializeField] PerfumeSession m_Session;

        [Header("Feedback")]
        [SerializeField] Renderer[] m_GlowRenderers;
        [SerializeField] Color m_GlowColor = new Color(0.25f, 0.22f, 0.18f);
        [SerializeField] AudioSource m_Audio;
        [SerializeField] AudioClip m_Clink;
        [SerializeField] AudioClip m_Hiss;
        [SerializeField] ParticleSystem m_Mist;
        [SerializeField, Range(1, 150)] int m_MistParticles = 110;

        XRGrabInteractable m_Grab;
        MaterialPropertyBlock m_Block;
        int m_Holds;
        Coroutine m_PendingRelease;

        public PerfumeProfile Profile => m_Profile;
        public bool IsHeld => m_Holds > 0;

        void Awake()
        {
            m_Grab = GetComponent<XRGrabInteractable>();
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
        }

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (IsSocket(args.interactorObject))
                return;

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
            if (!IsHeld && m_Session != null)
                m_Session.OnReleased(this);
        }

        void OnActivated(ActivateEventArgs args)
        {
            if (!IsHeld)
                return;

            if (m_Mist != null)
                m_Mist.Emit(m_MistParticles);
            if (m_Audio != null && m_Hiss != null)
                m_Audio.PlayOneShot(m_Hiss);
            if (m_Session != null)
                m_Session.OnSprayed(this);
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
