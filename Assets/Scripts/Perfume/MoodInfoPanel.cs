using TMPro;
using UnityEngine;

namespace Perfume
{
    /// <summary>Name, tagline and the notes of the layer the room is showing.</summary>
    public class MoodInfoPanel : MonoBehaviour
    {
        [SerializeField] TMP_Text m_Title;
        [SerializeField] TMP_Text m_Tagline;
        [SerializeField] TMP_Text m_Layer;
        [SerializeField] string m_IdleText = "Pick up a bottle";

        public void ShowIdle()
        {
            Set(m_Title, m_IdleText);
            Set(m_Tagline, string.Empty);
            Set(m_Layer, string.Empty);
        }

        public void Show(PerfumeProfile profile, int layer)
        {
            Set(m_Title, profile.displayName);
            Set(m_Tagline, profile.tagline);
            Set(m_Layer, $"{PerfumeProfile.LayerName(layer)} notes: {string.Join(", ", profile.Notes(layer))}");
        }

        static void Set(TMP_Text text, string value)
        {
            if (text != null)
                text.text = value;
        }
    }
}
