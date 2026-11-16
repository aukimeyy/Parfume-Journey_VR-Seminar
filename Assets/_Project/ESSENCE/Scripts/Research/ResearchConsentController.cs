using System;
using TMPro;
using UnityEngine;

namespace Essence
{
    /// <summary>
    /// The consent gate of Research Mode. It only shows text and reports the answer; whether anything
    /// is recorded is decided by the flow, which starts the session only after <see cref="Agree"/>.
    /// Showing this screen does not by itself satisfy institutional or GDPR requirements.
    /// </summary>
    public class ResearchConsentController : MonoBehaviour
    {
        [SerializeField] GameObject m_Root;
        [SerializeField] TMP_Text m_Title;
        [SerializeField] TMP_Text m_Body;
        [SerializeField] TMP_Text m_SessionLabel;

        public event Action ConsentGiven;
        public event Action ConsentDeclined;

        public bool IsShowing => m_Root != null && m_Root.activeSelf;

        public void Show(StudyConfiguration config, string sessionId)
        {
            if (m_Title != null) m_Title.text = config != null ? config.consentTitle : "Research session";
            if (m_Body != null) m_Body.text = config != null ? config.consentBody : string.Empty;
            if (m_SessionLabel != null) m_SessionLabel.text = "Session code  " + sessionId;
            if (m_Root != null) m_Root.SetActive(true);
        }

        public void Hide()
        {
            if (m_Root != null) m_Root.SetActive(false);
        }

        /// <summary>The "I agree" button.</summary>
        public void Agree()
        {
            Hide();
            ConsentGiven?.Invoke();
        }

        /// <summary>The "I do not agree" button.</summary>
        public void Decline()
        {
            Hide();
            ConsentDeclined?.Invoke();
        }
    }
}
