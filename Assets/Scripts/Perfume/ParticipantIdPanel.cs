using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Perfume
{
    /// <summary>
    /// The first thing in the headset, set up by the experimenter: the participant's ID from the pre-survey,
    /// then the world code, then a check screen with both and the tick that the consent form is signed. Only
    /// "Yes, start" begins the visit, so nothing is logged and nothing loads before that. Touch a key with a
    /// finger, or point at it and pinch.
    /// </summary>
    public class ParticipantIdPanel : MonoBehaviour
    {
        [SerializeField] SessionManager m_Manager;
        [SerializeField] CanvasGroup m_Panel;

        [Header("Entry")]
        [SerializeField] GameObject m_Entry;
        [SerializeField] TMP_Text m_Display;
        [SerializeField] TMP_Text m_Hint;
        [SerializeField] Button[] m_Keys;
        [SerializeField, Tooltip("The character each key in Keys types, in the same order.")] string m_KeyChars = "";
        [SerializeField] Button m_Delete;
        [SerializeField] Button m_Ok;

        [Header("World")]
        [SerializeField] GameObject m_World;
        [SerializeField, Tooltip("One per registry entry, in the same order.")] Button[] m_WorldButtons;
        [SerializeField] TMP_Text m_WorldMessage;
        [SerializeField] Button m_WorldBack;

        [Header("Check")]
        [SerializeField] GameObject m_Check;
        [SerializeField] TMP_Text m_CheckId;
        [SerializeField] TMP_Text m_CheckWorld;
        [SerializeField] TMP_Text m_CheckMessage;
        [SerializeField] Button m_Consent;
        [SerializeField] GameObject m_ConsentTick;
        [SerializeField] Button m_Yes;
        [SerializeField] Button m_Change;

        [SerializeField, Tooltip("Metres in front of the eyes.")] float m_Distance = 0.6f;
        [SerializeField, Tooltip("Metres below eye height.")] float m_Drop = 0.12f;
        [SerializeField, Tooltip("Degrees the visitor may turn away before the panel moves in front again.")] float m_FollowAfter = 50f;
        [SerializeField] int m_MaxLength = 3;

        const string k_HintEmpty = "1 letter and 2 numbers, e.g. P01";
        const string k_HintInvalid = "Not complete yet: 1 letter and 2 numbers, e.g. P01";

        string m_Typed = string.Empty;
        int m_Code;
        bool m_ConsentSigned;
        Transform m_Head;
        float m_Yaw;
        bool m_Placed;

        public bool Shown => m_Panel != null && m_Panel.gameObject.activeSelf;
        public string Typed => m_Typed;
        public string WorldMessage => m_WorldMessage.text;
        public string CheckMessage => m_CheckMessage.text;
        public bool ChoosingWorld => m_World.activeSelf;
        public bool Checking => m_Check.activeSelf;
        public Button OkButton => m_Ok;
        public Button WorldButton(int index) => m_WorldButtons[index];
        public Button ConsentButton => m_Consent;
        public Button StartButton => m_Yes;

        void Awake()
        {
            for (var i = 0; i < m_Keys.Length && i < m_KeyChars.Length; i++)
            {
                var c = m_KeyChars[i];
                m_Keys[i].onClick.AddListener(() => Type(c));
            }

            m_Delete.onClick.AddListener(Delete);
            m_Ok.onClick.AddListener(ShowWorlds);
            for (var i = 0; i < m_WorldButtons.Length; i++)
            {
                var index = i;
                m_WorldButtons[i].onClick.AddListener(() => ChooseWorld(m_Manager.Registry.worlds[index].code));
            }

            m_WorldBack.onClick.AddListener(ShowEntry);
            m_Consent.onClick.AddListener(() => SetConsent(!m_ConsentSigned));
            m_Yes.onClick.AddListener(Confirm);
            m_Change.onClick.AddListener(ShowEntry);
            m_Panel.gameObject.SetActive(true);
            ShowEntry();
        }

        void LateUpdate()
        {
            if (!Shown)
                return;
            if (m_Head == null)
            {
                var camera = Camera.main;
                if (camera == null)
                    return;
                m_Head = camera.transform;
            }

            var yaw = PanelPlacement.Yaw(m_Head);
            if (!m_Placed || Mathf.Abs(Mathf.DeltaAngle(m_Yaw, yaw)) > m_FollowAfter)
            {
                m_Yaw = yaw;
                m_Placed = true;
            }

            PanelPlacement.Place(m_Panel.transform, m_Head, m_Yaw, m_Distance, m_Drop);
        }

        public void Type(char c)
        {
            // First a letter, then numbers: other keys do nothing at that position.
            if (m_Typed.Length >= m_MaxLength || (m_Typed.Length == 0) != char.IsLetter(c))
                return;
            m_Typed += char.ToUpperInvariant(c);
            Refresh();
        }

        public void Delete()
        {
            if (m_Typed.Length == 0)
                return;
            m_Typed = m_Typed.Substring(0, m_Typed.Length - 1);
            Refresh();
        }

        void Refresh()
        {
            var valid = ParticipantSession.IsValid(m_Typed);
            m_Display.text = m_Typed.Length > 0 ? m_Typed : "_ _ _";
            m_Hint.text = m_Typed.Length == 0 || valid ? k_HintEmpty : k_HintInvalid;
            m_Ok.interactable = valid;
        }

        void ShowOnly(GameObject step)
        {
            m_Entry.SetActive(step == m_Entry);
            m_World.SetActive(step == m_World);
            m_Check.SetActive(step == m_Check);
        }

        void ShowEntry()
        {
            ShowOnly(m_Entry);
            Refresh();
        }

        void ShowWorlds()
        {
            if (!ParticipantSession.IsValid(m_Typed))
                return;
            m_WorldMessage.text = string.Empty;
            ShowOnly(m_World);
        }

        /// <summary>A world code was pressed: on to the check screen, or a message if that world cannot be used.</summary>
        public void ChooseWorld(int code)
        {
            var world = m_Manager.Registry.Choose(code, out var message);
            m_WorldMessage.text = message;
            if (world == null)
                return;
            m_Code = code;
            m_CheckId.text = m_Typed;
            m_CheckWorld.text = $"World {world.code}: {world.fragranceName}";
            m_CheckMessage.text = string.Empty;
            SetConsent(false);
            ShowOnly(m_Check);
        }

        void SetConsent(bool signed)
        {
            m_ConsentSigned = signed;
            m_ConsentTick.SetActive(signed);
            m_Yes.interactable = signed;
        }

        /// <summary>Starts the visit; the panel closes and the showroom comes in.</summary>
        void Confirm()
        {
            if (!m_Manager.Begin(m_Typed, m_Code, m_ConsentSigned, out var message))
            {
                m_CheckMessage.text = message;
                return;
            }

            m_Panel.gameObject.SetActive(false);
        }
    }
}
