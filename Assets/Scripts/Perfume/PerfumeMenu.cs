using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume
{
    /// <summary>
    /// The two floating panels. Holding a bottle in the boutique shows the prompt in front of the
    /// visitor: the perfume's name and an Enter button. Inside its world a small panel lists the three
    /// tones (top, heart, base) with their notes, plus a button back to the boutique. It stands in the same
    /// place in every world, below eye height on the slab's left side, turned up towards the standing spot
    /// like a tablet on a stand, so it never covers the horizon or the bottle. Point with the free hand's
    /// ray and pull its trigger, or touch a button with a finger.
    /// </summary>
    public class PerfumeMenu : MonoBehaviour
    {
        [SerializeField] PerfumeSession m_Session;

        [Header("Prompt (holding a bottle)")]
        [SerializeField] CanvasGroup m_Prompt;
        [SerializeField] TMP_Text m_PromptTitle;
        [SerializeField] Button m_EnterButton;
        [SerializeField, Tooltip("Metres in front of the eyes.")] float m_PromptDistance = 0.5f;
        [SerializeField, Tooltip("Metres below eye height; higher than a tablet would hang, so the perfume card on the table stays free.")] float m_PromptDrop = 0.03f;
        [SerializeField, Tooltip("The perfume card beside the prompt, on the side of the free hand.")] SpecCardView m_PromptCard;
        [SerializeField, Tooltip("Degrees from the middle of the prompt to the middle of the card.")] float m_PromptCardAside = 28f;

        [Header("Tones (inside a world)")]
        [SerializeField] CanvasGroup m_Tones;
        [SerializeField] TMP_Text m_TonesTitle;
        [SerializeField] Button[] m_ToneButtons = new Button[3];
        [SerializeField] Image[] m_ToneBackgrounds = new Image[3];
        [SerializeField] TMP_Text[] m_ToneLabels = new TMP_Text[3];
        [SerializeField] TMP_Text[] m_ToneNotes = new TMP_Text[3];
        [SerializeField] Button m_LeaveButton;
        [SerializeField] Color m_ToneIdle = new Color(0.98f, 0.97f, 0.95f, 0.94f);
        [SerializeField] Color m_ToneChosen = new Color(0.16f, 0.15f, 0.14f, 0.96f);
        [SerializeField] Color m_InkIdle = new Color(0.12f, 0.11f, 0.1f);
        [SerializeField] Color m_InkChosen = new Color(0.98f, 0.97f, 0.95f);
        [SerializeField, Tooltip("Where the tone panel stands in every world (the visitor starts at the origin, eyes at 1.6 m, looking along +Z).")]
        Vector3 m_TonesAt = new Vector3(-0.35f, 1.2f, 0.4f);
        [SerializeField, Tooltip("The point the tone panel turns to face: the eyes at the standing spot.")]
        Vector3 m_TonesFacing = new Vector3(0f, 1.6f, 0f);
        [SerializeField] float m_FadeSeconds = 0.25f;

        Transform m_Head;
        int m_ShownLayer = -2;

        public bool PromptShown => m_Prompt != null && m_Prompt.gameObject.activeSelf && m_Prompt.interactable;
        public bool TonesShown => m_Tones != null && m_Tones.gameObject.activeSelf && m_Tones.interactable;
        public Button EnterButton => m_EnterButton;
        public Button LeaveButton => m_LeaveButton;
        public Button ToneButton(int layer) => m_ToneButtons[layer];
        public Transform TonePanel => m_Tones.transform;

        void Awake()
        {
            m_EnterButton.onClick.AddListener(m_Session.Enter);
            for (var i = 0; i < m_ToneButtons.Length; i++)
            {
                var layer = i;
                m_ToneButtons[i].onClick.AddListener(() => m_Session.ChooseLayer(layer));
            }

            m_LeaveButton.onClick.AddListener(m_Session.Leave);
            Snap(m_Prompt, false);
            Snap(m_Tones, false);
        }

        void LateUpdate()
        {
            if (m_Head == null)
            {
                var camera = Camera.main;
                if (camera == null)
                    return;
                m_Head = camera.transform;
            }

            var state = m_Session.Worlds.Current;
            var active = m_Session.Active;
            var wantPrompt = active != null && active.IsHeld && !m_Session.Entered && !m_Session.Ended && state == PerfumeWorldManager.State.Entrance;
            // Only once the world is fully there: the panel belongs to the world, not to the glow between.
            var wantTones = active != null && m_Session.Entered && !m_Session.Ended && state == PerfumeWorldManager.State.InWorld;

            if (wantPrompt && !m_Prompt.interactable)
            {
                m_PromptTitle.text = active.Profile.displayName.ToUpperInvariant();
                PanelPlacement.Place(m_Prompt.transform, m_Head, PanelPlacement.Yaw(m_Head), m_PromptDistance, m_PromptDrop);
                m_PromptCard.Show(active.Profile);
                var aside = HeldOnTheLeft(active) ? m_PromptCardAside : -m_PromptCardAside;
                PanelPlacement.Place(m_PromptCard.transform, m_Head, PanelPlacement.Yaw(m_Head) + aside, m_PromptDistance, m_PromptDrop);
            }

            if (wantTones && !m_Tones.interactable)
            {
                m_TonesTitle.text = active.Profile.displayName.ToUpperInvariant();
                for (var i = 0; i < 3; i++)
                {
                    var notes = active.Profile.Notes(i);
                    m_ToneNotes[i].text = notes != null && notes.Length > 0 ? string.Join(", ", notes) : "no notes yet";
                }

                m_Tones.transform.SetPositionAndRotation(m_TonesAt, Quaternion.LookRotation(m_TonesAt - m_TonesFacing, Vector3.up));
                m_ShownLayer = -2;
            }

            if (wantTones && m_Session.Layer != m_ShownLayer)
                Highlight(m_Session.Layer);

            Fade(m_Prompt, wantPrompt);
            Fade(m_Tones, wantTones);
        }

        /// <summary>Which hand holds it; a hand that does not say counts by where it is.</summary>
        bool HeldOnTheLeft(PerfumeBottle bottle)
        {
            var hand = bottle.GetComponent<XRGrabInteractable>().firstInteractorSelecting;
            if (hand != null && hand.handedness != InteractorHandedness.None)
                return hand.handedness == InteractorHandedness.Left;
            var aside = bottle.transform.position - m_Head.position;
            return Vector3.Dot(aside, m_Head.right) < 0f;
        }

        void Highlight(int layer)
        {
            m_ShownLayer = layer;
            for (var i = 0; i < 3; i++)
            {
                var chosen = i == layer;
                m_ToneBackgrounds[i].color = chosen ? m_ToneChosen : m_ToneIdle;
                m_ToneLabels[i].color = chosen ? m_InkChosen : m_InkIdle;
                m_ToneNotes[i].color = chosen ? m_InkChosen : m_InkIdle;
            }
        }

        void Fade(CanvasGroup group, bool shown)
        {
            if (shown && !group.gameObject.activeSelf)
                group.gameObject.SetActive(true);
            group.interactable = shown;
            group.blocksRaycasts = shown;
            group.alpha = Mathf.MoveTowards(group.alpha, shown ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, m_FadeSeconds));
            if (!shown && group.alpha <= 0f && group.gameObject.activeSelf)
                group.gameObject.SetActive(false);
        }

        static void Snap(CanvasGroup group, bool shown)
        {
            group.alpha = shown ? 1f : 0f;
            group.interactable = shown;
            group.blocksRaycasts = shown;
            group.gameObject.SetActive(shown);
        }
    }
}
