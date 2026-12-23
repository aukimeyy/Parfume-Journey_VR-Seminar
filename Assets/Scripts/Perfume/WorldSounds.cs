using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// The visitor's footsteps and the single calls around them, the same in every world (Phase 5.6). The clips come from
    /// the world's profile; a world without clips stays silent. Nothing here is logged.
    /// </summary>
    public class WorldSounds : MonoBehaviour
    {
        [SerializeField, Tooltip("At the visitor's feet.")] AudioSource m_Steps;
        [SerializeField, Tooltip("Placed anew for each call.")] AudioSource m_Calls;
        [SerializeField, Tooltip("Metres each cell of the ground map covers; the map is square, centred on the start.")] float m_Cell = 0.5f;
        [SerializeField, Tooltip("Set by the builder: which of the profile's step surfaces lies in each cell, row by row along x. Empty: always the first.")]
        byte[] m_Ground = new byte[0];

        // After arriving, the world settles for a moment: no step for being put at the start.
        const float k_SettleSeconds = 1.5f;

        readonly StepRules m_Rules = new StepRules();
        readonly ClipPicker m_Picker = new ClipPicker(System.Environment.TickCount);
        readonly ClipPicker m_CallPicker = new ClipPicker(System.Environment.TickCount + 1);
        Transform m_Head;
        PerfumeSession m_Session;
        DistantCalls[] m_Now = System.Array.Empty<DistantCalls>();
        float[] m_NextCall = System.Array.Empty<float>();
        float m_SettledAt;

        public AudioSource Steps => m_Steps;
        public AudioSource Calls => m_Calls;

        /// <summary>Steps and calls played so far, and the last clip of each (for tests).</summary>
        public int StepCount { get; private set; }
        public int CallCount { get; private set; }
        public AudioClip LastStep { get; private set; }

        void Awake()
        {
            var camera = Camera.main;
            m_Head = camera != null ? camera.transform : null;
            m_Session = FindFirstObjectByType<PerfumeSession>();
            m_SettledAt = Time.time + k_SettleSeconds;
        }

        void OnApplicationPause(bool paused)
        {
            // The headset may come back on anywhere in the room.
            if (!paused)
                m_Rules.Restart();
        }

        /// <summary>The kind of ground under a place in the world, as an index into the profile's step surfaces.</summary>
        public int SurfaceAt(Vector3 at)
        {
            var side = Mathf.RoundToInt(Mathf.Sqrt(m_Ground.Length));
            if (side == 0)
                return 0;
            var x = Mathf.Clamp(Mathf.FloorToInt(at.x / m_Cell + side * 0.5f), 0, side - 1);
            var z = Mathf.Clamp(Mathf.FloorToInt(at.z / m_Cell + side * 0.5f), 0, side - 1);
            return m_Ground[z * side + x];
        }

        void Update()
        {
            var profile = m_Session != null && m_Session.Worlds != null ? m_Session.Worlds.ActiveProfile : null;
            if (profile == null || m_Head == null)
                return;

            if (m_Rules.Move(m_Head.position, Time.deltaTime) && Time.time >= m_SettledAt)
                Step(profile);
            for (var i = 0; i < m_Now.Length; i++)
            {
                // One after the other: moving the source would carry a call that still sounds along.
                if (Time.time >= m_NextCall[i] && !m_Calls.isPlaying)
                    Call(i);
            }
        }

        void Step(PerfumeProfile profile)
        {
            var surfaces = profile.stepSurfaces;
            if (m_Steps == null || surfaces == null || surfaces.Length == 0)
                return;
            var surface = surfaces[Mathf.Min(SurfaceAt(m_Head.position), surfaces.Length - 1)];
            var pick = m_Picker.Next(surface.clips.Length);
            if (pick < 0 || surface.clips[pick] == null)
                return;
            m_Steps.transform.position = new Vector3(m_Head.position.x, 0f, m_Head.position.z);
            m_Steps.pitch = m_Picker.Range(0.94f, 1.06f);
            m_Steps.PlayOneShot(surface.clips[pick], surface.volume * m_Picker.Range(0.8f, 1f));
            LastStep = surface.clips[pick];
            StepCount++;
        }

        /// <summary>The calls of the tone now showing (null for none); the first comes a little sooner than the gap between two.</summary>
        public void SetCalls(DistantCalls[] calls)
        {
            m_Now = m_Calls == null || calls == null ? System.Array.Empty<DistantCalls>() : System.Array.FindAll(calls, c => c != null && c.clips != null && c.clips.Length > 0);
            m_NextCall = System.Array.ConvertAll(m_Now, c => Time.time + 0.5f * m_CallPicker.Range(c.gap.x, c.gap.y));
        }

        void Call(int i)
        {
            var call = m_Now[i];
            m_NextCall[i] = Time.time + m_CallPicker.Range(call.gap.x, call.gap.y);
            var clip = call.clips[m_CallPicker.Next(call.clips.Length)];
            if (clip == null)
                return;
            var angle = m_CallPicker.Range(0f, 2f * Mathf.PI);
            var away = m_CallPicker.Range(call.distance.x, call.distance.y);
            m_Calls.transform.position = new Vector3(m_Head.position.x + Mathf.Sin(angle) * away, m_CallPicker.Range(call.height.x, call.height.y), m_Head.position.z + Mathf.Cos(angle) * away);
            m_Calls.PlayOneShot(clip, call.volume);
            CallCount++;
        }
    }
}
