using System;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// Connects the bottles to the room. Picking one up enters its world (or, for a profile without a
    /// world, colours the room); holding it moves on to the heart and base layers after the profile's
    /// layer times. When the bottle is back on its place, put there or floated back after a drop, the
    /// room returns to the entrance. Picking up another bottle switches to that perfume.
    /// </summary>
    public class PerfumeSession : MonoBehaviour
    {
        [SerializeField] MoodController m_Mood;
        [SerializeField] PerfumeWorldManager m_Worlds;
        [SerializeField] MoodInfoPanel m_Panel;
        [SerializeField] PerfumeBottle[] m_Bottles;

        PerfumeBottle m_Active;
        float m_HoldSeconds;
        int m_Layer = -1;

        public PerfumeBottle Active => m_Active;
        public int Layer => m_Layer;
        public float HoldSeconds => m_HoldSeconds;
        public PerfumeBottle[] Bottles => m_Bottles;

        /// <summary>(event, bottle, layer, hold seconds) for grab, release, return, spray and layerChange.</summary>
        public event Action<string, PerfumeBottle, int, float> Logged;

        void Start()
        {
            if (m_Panel != null)
                m_Panel.ShowIdle();
        }

        public void OnHovered(PerfumeBottle bottle)
        {
            if (m_Worlds != null && bottle != null && bottle.Profile != null && m_Active == null)
                m_Worlds.Preload(bottle.Profile);
        }

        public void OnGrabbed(PerfumeBottle bottle)
        {
            if (bottle == null || bottle.Profile == null)
                return;

            var switching = m_Active != null && m_Active != bottle;
            m_Active = bottle;
            m_HoldSeconds = 0f;
            m_Layer = -1;
            Logged?.Invoke("grab", bottle, 0, 0f);
            ShowLayer(0);
            if (bottle.Profile.HasWorld && m_Worlds != null)
                m_Worlds.Enter(bottle.Profile);
            else if (switching && m_Worlds != null)
                m_Worlds.Exit();
        }

        /// <summary>The hand let go. The world stays until the bottle is home again.</summary>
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
        }

        /// <summary>The bottle is seated on its place again (put back, or floated back after a drop).</summary>
        public void OnReturnedHome(PerfumeBottle bottle)
        {
            if (bottle != m_Active || bottle.IsHeld)
                return;

            Logged?.Invoke("return", bottle, m_Layer, m_HoldSeconds);
            m_Active = null;
            m_Layer = -1;
            m_HoldSeconds = 0f;
            if (m_Worlds != null && bottle.Profile.HasWorld)
                m_Worlds.Exit();
            if (m_Mood != null && !bottle.Profile.HasWorld)
                m_Mood.ShowNeutral();
            if (m_Panel != null)
                m_Panel.ShowIdle();
        }

        public void OnSprayed(PerfumeBottle bottle, Transform nozzle)
        {
            if (bottle == null || bottle.Profile == null)
                return;

            var layer = bottle == m_Active ? Mathf.Max(0, m_Layer) : 0;
            var inWorld = m_Worlds != null && m_Worlds.Rig != null && m_Worlds.ActiveProfile == bottle.Profile;
            if (inWorld)
                m_Worlds.Rig.Puff(nozzle.position + nozzle.forward * 0.12f, nozzle.forward);
            else if (m_Mood != null)
                m_Mood.Pulse(bottle.Profile.Layer(layer).secondaryColor);
            Logged?.Invoke("spray", bottle, layer, bottle == m_Active ? m_HoldSeconds : 0f);
        }

        void Update()
        {
            if (m_Active == null || !m_Active.IsHeld)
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
            var profile = m_Active.Profile;
            if (profile.HasWorld && m_Worlds != null)
                m_Worlds.SetLayer(layer);
            else if (m_Mood != null)
                m_Mood.SetMood(profile.Layer(layer));
            if (m_Panel != null)
                m_Panel.Show(profile, layer);
            if (changed)
                Logged?.Invoke("layerChange", m_Active, layer, m_HoldSeconds);
        }
    }
}
