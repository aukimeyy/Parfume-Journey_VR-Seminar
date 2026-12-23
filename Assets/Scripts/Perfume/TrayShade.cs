using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// The baked shadow each ingredient lays on its tray goes when the ingredient is lifted and comes back as it floats home
    /// (Phase 6.3: before, a dark patch like a hole stayed). The tray's light is in its vertex colours; the bake keeps the
    /// bare tray's light and, for each ingredient, how much of it that ingredient lets through. The shadow follows the
    /// distance from the ingredient's place, so nothing is done while all lie still. No extra draw call.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public class TrayShade : MonoBehaviour
    {
        /// <summary>This far from its place (m) an ingredient shades the tray no more.</summary>
        public const float FreeAt = 0.1f;

        // A change of the shadow smaller than this cannot be seen.
        const float k_Step = 0.004f;

        [SerializeField, Tooltip("The tone whose sun lights this tray: 0 to 2.")] int m_Tone;
        [SerializeField] BaseIngredient[] m_Items = new BaseIngredient[0];
        [SerializeField, HideInInspector, Tooltip("The bare tray's light: sun and sky, two bytes per vertex.")] byte[] m_Bare = new byte[0];
        [SerializeField, HideInInspector, Tooltip("What each ingredient lets through, one after the other, two bytes per vertex.")] byte[] m_Through = new byte[0];

        Mesh m_Mesh;
        Color32[] m_Colours;
        float[] m_Lifted;

        /// <summary>How much of its shadow is gone, by the distance from its place: 0 none, 1 all.</summary>
        public static float Lifted(float distance) => Mathf.SmoothStep(0f, 1f, distance / FreeAt);

        /// <summary>The light under several ingredients, each lifted a little or fully (0 to 1).</summary>
        public static byte Light(byte bare, byte[] through, int at, int stride, float[] lifted)
        {
            var light = (float)bare;
            for (var i = 0; i < lifted.Length; i++)
                light *= Mathf.Lerp(through[at + i * stride] / 255f, 1f, lifted[i]);
            return (byte)(light + 0.5f);
        }

        void Awake() => m_Lifted = new float[m_Items.Length];

        void LateUpdate()
        {
            var changed = false;
            for (var i = 0; i < m_Items.Length; i++)
            {
                var item = m_Items[i];
                var lifted = item == null ? 0f : Lifted(Vector3.Distance(item.transform.position, item.HomePosition));
                if (Mathf.Abs(lifted - m_Lifted[i]) < k_Step && (lifted == m_Lifted[i] || (lifted > 0f && lifted < 1f)))
                    continue;
                m_Lifted[i] = lifted;
                changed = true;
            }

            if (changed)
                Apply();
        }

        void Apply()
        {
            if (m_Mesh == null)
            {
                // The object's own copy: the saved mesh keeps the light it was baked with.
                m_Mesh = GetComponent<MeshFilter>().mesh;
                m_Colours = m_Mesh.colors32;
            }

            var stride = m_Bare.Length;
            for (var v = 0; v < m_Colours.Length; v++)
            {
                m_Colours[v][m_Tone] = Light(m_Bare[v * 2], m_Through, v * 2, stride, m_Lifted);
                m_Colours[v].a = Light(m_Bare[v * 2 + 1], m_Through, v * 2 + 1, stride, m_Lifted);
            }

            m_Mesh.SetColors(m_Colours);
        }

        void OnDestroy()
        {
            if (m_Mesh != null)
                Destroy(m_Mesh);
        }
    }
}
