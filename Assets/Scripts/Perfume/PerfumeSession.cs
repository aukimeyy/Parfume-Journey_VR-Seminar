using System;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// Connects the bottles to the room. Picking one up starts its top notes; holding it moves on to the
    /// heart and base notes after the profile's layer times; putting it back (or dropping it) returns the
    /// room to neutral. Picking up another bottle blends straight to that perfume's top notes.
    /// </summary>
    public class PerfumeSession : MonoBehaviour
    {
        [SerializeField] MoodController m_Mood;
        [SerializeField] MoodInfoPanel m_Panel;
        [SerializeField] PerfumeBottle[] m_Bottles;

        PerfumeBottle m_Active;
        float m_HoldSeconds;
        int m_Layer = -1;

        public PerfumeBottle Active => m_Active;
        public int Layer => m_Layer;
        public float HoldSeconds => m_HoldSeconds;

        /// <summary>(event, bottle, layer, hold seconds) for grab, release, spray and layerChange.</summary>
        public event Action<string, PerfumeBottle, int, float> Logged;

        void Start()
        {
            if (m_Panel != null)
                m_Panel.ShowIdle();
        }

        public void OnGrabbed(PerfumeBottle bottle)
        {
            if (bottle == null || bottle.Profile == null)
                return;

            m_Active = bottle;
            m_HoldSeconds = 0f;
            m_Layer = -1;
            Logged?.Invoke("grab", bottle, 0, 0f);
            ShowLayer(0);
        }

        public void OnReleased(PerfumeBottle bottle)
        {
            if (bottle != m_Active)
                return;

            Logged?.Invoke("release", bottle, m_Layer, m_HoldSeconds);
            foreach (var other in m_Bottles)
            {
                if (other != null && other != bottle && other.IsHeld)
                {
                    OnGrabbed(other);
                    return;
                }
            }

            m_Active = null;
            m_Layer = -1;
            m_HoldSeconds = 0f;
            if (m_Mood != null)
                m_Mood.ShowNeutral();
            if (m_Panel != null)
                m_Panel.ShowIdle();
        }

        public void OnSprayed(PerfumeBottle bottle)
        {
            if (bottle == null || bottle.Profile == null || m_Mood == null)
                return;

            var layer = bottle == m_Active ? m_Layer : 0;
            m_Mood.Pulse(bottle.Profile.Layer(Mathf.Max(0, layer)).secondaryColor);
            Logged?.Invoke("spray", bottle, layer, bottle == m_Active ? m_HoldSeconds : 0f);
        }

        void Update()
        {
            if (m_Active == null)
                return;

            m_HoldSeconds += Time.deltaTime;
            var times = m_Active.Profile.layerTimes;
            var layer = m_HoldSeconds >= times.baseAfter ? 2 : m_HoldSeconds >= times.heartAfter ? 1 : 0;
            if (layer != m_Layer)
                ShowLayer(layer);
        }

        void ShowLayer(int layer)
        {
            var changed = m_Layer >= 0;
            m_Layer = layer;
            if (m_Mood != null)
                m_Mood.SetMood(m_Active.Profile.Layer(layer));
            if (m_Panel != null)
                m_Panel.Show(m_Active.Profile, layer);
            if (changed)
                Logged?.Invoke("layerChange", m_Active, layer, m_HoldSeconds);
        }
    }
}
