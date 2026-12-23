using System;
using System.Globalization;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// A tuning aid for the one-hand press (Phase 6.1), never for participants: while a hand holds a bottle, a few lines
    /// above it show what the press sees (<see cref="OneHandPress"/>): index tracked or not, where its tip is in the box, how
    /// far it went down, how much it bent, what the press waits for, and why the last one did not spray. The same goes to a
    /// file of its own (press_test_&lt;date&gt;.csv in the app's data folder, never into the session file), 20 rows a second
    /// while a bottle is held, so one run on the Quest shows why a press failed. Off unless its GameObject is switched on
    /// (menu 6i).
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class OneHandReadout : MonoBehaviour
    {
        public const string Header = "time,hand,tracked,tip_x_mm,tip_y_mm,tip_z_mm,travel_mm,curl_change,waits_for,presses,sprays,refusal";
        const float k_RowSeconds = 0.05f;

        [SerializeField] TMP_Text m_Text;
        [SerializeField] OneHandPress[] m_Hands;

        readonly StringBuilder m_Lines = new StringBuilder(256);
        Canvas m_Canvas;
        StreamWriter m_File;
        float m_NextRow;
        int m_Presses;

        /// <summary>The test file, once a bottle was held.</summary>
        public string FilePath { get; private set; } = string.Empty;

        void Awake() => m_Canvas = GetComponent<Canvas>();

        void OnDisable()
        {
            m_File?.Dispose();
            m_File = null;
        }

        void LateUpdate()
        {
            PerfumeBottle bottle = null;
            m_Lines.Clear();
            var presses = 0;
            foreach (var hand in m_Hands)
                presses += hand.Presses;
            // A press is written at once, so none falls between two rows.
            var write = presses != m_Presses || Time.time >= m_NextRow;
            m_Presses = presses;
            foreach (var hand in m_Hands)
            {
                if (hand.Bottle == null)
                    continue;
                bottle = hand.Bottle;
                if (m_Lines.Length > 0)
                    m_Lines.Append('\n');
                m_Lines.Append(Lines(hand));
                if (write)
                    Write(hand);
            }

            if (write && bottle != null)
                m_NextRow = Time.time + k_RowSeconds;
            m_Canvas.enabled = bottle != null;
            var head = Camera.main;
            if (bottle == null || head == null)
                return;
            m_Text.text = m_Lines.ToString();
            var pose = IngredientCard.Place(bottle.transform.position, head.transform.position, 0.3f, 0.03f);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        static string Side(OneHandPress hand) => hand.Hand != null && hand.Hand.name.Contains("Left") ? "L" : "R";

        static bool IsTracked(OneHandPress hand) => hand.WaitsFor != OneHandPress.Wait.TrackedIndex;

        static string Lines(OneHandPress hand)
        {
            var tip = hand.TipInBottle * 1000f;
            return string.Format(CultureInfo.InvariantCulture,
                "{0} index {1}  tip {2:0} {3:0} {4:0} mm\ndown {5:0.0} mm  bent {6:0.00}  waits: {7}\n{8} presses, {9} sprays  last: {10}",
                Side(hand), IsTracked(hand) ? "seen" : "LOST", tip.x, tip.y, tip.z, hand.Travel * 1000f, hand.CurlChange, hand.WaitsFor,
                hand.Presses, hand.Sprays, hand.LastRefusal);
        }

        /// <summary>One row of the test file.</summary>
        public static string Row(float time, OneHandPress hand)
        {
            var tip = hand.TipInBottle * 1000f;
            return string.Format(CultureInfo.InvariantCulture, "{0:F3},{1},{2},{3:F1},{4:F1},{5:F1},{6:F1},{7:F3},{8},{9},{10},{11}",
                time, Side(hand), IsTracked(hand) ? 1 : 0, tip.x, tip.y, tip.z, hand.Travel * 1000f, hand.CurlChange, hand.WaitsFor,
                hand.Presses, hand.Sprays, hand.LastRefusal);
        }

        void Write(OneHandPress hand)
        {
            try
            {
                if (m_File == null)
                {
                    var folder = string.IsNullOrEmpty(SessionLogger.Folder) ? Application.persistentDataPath : SessionLogger.Folder;
                    Directory.CreateDirectory(folder);
                    FilePath = Path.Combine(folder, $"press_test_{DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)}.csv");
                    m_File = new StreamWriter(FilePath, append: true) { AutoFlush = true, NewLine = "\n" };
                    m_File.WriteLine(Header);
                }

                m_File.WriteLine(Row(Time.time, hand));
            }
            catch (IOException error)
            {
                Debug.LogWarning($"[Perfume] The press test file could not be written: {error.Message}");
                enabled = false;
            }
        }
    }
}
