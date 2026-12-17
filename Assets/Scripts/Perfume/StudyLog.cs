using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// Writes one CSV file per participant: time, event, object and value for everything the session
    /// reports (grab, release, enter, layerChange, rest, leave, return, spray). The file opens only once
    /// the personal ID is confirmed on the start panel and is named after it, e.g.
    /// P01_20261217-143005.csv, in the app's StudyData folder (on the Quest:
    /// /sdcard/Android/data/&lt;app id&gt;/files/StudyData). Each line is written straight away, so a
    /// crash or a removed headset loses nothing.
    /// </summary>
    public class StudyLog : MonoBehaviour
    {
        public const string Folder = "StudyData";
        const string k_Header = "time_s,utc,participant,event,object,value,layer";

        [SerializeField] PerfumeSession m_Session;

        StreamWriter m_Writer;
        float m_Start;

        public string FilePath { get; private set; } = string.Empty;
        public static string Directory => Path.Combine(Application.persistentDataPath, Folder);

        void OnEnable()
        {
            ParticipantSession.Started += Open;
            if (m_Session != null)
                m_Session.Logged += OnSessionLogged;
        }

        void OnDisable()
        {
            ParticipantSession.Started -= Open;
            if (m_Session != null)
                m_Session.Logged -= OnSessionLogged;
            Close();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
                m_Writer?.Flush();
        }

        void Open(string participant)
        {
            Close();
            System.IO.Directory.CreateDirectory(Directory);
            FilePath = Path.Combine(Directory, $"{participant}_{DateTime.Now:yyyyMMdd-HHmmss}.csv");
            m_Writer = new StreamWriter(FilePath, false) { AutoFlush = true };
            m_Writer.WriteLine(k_Header);
            m_Start = Time.realtimeSinceStartup;
            Write("session_start", "", "", -1);
        }

        void OnSessionLogged(string evt, PerfumeBottle bottle, int layer, float holdSeconds)
        {
            var name = bottle != null && bottle.Profile != null ? bottle.Profile.displayName : "";
            Write(evt, name, holdSeconds.ToString("F2", CultureInfo.InvariantCulture), layer);
        }

        /// <summary>Adds a line; ignored until the ID is confirmed.</summary>
        public void Write(string evt, string obj, string value, int layer)
        {
            if (m_Writer == null)
                return;
            var time = (Time.realtimeSinceStartup - m_Start).ToString("F3", CultureInfo.InvariantCulture);
            var utc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
            var layerText = layer >= 0 ? layer.ToString(CultureInfo.InvariantCulture) : "";
            m_Writer.WriteLine(string.Join(",", time, utc, ParticipantSession.Id, Csv(evt), Csv(obj), Csv(value), layerText));
        }

        void Close()
        {
            if (m_Writer == null)
                return;
            Write("session_end", "", "", -1);
            m_Writer.Dispose();
            m_Writer = null;
        }

        static string Csv(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            return text.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + text.Replace("\"", "\"\"") + "\"" : text;
        }
    }
}
