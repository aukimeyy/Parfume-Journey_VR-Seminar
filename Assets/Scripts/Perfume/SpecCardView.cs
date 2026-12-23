using System.Text;
using TMPro;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// Fills the store-style spec card from a profile's SpecCardData when the scene starts, so editing
    /// the profile in the Inspector changes the card without rebuilding the scene.
    /// </summary>
    public class SpecCardView : MonoBehaviour
    {
        [SerializeField] PerfumeProfile m_Profile;
        [SerializeField] TMP_Text m_Brand;
        [SerializeField] TMP_Text m_Title;
        [SerializeField] TMP_Text m_Subtitle;
        [SerializeField] TMP_Text m_Rows;
        [SerializeField] TMP_Text m_PyramidTop;
        [SerializeField] TMP_Text m_PyramidHeart;
        [SerializeField] TMP_Text m_PyramidBase;
        [SerializeField] TMP_Text m_Ingredients;
        [SerializeField] TMP_Text m_Footer;

        public PerfumeProfile Profile => m_Profile;

        void Start() => Apply();

        /// <summary>Shows this perfume.</summary>
        public void Show(PerfumeProfile profile)
        {
            m_Profile = profile;
            Apply();
        }

        public void Apply()
        {
            if (m_Profile == null || m_Profile.specCard == null)
                return;

            var card = m_Profile.specCard;
            Set(m_Brand, card.brand);
            Set(m_Title, card.name);
            Set(m_Subtitle, card.subtitle);
            Set(m_Rows, RowsText(card));
            Set(m_PyramidTop, string.Join(", ", m_Profile.topNotes));
            Set(m_PyramidHeart, string.Join(", ", m_Profile.heartNotes));
            Set(m_PyramidBase, string.Join(", ", m_Profile.baseNotes));
            Set(m_Ingredients, string.IsNullOrEmpty(card.ingredients) ? string.Empty : "<b>Ingredients:</b> " + card.ingredients);
            Set(m_Footer, card.footer);
        }

        /// <summary>One line per row, label in bold, with a small square marker in front.</summary>
        public static string RowsText(SpecCardData card)
        {
            var sb = new StringBuilder();
            foreach (var row in card.rows)
            {
                if (row == null)
                    continue;
                if (sb.Length > 0)
                    sb.Append('\n');
                sb.Append("<color=#9A8F80>•</color>  <b>").Append(row.label).Append(":</b> ").Append(row.value);
            }

            return sb.ToString();
        }

        static void Set(TMP_Text text, string value)
        {
            if (text != null)
                text.text = value ?? string.Empty;
        }
    }
}
