using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// The press of the holding hand's index finger, as plain numbers over time (Phase 6.1): the tip's height along the
    /// bottle and the finger's curl, both seen from the palm, so moving the whole hand changes neither. Ready once the tip
    /// has rested in the box for a moment; then a press is a drop of the height or a rise of the curl that takes between the
    /// shortest and the longest time. The next one counts only after the finger has come back part of the way. Anything
    /// that ends the ready state (tip not tracked, out of the box, cap on) starts it all again. No memory per frame.
    /// </summary>
    public sealed class IndexPressDetector
    {
        struct Sample
        {
            public float Time, Height, Curl;
        }

        /// <summary>Part of a press within which the finger still counts as at its start.</summary>
        const int k_RestSamples = 3;
        const float k_AtStart = 0.2f;

        /// <summary>This part of a press within one short frame is no finger: the tracking jumped.</summary>
        const float k_Jump = 0.8f, k_JumpSeconds = 0.02f;

        readonly HandSettings m_Settings;
        /// <summary>Seconds between two kept samples at least, so the window fits whatever the frame rate.</summary>
        const float k_SampleSeconds = 0.005f;

        readonly Sample[] m_Samples = new Sample[128];
        int m_First, m_Count;
        float m_Since = float.NaN;
        bool m_Spent, m_ByCurl;
        float m_From, m_Deepest;
        Sample m_Last;

        public IndexPressDetector(HandSettings settings) => m_Settings = HandSettings.Or(settings);

        /// <summary>The finger has rested in the box; a press counts now (unless <see cref="IsDown"/>).</summary>
        public bool IsReady { get; private set; }

        /// <summary>Pressed, and the finger has not come back far enough yet.</summary>
        public bool IsDown => m_Spent;

        /// <summary>Metres the tip is below its highest point of the last moments.</summary>
        public float Travel { get; private set; }

        /// <summary>How much more the index is bent than at its straightest in the last moments.</summary>
        public float CurlChange { get; private set; }

        /// <summary>0 at rest, 1 when the press is complete and while the finger stays down.</summary>
        public float Progress { get; private set; }

        public void Reset()
        {
            m_Count = 0;
            m_Since = float.NaN;
            m_Spent = false;
            IsReady = false;
            Travel = CurlChange = Progress = 0f;
        }

        /// <summary>
        /// One frame at <paramref name="now"/>. <paramref name="inPlace"/>: the bottle is held with its cap off and the
        /// tracked index tip is in the box. <paramref name="atNozzle"/>: the tip is low enough to touch the nozzle; higher up
        /// a press is not complete yet. True on the frame a press is complete.
        /// </summary>
        public bool Update(float now, bool inPlace, float height, float curl, bool atNozzle = true)
        {
            if (!inPlace)
            {
                Reset();
                return false;
            }

            if (!float.IsNaN(m_Since) && Jumped(now, height, curl))
                Reset();
            m_Last = new Sample { Time = now, Height = height, Curl = curl };
            if (float.IsNaN(m_Since))
                m_Since = now;
            Add(now, height, curl);
            if (!IsReady)
            {
                if (now - m_Since < m_Settings.readySeconds || !Rested(now))
                    return false;
                IsReady = true;
                // What led here (the finger coming down onto the nozzle) is no part of a press.
                m_Count = 0;
                Add(now, height, curl);
                return false;
            }

            if (m_Spent)
            {
                CameBack(height, curl);
                if (m_Spent)
                    return false;
                m_Count = 0;
                Add(now, height, curl);
            }

            return Pressed(now, height, curl, atNozzle);
        }

        bool Jumped(float now, float height, float curl) => now - m_Last.Time < k_JumpSeconds &&
            (Mathf.Abs(height - m_Last.Height) >= m_Settings.pressTravel * k_Jump || Mathf.Abs(curl - m_Last.Curl) >= m_Settings.pressCurl * k_Jump);

        void Add(float now, float height, float curl)
        {
            if (m_Count > 0 && now - m_Samples[(m_First + m_Count - 1) % m_Samples.Length].Time < k_SampleSeconds)
                return;
            if (m_Count == m_Samples.Length)
            {
                m_First = (m_First + 1) % m_Samples.Length;
                m_Count--;
            }

            m_Samples[(m_First + m_Count) % m_Samples.Length] = new Sample { Time = now, Height = height, Curl = curl };
            m_Count++;
            while (m_Count > 1 && now - m_Samples[m_First].Time > m_Settings.pressMaxSeconds)
            {
                m_First = (m_First + 1) % m_Samples.Length;
                m_Count--;
            }
        }

        /// <summary>The finger lay still for the ready time: neither the tip nor the curl moved by half a press.</summary>
        bool Rested(float now)
        {
            float low = float.PositiveInfinity, high = float.NegativeInfinity, straight = float.PositiveInfinity, bent = float.NegativeInfinity;
            var seen = 0;
            for (var i = 0; i < m_Count; i++)
            {
                var s = m_Samples[(m_First + i) % m_Samples.Length];
                if (now - s.Time > m_Settings.readySeconds)
                    continue;
                seen++;
                low = Mathf.Min(low, s.Height);
                high = Mathf.Max(high, s.Height);
                straight = Mathf.Min(straight, s.Curl);
                bent = Mathf.Max(bent, s.Curl);
            }

            // After a stall only the newest sample is left, and one sample always lies still.
            return seen >= k_RestSamples && high - low <= m_Settings.restTravel && bent - straight <= m_Settings.pressCurl * 0.5f;
        }

        bool Pressed(float now, float height, float curl, bool atNozzle)
        {
            float high = height, straight = curl;
            for (var i = 0; i < m_Count; i++)
            {
                var s = m_Samples[(m_First + i) % m_Samples.Length];
                high = Mathf.Max(high, s.Height);
                straight = Mathf.Min(straight, s.Curl);
            }

            Travel = high - height;
            CurlChange = curl - straight;
            Progress = 0f;
            if (!atNozzle)
                return false;
            Progress = Mathf.Clamp01(Mathf.Max(Travel / m_Settings.pressTravel, CurlChange / m_Settings.pressCurl));
            var down = Travel >= m_Settings.pressTravel;
            if (!down && CurlChange < m_Settings.pressCurl)
                return false;

            // When the finger was last (nearly) at its start: a jump that is over sooner than the shortest press is a
            // tracking glitch.
            var began = now;
            for (var i = m_Count - 1; i >= 0; i--)
            {
                var s = m_Samples[(m_First + i) % m_Samples.Length];
                began = s.Time;
                if (down ? s.Height >= high - m_Settings.pressTravel * k_AtStart : s.Curl <= straight + m_Settings.pressCurl * k_AtStart)
                    break;
            }

            if (now - began < m_Settings.pressMinSeconds)
                return false;
            m_Spent = true;
            m_ByCurl = !down;
            m_From = m_ByCurl ? straight : high;
            m_Deepest = m_ByCurl ? curl : height;
            Progress = 1f;
            return true;
        }

        void CameBack(float height, float curl)
        {
            var now = m_ByCurl ? curl : height;
            m_Deepest = m_ByCurl ? Mathf.Max(m_Deepest, now) : Mathf.Min(m_Deepest, now);
            var back = Mathf.Clamp01((now - m_Deepest) / (m_From - m_Deepest));
            Travel = m_ByCurl ? 0f : m_From - height;
            CurlChange = m_ByCurl ? curl - m_From : 0f;
            Progress = 1f - back;
            if (back >= m_Settings.comeBack)
                m_Spent = false;
        }
    }
}
