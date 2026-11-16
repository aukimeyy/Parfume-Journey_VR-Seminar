using System.Text;
using TMPro;
using UnityEngine;

namespace Essence
{
    /// <summary>
    /// World-space card for a perfume: its name, its story, its notes and (in Demo Mode) its world.
    /// The same component is used in the atelier and next to the display in the fragrance world.
    /// </summary>
    public class FragranceStoryPresenter : MonoBehaviour
    {
        [SerializeField] GameObject m_Root;
        [SerializeField] TMP_Text m_Title;
        [SerializeField] TMP_Text m_Subtitle;
        [SerializeField] TMP_Text m_Body;
        [SerializeField] GameObject m_WorldTab;

        CreatedPerfume m_Perfume;

        /// <summary>Shows the card for a perfume, opening on its story.</summary>
        public void Show(CreatedPerfume perfume, bool allowWorldTab)
        {
            m_Perfume = perfume;
            if (m_Root != null)
                m_Root.SetActive(perfume != null);
            if (m_WorldTab != null)
                m_WorldTab.SetActive(allowWorldTab);
            ShowStory();
        }

        public void Hide()
        {
            m_Perfume = null;
            if (m_Root != null)
                m_Root.SetActive(false);
        }

        /// <summary>Tab: the short fragrance story.</summary>
        public void ShowStory()
        {
            if (m_Perfume == null)
                return;

            Set(m_Perfume.Name, m_Perfume.Impression, m_Perfume.Story);
        }

        /// <summary>Tab: the three notes with their descriptions.</summary>
        public void ShowNotes()
        {
            if (m_Perfume == null)
                return;

            var recipe = m_Perfume.Recipe;
            var text = new StringBuilder();
            text.AppendLine($"<b>Top</b>  {recipe.Top.displayName}  <color=#B8AD9C>{recipe.Top.description}</color>");
            text.AppendLine($"<b>Heart</b>  {recipe.Heart.displayName}  <color=#B8AD9C>{recipe.Heart.description}</color>");
            text.Append($"<b>Base</b>  {recipe.Base.displayName}  <color=#B8AD9C>{recipe.Base.description}</color>");
            Set(m_Perfume.Name, "Top notes open, heart notes give character, base notes last.", text.ToString());
        }

        /// <summary>Tab (Demo Mode only): the fragrance world this perfume belongs to.</summary>
        public void ShowWorld()
        {
            if (m_Perfume == null || m_Perfume.World == null)
                return;

            Set(m_Perfume.World.displayName, m_Perfume.World.mood,
                "This world is an artistic interpretation of the perfume's character. It does not reproduce its scent.");
        }

        /// <summary>Shows one note in detail (used by the ingredient information points).</summary>
        public void ShowNote(PerfumeNoteDefinition note)
        {
            if (note == null)
                return;

            var role = note.layer == NoteLayer.Top ? "The opening impression of the fragrance."
                : note.layer == NoteLayer.Heart ? "The main character of the fragrance."
                : "The lasting foundation of the fragrance.";
            Set(note.displayName, $"{note.layer} note  ·  {note.family}", $"{Capitalize(note.description)}.\n{role}");
        }

        void Set(string title, string subtitle, string body)
        {
            if (m_Title != null) m_Title.text = title;
            if (m_Subtitle != null) m_Subtitle.text = subtitle;
            if (m_Body != null) m_Body.text = body;
        }

        static string Capitalize(string text) =>
            string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
    }
}
