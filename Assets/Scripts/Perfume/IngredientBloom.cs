using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// An ingredient that opens once (the midday magnolia, 2026-12-21): a closed bud until its first pick-up in the visit,
    /// then over <see cref="m_Seconds"/> the bud dissolves away while the open flower dissolves in through the same noise
    /// (Perfume/Desert's _BLOOM), growing a little from its centre, and a faint gold light rises at its centre. It runs
    /// on in a hand or on the tray; once open it stays open for the rest of the visit (the visit's record keeps it, so
    /// the open flower is there again if the world is entered anew). A crossfade between two models, not petal by petal.
    /// </summary>
    public class IngredientBloom : MonoBehaviour
    {
        static readonly int s_Fade = Shader.PropertyToID("_Fade");
        static readonly int s_FadeIn = Shader.PropertyToID("_FadeIn");
        static readonly int s_BloomGlow = Shader.PropertyToID("_BloomGlow");

        [SerializeField] BaseIngredient m_Ingredient;
        [SerializeField, Tooltip("The closed bud, shown until the bloom.")] Renderer m_Bud;
        [SerializeField, Tooltip("The open flower, shown from the bloom on.")] Renderer m_Open;
        [SerializeField, Tooltip("Seconds the bloom takes.")] float m_Seconds = 4f;
        [SerializeField, Tooltip("The open flower grows from this share of its size to full, about its centre.")] float m_FromScale = 0.45f;
        [SerializeField, Tooltip("The open flower's centre in this object's space (the gold light's middle, where it grows from).")] Vector3 m_Centre;
        [SerializeField, Tooltip("The gold light at the centre once open (HDR, faint).")] [ColorUsage(false, true)] Color m_Gold = new Color(0.5f, 0.36f, 0.1f);
        [SerializeField, Tooltip("Played once at the first pick-up: a soft breath of air.")] AudioClip m_PickUpSound;
        [SerializeField, Range(0f, 1f)] float m_PickUpVolume = 0.2f;
        [SerializeField, Tooltip("Played once as the bloom starts: a gentle tone as long as the bloom.")] AudioClip m_BloomSound;
        [SerializeField, Range(0f, 1f)] float m_BloomVolume = 0.25f;

        PerfumeSession m_Session;
        Material m_BudMaterial;
        Material m_OpenMaterial;
        float m_Progress = -1f;

        /// <summary>The bloom has started (it then always finishes).</summary>
        public bool HasStarted => m_Progress >= 0f;

        /// <summary>Fully open.</summary>
        public bool IsOpen => m_Progress >= 1f;

        /// <summary>0 closed, 1 open; -1 before the bloom.</summary>
        public float Progress => m_Progress;

        /// <summary>How far the bloom is, eased (what the fade and the growth use).</summary>
        public static float Eased(float progress) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));

        void Awake()
        {
            // The open flower's own copy of its material, made once.
            if (m_Open != null && m_Open.sharedMaterial != null)
            {
                m_OpenMaterial = new Material(m_Open.sharedMaterial) { name = m_Open.sharedMaterial.name + " (open)" };
                m_Open.sharedMaterial = m_OpenMaterial;
                m_OpenMaterial.SetFloat(s_FadeIn, 1f);
            }
        }

        void Start()
        {
            m_Session = FindFirstObjectByType<PerfumeSession>();
            // The bud's material is the ingredient's own glowing copy, made in its Awake (which may run after this Awake).
            m_BudMaterial = m_Bud != null ? m_Bud.sharedMaterial : null;

            var name = m_Ingredient != null ? m_Ingredient.IngredientName : "";
            Apply(m_Session != null && m_Session.HasBloomed(name) ? 1f : -1f);
        }

        void OnDestroy()
        {
            if (m_OpenMaterial != null)
                Destroy(m_OpenMaterial);
        }

        void Update()
        {
            if (m_Session == null || m_Ingredient == null || IsOpen)
                return;
            var name = m_Ingredient.IngredientName;
            if (!HasStarted)
            {
                // The first pick-up in the visit starts it, once.
                if (!m_Session.HasPicked(name))
                    return;
                m_Session.MarkBloomed(name);
                m_Ingredient.PlayOnce(m_PickUpSound, m_PickUpVolume);
                m_Ingredient.PlayOnce(m_BloomSound, m_BloomVolume);
                Apply(0f);
                return;
            }

            Apply(Mathf.Min(1f, m_Progress + Time.deltaTime / Mathf.Max(0.1f, m_Seconds)));
        }

        void Apply(float progress)
        {
            m_Progress = progress;
            var open = progress >= 0f;
            var e = open ? Eased(progress) : 0f;
            if (m_Bud != null)
                m_Bud.gameObject.SetActive(progress < 1f);
            if (m_Open != null)
            {
                m_Open.gameObject.SetActive(open);
                var s = Mathf.Lerp(m_FromScale, 1f, e);
                m_Open.transform.localScale = Vector3.one * s;
                m_Open.transform.localPosition = m_Centre - m_Centre * s;
            }

            if (m_BudMaterial != null)
            {
                m_BudMaterial.SetFloat(s_Fade, e);
                // The bud's dissolving edge is gold too, only while it goes.
                m_BudMaterial.SetColor(s_BloomGlow, progress > 0f && progress < 1f ? m_Gold : Color.black);
            }
            if (m_OpenMaterial != null)
            {
                m_OpenMaterial.SetFloat(s_Fade, e);
                m_OpenMaterial.SetColor(s_BloomGlow, m_Gold * e);
            }
        }
    }
}
