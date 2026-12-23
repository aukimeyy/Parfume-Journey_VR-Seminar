using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perfume
{
    /// <summary>
    /// The root of the showroom scene: its room, table, lights, labels and bottles. Core loads it next to the
    /// rig and fades it in and out. It starts faded out, because it also loads behind a world when the visitor
    /// goes back. Pressing Play in this scene alone opens Core, which brings the showroom back.
    /// </summary>
    public class Showroom : MonoBehaviour
    {
        public const string ScenePath = "Assets/Scenes/PerfumeRoom.unity";

        [SerializeField, Tooltip("Roots whose labels and cards fade with the room.")] Transform[] m_Roots;
        [SerializeField] Light[] m_Lights;
        [SerializeField] MoodController m_Mood;
        [SerializeField] PerfumeBottle[] m_Bottles;
        [SerializeField, Tooltip("Each bottle's place on the table; a slot whose world is not in the build stays hidden.")] ShowroomSlot[] m_Slots;
        [SerializeField, Tooltip("World x of the table's centre, the width of one slot and the slots' offset from the centre (the card sits to the right).")]
        float m_TableX, m_SlotWidth = 0.9f, m_SlotOffset = -0.14f;

        readonly List<CanvasGroup> m_Canvases = new List<CanvasGroup>();
        float[] m_LightIntensity;

        public MoodController Mood => m_Mood;
        public PerfumeBottle[] Bottles => m_Bottles;
        public ShowroomSlot[] Slots => m_Slots;
        /// <summary>Off for the survey after the visit: the card would still ask to pick up the bottle. What held the cards and labels goes with them.</summary>
        public bool ShowCards
        {
            get => m_ShowCards;
            set
            {
                m_ShowCards = value;
                foreach (var slot in m_Slots)
                    slot.ShowCardHolders(value);
            }
        }

        bool m_ShowCards = true;

        void Awake()
        {
            if (SessionManager.Instance == null)
            {
                SceneManager.LoadScene(SessionManager.ScenePath);
                return;
            }

            HideUnbuiltSlots(SessionManager.Instance.Registry);

            foreach (var root in m_Roots)
            {
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                {
                    if (!canvas.TryGetComponent<CanvasGroup>(out var group))
                        group = canvas.gameObject.AddComponent<CanvasGroup>();
                    m_Canvases.Add(group);
                }
            }

            m_LightIntensity = new float[m_Lights.Length];
            for (var i = 0; i < m_Lights.Length; i++)
                m_LightIntensity[i] = m_Lights[i].intensity;
            SetVisible(0f);
        }

        /// <summary>Hides every slot whose world is not in the build; their bottles leave the list the session uses.</summary>
        void HideUnbuiltSlots(WorldRegistry registry)
        {
            if (m_Slots == null)
                return;
            foreach (var slot in m_Slots)
            {
                if (slot != null)
                    slot.Show(ShowroomSlot.InBuild(registry, slot.Profile));
            }

            m_Bottles = m_Bottles.Where(b => b != null && b.gameObject.activeSelf).ToArray();

            // The shown slots move together to the middle of the table, so a lone bottle doesn't stand at its far end.
            var shown = m_Slots.Where(s => s != null && s.IsShown).ToArray();
            if (shown.Length == m_Slots.Length)
                return;
            for (var i = 0; i < shown.Length; i++)
                shown[i].Shift(m_TableX + m_SlotOffset + (i - (shown.Length - 1) * 0.5f) * m_SlotWidth - shown[i].CentreX);
        }

        /// <summary>Fades the lights and labels (0 gone, 1 there); the surfaces dissolve in their shaders.</summary>
        public void SetVisible(float visible)
        {
            for (var i = 0; i < m_Lights.Length; i++)
                m_Lights[i].intensity = m_LightIntensity[i] * visible;
            // Labels and cards are gone before the view reaches the plain glow (halfway), so none shows through it.
            var cards = ShowCards ? Mathf.Clamp01((visible - 0.5f) * 2f) : 0f;
            foreach (var group in m_Canvases)
                group.alpha = cards;
        }

        public void ShowRisers(bool shown)
        {
            foreach (var slot in m_Slots)
                slot.ShowRiser(shown);
        }

        public void ShowBottles(bool shown)
        {
            foreach (var bottle in m_Bottles)
            {
                if (bottle != null)
                    bottle.SetShown(shown);
            }
        }
    }
}
