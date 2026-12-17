using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Perfume
{
    /// <summary>
    /// The first thing in the headset: a panel with an on-screen keypad where the participant (or the
    /// researcher) enters the personal ID from the pre-survey. The bottles stay hidden until the ID is
    /// entered and confirmed, so nothing is logged without an ID. Point with the controller's ray and
    /// pull the trigger, or touch a key with a finger.
    /// </summary>
    public class ParticipantIdPanel : MonoBehaviour
    {
        [SerializeField] PerfumeSession m_Session;
        [SerializeField] CanvasGroup m_Panel;

        [Header("Entry")]
        [SerializeField] GameObject m_Entry;
        [SerializeField] TMP_Text m_Display;
        [SerializeField] TMP_Text m_Hint;
        [SerializeField] Button[] m_Keys;
        [SerializeField, Tooltip("The character each key in Keys types, in the same order.")] string m_KeyChars = "";
        [SerializeField] Button m_Delete;
        [SerializeField] Button m_Ok;

        [Header("Check")]
        [SerializeField] GameObject m_Check;
        [SerializeField] TMP_Text m_CheckId;
        [SerializeField] Button m_Yes;
        [SerializeField] Button m_Change;

        [SerializeField, Tooltip("Metres in front of the eyes.")] float m_Distance = 0.6f;
        [SerializeField, Tooltip("Metres below eye height.")] float m_Drop = 0.12f;
        [SerializeField, Tooltip("Degrees the visitor may turn away before the panel moves in front again.")] float m_FollowAfter = 50f;
        [SerializeField] int m_MaxLength = 3;

        const string k_HintEmpty = "1 letter and 2 numbers, e.g. P01";
        const string k_HintInvalid = "Not complete yet: 1 letter and 2 numbers, e.g. P01";

        string m_Typed = string.Empty;
        Transform m_Head;
        float m_Yaw;
        bool m_Placed;

        public bool Shown => m_Panel != null && m_Panel.gameObject.activeSelf;
        public string Typed => m_Typed;

        void Awake()
        {
            for (var i = 0; i < m_Keys.Length && i < m_KeyChars.Length; i++)
            {
                var c = m_KeyChars[i];
                m_Keys[i].onClick.AddListener(() => Type(c));
            }

            m_Delete.onClick.AddListener(Delete);
            m_Ok.onClick.AddListener(ShowCheck);
            m_Yes.onClick.AddListener(Confirm);
            m_Change.onClick.AddListener(ShowEntry);
        }

        IEnumerator Start()
        {
            ParticipantSession.Reset();
            m_Panel.gameObject.SetActive(true);
            ShowEntry();
            // The bottles hide after their own set-up, so they cannot be picked up before the ID is in.
            yield return null;
            if (!ParticipantSession.HasId)
                SetBottlesShown(false);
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

            var yaw = HeadYaw();
            if (!m_Placed || Mathf.Abs(Mathf.DeltaAngle(m_Yaw, yaw)) > m_FollowAfter)
            {
                m_Yaw = yaw;
                m_Placed = true;
            }

            var direction = Quaternion.Euler(0f, m_Yaw, 0f) * Vector3.forward;
            var position = m_Head.position + direction * m_Distance + Vector3.down * m_Drop;
            m_Panel.transform.SetPositionAndRotation(position, Quaternion.LookRotation(position - m_Head.position, Vector3.up));
        }

        float HeadYaw()
        {
            var f = m_Head.forward;
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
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

        void ShowEntry()
        {
            m_Entry.SetActive(true);
            m_Check.SetActive(false);
            Refresh();
        }

        void ShowCheck()
        {
            if (!ParticipantSession.IsValid(m_Typed))
                return;
            m_CheckId.text = m_Typed;
            m_Entry.SetActive(false);
            m_Check.SetActive(true);
        }

        /// <summary>Starts the session with the typed ID; the panel closes and the bottles appear.</summary>
        public void Confirm()
        {
            if (!ParticipantSession.Begin(m_Typed))
            {
                ShowEntry();
                return;
            }

            m_Panel.gameObject.SetActive(false);
            SetBottlesShown(true);
        }

        /// <summary>Types an ID and confirms it in one call (play-mode tests).</summary>
        public bool Submit(string id)
        {
            m_Typed = (id ?? string.Empty).ToUpperInvariant();
            Confirm();
            return ParticipantSession.HasId;
        }

        void SetBottlesShown(bool shown)
        {
            if (m_Session == null || m_Session.Bottles == null)
                return;
            foreach (var bottle in m_Session.Bottles)
            {
                if (bottle != null)
                    bottle.SetShown(shown);
            }
        }
    }
}
