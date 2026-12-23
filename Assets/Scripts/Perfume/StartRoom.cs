using System.Collections;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// The quiet room around the start panel (Phase 6.7 preparation): a floor, a horizon and a soft light, drawn behind
    /// everything. When the visit starts it fades into the plain glow the boutique comes out of, and is gone.
    /// </summary>
    public class StartRoom : MonoBehaviour
    {
        static readonly int s_Shown = Shader.PropertyToID("_Shown");

        [SerializeField] SessionManager m_Manager;
        [SerializeField] Renderer m_Renderer;
        [SerializeField] float m_FadeSeconds = 0.6f;

        MaterialPropertyBlock m_Block;

        public bool Shown => m_Renderer.enabled;

        void Awake()
        {
            m_Block = new MaterialPropertyBlock();
            m_Manager.Started += Leave;
        }

        void OnDestroy() => m_Manager.Started -= Leave;

        void Leave() => StartCoroutine(FadeOut());

        IEnumerator FadeOut()
        {
            for (var shown = 1f; shown > 0f; shown -= Time.unscaledDeltaTime / m_FadeSeconds)
            {
                m_Block.SetFloat(s_Shown, shown);
                m_Renderer.SetPropertyBlock(m_Block);
                yield return null;
            }

            m_Renderer.enabled = false;
        }
    }
}
