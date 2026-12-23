using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Perfume
{
    /// <summary>
    /// Writes the session's data: one CSV file per visit, named after the participant and the world code
    /// (P07_W2.csv), in the app's data folder (on the Quest: /sdcard/Android/data/&lt;app id&gt;/files). One line per
    /// event with the columns time, event, object, value and detail; what each event means is in Docs/DataDictionary.md.
    /// Lives in Core, so it runs through every scene change. Each line is written straight away, so a crash or a
    /// headset taken off loses nothing. An existing file is never overwritten: a second visit with the same ID
    /// and code becomes P07_W2_2.csv. If the headset's storage fails, the visit goes on and the errors are counted.
    /// </summary>
    public class SessionLogger : MonoBehaviour
    {
        public const string Header = "time,event,object,value,detail";

        [SerializeField] PerfumeSession m_Session;

        readonly Stopwatch m_Clock = new Stopwatch();
        StreamWriter m_Writer;

        /// <summary>Where the files go; the app's data folder unless a test sets another one.</summary>
        public static string Folder { get; set; }
        public string FilePath { get; private set; } = string.Empty;
        public bool IsOpen => m_Writer != null;
        public int WriteErrors { get; private set; }

        void OnEnable()
        {
            m_Session.Logged += OnSessionLogged;
            m_Session.IngredientGrabbed += OnIngredientGrabbed;
        }

        void OnDisable()
        {
            m_Session.Logged -= OnSessionLogged;
            m_Session.IngredientGrabbed -= OnIngredientGrabbed;
            Close("app_closed");
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
                Flush();
        }

        void OnApplicationQuit() => Close("app_closed");

        public static string FileName(string participant, int world, int visit = 1) =>
            string.Format(CultureInfo.InvariantCulture, visit > 1 ? "{0}_W{1}_{2}.csv" : "{0}_W{1}.csv", participant, world, visit);

        /// <summary>One row, always with all five fields: a program that reads the file needs the same number in every row.</summary>
        public static string Line(double seconds, string evt, string obj, string value, string detail = "") =>
            string.Join(",", seconds.ToString("F3", CultureInfo.InvariantCulture), Cell(evt), Cell(obj), Cell(value), Cell(detail));

        static string Cell(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;
            return text.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 ? "\"" + text.Replace("\"", "\"\"") + "\"" : text;
        }

        /// <summary>Starts the file of a visit. False if it cannot be created; the visit must not start then.</summary>
        public bool Open(string participant, int world)
        {
            Close("replaced");
            try
            {
                var folder = string.IsNullOrEmpty(Folder) ? Application.persistentDataPath : Folder;
                Directory.CreateDirectory(folder);
                var visit = 1;
                while (File.Exists(Path.Combine(folder, FileName(participant, world, visit))))
                    visit++;
                FilePath = Path.Combine(folder, FileName(participant, world, visit));
                m_Writer = new StreamWriter(new FileStream(FilePath, FileMode.CreateNew, FileAccess.Write, FileShare.Read)) { AutoFlush = true, NewLine = "\n" };
                m_Writer.WriteLine(Header);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogError($"[Perfume] The session file could not be created: {error.Message}");
                Discard();
                return false;
            }

            WriteErrors = 0;
            m_Clock.Restart();
            return true;
        }

        /// <summary>A file that could not even take its header (the storage is full): closing it may fail as well, and that must not hide the message.</summary>
        void Discard()
        {
            var writer = m_Writer;
            m_Writer = null;
            try
            {
                writer?.Dispose();
            }
            catch (IOException error)
            {
                Debug.LogError($"[Perfume] The session file could not be closed: {error.Message}");
            }
        }

        /// <summary>Adds a line; does nothing while no visit is running.</summary>
        public void Write(string evt, string obj = "", string value = "", string detail = "")
        {
            if (m_Writer == null)
                return;
            try
            {
                m_Writer.WriteLine(Line(m_Clock.Elapsed.TotalSeconds, evt, obj, value, detail));
            }
            catch (IOException error)
            {
                if (WriteErrors++ == 0)
                    Debug.LogError($"[Perfume] A line could not be written to the session file: {error.Message}");
            }
        }

        /// <summary>The moment the visitor smells the paper strip; called by that step once it exists.</summary>
        public void WriteKeyMoment(string what) => Write("key_moment", what);

        /// <summary>One answer of the post-survey.</summary>
        public void WriteAnswer(string question, string answer) => Write("answer", question, answer);

        /// <summary>Writes session_end and closes the file. The reason is "finished" or why the visit stopped early.</summary>
        public void Close(string reason)
        {
            if (m_Writer == null)
                return;
            Write("session_end", "", reason);
            var writer = m_Writer;
            m_Writer = null;
            try
            {
                writer.Dispose();
            }
            catch (IOException error)
            {
                Debug.LogError($"[Perfume] The session file could not be closed: {error.Message}");
            }
        }

        void Flush()
        {
            try
            {
                m_Writer?.Flush();
            }
            catch (IOException)
            {
                WriteErrors++;
            }
        }

        /// <summary>An ingredient: the same grab event as the bottle, with the ingredient's name, no value, and where it was as detail.</summary>
        void OnIngredientGrabbed(string ingredient, string place) => Write("grab", ingredient, "", place);

        void OnSessionLogged(string evt, PerfumeBottle bottle, int layer, float holdSeconds)
        {
            var value = evt == "tone_change" ? PerfumeProfile.LayerName(layer) : holdSeconds.ToString("F2", CultureInfo.InvariantCulture);
            Write(evt, bottle.Profile.displayName, value, evt == "spray" ? bottle.LastSprayMethod.Code() : string.Empty);
        }
    }
}
