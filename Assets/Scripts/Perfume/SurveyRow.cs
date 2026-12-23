using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Perfume
{
    /// <summary>One row of a survey table: the question on the left, its answer buttons on the right.</summary>
    public class SurveyRow : MonoBehaviour
    {
        [SerializeField] TMP_Text m_Question;
        [SerializeField] Button[] m_Options;
        [SerializeField] TMP_Text m_Low;
        [SerializeField] TMP_Text m_High;
        [SerializeField, Tooltip("Shown at the left edge until the row is answered.")] Image m_Open;

        /// <summary>Free space between the buttons of two rows, in mm (the panel's units).</summary>
        const float k_RowGap = 12f;

        public Button[] Options => m_Options;

        /// <summary>
        /// Shows a question. Under a table heading the buttons stay empty; otherwise they carry their number, with
        /// the scale's end words under the first and the last one.
        /// </summary>
        public void Show(SurveyItem item, bool underHeadings, Vector2 edges, float gap)
        {
            m_Question.text = item.Question;
            m_Low.text = underHeadings ? "" : item.LowLabel;
            m_High.text = underHeadings ? "" : item.HighLabel;
            // The end words need the row's lower third; without them only the gap to the next row stays free.
            var bottom = underHeadings ? 0f : 0.32f;
            var margin = underHeadings ? k_RowGap * 0.5f : 0f;
            var count = item.Options.Length;
            for (var i = 0; i < m_Options.Length; i++)
            {
                m_Options[i].gameObject.SetActive(i < count);
                if (i >= count)
                    continue;
                var rect = (RectTransform)m_Options[i].transform;
                var column = Column(i, count, edges, gap);
                rect.anchorMin = new Vector2(column.x, bottom);
                rect.anchorMax = new Vector2(column.y, underHeadings ? 1f : 0.9f);
                rect.offsetMin = new Vector2(0f, margin);
                rect.offsetMax = new Vector2(0f, -margin);
                m_Options[i].GetComponentInChildren<TMP_Text>(true).text = underHeadings ? "" : item.Options[i];
            }
        }

        public void Paint(int choice, Color option, Color chosen)
        {
            for (var i = 0; i < m_Options.Length; i++)
                m_Options[i].targetGraphic.color = i == choice ? chosen : option;
            m_Open.enabled = choice < 0;
        }

        /// <summary>Left and right edge of an answer column (0-1 of the row), the same for buttons and headings.</summary>
        public static Vector2 Column(int index, int count, Vector2 edges, float gap)
        {
            var width = (edges.y - edges.x - gap * (count - 1)) / count;
            var left = edges.x + index * (width + gap);
            return new Vector2(left, left + width);
        }
    }
}
