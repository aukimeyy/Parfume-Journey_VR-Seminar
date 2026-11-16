using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Essence
{
    /// <summary>
    /// Appends one JSON object per line to events_&lt;session&gt;.jsonl. It writes nothing until
    /// <see cref="Begin"/> is called, which only happens after consent.
    /// </summary>
    public class InteractionEventLogger
    {
        readonly string m_Directory;
        string m_SessionId;
        DateTime m_StartUtc;

        public InteractionEventLogger(string directory)
        {
            m_Directory = directory;
        }

        public bool Enabled { get; private set; }
        public int WriteErrors { get; private set; }
        public int EventCount { get; private set; }
        public string FilePath { get; private set; }

        /// <summary>Starts the log file for a consenting session.</summary>
        public void Begin(string sessionId, DateTime startUtc)
        {
            m_SessionId = sessionId;
            m_StartUtc = startUtc;
            FilePath = Path.Combine(m_Directory, $"events_{sessionId}.jsonl");
            Enabled = true;
            WriteErrors = 0;
            EventCount = 0;
        }

        /// <summary>Stops logging. Later calls to <see cref="Log"/> are ignored.</summary>
        public void End()
        {
            Enabled = false;
        }

        /// <summary>Records one event. Does nothing when logging is not enabled.</summary>
        public void Log(string eventName, string detail = "", string state = "")
        {
            if (!Enabled)
                return;

            var now = DateTime.UtcNow;
            var line = new StringBuilder(160);
            line.Append("{\"session_id\":").Append(Quote(m_SessionId));
            line.Append(",\"t_utc\":").Append(Quote(now.ToString("o", CultureInfo.InvariantCulture)));
            line.Append(",\"t_s\":").Append((now - m_StartUtc).TotalSeconds.ToString("F2", CultureInfo.InvariantCulture));
            line.Append(",\"event\":").Append(Quote(eventName));
            line.Append(",\"detail\":").Append(Quote(detail));
            line.Append(",\"state\":").Append(Quote(state));
            line.Append("}\n");

            try
            {
                Directory.CreateDirectory(m_Directory);
                File.AppendAllText(FilePath, line.ToString(), Encoding.UTF8);
                EventCount++;
            }
            catch (Exception exception)
            {
                WriteErrors++;
                Debug.LogWarning($"[ESSENCE] Could not write study event '{eventName}': {exception.Message}");
            }
        }

        static string Quote(string value)
        {
            var text = new StringBuilder("\"");
            foreach (var c in value ?? string.Empty)
            {
                switch (c)
                {
                    case '"': text.Append("\\\""); break;
                    case '\\': text.Append("\\\\"); break;
                    case '\n': text.Append("\\n"); break;
                    case '\r': text.Append("\\r"); break;
                    case '\t': text.Append("\\t"); break;
                    default:
                        if (c < ' ') text.Append("\\u").Append(((int)c).ToString("x4"));
                        else text.Append(c);
                        break;
                }
            }

            return text.Append('"').ToString();
        }
    }

    /// <summary>One row of sessions.csv. See Docs/DataDictionary.md for the meaning of every field.</summary>
    public class SessionSummary
    {
        public string session_id = string.Empty;
        public string study_id = string.Empty;
        public string app_version = string.Empty;
        public string condition = string.Empty;
        public string consent = string.Empty;
        public string started_utc = string.Empty;
        public string ended_utc = string.Empty;
        public float duration_s;
        public string completion_status = string.Empty;
        public string perfume_recipe = string.Empty;
        public string perfume_name = string.Empty;
        public string presented_space = string.Empty;
        public float time_in_presentation_s;
        public float time_at_display_s;
        public float head_dwell_on_product_s;
        public int bottle_grabs;
        public int ingredient_interactions;
        public int info_point_activations;
        public int interruptions;
        public int event_count;
        public int write_errors;
    }

    /// <summary>Writes session summaries as CSV and reads back which session ids already exist.</summary>
    public static class SessionSummaryExporter
    {
        public const string FileName = "sessions.csv";

        public static readonly string[] Columns =
        {
            "session_id", "study_id", "app_version", "condition", "consent", "started_utc", "ended_utc", "duration_s",
            "completion_status", "perfume_recipe", "perfume_name", "presented_space", "time_in_presentation_s",
            "time_at_display_s", "head_dwell_on_product_s", "bottle_grabs", "ingredient_interactions",
            "info_point_activations", "interruptions", "event_count", "write_errors",
        };

        public static string Header => string.Join(",", Columns);

        public static string ToRow(SessionSummary s)
        {
            var values = new[]
            {
                Escape(s.session_id), Escape(s.study_id), Escape(s.app_version), Escape(s.condition), Escape(s.consent),
                Escape(s.started_utc), Escape(s.ended_utc), Number(s.duration_s), Escape(s.completion_status),
                Escape(s.perfume_recipe), Escape(s.perfume_name), Escape(s.presented_space), Number(s.time_in_presentation_s),
                Number(s.time_at_display_s), Number(s.head_dwell_on_product_s), s.bottle_grabs.ToString(CultureInfo.InvariantCulture),
                s.ingredient_interactions.ToString(CultureInfo.InvariantCulture), s.info_point_activations.ToString(CultureInfo.InvariantCulture),
                s.interruptions.ToString(CultureInfo.InvariantCulture), s.event_count.ToString(CultureInfo.InvariantCulture),
                s.write_errors.ToString(CultureInfo.InvariantCulture),
            };
            return string.Join(",", values);
        }

        /// <summary>
        /// Appends the summary to sessions.csv. If that file has a different header (older app version),
        /// the row goes to a new dated file instead of corrupting the old one.
        /// </summary>
        public static bool Append(string directory, SessionSummary summary, out string writtenPath, out string error)
        {
            writtenPath = Path.Combine(directory, FileName);
            error = string.Empty;
            try
            {
                Directory.CreateDirectory(directory);
                if (File.Exists(writtenPath))
                {
                    using (var reader = new StreamReader(writtenPath))
                    {
                        if (reader.ReadLine() != Header)
                            writtenPath = Path.Combine(directory, $"sessions_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv");
                    }
                }

                if (!File.Exists(writtenPath))
                    File.WriteAllText(writtenPath, Header + "\n", Encoding.UTF8);
                File.AppendAllText(writtenPath, ToRow(summary) + "\n", Encoding.UTF8);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                Debug.LogWarning("[ESSENCE] Could not write the session summary: " + exception.Message);
                return false;
            }
        }

        /// <summary>Session ids already used in this folder (from summaries and event files).</summary>
        public static HashSet<string> ExistingSessionIds(string directory)
        {
            var ids = new HashSet<string>();
            try
            {
                if (!Directory.Exists(directory))
                    return ids;

                foreach (var file in Directory.GetFiles(directory, "events_*.jsonl"))
                    ids.Add(Path.GetFileNameWithoutExtension(file).Substring("events_".Length));

                foreach (var file in Directory.GetFiles(directory, "sessions*.csv"))
                {
                    var lines = File.ReadAllLines(file);
                    for (var i = 1; i < lines.Length; i++)
                    {
                        var comma = lines[i].IndexOf(',');
                        if (comma > 0)
                            ids.Add(lines[i].Substring(0, comma).Trim('"'));
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[ESSENCE] Could not read existing session ids: " + exception.Message);
            }

            return ids;
        }

        static string Number(float value) => value.ToString("F2", CultureInfo.InvariantCulture);

        static string Escape(string value)
        {
            value = value ?? string.Empty;
            return value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
        }
    }

    /// <summary>
    /// Decides the presentation condition for the next consenting participant and remembers the count
    /// on disk, so alternation stays balanced across app restarts.
    /// </summary>
    public class ExperimentConditionController
    {
        const string k_StateFile = "assignment_state.txt";
        readonly string m_Directory;
        readonly System.Random m_Random;

        public ExperimentConditionController(string directory, int? seed = null)
        {
            m_Directory = directory;
            m_Random = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
        }

        /// <summary>Number of participants assigned so far (consenting sessions only).</summary>
        public int AssignedCount
        {
            get
            {
                try
                {
                    var path = Path.Combine(m_Directory, k_StateFile);
                    return File.Exists(path) && int.TryParse(File.ReadAllText(path).Trim(), out var count) ? count : 0;
                }
                catch (Exception)
                {
                    return 0;
                }
            }
        }

        /// <summary>The condition the next participant would get. Does not change the count.</summary>
        public StudyCondition Peek(ConditionAssignment mode)
        {
            switch (mode)
            {
                case ConditionAssignment.AlwaysNeutral: return StudyCondition.NeutralPresentation;
                case ConditionAssignment.AlwaysImmersive: return StudyCondition.ImmersiveStorytelling;
                case ConditionAssignment.Random:
                    return m_Random.Next(2) == 0 ? StudyCondition.NeutralPresentation : StudyCondition.ImmersiveStorytelling;
                default:
                    return AssignedCount % 2 == 0 ? StudyCondition.NeutralPresentation : StudyCondition.ImmersiveStorytelling;
            }
        }

        /// <summary>Records that a participant was assigned. Call once per consenting session.</summary>
        public void Commit()
        {
            try
            {
                Directory.CreateDirectory(m_Directory);
                File.WriteAllText(Path.Combine(m_Directory, k_StateFile), (AssignedCount + 1).ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[ESSENCE] Could not save the assignment count: " + exception.Message);
            }
        }
    }
}
