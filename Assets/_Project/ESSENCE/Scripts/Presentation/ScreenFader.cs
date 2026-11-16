using System.Collections;
using UnityEngine;

namespace Essence
{
    /// <summary>
    /// Fades the view to a dark colour and back using a small sphere around the head.
    /// Used so that changing place never shows motion: the comfort-safe way to travel in VR.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] Renderer m_Renderer;
        [SerializeField] Color m_Color = new Color(0.03f, 0.03f, 0.03f, 1f);

        MaterialPropertyBlock m_Block;
        float m_Alpha;

        public float Alpha => m_Alpha;

        void Awake()
        {
            m_Block = new MaterialPropertyBlock();
            SetAlpha(0f);
        }

        /// <summary>Animates the fade to <paramref name="target"/> (0 = clear, 1 = dark).</summary>
        public IEnumerator Fade(float target, float seconds)
        {
            var start = m_Alpha;
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds))
            {
                SetAlpha(Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }

            SetAlpha(target);
        }

        void SetAlpha(float alpha)
        {
            m_Alpha = alpha;
            if (m_Renderer == null)
                return;

            m_Renderer.enabled = alpha > 0.001f;
            var color = m_Color;
            color.a = alpha;
            m_Block.SetColor(k_BaseColor, color);
            m_Renderer.SetPropertyBlock(m_Block);
        }
    }
}
