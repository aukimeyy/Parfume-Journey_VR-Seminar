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

        /// <summary>Two audio sources: one fading in to a target volume, the other fading out.</summary>
        sealed class AudioChannel
        {
            AudioSource m_In, m_Out;
            float m_InFrom, m_InTo, m_OutFrom;

            public AudioChannel(AudioSource a, AudioSource b)
            {
                m_In = a;
                m_Out = b;
            }

            public void Retarget(AudioClip clip, float volume)
            {
                if (m_In == null || m_Out == null)
                    return;

                if (clip != null && m_In.clip == clip)
                {
                    m_InFrom = m_In.volume;
                    m_InTo = volume;
                    m_OutFrom = m_Out.volume;
                    return;
                }

                (m_In, m_Out) = (m_Out, m_In);
                m_OutFrom = m_Out.volume;
                m_In.Stop();
                m_In.clip = clip;
                m_In.volume = 0f;
                m_InFrom = 0f;
                m_InTo = clip != null ? volume : 0f;
                if (clip != null)
                {
                    m_In.time = m_Out.clip == clip ? m_Out.time : 0f;
                    m_In.Play();
                }
            }

            public void Step(float t)
            {
                if (m_In == null || m_Out == null)
                    return;
                m_In.volume = Mathf.Lerp(m_InFrom, m_InTo, t);
                m_Out.volume = Mathf.Lerp(m_OutFrom, 0f, t);
                if (t >= 1f && m_Out.isPlaying)
                    m_Out.Stop();
            }
        }

        Look m_From, m_To, m_Now;
        float m_Blend = 1f;
        float m_BlendDuration = 1f;
        float m_Pulse = 1f;
        Color m_PulseColor;

        ParticleSystem m_PartIn, m_PartOut;
        float m_PartInRate, m_PartOutRate;

        AudioChannel m_Ambient, m_Sparkle;

        void Awake()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

            m_Ambient = new AudioChannel(m_AmbientA, m_AmbientB);
            m_Sparkle = new AudioChannel(m_SparkleA, m_SparkleB);
            m_PartIn = m_ParticlesA;
            m_PartOut = m_ParticlesB;
            SetRate(m_PartOut, 0f);

            Current = m_Neutral;
            m_Now = m_From = m_To = Look.From(m_Neutral);
            ApplyLook(m_Now);
            ConfigureParticles(m_PartIn, m_Neutral.particles);
            m_PartInRate = m_Neutral.particles.rate;
            SetRate(m_PartIn, m_PartInRate);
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

            // The system that was fading in now fades out from its current rate; the other takes the new preset.
            var outgoingRate = CurrentRate(m_PartIn);
            (m_PartIn, m_PartOut) = (m_PartOut, m_PartIn);
            m_PartOutRate = outgoingRate;
            m_PartInRate = layer.particles.rate;
            ConfigureParticles(m_PartIn, layer.particles);
            SetRate(m_PartIn, 0f);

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
                SetRate(m_PartIn, m_PartInRate * eased);
                SetRate(m_PartOut, m_PartOutRate * (1f - eased));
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

        static float CurrentRate(ParticleSystem system) => system == null ? 0f : system.emission.rateOverTimeMultiplier;

        static void SetRate(ParticleSystem system, float rate)
        {
            if (system == null)
                return;
            var emission = system.emission;
            emission.rateOverTimeMultiplier = rate;
        }

        void ConfigureParticles(ParticleSystem system, ParticlePreset preset)
        {
            if (system == null || preset == null)
                return;

            var main = system.main;
            main.startLifetime = preset.lifetime;
            main.startSize = new ParticleSystem.MinMaxCurve(preset.size * 0.7f, preset.size * 1.3f);
            main.startColor = preset.color;
            main.startSpeed = 0f;
            main.startRotation = preset.shape == ParticleShape.Petal ? new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f) : new ParticleSystem.MinMaxCurve(0f);

            var shape = system.shape;
            shape.position = new Vector3(0f, preset.emitHeight, 0f);
            shape.scale = m_ParticleArea;

            var velocity = system.velocityOverLifetime;
            var v = preset.direction.normalized * preset.speed;
            var s = preset.spread;
            velocity.x = new ParticleSystem.MinMaxCurve(v.x - s, v.x + s);
            velocity.y = new ParticleSystem.MinMaxCurve(v.y - s, v.y + s);
            velocity.z = new ParticleSystem.MinMaxCurve(v.z - s, v.z + s);

            var rotation = system.rotationOverLifetime;
            rotation.enabled = preset.spin > 0f;
            rotation.z = new ParticleSystem.MinMaxCurve(-preset.spin * Mathf.Deg2Rad, preset.spin * Mathf.Deg2Rad);

            var renderer = system.GetComponent<ParticleSystemRenderer>();
            var material = preset.shape == ParticleShape.Petal ? m_PetalMaterial : m_DotMaterial;
            if (renderer != null && renderer.sharedMaterial != material)
                renderer.sharedMaterial = material;

            if (!system.isPlaying)
                system.Play();
        }
    }
}
