using System;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// Decides from the head's position when a foot falls (Phase 5.6): one step per <see cref="Stride"/> metres walked, and
    /// one per teleport. Leaning, nodding and crouching make none, because the count starts again wherever the visitor stands.
    /// </summary>
    public sealed class StepRules
    {
        public const float Stride = 0.65f;
        /// <summary>Slower than this, the head only sways or leans (m/s).</summary>
        const float k_WalkingSpeed = 0.3f;
        /// <summary>After this long without walking, the visitor stands (s).</summary>
        const float k_StandingAfter = 0.35f;
        const float k_JumpDistance = 0.3f, k_JumpSpeed = 6f;

        Vector2 m_Last, m_Foot;
        float m_Speed, m_Standing;
        bool m_Started;

        /// <summary>True when a step is due. Call once per frame with the head's place in the world.</summary>
        public bool Move(Vector3 head, float seconds)
        {
            var at = new Vector2(head.x, head.z);
            if (!m_Started || seconds <= 0f)
            {
                if (!m_Started)
                    m_Last = m_Foot = at;
                m_Started = true;
                return false;
            }

            var moved = Vector2.Distance(at, m_Last);
            m_Last = at;
            if (moved > k_JumpDistance && moved / seconds > k_JumpSpeed)
            {
                m_Foot = at;
                m_Speed = m_Standing = 0f;
                return true;
            }

            m_Speed = Mathf.Lerp(m_Speed, moved / seconds, 1f - Mathf.Exp(-seconds / 0.1f));
            m_Standing = m_Speed < k_WalkingSpeed ? m_Standing + seconds : 0f;
            if (m_Standing > k_StandingAfter)
                m_Foot = at;
            if (Vector2.Distance(at, m_Foot) < Stride)
                return false;
            m_Foot = at;
            return true;
        }

        /// <summary>Forgets where the head was, so the next call only takes a new start.</summary>
        public void Restart()
        {
            m_Started = false;
            m_Speed = m_Standing = 0f;
        }
    }

    /// <summary>Picks clips at random, never the same one twice in a row.</summary>
    public sealed class ClipPicker
    {
        readonly System.Random m_Random;
        int m_Last = -1;

        public ClipPicker(int seed) => m_Random = new System.Random(seed);

        public int Next(int count)
        {
            if (count <= 0)
                return -1;
            var pick = count == 1 || m_Last < 0 || m_Last >= count ? m_Random.Next(count) : (m_Last + 1 + m_Random.Next(count - 1)) % count;
            m_Last = pick;
            return pick;
        }

        public float Range(float from, float to) => Mathf.Lerp(from, to, (float)m_Random.NextDouble());
    }

    /// <summary>The steps of one kind of ground, 8 to 12 single steps.</summary>
    [Serializable]
    public class StepSurface
    {
        [Tooltip("For people only, e.g. Sand.")] public string name = "";
        public AudioClip[] clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 0.3f;
    }

    /// <summary>Single sounds that come now and then from somewhere around the visitor: a bird, a bee.</summary>
    [Serializable]
    public class DistantCalls
    {
        public AudioClip[] clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 0.3f;
        [Tooltip("Seconds between two of them, at random.")] public Vector2 gap = new Vector2(15f, 40f);
        [Tooltip("Metres from the visitor, at random.")] public Vector2 distance = new Vector2(8f, 16f);
        [Tooltip("Metres above the ground, at random.")] public Vector2 height = new Vector2(1f, 4f);
    }
}
