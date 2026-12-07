using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Perfume
{
    /// <summary>
    /// The two floating panels. Holding a bottle in the boutique shows the prompt in front of the
    /// visitor: the perfume's name and an Enter button. Inside its world a panel at the visitor's side
    /// lists the three tones (top, heart, base) with their notes, plus a button back to the boutique.
    /// Both face the visitor; the side panel follows when they turn well away from it. Point with the
    /// free hand's ray and pull its trigger, or touch a button with a finger.
    /// </summary>
    public class PerfumeMenu : MonoBehaviour
    {
        [SerializeField] PerfumeSession m_Session;

        [Header("Prompt (holding a bottle)")]
        [SerializeField] CanvasGroup m_Prompt;
        [SerializeField] TMP_Text m_PromptTitle;
        [SerializeField] Button m_EnterButton;
        [SerializeField, Tooltip("Metres in front of the eyes.")] float m_PromptDistance = 0.55f;
        [SerializeField, Tooltip("Metres below eye height.")] float m_PromptDrop = 0.16f;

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
        [SerializeField, Tooltip("Degrees to the left of where the visitor faces.")] float m_SideAngle = 38f;
        [SerializeField] float m_SideDistance = 0.62f;
        [SerializeField] float m_SideDrop = 0.2f;
        [SerializeField, Tooltip("Degrees the visitor may turn away before the side panel follows.")] float m_FollowAfter = 60f;
        [SerializeField, Tooltip("Degrees per second while following.")] float m_FollowSpeed = 120f;
        [SerializeField] float m_FadeSeconds = 0.25f;

        Transform m_Head;
        float m_SideYaw;
        bool m_Following;
        int m_ShownLayer = -2;

        public bool PromptShown => m_Prompt != null && m_Prompt.gameObject.activeSelf && m_Prompt.interactable;
        public bool TonesShown => m_Tones != null && m_Tones.gameObject.activeSelf && m_Tones.interactable;
        public Button EnterButton => m_EnterButton;
        public Button LeaveButton => m_LeaveButton;
        public Button ToneButton(int layer) => m_ToneButtons[layer];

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

            var state = m_Session.Worlds != null ? m_Session.Worlds.Current : PerfumeWorldManager.State.Entrance;
            var active = m_Session.Active;
            var wantPrompt = active != null && active.IsHeld && !m_Session.Entered && state == PerfumeWorldManager.State.Entrance;
            var wantTones = active != null && m_Session.Entered && state != PerfumeWorldManager.State.Loading && state != PerfumeWorldManager.State.Exiting;

            if (wantPrompt && !m_Prompt.interactable)
            {
                m_PromptTitle.text = active.Profile.displayName.ToUpperInvariant();
                Place(m_Prompt.transform, Yaw(), m_PromptDistance, m_PromptDrop);
            }

            if (wantTones && !m_Tones.interactable)
            {
                m_TonesTitle.text = active.Profile.displayName.ToUpperInvariant();
                for (var i = 0; i < 3; i++)
                {
                    var notes = active.Profile.Notes(i);
                    m_ToneNotes[i].text = notes != null && notes.Length > 0 ? string.Join(", ", notes) : "no notes yet";
                }

                m_SideYaw = Yaw() - m_SideAngle;
                m_Following = false;
                m_ShownLayer = -2;
            }

            if (wantTones)
                FollowSide();

            if (wantTones && m_Session.Layer != m_ShownLayer)
                Highlight(m_Session.Layer);

            Fade(m_Prompt, wantPrompt);
            Fade(m_Tones, wantTones);
        }

        float Yaw()
        {
            var f = m_Head.forward;
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        void FollowSide()
        {
            var target = Yaw() - m_SideAngle;
            if (Mathf.Abs(Mathf.DeltaAngle(m_SideYaw, target)) > m_FollowAfter)
                m_Following = true;
            if (m_Following)
            {
                m_SideYaw = Mathf.MoveTowardsAngle(m_SideYaw, target, m_FollowSpeed * Time.unscaledDeltaTime);
                if (Mathf.Abs(Mathf.DeltaAngle(m_SideYaw, target)) < 2f)
                    m_Following = false;
            }

            Place(m_Tones.transform, m_SideYaw, m_SideDistance, m_SideDrop);
        }

        /// <summary>Puts a panel at a yaw around the head, a little below the eyes, turned to face them.</summary>
        void Place(Transform panel, float yaw, float distance, float drop)
        {
            var direction = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var position = m_Head.position + direction * distance + Vector3.down * drop;
            panel.SetPositionAndRotation(position, Quaternion.LookRotation(position - m_Head.position, Vector3.up));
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
