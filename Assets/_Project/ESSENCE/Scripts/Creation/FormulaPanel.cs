using TMPro;
using UnityEngine;

namespace Essence
{
    /// <summary>World-space panel that always shows which top, heart and base note are chosen.</summary>
    public class FormulaPanel : MonoBehaviour
    {
        [SerializeField] PerfumeComposer m_Composer;
        [SerializeField] TMP_Text m_TopText;
        [SerializeField] TMP_Text m_HeartText;
        [SerializeField] TMP_Text m_BaseText;
        [SerializeField] TMP_Text m_ImpressionText;
        [SerializeField] TMP_Text m_DetailText;
        [SerializeField] TMP_Text m_MessageText;
        [SerializeField] TMP_Text m_CreateLabel;
        [SerializeField] Color m_ReadyColor = Color.white;
        [SerializeField] Color m_WaitingColor = new Color(1f, 1f, 1f, 0.45f);

        const string k_Empty = "<color=#8C8477>choose a note</color>";

        void OnEnable()
        {
            if (m_Composer != null)
                m_Composer.SelectionChanged += OnSelectionChanged;
            Refresh(null);
        }

        void OnDisable()
        {
            if (m_Composer != null)
                m_Composer.SelectionChanged -= OnSelectionChanged;
        }

        void OnSelectionChanged(NoteLayer layer, PerfumeNoteDefinition note) => Refresh(note);

        /// <summary>Shows a short message under the formula, e.g. why it cannot be created yet.</summary>
        public void ShowMessage(string message)
        {
            if (m_MessageText != null)
                m_MessageText.text = message;
        }

        void Refresh(PerfumeNoteDefinition lastChanged)
        {
            if (m_Composer == null)
                return;

            var recipe = m_Composer.Recipe;
            SetLine(m_TopText, recipe.Top);
            SetLine(m_HeartText, recipe.Heart);
            SetLine(m_BaseText, recipe.Base);

            if (m_ImpressionText != null)
            {
                var impression = PerfumeStoryService.GetImpression(recipe);
                m_ImpressionText.text = string.IsNullOrEmpty(impression) ? string.Empty : "Primary impression: " + impression;
            }

            if (m_DetailText != null)
            {
                m_DetailText.text = lastChanged != null
                    ? $"<b>{lastChanged.displayName}</b>  ·  {lastChanged.layer.ToString().ToLowerInvariant()} note\n{lastChanged.description}"
                    : "Pick up a vial to choose its note.";
            }

            if (m_CreateLabel != null)
                m_CreateLabel.color = recipe.IsComplete ? m_ReadyColor : m_WaitingColor;
            ShowMessage(string.Empty);
        }

        static void SetLine(TMP_Text text, PerfumeNoteDefinition note)
        {
            if (text != null)
                text.text = note != null ? note.displayName : k_Empty;
        }
    }
}
