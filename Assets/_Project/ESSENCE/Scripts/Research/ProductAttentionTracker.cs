using UnityEngine;

namespace Essence
{
    /// <summary>
    /// Adds up (a) how long the head points roughly at the product and (b) how long the participant
    /// stands at the display. This is a head-direction PROXY for visual attention. It is not eye
    /// tracking and must not be reported as such. Only totals are kept; no pose trace is stored.
    /// </summary>
    public class ProductAttentionTracker : MonoBehaviour
    {
        [SerializeField] Transform m_Head;
        [SerializeField] Transform m_Product;
        [SerializeField] float m_SampleInterval = 0.1f;

        Transform m_Display;
        float m_AngleDegrees = 15f;
        float m_DisplayRadius = 1.5f;
        float m_Timer;

        public bool Tracking { get; private set; }
        public float HeadDwellSeconds { get; private set; }
        public float AtDisplaySeconds { get; private set; }

        /// <summary>Starts counting from zero for the given display.</summary>
        public void Begin(Transform display, float angleDegrees, float displayRadius)
        {
            m_Display = display;
            m_AngleDegrees = angleDegrees;
            m_DisplayRadius = displayRadius;
            HeadDwellSeconds = 0f;
            AtDisplaySeconds = 0f;
            m_Timer = 0f;
            Tracking = true;
        }

        public void Stop()
        {
            Tracking = false;
        }

        void Update()
        {
            if (!Tracking || m_Head == null)
                return;

            m_Timer += Time.unscaledDeltaTime;
            if (m_Timer < m_SampleInterval)
                return;

            var elapsed = m_Timer;
            m_Timer = 0f;

            if (m_Product != null)
            {
                var toProduct = m_Product.position - m_Head.position;
                if (toProduct.sqrMagnitude > 0.0001f && toProduct.magnitude < 4f && Vector3.Angle(m_Head.forward, toProduct) <= m_AngleDegrees)
                    HeadDwellSeconds += elapsed;
            }

            if (m_Display != null)
            {
                var flat = m_Display.position - m_Head.position;
                flat.y = 0f;
                if (flat.magnitude <= m_DisplayRadius)
                    AtDisplaySeconds += elapsed;
            }
        }
    }
}
