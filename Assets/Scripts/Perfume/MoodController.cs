using System;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// Blends the whole room between moods: wall/floor/ceiling colours and glow, the light, fog and
    /// ambient light, two particle systems (one fades out while the other fades in) and two pairs of
    /// audio sources (crossfaded, never cut). One per scene. Nothing is allocated per frame.
    /// </summary>
    public class MoodController : MonoBehaviour
    {
        [SerializeField] MoodMaterials m_Materials;
        [SerializeField] Light m_Light;

        [Header("Particles (two systems crossfade)")]
        [SerializeField] ParticleSystem m_ParticlesA;
        [SerializeField] ParticleSystem m_ParticlesB;
        [SerializeField] Material m_DotMaterial;
        [SerializeField] Material m_PetalMaterial;
        [SerializeField, Tooltip("Room area the particles fill (metres).")] Vector3 m_ParticleArea = new Vector3(4.4f, 0.6f, 4.4f);

        [Header("Audio (two sources per channel crossfade)")]
        [SerializeField] AudioSource m_AmbientA;
        [SerializeField] AudioSource m_AmbientB;
        [SerializeField] AudioSource m_SparkleA;
        [SerializeField] AudioSource m_SparkleB;

        [Header("Moods")]
        [SerializeField] MoodLayer m_Neutral = new MoodLayer();
        [SerializeField, Tooltip("Seconds to blend into a perfume layer.")] float m_BlendSeconds = 2.5f;
        [SerializeField, Tooltip("Seconds to blend back to neutral.")] float m_NeutralSeconds = 3f;

        [Header("Spray pulse")]
        [SerializeField, Range(0f, 1f), Tooltip("How far the room leans towards the secondary colour at the peak.")] float m_PulseStrength = 0.3f;
        [SerializeField] float m_PulseSeconds = 0.9f;

        public MoodLayer Neutral => m_Neutral;
        public MoodLayer Current { get; private set; }
        public bool IsBlending => m_Blend < 1f;

        /// <summary>Raised when a new target mood starts blending in.</summary>
        public event Action<MoodLayer> MoodChanged;

        struct Look
        {
            public Color wall, floor, ceiling, emission, ambient, light, fog;
            public float intensity, fogDensity, smoothness;

            public static Look From(MoodLayer m) => new Look
            {
                wall = m.primaryColor, floor = m.secondaryColor, ceiling = m.ambientColor, emission = m.wallEmission,
                ambient = m.ambientColor, light = m.lightColor, fog = m.fogColor,
                intensity = m.lightIntensity, fogDensity = m.fogDensity, smoothness = m.surfaceSmoothness,
            };

            public static Look Lerp(in Look a, in Look b, float t) => new Look
            {
                wall = Color.LerpUnclamped(a.wall, b.wall, t), floor = Color.LerpUnclamped(a.floor, b.floor, t),
                ceiling = Color.LerpUnclamped(a.ceiling, b.ceiling, t), emission = Color.LerpUnclamped(a.emission, b.emission, t),
                ambient = Color.LerpUnclamped(a.ambient, b.ambient, t), light = Color.LerpUnclamped(a.light, b.light, t),
                fog = Color.LerpUnclamped(a.fog, b.fog, t), intensity = Mathf.LerpUnclamped(a.intensity, b.intensity, t),
                fogDensity = Mathf.LerpUnclamped(a.fogDensity, b.fogDensity, t), smoothness = Mathf.LerpUnclamped(a.smoothness, b.smoothness, t),
            };
        }

        Look m_From, m_To, m_Now;
        float m_Blend = 1f;
        float m_BlendDuration = 1f;
        float m_Pulse = 1f;
        Color m_PulseColor;

        ParticleCrossfade m_Particles;
        AudioCrossfade m_Ambient, m_Sparkle;

        void Awake()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

            m_Ambient = new AudioCrossfade(m_AmbientA, m_AmbientB);
            m_Sparkle = new AudioCrossfade(m_SparkleA, m_SparkleB);
            m_Particles = new ParticleCrossfade(m_ParticlesA, m_ParticlesB, m_DotMaterial, m_PetalMaterial, m_ParticleArea);

            Current = m_Neutral;
            m_Now = m_From = m_To = Look.From(m_Neutral);
            ApplyLook(m_Now);
            m_Particles.Retarget(m_Neutral.particles);
            m_Particles.Step(1f);
            m_Ambient.Retarget(m_Neutral.ambientClip, m_Neutral.ambientVolume);
            m_Sparkle.Retarget(m_Neutral.sparkleClip, m_Neutral.sparkleVolume);
            m_Ambient.Step(1f);
            m_Sparkle.Step(1f);
        }

        public void ShowNeutral() => SetMood(m_Neutral, m_NeutralSeconds);

        /// <summary>Blends from wherever the room is now to <paramref name="layer"/>; safe to call mid-blend.</summary>
        public void SetMood(MoodLayer layer, float seconds = -1f)
        {
            layer ??= m_Neutral;
            m_From = m_Now;
            m_To = Look.From(layer);
            m_BlendDuration = Mathf.Max(0.05f, seconds < 0f ? m_BlendSeconds : seconds);
            m_Blend = 0f;

            m_Particles.Retarget(layer.particles);

            m_Ambient.Retarget(layer.ambientClip, layer.ambientVolume);
            m_Sparkle.Retarget(layer.sparkleClip, layer.sparkleVolume);

            Current = layer;
            MoodChanged?.Invoke(layer);
        }

        /// <summary>A short lean towards <paramref name="color"/> (spray). Rises and falls smoothly, no flash.</summary>
        public void Pulse(Color color)
        {
            m_PulseColor = color;
            m_Pulse = 0f;
        }

        void Update()
        {
            var changed = false;
            if (m_Blend < 1f)
            {
                m_Blend = Mathf.Min(1f, m_Blend + Time.deltaTime / m_BlendDuration);
                var eased = Mathf.SmoothStep(0f, 1f, m_Blend);
                m_Now = Look.Lerp(m_From, m_To, eased);
                m_Particles.Step(eased);
                m_Ambient.Step(eased);
                m_Sparkle.Step(eased);
                changed = true;
            }

            if (m_Pulse < 1f)
            {
                m_Pulse = Mathf.Min(1f, m_Pulse + Time.deltaTime / Mathf.Max(0.1f, m_PulseSeconds));
                changed = true;
            }

            if (!changed)
                return;

            var lean = m_Pulse < 1f ? Mathf.Sin(m_Pulse * Mathf.PI) * m_PulseStrength : 0f;
            if (lean <= 0f)
            {
                ApplyLook(m_Now);
                return;
            }

            var look = m_Now;
            look.wall = Color.Lerp(look.wall, m_PulseColor, lean * 0.6f);
            look.ambient = Color.Lerp(look.ambient, m_PulseColor, lean);
            look.emission = Color.Lerp(look.emission, m_PulseColor * 0.12f, lean);
            ApplyLook(look);
        }

        /// <summary>Writes the entrance's fog, ambient and light again (after a world changed them).</summary>
        public void ApplyNow()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            ApplyLook(m_Now);
        }

        /// <summary>Stops the entrance's own particles and sounds while a world is shown.</summary>
        public void Quiet(bool quiet)
        {
            enabled = !quiet;
            if (quiet)
            {
                m_Particles.Stop();
                m_Ambient.Silence();
                m_Sparkle.Silence();
            }
            else
            {
                m_Particles.Retarget(Current.particles);
                m_Particles.Step(1f);
                m_Ambient.Retarget(Current.ambientClip, Current.ambientVolume);
                m_Sparkle.Retarget(Current.sparkleClip, Current.sparkleVolume);
                m_Ambient.Step(1f);
                m_Sparkle.Step(1f);
            }
        }

        void ApplyLook(in Look look)
        {
            if (m_Materials != null)
                m_Materials.Apply(look.wall, look.floor, look.ceiling, look.emission, look.smoothness);
            if (m_Light != null)
            {
                m_Light.color = look.light;
                m_Light.intensity = look.intensity;
            }

            RenderSettings.fogColor = look.fog;
            RenderSettings.fogDensity = look.fogDensity;
            RenderSettings.ambientLight = look.ambient;
        }
    }
}
