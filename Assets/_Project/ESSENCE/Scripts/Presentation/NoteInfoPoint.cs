using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Essence
{
    /// <summary>
    /// A small stand beside the perfume display for one of its notes. Selecting it (ray or hand)
    /// shows that note on the story card.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class NoteInfoPoint : MonoBehaviour
    {
        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int k_EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] NoteLayer m_Layer;
        [SerializeField] Renderer m_OrbRenderer;
        [SerializeField] FragranceStoryPresenter m_Presenter;
        [SerializeField] EssenceAudio m_Audio;

        XRSimpleInteractable m_Interactable;
        MaterialPropertyBlock m_Block;
        PerfumeNoteDefinition m_Note;
        bool m_Hovered;

        /// <summary>Raised when the visitor opens this note's information.</summary>
        public event Action<PerfumeNoteDefinition> Activated;

        public NoteLayer Layer => m_Layer;

        void Awake()
        {
            m_Interactable = GetComponent<XRSimpleInteractable>();
            m_Block = new MaterialPropertyBlock();
        }

        void OnEnable()
        {
            m_Interactable.hoverEntered.AddListener(OnHoverEntered);
            m_Interactable.hoverExited.AddListener(OnHoverExited);
            m_Interactable.selectEntered.AddListener(OnSelectEntered);
            Refresh();
        }

        void OnDisable()
        {
            m_Interactable.hoverEntered.RemoveListener(OnHoverEntered);
            m_Interactable.hoverExited.RemoveListener(OnHoverExited);
            m_Interactable.selectEntered.RemoveListener(OnSelectEntered);
        }

        /// <summary>Assigns the note this point explains (the matching layer of the shown perfume).</summary>
        public void SetNote(PerfumeNoteDefinition note)
        {
            m_Note = note;
            Refresh();
        }

        void OnHoverEntered(HoverEnterEventArgs args)
        {
            m_Hovered = true;
            Refresh();
        }

        void OnHoverExited(HoverExitEventArgs args)
        {
            m_Hovered = false;
            Refresh();
        }

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (m_Note == null)
                return;

            if (m_Presenter != null)
                m_Presenter.ShowNote(m_Note);
            if (m_Audio != null)
                m_Audio.PlayAt(m_Audio.noteSelect, transform.position, 0.6f);
            Activated?.Invoke(m_Note);
        }

        void Refresh()
        {
            if (m_OrbRenderer == null || m_Block == null)
                return;

            var color = m_Note != null ? m_Note.primaryColor : new Color(0.5f, 0.5f, 0.5f);
            m_OrbRenderer.GetPropertyBlock(m_Block);
            m_Block.SetColor(k_BaseColor, color);
            m_Block.SetColor(k_EmissionColor, color * (m_Hovered ? 0.9f : 0.35f));
            m_OrbRenderer.SetPropertyBlock(m_Block);
        }
    }
}
