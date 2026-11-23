using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// Owns the room's wall, floor and ceiling materials. At startup it makes one runtime copy of each
    /// shared material (so Play mode never edits the assets) and from then on only changes colours on
    /// those copies: no new material instances, and SRP Batcher compatible.
    /// </summary>
    public class MoodMaterials : MonoBehaviour
    {
        static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int s_EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly int s_Smoothness = Shader.PropertyToID("_Smoothness");

        [SerializeField] Renderer[] m_Walls;
        [SerializeField] Renderer[] m_Floors;
        [SerializeField] Renderer[] m_Ceilings;

        Material m_Wall;
        Material m_Floor;
        Material m_Ceiling;

        void Awake()
        {
            m_Wall = Copy(m_Walls);
            m_Floor = Copy(m_Floors);
            m_Ceiling = Copy(m_Ceilings);
        }

        static Material Copy(Renderer[] renderers)
        {
            if (renderers == null || renderers.Length == 0 || renderers[0] == null)
                return null;

            var copy = new Material(renderers[0].sharedMaterial) { name = renderers[0].sharedMaterial.name + " (mood)" };
            foreach (var renderer in renderers)
            {
                if (renderer != null)
                    renderer.sharedMaterial = copy;
            }

            return copy;
        }

        /// <summary>Walls take the primary colour and the glow, the floor the secondary, the ceiling the ambient.</summary>
        public void Apply(Color wall, Color floor, Color ceiling, Color wallEmission, float smoothness)
        {
            if (m_Wall != null)
            {
                m_Wall.SetColor(s_BaseColor, wall);
                m_Wall.SetColor(s_EmissionColor, wallEmission);
                m_Wall.SetFloat(s_Smoothness, smoothness);
            }

            if (m_Floor != null)
            {
                m_Floor.SetColor(s_BaseColor, floor);
                m_Floor.SetFloat(s_Smoothness, Mathf.Clamp01(smoothness + 0.15f));
            }

            if (m_Ceiling != null)
            {
                m_Ceiling.SetColor(s_BaseColor, ceiling);
                m_Ceiling.SetColor(s_EmissionColor, wallEmission * 0.6f);
            }
        }

        void OnDestroy()
        {
            Destroy(m_Wall);
            Destroy(m_Floor);
            Destroy(m_Ceiling);
        }
    }
}
