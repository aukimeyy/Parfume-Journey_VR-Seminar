using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume
{
    /// <summary>
    /// Connects the bottles to the room. Picking one up offers to enter its world (the menu's Enter
    /// button calls <see cref="Enter"/>); inside, the side panel picks the top, heart or base tone
    /// (<see cref="ChooseLayer"/>) and the back button is the only way out (<see cref="Leave"/>).
    /// Putting the bottle down in a world rests it on the rock in front of the visitor, and the world
    /// stays; once the entrance is showing again the bottle floats to its place on the table. While a
    /// world shows, the other bottles are hidden. A profile without a world colours the room instead.
    /// </summary>
    public class PerfumeSession : MonoBehaviour
    {
        [SerializeField] MoodController m_Mood;
        [SerializeField] PerfumeWorldManager m_Worlds;
        [SerializeField] MoodInfoPanel m_Panel;
        [SerializeField] PerfumeBottle[] m_Bottles;
        [SerializeField, Tooltip("Socket on the worlds' rock, in front of the start point, where the bottle rests; live only inside a world.")]
        XRSocketInteractor m_WorldReturn;

        PerfumeBottle m_Active;
        float m_HoldSeconds;
        int m_Layer = -1;
        bool m_Entered;
        Coroutine m_BackToTable;

        public PerfumeBottle Active => m_Active;
        public int Layer => m_Layer;
        /// <summary>The visitor pressed Enter for the active bottle and has not gone back yet.</summary>
        public bool Entered => m_Entered;
        public float HoldSeconds => m_HoldSeconds;
        public PerfumeBottle[] Bottles => m_Bottles;
        public PerfumeWorldManager Worlds => m_Worlds;
        public XRSocketInteractor WorldReturn => m_WorldReturn;

        /// <summary>(event, bottle, layer, hold seconds) for grab, release, enter, layerChange, rest, leave, return and spray.</summary>
        public event Action<string, PerfumeBottle, int, float> Logged;

        void Start()
        {
            SetWorldReturn(false);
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
            if (bottle == null || bottle.Profile == null || (m_Entered && bottle != m_Active))
                return;

            if (bottle != m_Active)
            {
                m_Active = bottle;
                m_HoldSeconds = 0f;
                m_Layer = -1;
            }

            Logged?.Invoke("grab", bottle, Mathf.Max(0, m_Layer), m_HoldSeconds);
        }

        /// <summary>The hand let go. Inside a world the bottle floats to the rock; outside, to the table.</summary>
        public void OnReleased(PerfumeBottle bottle)
        {
            if (bottle != m_Active)
                return;
            Logged?.Invoke("release", bottle, m_Layer, m_HoldSeconds);
            if (!m_Entered)
                TakeOverHeldBottle(bottle);
        }

        /// <summary>When the active bottle is put down, a bottle still in the other hand becomes the active one.</summary>
        void TakeOverHeldBottle(PerfumeBottle putDown)
        {
            foreach (var other in m_Bottles)
            {
                if (other != null && other != putDown && other.IsHeld)
                {
                    OnGrabbed(other);
                    return;
                }
            }
        }

        /// <summary>The bottle is seated: on the world's rock (the world stays) or on its table place.</summary>
        public void OnReturnedHome(PerfumeBottle bottle)
        {
            if (bottle != m_Active || bottle.IsHeld)
                return;

            if (m_Entered)
                Logged?.Invoke("rest", bottle, m_Layer, m_HoldSeconds);
            else if (bottle.IsHome)
            {
                // Set straight back on its riser (before the release reached the session): hand over too.
                ClearActive();
                TakeOverHeldBottle(bottle);
            }
        }

        /// <summary>Enter button: steps into the held bottle's world, starting on the top tone.</summary>
        public void Enter()
        {
            if (m_Active == null || m_Entered)
                return;
            if (m_Worlds != null && m_Worlds.Current != PerfumeWorldManager.State.Entrance)
                return;

            if (m_BackToTable != null)
            {
                StopCoroutine(m_BackToTable);
                m_BackToTable = null;
            }

            m_Entered = true;
            Logged?.Invoke("enter", m_Active, 0, m_HoldSeconds);
            var profile = m_Active.Profile;
            m_Layer = -1;
            ShowLayer(0);
            if (!profile.HasWorld || m_Worlds == null)
                return;

            m_Worlds.Enter(profile);
            if (m_WorldReturn != null && m_WorldReturn.attachTransform != null)
                m_WorldReturn.attachTransform.localPosition = m_Active.AttachOffset;
            SetWorldReturn(true);
            m_Active.SetAwaySocket(m_WorldReturn);
            ShowOthers(false);
        }

        /// <summary>Side panel: shows the top (0), heart (1) or base (2) tone.</summary>
        public void ChooseLayer(int layer)
        {
            if (!m_Entered || layer < 0 || layer > 2 || layer == m_Layer)
                return;
            ShowLayer(layer);
        }

        /// <summary>Side panel's back button: returns to the entrance. A bottle in hand stays in hand; one resting on the rock floats to the table.</summary>
        public void Leave()
        {
            if (!m_Entered)
                return;

            m_Entered = false;
            Logged?.Invoke("leave", m_Active, m_Layer, m_HoldSeconds);
            m_Layer = -1;
            if (m_Active.Profile.HasWorld && m_Worlds != null)
                m_Worlds.Exit();
            else if (m_Mood != null)
                m_Mood.ShowNeutral();
            ShowOthers(true);
            if (m_Panel != null)
                m_Panel.ShowIdle();
            m_BackToTable = StartCoroutine(BackToTable(m_Active));
        }

        /// <summary>Waits for the entrance, then sends a bottle left on the rock back to the table.</summary>
        IEnumerator BackToTable(PerfumeBottle bottle)
        {
            if (bottle.IsHeld)
            {
                // Still in hand: a drop from now on goes to the table.
                bottle.SetAwaySocket(null);
                SetWorldReturn(false);
            }

            while (m_Worlds != null && m_Worlds.Current != PerfumeWorldManager.State.Entrance)
                yield return null;

            m_BackToTable = null;
            SetWorldReturn(false);
            if (bottle.IsHome)
            {
                if (bottle == m_Active)
                    ClearActive();
            }
            else if (!bottle.IsHeld)
            {
                bottle.ReturnToTable();
            }
            else
            {
                bottle.SetAwaySocket(null);
            }
        }

        void ClearActive()
        {
            Logged?.Invoke("return", m_Active, m_Layer, m_HoldSeconds);
            m_Active = null;
            m_Layer = -1;
            m_HoldSeconds = 0f;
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
            if (m_Active != null && m_Active.IsHeld)
                m_HoldSeconds += Time.deltaTime;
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

        void ShowOthers(bool shown)
        {
            foreach (var bottle in m_Bottles)
            {
                if (bottle != null && bottle != m_Active)
                    bottle.SetShown(shown);
            }
        }

        void SetWorldReturn(bool live)
        {
            if (m_WorldReturn != null)
                m_WorldReturn.socketActive = live;
        }
    }
}
