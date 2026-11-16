using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Essence
{
    /// <summary>
    /// Shows exactly one space at a time (the atelier, a fragrance world, or the neutral studio) and
    /// applies its sky, light, fog and ambience. Worlds are pre-built scene objects that are switched on;
    /// nothing is instantiated at runtime.
    /// </summary>
    public class FragranceEnvironmentController : MonoBehaviour
    {
        [Serializable]
        public class WorldEntry
        {
            public EnvironmentProfile profile;
            public EnvironmentPresetView view;
        }

        [SerializeField] List<WorldEntry> m_Worlds = new List<WorldEntry>();
        [SerializeField] EnvironmentProfile m_AtelierProfile;
        [SerializeField] EnvironmentProfile m_NeutralProfile;
        [SerializeField] GameObject m_NeutralRoot;
        [SerializeField] GameObject m_AtelierRoot;
        [SerializeField] GameObject m_WorldStageRoot;
        [SerializeField] Light m_Sun;
        [SerializeField] AudioSource m_Ambience;
        [SerializeField] float m_AmbienceFadeSeconds = 1.2f;

        Coroutine m_AmbienceFade;

        /// <summary>The space currently shown.</summary>
        public EnvironmentProfile CurrentSpace { get; private set; }

        /// <summary>Raised after the shown space changed.</summary>
        public event Action<EnvironmentProfile> SpaceChanged;

        /// <summary>Shows the atelier and hides every world.</summary>
        public void ShowAtelier()
        {
            SetActive(m_AtelierRoot, true);
            SetActive(m_WorldStageRoot, false);
            SetActive(m_NeutralRoot, false);
            foreach (var world in m_Worlds)
                SetActive(world.view != null ? world.view.gameObject : null, false);
            ApplyProfile(m_AtelierProfile, null);
        }

        /// <summary>
        /// Shows the perfume's presentation space: its fragrance world, or the neutral studio when
        /// <paramref name="neutral"/> is true (research condition A).
        /// </summary>
        public void ShowWorld(CreatedPerfume perfume, bool neutral)
        {
            SetActive(m_AtelierRoot, false);
            SetActive(m_WorldStageRoot, true);
            SetActive(m_NeutralRoot, neutral);

            EnvironmentProfile shown = neutral ? m_NeutralProfile : null;
            foreach (var world in m_Worlds)
            {
                var isMatch = !neutral && perfume != null && world.profile == perfume.World;
                SetActive(world.view != null ? world.view.gameObject : null, isMatch);
                if (!isMatch)
                    continue;

                shown = world.profile;
                if (world.view != null)
                    world.view.Apply(perfume);
            }

            if (shown == null)
            {
                Debug.LogWarning("[ESSENCE] No world is configured for this perfume; showing the neutral studio instead.", this);
                SetActive(m_NeutralRoot, true);
                shown = m_NeutralProfile;
            }

            ApplyProfile(shown, shown != null && shown.isNeutral ? null : perfume);
        }

        void ApplyProfile(EnvironmentProfile profile, CreatedPerfume perfume)
        {
            CurrentSpace = profile;
            if (profile == null)
                return;

            RenderSettings.skybox = profile.skybox;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = profile.ambientSky;
            RenderSettings.ambientEquatorColor = profile.ambientEquator;
            RenderSettings.ambientGroundColor = profile.ambientGround;
            RenderSettings.fog = profile.fog;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = profile.fogColor;
            RenderSettings.fogDensity = profile.fogDensity;

            if (m_Sun != null)
            {
                // Each note nudges the light colour a little: an editable artistic choice, not a measurement.
                var color = profile.sunColor;
                if (perfume != null)
                {
                    foreach (var note in perfume.Recipe.Notes())
                        color = Color.Lerp(color, note.lightTint, note.lightTintStrength);
                }

                m_Sun.color = color;
                m_Sun.intensity = profile.sunIntensity;
                m_Sun.transform.rotation = Quaternion.Euler(profile.sunEuler);
            }

            if (m_Ambience != null && isActiveAndEnabled)
            {
                if (m_AmbienceFade != null)
                    StopCoroutine(m_AmbienceFade);
                m_AmbienceFade = StartCoroutine(SwapAmbience(profile.ambience, profile.ambienceVolume));
            }

            SpaceChanged?.Invoke(profile);
        }

        IEnumerator SwapAmbience(AudioClip clip, float volume)
        {
            var half = Mathf.Max(0.05f, m_AmbienceFadeSeconds * 0.5f);
            if (m_Ambience.isPlaying && m_Ambience.clip != clip)
            {
                var from = m_Ambience.volume;
                for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / half)
                {
                    m_Ambience.volume = Mathf.Lerp(from, 0f, t);
                    yield return null;
                }
            }

            if (m_Ambience.clip != clip)
            {
                m_Ambience.Stop();
                m_Ambience.clip = clip;
                m_Ambience.volume = 0f;
                if (clip != null)
                    m_Ambience.Play();
            }

            if (clip != null)
            {
                var from = m_Ambience.volume;
                for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / half)
                {
                    m_Ambience.volume = Mathf.Lerp(from, volume, t);
                    yield return null;
                }

                m_Ambience.volume = volume;
            }

            m_AmbienceFade = null;
        }

        static void SetActive(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active)
                target.SetActive(active);
        }
    }
}
