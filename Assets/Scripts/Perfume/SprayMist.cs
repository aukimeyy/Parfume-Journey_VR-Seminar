using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// One puff of the atomiser: a short stream of fine, fast mist out of the nozzle, a soft cloud where it slows down, and a
    /// few larger droplets that fly on and fall. The particle systems do the work, in world space, so the stream follows a
    /// moving nozzle and what has left it stays behind. The mist takes on a little of the air's colour in the current tone.
    /// Built by "4d Update Spray Mist (all bottles)".
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(ParticleSystem))]
    public sealed class SprayMist : MonoBehaviour
    {
        [SerializeField, Tooltip("The stream (this object), then the cloud and the droplets (its children).")]
        ParticleSystem[] m_Systems;

        [SerializeField, Range(1, 40), Tooltip("Particles that are there in the very frame of the press.")]
        int m_FirstParticles = 12;

        [SerializeField, Range(0f, 1f), Tooltip("How much of the haze's hue the mist takes on.")]
        float m_AirTint = 0.45f;

        [SerializeField, Range(0f, 1f), Tooltip("How much the mist darkens with the haze.")]
        float m_AirShade = 0.4f;

        ParticleSystem.MinMaxGradient[] m_Colors;

        ParticleSystem Stream => m_Systems[0];

        /// <summary>Mist is coming out of the nozzle right now.</summary>
        public bool IsStreaming => Stream.isEmitting;

        void Awake()
        {
            m_Colors = new ParticleSystem.MinMaxGradient[m_Systems.Length];
            for (var i = 0; i < m_Systems.Length; i++)
                m_Colors[i] = m_Systems[i].main.startColor;
        }

        /// <summary>One puff. What is left of the last one lives on.</summary>
        public void Puff()
        {
            var air = AirColor();
            for (var i = 0; i < m_Systems.Length; i++)
            {
                var main = m_Systems[i].main;
                main.startColor = new ParticleSystem.MinMaxGradient(m_Colors[i].colorMin * air, m_Colors[i].colorMax * air);
            }

            Stream.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Stream.Play(true);
            Stream.Emit(m_FirstParticles);
        }

        /// <summary>Ends the puff and removes all of it at once.</summary>
        public void Clear() => Stream.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        /// <summary>The haze's hue and brightness, mixed into white; white where there is no haze.</summary>
        Color AirColor()
        {
            if (!RenderSettings.fog)
                return Color.white;
            var haze = RenderSettings.fogColor;
            var brightness = Mathf.Max(0.01f, haze.maxColorComponent);
            var air = Color.Lerp(Color.white, haze / brightness, m_AirTint) * Mathf.Lerp(1f, Mathf.Min(1f, brightness), m_AirShade);
            air.a = 1f;
            return air;
        }
    }
}
