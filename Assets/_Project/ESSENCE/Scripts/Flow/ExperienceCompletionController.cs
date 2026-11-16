using TMPro;
using UnityEngine;

namespace Essence
{
    /// <summary>
    /// The control panel in the presentation space: Return, Finish, and the final "complete" state with
    /// Restart. In Research Mode it also runs the standardised evaluation window.
    /// </summary>
    public class ExperienceCompletionController : MonoBehaviour
    {
        [SerializeField] GameObject m_Root;
        [SerializeField] TMP_Text m_Title;
        [SerializeField] TMP_Text m_Body;
        [SerializeField] GameObject m_ReturnButton;
        [SerializeField] GameObject m_FinishButton;
        [SerializeField] GameObject m_RestartButton;
        [SerializeField] TMP_Text m_RestartLabel;

        float m_MinimumSeconds;
        float m_WindowSeconds;
        float m_Elapsed;
        bool m_Timing;
        bool m_WindowAnnounced;

        /// <summary>Demo Mode: free exploration with Return and Finish.</summary>
        public void ShowDemoControls(string perfumeName)
        {
            m_Timing = false;
            Set("Explore", $"Look around the world of {perfumeName}. Pick up the bottle, or select a stand to learn about a note.", true, true, false);
        }

        /// <summary>Research Mode: Finish appears after the minimum time; a prompt appears when the window ends.</summary>
        public void ShowResearchControls(float minimumSeconds, float windowSeconds)
        {
            m_MinimumSeconds = minimumSeconds;
            m_WindowSeconds = windowSeconds;
            m_Elapsed = 0f;
            m_Timing = true;
            m_WindowAnnounced = false;
            Set("Examine the perfume", "Take your time. Pick up the bottle, read its card and select the stands to learn about its notes.", false, minimumSeconds <= 0f, false);
        }

        /// <summary>The final state.</summary>
        public void ShowComplete(bool research, string sessionId)
        {
            m_Timing = false;
            if (research)
            {
                Set("Session complete", $"Thank you. Please take off the headset and tell the researcher your session code:\n\n<b>{sessionId}</b>", false, false, true);
                if (m_RestartLabel != null) m_RestartLabel.text = "Next participant";
            }
            else
            {
                Set("Thank you", "You have completed ESSENCE. You can create another fragrance at any time.", false, false, true);
                if (m_RestartLabel != null) m_RestartLabel.text = "Start again";
            }
        }

        public void Hide()
        {
            m_Timing = false;
            if (m_Root != null) m_Root.SetActive(false);
        }

        void Update()
        {
            if (!m_Timing)
                return;

            m_Elapsed += Time.unscaledDeltaTime;
            if (m_FinishButton != null && !m_FinishButton.activeSelf && m_Elapsed >= m_MinimumSeconds)
                m_FinishButton.SetActive(true);

            if (!m_WindowAnnounced && m_WindowSeconds > 0f && m_Elapsed >= m_WindowSeconds)
            {
                m_WindowAnnounced = true;
                if (m_Title != null) m_Title.text = "Time is up";
                if (m_Body != null) m_Body.text = "Please press Finish when you are ready.";
            }
        }

        void Set(string title, string body, bool returnButton, bool finishButton, bool restartButton)
        {
            if (m_Root != null) m_Root.SetActive(true);
            if (m_Title != null) m_Title.text = title;
            if (m_Body != null) m_Body.text = body;
            if (m_ReturnButton != null) m_ReturnButton.SetActive(returnButton);
            if (m_FinishButton != null) m_FinishButton.SetActive(finishButton);
            if (m_RestartButton != null) m_RestartButton.SetActive(restartButton);
        }
    }
}
