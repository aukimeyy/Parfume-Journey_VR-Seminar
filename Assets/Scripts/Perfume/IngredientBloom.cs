using System;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// An ingredient that opens once (the midday magnolia, 2026-12-21): a closed bud until its first pick-up in the visit,
    /// then over <see cref="m_Seconds"/> it opens, in a hand or on the tray; once open it stays open for the rest of the
    /// visit (the visit's record keeps it, so the open flower is there again if the world is entered anew). A faint gold
    /// light rises at the centre. Two ways to open, chosen by <see cref="m_Mode"/>:
    /// <list type="bullet">
    /// <item><b>PetalSplit</b> (default): the flower is in pieces (petals, stamens, centre). Each piece goes from its closed
    /// pose (fitted from the bud by the builder) to its open pose over its own window of the bloom, turning about its
    /// base; the bud, drawn over the closed pieces, dissolves away as the first petals move, and its
    /// hint glow fades with it. At the end the pieces give way to the one open flower model (the same vertices).</item>
    /// <item><b>Crossfade</b>: the bud dissolves away while the open flower dissolves in through the same noise (Perfume/Desert's
    /// _BLOOM), growing a little from its centre.</item>
    /// </list>
    /// Nothing here is the magnolia's own: the pieces, poses and windows come from the builder.
    /// </summary>
    public class IngredientBloom : MonoBehaviour
    {
        public enum BloomMode
        {
            PetalSplit,
            Crossfade,
        }

        /// <summary>One piece of the flower: how it sits closed and when it opens.</summary>
        [Serializable]
        public struct Piece
        {
            [Tooltip("The piece; open, its transform is the identity under the pieces' parent.")]
            public Transform transform;
            [Tooltip("The point it turns about (its base), in the parent's space, open.")]
            public Vector3 pivot;
            [Tooltip("Closed: where the pivot is.")]
            public Vector3 closedPivot;
            [Tooltip("Closed: its turn (open is none).")]
            public Quaternion closedRotation;
            [Tooltip("Closed: its size (open is 1).")]
            public float closedScale;
            [Tooltip("Share of the bloom at which it starts to open (0..1).")]
            public float start;
            [Tooltip("Share of the bloom it takes to open; start + window is at most 1.")]
            public float window;
        }

        static readonly int s_Fade = Shader.PropertyToID("_Fade");
        static readonly int s_FadeIn = Shader.PropertyToID("_FadeIn");
        static readonly int s_BloomGlow = Shader.PropertyToID("_BloomGlow");

        [SerializeField, Tooltip("PetalSplit: petals open one after another (default). Crossfade: the bud fades into the open flower (2026-12-21 first version, kept to compare).")]
        BloomMode m_Mode = BloomMode.PetalSplit;
        [SerializeField] BaseIngredient m_Ingredient;
        [SerializeField, Tooltip("The closed bud, shown until the bloom; it carries the hint glow.")] Renderer m_Bud;
        [SerializeField, Tooltip("The open flower, shown once open (and through the Crossfade bloom).")] Renderer m_Open;
        [SerializeField, Tooltip("Seconds the bloom takes.")] float m_Seconds = 4f;
        [SerializeField, Tooltip("Crossfade: the open flower grows from this share of its size to full, about its centre.")] float m_FromScale = 0.45f;
        [SerializeField, Tooltip("The open flower's centre in this object's space (the gold light's middle, where it grows from).")] Vector3 m_Centre;
        [SerializeField, Tooltip("The gold light at the centre once open (HDR, faint).")] [ColorUsage(false, true)] Color m_Gold = new Color(0.5f, 0.36f, 0.1f);
        [SerializeField, Tooltip("PetalSplit: the parent of the pieces, shown only while it opens.")] Transform m_PieceRoot;
        [SerializeField, Tooltip("PetalSplit: the pieces, outer first.")] Piece[] m_Pieces = Array.Empty<Piece>();
        [SerializeField, Tooltip("PetalSplit: seconds the bud (and its glow) takes to fade away at the start.")] float m_BudFadeSeconds = 1f;
        [SerializeField, Tooltip("PetalSplit: seconds the bud stays whole while the first petals already leave it.")] float m_BudStaysSeconds;
        [SerializeField, Tooltip("PetalSplit: the bud is drawn this much larger, about the centre, so it lies over the closed pieces.")] float m_BudOverScale = 1.01f;
        [SerializeField, Tooltip("PetalSplit: share of the bloom at which the gold light starts to rise (as the inner petals open).")] float m_GoldFrom = 0.43f;
        [SerializeField, Tooltip("Played once at the first pick-up: a soft breath of air.")] AudioClip m_PickUpSound;
        [SerializeField, Range(0f, 1f)] float m_PickUpVolume = 0.2f;
        [SerializeField, Tooltip("Played once as the bloom starts: a gentle tone as long as the bloom.")] AudioClip m_BloomSound;
        [SerializeField, Range(0f, 1f)] float m_BloomVolume = 0.25f;

        [SerializeField, Tooltip("The boxes a hand takes it by: round the closed one, then round the open one.")] BoxCollider[] m_Boxes;
        [SerializeField] Bounds[] m_ClosedBoxes, m_OpenBoxes;

        PerfumeSession m_Session;
        Material m_BudMaterial;
        Material m_OpenMaterial;
        Material m_PieceMaterial;
        float m_Progress = -1f;

        /// <summary>How it opens.</summary>
        public BloomMode Mode => m_Mode;

        /// <summary>The bloom has started (it then always finishes).</summary>
        public bool HasStarted => m_Progress >= 0f;

        /// <summary>Fully open.</summary>
        public bool IsOpen => m_Progress >= 1f;

        /// <summary>It is opening now, and the visitor can see it: its tone shows.</summary>
        public bool IsOpeningInView => HasStarted && !IsOpen && m_Session != null && m_Ingredient != null && m_Session.Layer == m_Ingredient.Layer;

        /// <summary>0 closed, 1 open; -1 before the bloom.</summary>
        public float Progress => m_Progress;

        /// <summary>The pieces (PetalSplit), for checks and stills.</summary>
        public int PieceCount => m_Pieces.Length;

        /// <summary>The parent of the pieces (PetalSplit): shown only while it opens, in place of the open flower.</summary>
        public Transform PieceRoot => m_PieceRoot;

        /// <summary>How far the bloom is, eased (what the fade and the growth use).</summary>
        public static float Eased(float progress) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));

        /// <summary>How far a piece that opens over [start, start + window] of the bloom is at <paramref name="progress"/>, eased.</summary>
        public static float PieceOpen(float progress, float start, float window) =>
            Eased(window > 0f ? (progress - start) / window : progress >= start ? 1f : 0f);

        bool Split => m_Mode == BloomMode.PetalSplit && m_PieceRoot != null && m_Pieces.Length > 0;

        void Awake()
        {
            // Own copies of the materials, made once: the open flower's (it fades in for the Crossfade) and the pieces'
            // (one for all, for the gold light).
            if (m_Open != null && m_Open.sharedMaterial != null)
            {
                m_OpenMaterial = new Material(m_Open.sharedMaterial) { name = m_Open.sharedMaterial.name + " (open)" };
                m_Open.sharedMaterial = m_OpenMaterial;
                m_OpenMaterial.SetFloat(s_FadeIn, 1f);
            }

            if (m_PieceRoot != null)
            {
                var renderers = m_PieceRoot.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length > 0 && renderers[0].sharedMaterial != null)
                {
                    m_PieceMaterial = new Material(renderers[0].sharedMaterial) { name = renderers[0].sharedMaterial.name + " (pieces)" };
                    foreach (var r in renderers)
                        r.sharedMaterial = m_PieceMaterial;
                }
            }

            // PetalSplit: the bud's hint glow fades with the bud instead of stopping at once.
            if (m_Ingredient != null)
                m_Ingredient.GlowFadeOutSeconds = Split ? m_BudStaysSeconds + m_BudFadeSeconds : 0f;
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
            if (m_PieceMaterial != null)
                Destroy(m_PieceMaterial);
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

        /// <summary>
        /// Shows the bloom at <paramref name="progress"/> (-1 closed, 0..1 opening, 1 open) without sound or record: for
        /// the Editor's bloom scrub only. It goes on from there unless time is stopped.
        /// </summary>
        public void Scrub(float progress) => Apply(Mathf.Clamp(progress, -1f, 1f));

        void Apply(float progress)
        {
            m_Progress = progress;
            var shape = IsOpen ? m_OpenBoxes : m_ClosedBoxes;
            for (var i = 0; m_Boxes != null && i < m_Boxes.Length; i++)
            {
                m_Boxes[i].center = shape[i].center;
                m_Boxes[i].size = shape[i].size;
            }

            if (Split)
                ApplySplit(progress);
            else
                ApplyCrossfade(progress);
        }

        void ApplyCrossfade(float progress)
        {
            var open = progress >= 0f;
            var e = open ? Eased(progress) : 0f;
            if (m_PieceRoot != null)
                m_PieceRoot.gameObject.SetActive(false);
            if (m_Bud != null)
            {
                m_Bud.gameObject.SetActive(progress < 1f);
                SetAbout(m_Bud.transform, 1f);
            }
            if (m_Open != null)
            {
                m_Open.gameObject.SetActive(open);
                SetAbout(m_Open.transform, Mathf.Lerp(m_FromScale, 1f, e));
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

        void ApplySplit(float progress)
        {
            var opening = progress >= 0f && progress < 1f;
            var open = progress >= 1f;
            // The bud: whole before, then dissolving away as it starts to open, a little larger than the closed pieces.
            var budFade = progress < 0f ? 0f : Eased((progress * m_Seconds - m_BudStaysSeconds) / Mathf.Max(0.05f, m_BudFadeSeconds));
            if (m_Bud != null)
            {
                m_Bud.gameObject.SetActive(!open && budFade < 1f);
                SetAbout(m_Bud.transform, opening ? m_BudOverScale : 1f);
            }
            if (m_BudMaterial != null)
            {
                m_BudMaterial.SetFloat(s_Fade, budFade);
                m_BudMaterial.SetColor(s_BloomGlow, opening && budFade > 0f ? m_Gold : Color.black);
            }

            // The pieces, only while it opens; then the one open flower, the same vertices in the same place.
            m_PieceRoot.gameObject.SetActive(opening);
            if (opening)
            {
                foreach (var piece in m_Pieces)
                    Pose(piece, PieceOpen(progress, piece.start, piece.window));
            }

            var gold = m_Gold * Eased((progress - m_GoldFrom) / Mathf.Max(0.05f, 1f - m_GoldFrom));
            if (m_PieceMaterial != null)
                m_PieceMaterial.SetColor(s_BloomGlow, opening ? gold : Color.black);
            if (m_Open != null)
            {
                m_Open.gameObject.SetActive(open);
                SetAbout(m_Open.transform, 1f);
            }
            if (m_OpenMaterial != null)
            {
                m_OpenMaterial.SetFloat(s_Fade, open ? 1f : 0f);
                m_OpenMaterial.SetColor(s_BloomGlow, open ? m_Gold : Color.black);
            }
        }

        /// <summary>A piece <paramref name="w"/> of the way from closed (0) to open (1), turning about its base.</summary>
        static void Pose(Piece piece, float w)
        {
            if (piece.transform == null)
                return;
            var rotation = Quaternion.Slerp(piece.closedRotation, Quaternion.identity, w);
            var scale = Mathf.Lerp(piece.closedScale, 1f, w);
            var pivot = Vector3.Lerp(piece.closedPivot, piece.pivot, w);
            piece.transform.localRotation = rotation;
            piece.transform.localScale = Vector3.one * scale;
            // The base where it is now, the rest turned and sized about it.
            piece.transform.localPosition = pivot - rotation * (piece.pivot * scale);
        }

        /// <summary>Sizes <paramref name="t"/> to <paramref name="scale"/> about the flower's centre.</summary>
        void SetAbout(Transform t, float scale)
        {
            t.localScale = Vector3.one * scale;
            t.localPosition = m_Centre - m_Centre * scale;
        }
    }
}
