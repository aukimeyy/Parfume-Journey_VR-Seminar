using UnityEngine;

namespace Essence
{
    /// <summary>
    /// The scene side of one fragrance world: its accent groups (one per note, named "Accent_&lt;tag&gt;")
    /// and the parts that take the perfume's colours.
    /// </summary>
    public class EnvironmentPresetView : MonoBehaviour
    {
        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int k_EmissionColor = Shader.PropertyToID("_EmissionColor");
        const string k_AccentPrefix = "Accent_";

        [SerializeField] GameObject[] m_AccentGroups;
        [SerializeField] ParticleSystem[] m_TintedParticles;
        [SerializeField] Renderer[] m_TintedRenderers;

        MaterialPropertyBlock m_Block;

        /// <summary>Switches on the accents of the perfume's notes and applies its colours.</summary>
        public void Apply(CreatedPerfume perfume)
        {
            if (m_AccentGroups != null)
            {
                foreach (var group in m_AccentGroups)
                {
                    if (group == null)
                        continue;

                    var tag = group.name.StartsWith(k_AccentPrefix) ? group.name.Substring(k_AccentPrefix.Length) : group.name;
                    group.SetActive(perfume != null && perfume.AccentTags.Contains(tag));
                }
            }

            if (perfume == null)
                return;

            var heart = perfume.Recipe.Heart;
            if (m_TintedParticles != null)
            {
                foreach (var particles in m_TintedParticles)
                {
                    if (particles == null)
                        continue;

                    var main = particles.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(heart.primaryColor, heart.accentColor);
                }
            }

            if (m_TintedRenderers == null)
                return;

            if (m_Block == null)
                m_Block = new MaterialPropertyBlock();
            var colors = new[] { perfume.Recipe.Top.primaryColor, heart.primaryColor, perfume.Recipe.Base.primaryColor };
            for (var i = 0; i < m_TintedRenderers.Length; i++)
            {
                if (m_TintedRenderers[i] == null)
                    continue;

                var color = colors[i % colors.Length];
                m_TintedRenderers[i].GetPropertyBlock(m_Block);
                m_Block.SetColor(k_BaseColor, color);
                m_Block.SetColor(k_EmissionColor, color * 0.6f);
                m_TintedRenderers[i].SetPropertyBlock(m_Block);
            }
        }
    }
}
