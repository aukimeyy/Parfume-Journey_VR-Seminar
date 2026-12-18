using UnityEngine;

namespace Perfume
{
    /// <summary>Two audio sources: one fades in to a target volume while the other fades out; never cuts.</summary>
    public sealed class AudioCrossfade
    {
        AudioSource m_In, m_Out;
        float m_InFrom, m_InTo, m_OutFrom;

        public AudioCrossfade(AudioSource a, AudioSource b)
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
                if (!m_In.isPlaying)
                    m_In.Play();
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

        /// <summary>t from 0 (start of the blend) to 1 (done).</summary>
        public void Step(float t)
        {
            if (m_In == null || m_Out == null)
                return;
            m_In.volume = Mathf.Lerp(m_InFrom, m_InTo, t);
            m_Out.volume = Mathf.Lerp(m_OutFrom, 0f, t);
            if (t >= 1f && m_Out.isPlaying)
                m_Out.Stop();
        }

        public void Silence()
        {
            foreach (var source in new[] { m_In, m_Out })
            {
                if (source == null)
                    continue;
                source.Stop();
                source.volume = 0f;
            }
        }
    }

    /// <summary>
    /// Two particle systems: the incoming one takes the new preset and ramps its rate up while the
    /// outgoing one ramps down from wherever it was. No allocation per frame.
    /// </summary>
    public sealed class ParticleCrossfade
    {
        readonly Vector3 m_Area;
        readonly Material m_Dot, m_Petal;
        ParticleSystem m_In, m_Out;
        float m_InRate, m_OutRate;

        public ParticleCrossfade(ParticleSystem a, ParticleSystem b, Material dot, Material petal, Vector3 area)
        {
            m_In = a;
            m_Out = b;
            m_Dot = dot;
            m_Petal = petal;
            m_Area = area;
            SetRate(m_Out, 0f);
        }

        public ParticleSystem Active => m_In;

        public void Retarget(ParticlePreset preset)
        {
            m_OutRate = CurrentRate(m_In);
            (m_In, m_Out) = (m_Out, m_In);
            m_InRate = preset != null ? preset.rate : 0f;
            Configure(m_In, preset);
            SetRate(m_In, 0f);
        }

        public void Step(float t)
        {
            SetRate(m_In, m_InRate * t);
            SetRate(m_Out, m_OutRate * (1f - t));
        }

        public void Stop()
        {
            SetRate(m_In, 0f);
            SetRate(m_Out, 0f);
            m_InRate = m_OutRate = 0f;
        }

        static float CurrentRate(ParticleSystem system) => system == null ? 0f : system.emission.rateOverTimeMultiplier;

        static void SetRate(ParticleSystem system, float rate)
        {
            if (system == null)
                return;
            var emission = system.emission;
            emission.rateOverTimeMultiplier = rate;
        }

        void Configure(ParticleSystem system, ParticlePreset preset)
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
            shape.scale = m_Area;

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
            var material = preset.shape == ParticleShape.Petal ? m_Petal : m_Dot;
            if (renderer != null && material != null && renderer.sharedMaterial != material)
                renderer.sharedMaterial = material;

            if (!system.isPlaying)
                system.Play();
        }

        ParticleSystem.Particle[] m_Buffer;

        /// <summary>
        /// Ends, within 0.4 s, every mote inside a tube of <paramref name="radius"/> around the line from
        /// <paramref name="a"/> to <paramref name="b"/> (the eyes and the bottle), so none floats between them. The
        /// motes fade out at the end of their life, so they vanish softly instead of popping.
        /// </summary>
        public void KeepClear(Vector3 a, Vector3 b, float radius)
        {
            KeepClear(m_In, a, b, radius);
            KeepClear(m_Out, a, b, radius);
        }

        void KeepClear(ParticleSystem system, Vector3 a, Vector3 b, float radius)
        {
            if (system == null || system.particleCount == 0)
                return;
            if (m_Buffer == null || m_Buffer.Length < system.main.maxParticles)
                m_Buffer = new ParticleSystem.Particle[system.main.maxParticles];
            var count = system.GetParticles(m_Buffer);
            var ab = b - a;
            var length = Mathf.Max(ab.sqrMagnitude, 1e-6f);
            var changed = false;
            for (var i = 0; i < count; i++)
            {
                var p = m_Buffer[i].position;
                var t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / length);
                if ((a + ab * t - p).sqrMagnitude < radius * radius && m_Buffer[i].remainingLifetime > 0.4f)
                {
                    m_Buffer[i].remainingLifetime = 0.4f;
                    changed = true;
                }
            }

            if (changed)
                system.SetParticles(m_Buffer, count);
        }

        /// <summary>A short burst at a point, using the active preset (spray in a world).</summary>
        public void Puff(Vector3 position, Vector3 velocity, int count)
        {
            if (m_In == null)
                return;
            var emit = new ParticleSystem.EmitParams { position = position, velocity = velocity, applyShapeToPosition = false };
            m_In.Emit(emit, count);
        }
    }
}
