using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace Essence
{
    /// <summary>
    /// The atelier side of perfume creation: section read-outs, the creation moment on the central
    /// pedestal, the perfume card and the doorway that unlocks once a perfume exists.
    /// </summary>
    public class PerfumeAtelierController : MonoBehaviour
    {
        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int k_EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] PerfumeComposer m_Composer;
        [SerializeField] PerfumeBottle m_Bottle;
        [SerializeField] FormulaPanel m_FormulaPanel;
        [SerializeField] GameObject m_FormulaView;
        [SerializeField] FragranceStoryPresenter m_PerfumeCard;
        [SerializeField] EssenceAudio m_Audio;

        [Header("Sections, in Top / Heart / Base order")]
        [SerializeField] TMP_Text[] m_SectionStatus;
        [SerializeField] Renderer[] m_SectionAccents;

        [Header("Creation moment")]
        [SerializeField] Light m_CreationLight;
        [SerializeField] ParticleSystem m_CreationParticles;
        [SerializeField] float m_CreationSeconds = 1.8f;

        [Header("Doorway")]
        [SerializeField] Renderer m_PortalSurface;
        [SerializeField] Light m_PortalLight;
        [SerializeField] TMP_Text m_PortalTitle;
        [SerializeField] TMP_Text m_PortalHint;
        [SerializeField] GameObject m_EnterButton;
        [SerializeField] TMP_Text m_EnterLabel;

        MaterialPropertyBlock m_Block;
        Coroutine m_Sequence;
        float m_CreationLightIntensity;

        /// <summary>Raised when a perfume is finished and the doorway has opened.</summary>
        public event Action<CreatedPerfume> PerfumeReady;

        /// <summary>Raised when the visitor presses Create with an incomplete formula.</summary>
        public event Action<string> CreationRejected;

        public CreatedPerfume Perfume { get; private set; }

        void Awake()
        {
            m_Block = new MaterialPropertyBlock();
            if (m_CreationLight != null)
            {
                m_CreationLightIntensity = m_CreationLight.intensity;
                m_CreationLight.intensity = 0f;
            }
        }

        void OnEnable()
        {
            if (m_Composer != null)
                m_Composer.SelectionChanged += OnSelectionChanged;
        }

        void OnDisable()
        {
            if (m_Composer != null)
                m_Composer.SelectionChanged -= OnSelectionChanged;
        }

        /// <summary>The "Create My Perfume" button.</summary>
        public void CreatePerfume()
        {
            if (Perfume != null || m_Sequence != null || m_Composer == null)
                return;

            if (!m_Composer.TryCreate(out var perfume, out var message))
            {
                if (m_FormulaPanel != null)
                    m_FormulaPanel.ShowMessage(message);
                if (m_Audio != null)
                    m_Audio.Play(m_Audio.invalid);
                CreationRejected?.Invoke(message);
                return;
            }

            m_Composer.SetLocked(true);
            m_Sequence = StartCoroutine(CreationSequence(perfume, "Enter the world of " + perfume.Name, "Enter", true));
        }

        /// <summary>
        /// Presents a given perfume without the creation step (Research Mode's standardised perfume).
        /// The doorway text is deliberately neutral so it reveals nothing about the presentation condition.
        /// </summary>
        public void PresentPerfume(CreatedPerfume perfume, string portalTitle, string enterLabel)
        {
            if (perfume == null || m_Sequence != null)
                return;

            if (m_Composer != null)
                m_Composer.SetLocked(true);
            m_Sequence = StartCoroutine(CreationSequence(perfume, portalTitle, enterLabel, false));
        }

        /// <summary>The "Start over" button: clears the perfume, the selections and closes the doorway.</summary>
        public void ResetCreation()
        {
            if (m_Sequence != null)
            {
                StopCoroutine(m_Sequence);
                m_Sequence = null;
            }

            Perfume = null;
            if (m_CreationLight != null)
                m_CreationLight.intensity = 0f;
            if (m_Bottle != null)
                m_Bottle.ResetAppearance();
            if (m_PerfumeCard != null)
                m_PerfumeCard.Hide();
            if (m_FormulaView != null)
                m_FormulaView.SetActive(true);
            if (m_Composer != null)
            {
                m_Composer.SetLocked(false);
                m_Composer.ResetSelections();
            }

            for (var i = 0; i < 3; i++)
                RefreshSection((NoteLayer)i, null);
            SetPortal(false, new Color(0.25f, 0.23f, 0.2f), "Your fragrance world", "Create your perfume to open this doorway.", "Enter");
        }

        void OnSelectionChanged(NoteLayer layer, PerfumeNoteDefinition note) => RefreshSection(layer, note);

        void RefreshSection(NoteLayer layer, PerfumeNoteDefinition note)
        {
            var index = (int)layer;
            if (m_SectionStatus != null && index < m_SectionStatus.Length && m_SectionStatus[index] != null)
                m_SectionStatus[index].text = note != null ? "Selected  ·  " + note.displayName : "Choose one";

            if (m_SectionAccents == null || index >= m_SectionAccents.Length || m_SectionAccents[index] == null)
                return;

            var color = note != null ? note.primaryColor : new Color(0.55f, 0.48f, 0.38f);
            m_SectionAccents[index].GetPropertyBlock(m_Block);
            m_Block.SetColor(k_BaseColor, color);
            m_Block.SetColor(k_EmissionColor, color * (note != null ? 1.4f : 0.5f));
            m_SectionAccents[index].SetPropertyBlock(m_Block);
        }

        IEnumerator CreationSequence(CreatedPerfume perfume, string portalTitle, string enterLabel, bool allowWorldTab)
        {
            if (m_Audio != null)
                m_Audio.Play(m_Audio.perfumeCreated, 0.8f);
            if (m_CreationParticles != null)
                m_CreationParticles.Play();
            if (m_Bottle != null)
                m_Bottle.Apply(perfume, m_CreationSeconds);

            // One slow swell of warm light on the pedestal: a restrained celebration, no flashing.
            for (var t = 0f; t < 1f; t += Time.deltaTime / m_CreationSeconds)
            {
                if (m_CreationLight != null)
                    m_CreationLight.intensity = Mathf.Sin(t * Mathf.PI) * m_CreationLightIntensity + t * m_CreationLightIntensity * 0.35f;
                yield return null;
            }

            if (m_CreationLight != null)
                m_CreationLight.intensity = m_CreationLightIntensity * 0.35f;

            Perfume = perfume;
            if (m_FormulaView != null)
                m_FormulaView.SetActive(false);
            if (m_PerfumeCard != null)
                m_PerfumeCard.Show(perfume, allowWorldTab);

            var tint = perfume.Recipe.Top.primaryColor * 0.4f + perfume.Recipe.Heart.primaryColor * 0.3f + perfume.Recipe.Base.primaryColor * 0.3f;
            SetPortal(true, allowWorldTab ? tint : new Color(0.8f, 0.76f, 0.7f), portalTitle, "Step up to the doorway when you are ready.", enterLabel);
            if (m_Audio != null)
                m_Audio.Play(m_Audio.portalReady, 0.6f);

            m_Sequence = null;
            PerfumeReady?.Invoke(perfume);
        }

        void SetPortal(bool open, Color color, string title, string hint, string enterLabel)
        {
            if (m_PortalSurface != null)
            {
                if (m_Block == null)
                    m_Block = new MaterialPropertyBlock();
                m_PortalSurface.GetPropertyBlock(m_Block);
                var surface = color;
                surface.a = open ? 0.9f : 0.25f;
                m_Block.SetColor(k_BaseColor, surface);
                m_PortalSurface.SetPropertyBlock(m_Block);
            }

            if (m_PortalLight != null)
            {
                m_PortalLight.color = color;
                m_PortalLight.enabled = open;
            }

            if (m_PortalTitle != null) m_PortalTitle.text = title;
            if (m_PortalHint != null) m_PortalHint.text = hint;
            if (m_EnterLabel != null) m_EnterLabel.text = enterLabel;
            if (m_EnterButton != null) m_EnterButton.SetActive(open);
        }
    }
}
