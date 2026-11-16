using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Essence
{
    /// <summary>
    /// A sample vial for one note. Picking it up (by hand or with the ray) chooses that note;
    /// letting go sends it back to its place. A ring under the vial shows the current choice.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class IngredientSample : MonoBehaviour
    {
        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int k_EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] PerfumeNoteDefinition m_Note;
        [SerializeField] PerfumeComposer m_Composer;
        [SerializeField] EssenceAudio m_Audio;
        [SerializeField] Renderer m_ContentRenderer;
        [SerializeField] Renderer m_RingRenderer;
        [SerializeField] ParticleSystem m_SelectParticles;
        [SerializeField] TMP_Text m_Label;
        [SerializeField] float m_ReturnDelay = 0.35f;
        [SerializeField] float m_ReturnSeconds = 0.3f;

        XRGrabInteractable m_Grab;
        MaterialPropertyBlock m_Block;
        Vector3 m_HomePosition;
        Quaternion m_HomeRotation;
        Coroutine m_Return;
        bool m_Hovered;

        /// <summary>Raised each time the visitor picks the vial up.</summary>
        public event Action<IngredientSample> PickedUp;

        public PerfumeNoteDefinition Note => m_Note;

        void Awake()
        {
            m_Grab = GetComponent<XRGrabInteractable>();
            m_Block = new MaterialPropertyBlock();
            m_HomePosition = transform.position;
            m_HomeRotation = transform.rotation;
            if (m_Label != null && m_Note != null)
                m_Label.text = m_Note.displayName;
        }

        void OnEnable()
        {
            m_Grab.hoverEntered.AddListener(OnHoverEntered);
            m_Grab.hoverExited.AddListener(OnHoverExited);
            m_Grab.selectEntered.AddListener(OnSelectEntered);
            m_Grab.selectExited.AddListener(OnSelectExited);
            if (m_Composer != null)
            {
                m_Composer.SelectionChanged += OnSelectionChanged;
                m_Composer.LockChanged += OnLockChanged;
            }

            RefreshVisuals();
        }

        void OnDisable()
        {
            m_Grab.hoverEntered.RemoveListener(OnHoverEntered);
            m_Grab.hoverExited.RemoveListener(OnHoverExited);
            m_Grab.selectEntered.RemoveListener(OnSelectEntered);
            m_Grab.selectExited.RemoveListener(OnSelectExited);
            if (m_Composer != null)
            {
                m_Composer.SelectionChanged -= OnSelectionChanged;
                m_Composer.LockChanged -= OnLockChanged;
            }
        }

        void OnHoverEntered(HoverEnterEventArgs args)
        {
            m_Hovered = true;
            RefreshVisuals();
        }

        void OnHoverExited(HoverExitEventArgs args)
        {
            m_Hovered = false;
            RefreshVisuals();
        }

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (m_Return != null)
                StopCoroutine(m_Return);

            PickedUp?.Invoke(this);
            if (m_Composer == null || m_Note == null)
                return;

            if (!m_Composer.Select(m_Note))
            {
                if (m_Audio != null)
                    m_Audio.PlayAt(m_Audio.invalid, transform.position, 0.7f);
                return;
            }

            if (m_Audio != null)
                m_Audio.PlayAt(m_Note.selectCue != null ? m_Note.selectCue : m_Audio.noteSelect, transform.position, 0.8f);
            if (m_SelectParticles != null)
                m_SelectParticles.Play();
        }

        void OnSelectExited(SelectExitEventArgs args)
        {
            if (isActiveAndEnabled)
                m_Return = StartCoroutine(ReturnHome());
        }

        void OnSelectionChanged(NoteLayer layer, PerfumeNoteDefinition note)
        {
            if (m_Note != null && layer == m_Note.layer)
                RefreshVisuals();
        }

        void OnLockChanged(bool locked)
        {
            // A locked station must not hand out notes; the vials stay visible but cannot be picked up.
            m_Grab.enabled = !locked;
            m_Hovered = false;
            RefreshVisuals();
        }

        IEnumerator ReturnHome()
        {
            yield return new WaitForSeconds(m_ReturnDelay);
            var fromPosition = transform.position;
            var fromRotation = transform.rotation;
            for (var t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.01f, m_ReturnSeconds))
            {
                if (m_Grab.isSelected)
                    yield break;

                var eased = Mathf.SmoothStep(0f, 1f, t);
                transform.SetPositionAndRotation(Vector3.Lerp(fromPosition, m_HomePosition, eased), Quaternion.Slerp(fromRotation, m_HomeRotation, eased));
                yield return null;
            }

            transform.SetPositionAndRotation(m_HomePosition, m_HomeRotation);
            m_Return = null;
        }

        void RefreshVisuals()
        {
            if (m_Note == null)
                return;

            var chosen = m_Composer != null && m_Composer.Recipe.Get(m_Note.layer) == m_Note;
            if (m_ContentRenderer != null)
            {
                m_ContentRenderer.GetPropertyBlock(m_Block);
                m_Block.SetColor(k_BaseColor, m_Note.primaryColor * (m_Hovered ? 1.3f : 1f));
                m_Block.SetColor(k_EmissionColor, m_Note.primaryColor * (m_Hovered ? 0.35f : chosen ? 0.2f : 0.05f));
                m_ContentRenderer.SetPropertyBlock(m_Block);
            }

            if (m_RingRenderer != null)
            {
                m_RingRenderer.GetPropertyBlock(m_Block);
                m_Block.SetColor(k_BaseColor, chosen ? m_Note.primaryColor : new Color(0.16f, 0.15f, 0.14f));
                m_Block.SetColor(k_EmissionColor, chosen ? m_Note.primaryColor * 1.6f : Color.black);
                m_RingRenderer.SetPropertyBlock(m_Block);
            }
        }
    }
}
