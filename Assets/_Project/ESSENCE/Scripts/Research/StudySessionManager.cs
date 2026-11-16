using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Essence
{
    /// <summary>
    /// Owns one research session: the pseudonymous id, the assigned condition, the event log and the
    /// summary row. Nothing is written to disk before <see cref="BeginSession"/>, which the flow only
    /// calls after the participant has agreed on the consent screen.
    /// </summary>
    public class StudySessionManager : MonoBehaviour
    {
        [SerializeField] StudyConfiguration m_Config;
        [SerializeField] ProductAttentionTracker m_Attention;

        InteractionEventLogger m_Logger;
        ExperimentConditionController m_Conditions;
        SessionSummary m_Summary;
        DateTime m_StartUtc;
        float m_PresentationStart = -1f;
        float m_PresentationSeconds;

        public StudyConfiguration Config => m_Config;
        public bool SessionActive { get; private set; }
        public string SessionId { get; private set; } = string.Empty;
        public StudyCondition Condition { get; private set; }
        public string LastSummaryPath { get; private set; } = string.Empty;

        /// <summary>Folder that receives the study files.</summary>
        public string DataDirectory =>
            Path.Combine(Application.persistentDataPath, m_Config != null ? m_Config.dataFolderName : "EssenceStudy");

        /// <summary>
        /// Picks a fresh session id and the condition for the next participant. Nothing is stored yet,
        /// so a participant who declines leaves no trace.
        /// </summary>
        public string PrepareSession()
        {
            m_Conditions = new ExperimentConditionController(DataDirectory);
            Condition = m_Conditions.Peek(m_Config != null ? m_Config.assignment : ConditionAssignment.Alternate);

            var existing = SessionSummaryExporter.ExistingSessionIds(DataDirectory);
            var random = new System.Random();
            do
            {
                SessionId = $"S{DateTime.UtcNow:yyMMdd}-{random.Next(0, 0xFFFF):X4}";
            }
            while (existing.Contains(SessionId));

            return SessionId;
        }

        /// <summary>Starts recording. Only call this after consent was given.</summary>
        public void BeginSession(CreatedPerfume perfume)
        {
            if (string.IsNullOrEmpty(SessionId))
                PrepareSession();

            m_StartUtc = DateTime.UtcNow;
            m_PresentationStart = -1f;
            m_PresentationSeconds = 0f;
            m_Logger = new InteractionEventLogger(DataDirectory);
            m_Logger.Begin(SessionId, m_StartUtc);
            m_Conditions.Commit();

            m_Summary = new SessionSummary
            {
                session_id = SessionId,
                study_id = m_Config != null ? m_Config.studyId : string.Empty,
                app_version = Application.version,
                condition = Condition.ToString(),
                consent = "given",
                started_utc = m_StartUtc.ToString("o", CultureInfo.InvariantCulture),
                perfume_recipe = perfume != null ? perfume.Recipe.ToId() : string.Empty,
                perfume_name = perfume != null ? perfume.Name : string.Empty,
            };

            SessionActive = true;
            Log("session_started", Condition.ToString());
        }

        /// <summary>Writes an event if a consenting session is running; otherwise does nothing.</summary>
        public void Log(string eventName, string detail = "", string state = "")
        {
            if (SessionActive && m_Logger != null)
                m_Logger.Log(eventName, detail, state);
        }

        public void CountBottleGrab()
        {
            if (!SessionActive) return;
            m_Summary.bottle_grabs++;
            Log("bottle_grabbed");
        }

        public void CountIngredientInteraction(string noteId)
        {
            if (!SessionActive) return;
            m_Summary.ingredient_interactions++;
            Log("ingredient_picked_up", noteId);
        }

        public void CountInfoPoint(string noteId)
        {
            if (!SessionActive) return;
            m_Summary.info_point_activations++;
            Log("info_point_activated", noteId);
        }

        /// <summary>The participant arrived in the presentation space (neutral studio or fragrance world).</summary>
        public void PresentationStarted(string spaceId, Transform display)
        {
            if (!SessionActive) return;
            m_Summary.presented_space = spaceId;
            m_PresentationStart = Time.realtimeSinceStartup;
            if (m_Attention != null && m_Config != null && m_Config.measureHeadDirectionDwell)
                m_Attention.Begin(display, m_Config.dwellAngleDegrees, m_Config.displayRadiusMeters);
            Log("presentation_started", spaceId);
        }

        /// <summary>Closes the session and writes its summary row. Safe to call when no session runs.</summary>
        public void EndSession(string completionStatus)
        {
            if (!SessionActive)
                return;

            if (m_PresentationStart >= 0f)
                m_PresentationSeconds += Time.realtimeSinceStartup - m_PresentationStart;
            m_PresentationStart = -1f;

            if (m_Attention != null)
            {
                m_Attention.Stop();
                m_Summary.head_dwell_on_product_s = m_Attention.HeadDwellSeconds;
                m_Summary.time_at_display_s = m_Attention.AtDisplaySeconds;
            }

            var endUtc = DateTime.UtcNow;
            Log("session_ended", completionStatus);
            m_Summary.ended_utc = endUtc.ToString("o", CultureInfo.InvariantCulture);
            m_Summary.duration_s = (float)(endUtc - m_StartUtc).TotalSeconds;
            m_Summary.completion_status = completionStatus;
            m_Summary.time_in_presentation_s = m_PresentationSeconds;
            m_Summary.event_count = m_Logger.EventCount;
            m_Summary.write_errors = m_Logger.WriteErrors;

            if (SessionSummaryExporter.Append(DataDirectory, m_Summary, out var path, out _))
                LastSummaryPath = path;

            m_Logger.End();
            SessionActive = false;
        }

        /// <summary>Forgets the prepared id so the next participant gets a new one.</summary>
        public void ClearSession()
        {
            EndSession("aborted");
            SessionId = string.Empty;
            Condition = StudyCondition.None;
        }

        void OnApplicationPause(bool paused)
        {
            if (!SessionActive)
                return;

            // Taking the headset off pauses the app. Count it and keep the session open.
            if (paused)
                m_Summary.interruptions++;
            Log(paused ? "app_paused" : "app_resumed");
        }

        void OnApplicationQuit()
        {
            EndSession("aborted");
        }
    }
}
