using System.Text;
using TMPro;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// A tuning aid for the thumb press (2026-12-21), never for participants: while a hand holds a bottle, a small line of
    /// text above it shows, for each hand's <see cref="ThumbPress"/>, how far the thumb tip is from the middle of the top,
    /// whether it is in the zone, the deepest push of the last two seconds, and the pushes and puffs so far. Off unless
    /// its GameObject is switched on (menu 6f); not logged, nothing to touch.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class ThumbReadout : MonoBehaviour
    {
        [SerializeField] TMP_Text m_Text;
        [SerializeField] ThumbPress[] m_Thumbs;

        Canvas m_Canvas;
        readonly StringBuilder m_Line = new StringBuilder(128);

        /// <summary>One hand's line, for example "R 5.2 cm in  push 3.1 mm  2/1".</summary>
        public static string Line(string hand, float distance, bool inZone, float drop, int pushes, int sprays) =>
            float.IsNaN(distance)
                ? $"{hand} -"
                : $"{hand} {distance * 100f:0.0} cm {(inZone ? "in" : "out")}  push {drop * 1000f:0.0} mm  {pushes}/{sprays}";

        void Awake() => m_Canvas = GetComponent<Canvas>();

        void LateUpdate()
        {
            PerfumeBottle bottle = null;
            m_Line.Clear();
            if (m_Thumbs != null)
            {
                foreach (var thumb in m_Thumbs)
                {
                    if (thumb == null)
                        continue;
                    bottle ??= thumb.Bottle;
                    if (m_Line.Length > 0)
                        m_Line.Append('\n');
                    var side = thumb.Hand != null && thumb.Hand.name.Contains("Left") ? "L" : "R";
                    m_Line.Append(Line(side, thumb.Distance, thumb.InZone, thumb.RecentDrop, thumb.Pushes, thumb.Sprays));
                }
            }

            m_Canvas.enabled = bottle != null;
            var head = Camera.main;
            if (bottle == null || head == null || m_Text == null)
                return;
            m_Text.text = m_Line.ToString();
            var pose = IngredientCard.Place(bottle.transform.position, head.transform.position, 0.28f, 0.03f);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
        }
    }
}
