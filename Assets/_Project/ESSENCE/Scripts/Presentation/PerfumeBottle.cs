using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Essence
{
    /// <summary>
    /// The personalised bottle: tints its liquid and accents from the recipe, shows the perfume's name,
    /// reports grabs, and finds its way back to its display socket if it is dropped.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public class PerfumeBottle : MonoBehaviour
    {
        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int k_EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Renderer m_LiquidRenderer;
        [SerializeField] Renderer[] m_AccentRenderers;
        [SerializeField] TMP_Text m_NameLabel;
        [SerializeField] TMP_Text m_NotesLabel;
        [SerializeField] Color m_EmptyLiquid = new Color(0.82f, 0.8f, 0.76f);
        [SerializeField] Color m_EmptyAccent = new Color(0.7f, 0.62f, 0.48f);
        [SerializeField] EssenceAudio m_Audio;
        [SerializeField] float m_ReturnAfterSeconds = 3f;

        XRGrabInteractable m_Grab;
        Rigidbody m_Body;
        MaterialPropertyBlock m_Block;
        XRSocketInteractor m_HomeSocket;
        Coroutine m_Tint;
        float m_AwayTimer;

        /// <summary>Raised when a hand or ray picks the bottle up (sockets do not count).</summary>
        public event Action Grabbed;

        public CreatedPerfume Perfume { get; private set; }
        public bool IsHeld { get; private set; }

        void Awake()
        {
            m_Grab = GetComponent<XRGrabInteractable>();
            m_Body = GetComponent<Rigidbody>();
            m_Block = new MaterialPropertyBlock();
            ResetAppearance();
        }

        void OnEnable()
        {
            m_Grab.selectEntered.AddListener(OnSelectEntered);
            m_Grab.selectExited.AddListener(OnSelectExited);
        }

        void OnDisable()
        {
            m_Grab.selectEntered.RemoveListener(OnSelectEntered);
            m_Grab.selectExited.RemoveListener(OnSelectExited);
        }

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (args.interactorObject is XRSocketInteractor)
                return;

            IsHeld = true;
            if (m_Audio != null)
                m_Audio.PlayAt(m_Audio.bottleGrab, transform.position, 0.6f);
            Grabbed?.Invoke();
        }

        void OnSelectExited(SelectExitEventArgs args)
        {
            if (!(args.interactorObject is XRSocketInteractor))
                IsHeld = false;
        }

        void Update()
        {
            // A bottle left on the floor or far from its display goes back by itself.
            if (m_HomeSocket == null || m_Grab.isSelected)
            {
                m_AwayTimer = 0f;
                return;
            }

            var home = m_HomeSocket.transform.position;
            var away = transform.position.y < home.y - 0.35f || (transform.position - home).sqrMagnitude > 0.3f * 0.3f;
            m_AwayTimer = away ? m_AwayTimer + Time.deltaTime : 0f;
            if (m_AwayTimer > m_ReturnAfterSeconds)
                MoveToSocket(m_HomeSocket);
        }

        /// <summary>Shows the perfume on the bottle. With seconds above zero the liquid colour fades in.</summary>
        public void Apply(CreatedPerfume perfume, float seconds = 0f)
        {
            Perfume = perfume;
            if (perfume == null)
            {
                ResetAppearance();
                return;
            }

            var recipe = perfume.Recipe;
            var liquid = recipe.Top.primaryColor * 0.3f + recipe.Heart.primaryColor * 0.3f + recipe.Base.primaryColor * 0.4f;
            liquid.a = 1f;
            var accent = Color.Lerp(recipe.Heart.accentColor, recipe.Base.primaryColor, 0.35f);

            if (m_NameLabel != null)
                m_NameLabel.text = perfume.Name.ToUpperInvariant();
            if (m_NotesLabel != null)
                m_NotesLabel.text = $"{recipe.Top.displayName} · {recipe.Heart.displayName} · {recipe.Base.displayName}";

            if (m_Tint != null)
                StopCoroutine(m_Tint);
            if (seconds > 0f && isActiveAndEnabled)
                m_Tint = StartCoroutine(TintOverTime(liquid, accent, seconds));
            else
                SetColors(liquid, accent);
        }

        /// <summary>Back to the clear, unnamed bottle.</summary>
        public void ResetAppearance()
        {
            Perfume = null;
            if (m_Tint != null)
                StopCoroutine(m_Tint);
            if (m_NameLabel != null)
                m_NameLabel.text = "ESSENCE";
            if (m_NotesLabel != null)
                m_NotesLabel.text = "your fragrance";
            if (m_Block == null)
                m_Block = new MaterialPropertyBlock();
            SetColors(m_EmptyLiquid, m_EmptyAccent);
        }

        /// <summary>Takes the bottle out of any hand and stands it on a display socket.</summary>
        public void MoveToSocket(XRSocketInteractor socket)
        {
            if (socket == null)
                return;

            m_HomeSocket = socket;
            m_AwayTimer = 0f;
            IsHeld = false;
            if (m_Grab.isSelected && m_Grab.interactionManager != null)
                m_Grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)m_Grab);

            var attach = socket.attachTransform != null ? socket.attachTransform : socket.transform;
            var offset = m_Grab.attachTransform != null ? m_Grab.attachTransform.localPosition : Vector3.zero;
            var rotation = attach.rotation;
            var position = attach.position - rotation * offset;
            if (!m_Body.isKinematic)
            {
                m_Body.linearVelocity = Vector3.zero;
                m_Body.angularVelocity = Vector3.zero;
            }

            transform.SetPositionAndRotation(position, rotation);
            m_Body.position = position;
            m_Body.rotation = rotation;
            Physics.SyncTransforms();
        }

        IEnumerator TintOverTime(Color liquid, Color accent, float seconds)
        {
            for (var t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                var eased = Mathf.SmoothStep(0f, 1f, t);
                SetColors(Color.Lerp(m_EmptyLiquid, liquid, eased), Color.Lerp(m_EmptyAccent, accent, eased));
                yield return null;
            }

            SetColors(liquid, accent);
            m_Tint = null;
        }

        void SetColors(Color liquid, Color accent)
        {
            if (m_LiquidRenderer != null)
            {
                m_LiquidRenderer.GetPropertyBlock(m_Block);
                m_Block.SetColor(k_BaseColor, liquid);
                m_Block.SetColor(k_EmissionColor, liquid * 0.25f);
                m_LiquidRenderer.SetPropertyBlock(m_Block);
            }

            if (m_AccentRenderers == null)
                return;

            foreach (var accentRenderer in m_AccentRenderers)
            {
                if (accentRenderer == null)
                    continue;

                accentRenderer.GetPropertyBlock(m_Block);
                m_Block.SetColor(k_BaseColor, accent);
                m_Block.SetColor(k_EmissionColor, Color.black);
                accentRenderer.SetPropertyBlock(m_Block);
            }
        }
    }
}
