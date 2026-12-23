using System.Collections.Generic;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// The root of a perfume world scene. Blends sky, sun, ambient light, linear fog, particles and sound
    /// between the profile's three times of day. The scene is authored with its origin at the
    /// entrance's start point and the floor at y = 0, so nothing moves when it loads.
    /// </summary>
    public class WorldRig : MonoBehaviour
    {
        static readonly int s_Top = Shader.PropertyToID("_TopColor");
        static readonly int s_Horizon = Shader.PropertyToID("_HorizonColor");
        static readonly int s_Ground = Shader.PropertyToID("_GroundColor");
        static readonly int s_Stars = Shader.PropertyToID("_Stars");
        static readonly int s_SkyTint = Shader.PropertyToID("_Tint");
        static readonly int s_DistanceTint = Shader.PropertyToID("_PerfumeDistanceTint");
        // Naseberry (2026-12-21): read by Perfume/Vegetation, for the plants near the standing spot.
        static readonly int s_Revive = Shader.PropertyToID("_PerfumeRevive");
        static readonly int s_ReviveTint = Shader.PropertyToID("_PerfumeReviveTint");
        static readonly int s_Tone = Shader.PropertyToID("_PerfumeTone");

        [SerializeField] Light m_Sun;
        [SerializeField] Renderer m_Sky;
        [SerializeField] Transform[] m_SpawnGroups = new Transform[3];
        [SerializeField] Transform m_ReturnRock;
        [SerializeField] Transform m_PlayerBlob;

        [Header("Particles and sound")]
        [SerializeField] ParticleSystem m_ParticlesA;
        [SerializeField] ParticleSystem m_ParticlesB;
        [SerializeField] Material m_DotMaterial;
        [SerializeField] Material m_PetalMaterial;
        [SerializeField] Vector3 m_ParticleArea = new Vector3(9f, 0.8f, 9f);
        [SerializeField, Tooltip("Motes round a picked-up ingredient (base notes step 3); at most 30 alive.")] ParticleSystem m_IngredientMotes;
        [SerializeField, Tooltip("Plants near the standing spot, set by the builder: foot x, ground y, foot z, height (m). A response that revives plants lets its motes rise among those within its reach.")]
        Vector4[] m_RevivePlants = new Vector4[0];
        [SerializeField] AudioSource m_AmbientA;
        [SerializeField] AudioSource m_AmbientB;
        [SerializeField] AudioSource m_SparkleA;
        [SerializeField] AudioSource m_SparkleB;
        [SerializeField, Tooltip("Footsteps and single calls (Phase 5.6).")] WorldSounds m_Sounds;
        [SerializeField, Tooltip("Seconds the smell moment's swell lasts (rises and falls back).")] float m_SwellSeconds = 4f;
        [SerializeField, Tooltip("Metres around the line from the eyes to the bottle kept free of motes.")] float m_ClearRadius = 0.3f;
        [SerializeField, Tooltip("The engraved ring glows while the bottle or the test paper is held this close to it (m).")] float m_RingReach = 0.6f;

        struct Look
        {
            public Color top, horizon, ground, sun, ambient, fog;
            public float stars, intensity, fogStart, fogEnd;
            public Quaternion sunRotation;
            /// <summary>How much of each tone shows: the baked light and the still life follow it.</summary>
            public Vector3 tone;

            public static Look From(WorldLayer l, int index) => new Look
            {
                tone = new Vector3(index == 0 ? 1f : 0f, index == 1 ? 1f : 0f, index == 2 ? 1f : 0f),
                top = l.skyTop, horizon = l.skyHorizon, ground = l.skyGround, stars = l.stars, sun = l.sunColor, intensity = l.sunIntensity,
                sunRotation = Quaternion.Euler(l.sunPitch, l.sunYaw + 180f, 0f), ambient = l.ambientColor, fog = l.fogColor, fogStart = l.fogStart, fogEnd = l.fogEnd,
            };

            public static Look Lerp(in Look a, in Look b, float t) => new Look
            {
                tone = Vector3.Lerp(a.tone, b.tone, t),
                top = Color.Lerp(a.top, b.top, t), horizon = Color.Lerp(a.horizon, b.horizon, t), ground = Color.Lerp(a.ground, b.ground, t),
                stars = Mathf.Lerp(a.stars, b.stars, t), sun = Color.Lerp(a.sun, b.sun, t), intensity = Mathf.Lerp(a.intensity, b.intensity, t),
                sunRotation = Quaternion.Slerp(a.sunRotation, b.sunRotation, t), ambient = Color.Lerp(a.ambient, b.ambient, t), fog = Color.Lerp(a.fog, b.fog, t),
                fogStart = Mathf.Lerp(a.fogStart, b.fogStart, t), fogEnd = Mathf.Lerp(a.fogEnd, b.fogEnd, t),
            };
        }

        Material m_SkyMaterial;
        ParticleCrossfade m_Particles;
        AudioCrossfade m_Ambient, m_Sparkle;
        Look m_From, m_To, m_Now;
        float m_Blend = 1f, m_Duration = 1f;
        bool m_HasLook;
        Transform m_Head;
        float m_SwellAt = float.NegativeInfinity;
        float m_PuffAt = float.NegativeInfinity;
        static readonly int s_Glow = Shader.PropertyToID("_Glow");
        Renderer m_Ring;
        TestPaper m_Paper;
        PerfumeSession m_Session;
        MaterialPropertyBlock m_RingBlock;
        float m_RingGlow;
        bool m_Swelled;
        readonly IngredientResponses m_Responses = new IngredientResponses();
        bool m_Responding;
        int m_SeenPicked;
        BaseIngredient[] m_Ingredients;
        IngredientBloom[] m_Blooms;

        /// <summary>The ingredient responses running in this world (base notes step 3).</summary>
        public IngredientResponses Responses => m_Responses;

        public Transform ReturnRock => m_ReturnRock;
        public Light Sun => m_Sun;
        public bool IsBlending => m_Blend < 1f;

        public Transform SpawnGroup(int index) => m_SpawnGroups != null && index >= 0 && index < m_SpawnGroups.Length ? m_SpawnGroups[index] : null;

        void Awake()
        {
            if (m_Sky != null)
            {
                m_SkyMaterial = new Material(m_Sky.sharedMaterial) { name = m_Sky.sharedMaterial.name + " (runtime)" };
                m_Sky.sharedMaterial = m_SkyMaterial;
            }

            m_Particles = new ParticleCrossfade(m_ParticlesA, m_ParticlesB, m_DotMaterial, m_PetalMaterial, m_ParticleArea);
            m_Ambient = new AudioCrossfade(m_AmbientA, m_AmbientB);
            m_Sparkle = new AudioCrossfade(m_SparkleA, m_SparkleB);
            m_Ingredients = GetComponentsInChildren<BaseIngredient>(true);
            var sources = new List<AudioSource> { m_AmbientA, m_AmbientB, m_SparkleA, m_SparkleB, m_Sounds != null ? m_Sounds.Steps : null, m_Sounds != null ? m_Sounds.Calls : null };
            foreach (var ingredient in m_Ingredients)
                sources.Add(ingredient.LoopAudio);
            m_Sources = sources.ToArray();
            var camera = Camera.main;
            m_Head = camera != null ? camera.transform : null;
            var ring = m_ReturnRock != null ? m_ReturnRock.Find("Glow Ring") : null;
            m_Ring = ring != null ? ring.GetComponent<Renderer>() : null;
            m_Paper = GetComponentInChildren<TestPaper>(true);
            m_Session = FindFirstObjectByType<PerfumeSession>();
            m_RingBlock = new MaterialPropertyBlock();
            m_Blooms = GetComponentsInChildren<IngredientBloom>(true);
            ApplyRevive(0f, Color.white, 0f);
        }

        /// <summary>
        /// Starts the response of every ingredient newly in the visit's record (once each), then blends them and lets
        /// their motes rise round the ingredient. True while the light and fog still change. An ingredient that opens
        /// first (the magnolia) starts its response once it is open; one that has ended for the visit does not start again.
        /// </summary>
        bool UpdateResponses()
        {
            var profile = m_Session != null && m_Session.Worlds != null ? m_Session.Worlds.ActiveProfile : null;
            if (profile != null && (m_Session.PickedIngredients.Count != m_SeenPicked || m_WaitingToBegin))
            {
                m_SeenPicked = m_Session.PickedIngredients.Count;
                m_WaitingToBegin = false;
                foreach (var ingredient in m_Session.PickedIngredients)
                {
                    var response = profile.Response(ingredient);
                    if (response == null || m_Responses.Has(ingredient) || m_Session.ResponseEnded(ingredient))
                        continue;
                    if (!IsReady(ingredient))
                    {
                        m_WaitingToBegin = true;
                        continue;
                    }

                    // Begin is true only the first time: the one tone sounds once per visit.
                    if (m_Responses.Begin(response))
                        Sound(ingredient, response);
                }
            }

            if (m_Responses.Count == 0)
                return false;
            // A response bound to a tone (the naseberry: dawn only) fades out when it is left and back in on return;
            // the magnolia's ends for the visit when midday is left.
            // Leaving the world is no change of tone: the last one stays until the world is gone.
            if (m_Session != null && m_Session.Layer >= 0)
                m_Tone = m_Session.Layer;
            var changed = m_Responses.Step(Time.deltaTime, m_Tone);
            foreach (var ingredient in m_Session.PickedIngredients)
                if (m_Responses.Ended(ingredient))
                    m_Session.MarkResponseEnded(ingredient);
            EmitIngredientMotes();
            UpdateLoops(profile);
            return changed;
        }

        bool m_WaitingToBegin;
        int m_Tone = -1;

        /// <summary>False while an object of <paramref name="ingredient"/> is still opening (or not yet open).</summary>
        bool IsReady(string ingredient)
        {
            if (m_Ingredients == null)
                return true;
            foreach (var i in m_Ingredients)
                if (i.IngredientName == ingredient && !i.CardReady)
                    return false;
            return true;
        }

        /// <summary>The responses' loops (the magnolia's pad): volume follows the blend, silent and stopped at 0.</summary>
        void UpdateLoops(PerfumeProfile profile)
        {
            if (profile == null || m_Ingredients == null)
                return;
            foreach (var i in m_Ingredients)
            {
                var response = profile.Response(i.IngredientName);
                if (response == null || response.loopSound == null)
                    continue;
                i.SetLoop(response.loopSound, response.loopVolume * m_Responses.Weight(i.IngredientName));
            }
        }

        void Sound(string ingredient, IngredientResponse response)
        {
            if (response.sound == null || m_Ingredients == null)
                return;
            // Once, from one object: the half in the hand if the ingredient has several (the naseberry), else the first.
            BaseIngredient from = null;
            foreach (var i in m_Ingredients)
            {
                if (i.IngredientName != ingredient)
                    continue;
                if (from == null || (i.IsHeld && !from.IsHeld))
                    from = i;
            }

            from?.PlayOnce(response.sound, response.soundVolume);
        }

        ParticleSystem.Particle[] m_MoteBuffer;

        /// <summary>
        /// A response that has left its tone (the naseberry outside dawn) takes its motes with it: those still alive near
        /// its ingredient end within its fade-out, so none are left when the response is gone. Others' motes stay.
        /// </summary>
        void EndMotesOutOfTone()
        {
            if (m_IngredientMotes == null || m_Ingredients == null || m_Session == null || m_IngredientMotes.particleCount == 0)
                return;
            var profile = m_Session.Worlds != null ? m_Session.Worlds.ActiveProfile : null;
            if (profile == null)
                return;
            var alive = -1;
            var changed = false;
            foreach (var ingredient in m_Ingredients)
            {
                var response = profile.Response(ingredient.IngredientName);
                if (response == null || response.onlyInLayer < 0 || IngredientResponses.ShowsIn(response, m_Tone) || !m_Responses.Has(response.name))
                    continue;
                if (alive < 0)
                {
                    if (m_MoteBuffer == null || m_MoteBuffer.Length < m_IngredientMotes.main.maxParticles)
                        m_MoteBuffer = new ParticleSystem.Particle[m_IngredientMotes.main.maxParticles];
                    alive = m_IngredientMotes.GetParticles(m_MoteBuffer);
                }

                var end = Mathf.Max(0.05f, response.fadeOutSeconds);
                for (var i = 0; i < alive; i++)
                {
                    if (m_MoteBuffer[i].remainingLifetime <= end || !IsMoteOf(ingredient, response, m_MoteBuffer[i].position))
                        continue;
                    m_MoteBuffer[i].remainingLifetime = end;
                    changed = true;
                }
            }

            if (changed)
                m_IngredientMotes.SetParticles(m_MoteBuffer, alive);
        }

        readonly List<Vector4> m_PlantsInReach = new List<Vector4>();
        float m_ReachOf = -1f;

        /// <summary>The builder's plants whose foot lies within <paramref name="radius"/> m of the standing spot.</summary>
        List<Vector4> PlantsWithin(float radius)
        {
            if (!Mathf.Approximately(radius, m_ReachOf))
            {
                m_ReachOf = radius;
                m_PlantsInReach.Clear();
                foreach (var p in m_RevivePlants)
                    if (new Vector2(p.x, p.z).magnitude <= radius)
                        m_PlantsInReach.Add(p);
            }

            return m_PlantsInReach;
        }

        /// <summary>Half the width round a plant's foot in which its motes start (metres).</summary>
        static float PlantSpread(Vector4 plant) => Mathf.Clamp(plant.w * 0.35f, 0.25f, 0.7f);

        /// <summary>The motes of a response that revives plants rise among them; any other's round its ingredient.</summary>
        bool RisesAmongPlants(IngredientResponse response) => response.reviveRadius > 0f && PlantsWithin(response.reviveRadius).Count > 0;

        bool IsMoteOf(BaseIngredient ingredient, IngredientResponse response, Vector3 p)
        {
            if (!RisesAmongPlants(response))
            {
                // Motes start within 0.25 m (sideways) of the ingredient and rise slowly: 0.45 m covers them.
                var home = ingredient.HomePosition;
                return new Vector2(p.x - home.x, p.z - home.z).sqrMagnitude <= 0.45f * 0.45f;
            }

            foreach (var plant in PlantsWithin(response.reviveRadius))
            {
                var reach = PlantSpread(plant) + 0.3f;
                if (new Vector2(p.x - plant.x, p.z - plant.z).sqrMagnitude <= reach * reach)
                    return true;
            }

            return false;
        }

        readonly HashSet<string> m_EmittedFor = new HashSet<string>();

        void EmitIngredientMotes()
        {
            if (m_IngredientMotes == null || m_Ingredients == null)
                return;
            EndMotesOutOfTone();
            // Once per ingredient, not per object: the naseberry's two halves share one response.
            m_EmittedFor.Clear();
            foreach (var ingredient in m_Ingredients)
            {
                if (!m_EmittedFor.Add(ingredient.IngredientName))
                    continue;
                var count = m_Responses.MotesToEmit(ingredient.IngredientName, Time.deltaTime);
                if (count <= 0)
                    continue;
                var response = m_Session.Worlds.ActiveProfile.Response(ingredient.IngredientName);
                var preset = response.particles;
                var amongPlants = RisesAmongPlants(response);
                var centre = ingredient.HomePosition + Vector3.up * preset.emitHeight;
                var drift = preset.direction.normalized * preset.speed;
                for (var i = 0; i < count; i++)
                {
                    var at = centre + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(-0.06f, 0.06f), Random.Range(-0.25f, 0.25f));
                    if (amongPlants)
                    {
                        var plants = PlantsWithin(response.reviveRadius);
                        var plant = plants[Random.Range(0, plants.Count)];
                        var spread = PlantSpread(plant);
                        at = new Vector3(plant.x + Random.Range(-spread, spread), plant.y + plant.w * Random.Range(0.2f, 0.9f), plant.z + Random.Range(-spread, spread));
                    }

                    var emit = new ParticleSystem.EmitParams
                    {
                        position = at,
                        velocity = drift + Random.insideUnitSphere * preset.spread,
                        startColor = preset.color,
                        startSize = preset.size * Random.Range(0.7f, 1.3f),
                        startLifetime = preset.lifetime,
                        applyShapeToPosition = false,
                    };
                    m_IngredientMotes.Emit(emit, 1);
                }
            }
        }

        /// <summary>0..1: how much the engraved ring under the bottle spot glows now.</summary>
        public float RingGlow => m_RingGlow;

        void UpdateRing()
        {
            if (m_Ring == null)
                return;
            var centre = m_Ring.transform.position;
            var bottle = m_Session != null ? m_Session.Assigned : null;
            var near = (bottle != null && bottle.IsHeld && Vector3.Distance(bottle.transform.position, centre) < m_RingReach)
                       || (m_Paper != null && m_Paper.IsHeld && Vector3.Distance(m_Paper.transform.position, centre) < m_RingReach);
            m_RingGlow = Mathf.MoveTowards(m_RingGlow, near ? 1f : 0f, Time.deltaTime / 0.4f);
            m_Ring.GetPropertyBlock(m_RingBlock);
            m_RingBlock.SetFloat(s_Glow, m_RingGlow);
            m_Ring.SetPropertyBlock(m_RingBlock);
        }

        void OnDestroy()
        {
            if (m_SkyMaterial != null)
                Destroy(m_SkyMaterial);
            // The globals outlive the world: leave no plant tinted for the next one.
            ApplyRevive(0f, Color.white, 0f);
        }

        static void ApplyRevive(float radius, Color tint, float amount, float saturation = 1f)
        {
            Shader.SetGlobalVector(s_Revive, new Vector4(radius, amount, saturation, 0f));
            Shader.SetGlobalVector(s_ReviveTint, tint);
        }

        /// <summary>
        /// Blends to <paramref name="layer"/> (0 top, 1 heart, 2 base: <paramref name="index"/>) over <paramref name="seconds"/>. The first call starts from the
        /// current fog and ambient light (the entrance), so the transition into the world is one blend.
        /// </summary>
        public void SetLayer(WorldLayer layer, int index, float seconds)
        {
            if (layer == null)
                return;

            if (!m_HasLook)
            {
                m_Now = Look.From(layer, index);
                m_Now.ambient = RenderSettings.ambientLight;
                m_Now.fog = RenderSettings.fogColor;
                m_HasLook = true;
                Shader.SetGlobalVector(s_Tone, m_Now.tone);
            }

            m_From = m_Now;
            m_To = Look.From(layer, index);
            m_Duration = Mathf.Max(0.05f, seconds);
            m_Blend = 0f;
            m_Particles.Retarget(layer.particles);
            m_Ambient.Retarget(layer.ambientClip, layer.ambientVolume);
            m_Sparkle.Retarget(layer.sparkleClip, layer.sparkleVolume);
            if (m_Sounds != null)
                m_Sounds.SetCalls(layer.calls);
        }

        float[] m_FadeFrom;
        AudioSource[] m_Sources;

        /// <summary>Fades the world's sound out and stops its particles (while it dissolves away).</summary>
        public void FadeOut(float t)
        {
            var sources = m_Sources;
            if (m_FadeFrom == null)
            {
                m_FadeFrom = new float[sources.Length];
                for (var i = 0; i < sources.Length; i++)
                    m_FadeFrom[i] = sources[i] != null ? sources[i].volume : 0f;
                m_Particles.Stop();
                if (m_Sounds != null)
                    m_Sounds.SetCalls(null);
                // The showroom takes over fog and ambient light.
                m_Blend = 1f;
                m_SwellAt = float.NegativeInfinity;
                m_Swelled = false;
            }

            var keep = 1f - Mathf.Clamp01(t);
            for (var i = 0; i < sources.Length; i++)
            {
                if (sources[i] != null)
                    sources[i].volume = m_FadeFrom[i] * keep;
            }
        }

        /// <summary>A short puff of the current layer's particles (spray in the world).</summary>
        public void Puff(Vector3 position, Vector3 direction)
        {
            m_PuffAt = Time.time;
            m_Particles.Puff(position, direction * 0.4f, 40);
        }

        /// <summary>The smell moment: the current tone grows a little warmer and brighter for a few seconds, with a rise of motes at <paramref name="position"/>.</summary>
        public void Swell(Vector3 position)
        {
            m_SwellAt = m_PuffAt = Time.time;
            m_Particles.Puff(position, Vector3.up * 0.15f, 40);
        }

        /// <summary>
        /// Something the visitor is in the middle of: a smell (its swell runs, or the damp strip is still at the nose) or an
        /// ingredient opening in the tone that shows. The time limit lets it finish (<see cref="SessionManager"/>).
        /// </summary>
        public bool IsMomentRunning
        {
            get
            {
                if (Time.time - m_SwellAt < Mathf.Max(0.1f, m_SwellSeconds) || (m_Paper != null && m_Paper.IsAtNose))
                    return true;
                foreach (var bloom in m_Blooms)
                    if (bloom.IsOpeningInView)
                        return true;
                return false;
            }
        }

        /// <summary>0 outside the swell, rising to 1 halfway and back to 0.</summary>
        public float SwellAmount
        {
            get
            {
                var t = (Time.time - m_SwellAt) / Mathf.Max(0.1f, m_SwellSeconds);
                return t >= 0f && t < 1f ? Mathf.Sin(t * Mathf.PI) : 0f;
            }
        }

        void Update()
        {
            if (m_PlayerBlob != null && m_Head != null)
            {
                var p = m_Head.position;
                m_PlayerBlob.position = new Vector3(p.x, 0.012f, p.z);
            }

            UpdateRing();
            // Once the world fades out, the showroom owns fog and ambient light: no response may write them again.
            var responding = m_FadeFrom == null && UpdateResponses();

            // No mote floats between the eyes and the bottle on the rock; a spray's or a swell's own motes may, for 4 s.
            if (m_Head != null && m_ReturnRock != null && m_Particles != null && Time.time - m_PuffAt > 4f)
                m_Particles.KeepClear(m_Head.position, m_ReturnRock.position + Vector3.up * 1.0f, m_ClearRadius);

            var swell = SwellAmount;
            if (!m_HasLook || (m_Blend >= 1f && swell <= 0f && !m_Swelled && !responding && !m_Responding))
                return;
            // One more frame after an ingredient's blend ends, so its final look is applied.
            m_Responding = responding;

            if (m_Blend < 1f)
            {
                m_Blend = Mathf.Min(1f, m_Blend + Time.deltaTime / m_Duration);
                var eased = Mathf.SmoothStep(0f, 1f, m_Blend);
                m_Now = Look.Lerp(m_From, m_To, eased);
                m_Particles.Step(eased);
                m_Ambient.Step(eased);
                m_Sparkle.Step(eased);
            }

            // The swell lifts the sun and warms the ambient light, then lets go (one more frame of the plain look).
            m_Swelled = swell > 0f;
            var look = m_Now;
            // The ingredients picked up so far (base notes step 3), over whatever tone shows; the swell goes on top.
            m_Responses.ApplyTo(ref look.sun, ref look.intensity, ref look.ambient, ref look.fog, ref look.fogStart, ref look.fogEnd);
            look.intensity *= 1f + 0.2f * swell;
            look.ambient = Color.Lerp(look.ambient, look.ambient * new Color(1.18f, 1.06f, 0.9f), swell);
            Apply(look);
            if (m_SkyMaterial != null)
                m_SkyMaterial.SetColor(s_SkyTint, m_Responses.SkyTint());
            Shader.SetGlobalColor(s_DistanceTint, m_Responses.SkyTint());
            m_Responses.Revive(out var reviveRadius, out var reviveTint, out var reviveAmount, out var reviveSaturation);
            ApplyRevive(reviveRadius, reviveTint, reviveAmount, reviveSaturation);
        }

        void Apply(in Look look)
        {
            if (m_SkyMaterial != null)
            {
                m_SkyMaterial.SetColor(s_Top, look.top);
                m_SkyMaterial.SetColor(s_Horizon, look.horizon);
                m_SkyMaterial.SetColor(s_Ground, look.ground);
                m_SkyMaterial.SetFloat(s_Stars, look.stars);
            }

            if (m_Sun != null)
            {
                m_Sun.color = look.sun;
                m_Sun.intensity = look.intensity;
                m_Sun.transform.rotation = look.sunRotation;
            }

            Shader.SetGlobalVector(s_Tone, look.tone);
            RenderSettings.ambientLight = look.ambient;
            RenderSettings.fogColor = look.fog;
            RenderSettings.fogStartDistance = look.fogStart;
            RenderSettings.fogEndDistance = look.fogEnd;
        }
    }
}
