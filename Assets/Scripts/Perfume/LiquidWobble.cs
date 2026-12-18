using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// The perfume moves when the bottle does: its surface leans against the movement like real liquid, swings a little
    /// and settles. Perfume/Liquid already keeps the surface level while the bottle tilts; this adds the slosh, as the
    /// surface's slope along the world's x and z.
    /// </summary>
    public class LiquidWobble : MonoBehaviour
    {
        static readonly int s_WobbleX = Shader.PropertyToID("_WobbleX");
        static readonly int s_WobbleZ = Shader.PropertyToID("_WobbleZ");

        [SerializeField] Renderer m_Liquid;
        [SerializeField, Tooltip("How fast the surface swings back.")] float m_Stiffness = 70f;
        [SerializeField, Tooltip("How fast the swinging dies down.")] float m_Damping = 5f;
        [SerializeField, Tooltip("Steepest slope (0.2 = 2 mm per cm).")] float m_MaxSlope = 0.2f;

        MaterialPropertyBlock m_Block;
        Vector3 m_LastPosition;
        Vector2 m_Velocity, m_Slope, m_SlopeSpeed;

        public Vector2 Slope => m_Slope;

        void OnEnable()
        {
            m_Block ??= new MaterialPropertyBlock();
            m_LastPosition = m_Liquid.bounds.center;
            m_Velocity = m_Slope = m_SlopeSpeed = Vector2.zero;
        }

        void LateUpdate()
        {
            var dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f)
                return;
            var position = m_Liquid.bounds.center;
            var moved = position - m_LastPosition;
            m_LastPosition = position;
            // A jump (seated, replaced) is not a movement of the hand.
            var velocity = moved.magnitude > 0.5f ? Vector2.zero : new Vector2(moved.x, moved.z) / dt;
            // Smoothed over about 50 ms, so the jitter of hand tracking does not make the surface tremble.
            var smooth = Vector2.Lerp(m_Velocity, velocity, 1f - Mathf.Exp(-dt / 0.05f));
            var lean = -(smooth - m_Velocity) / dt / 9.81f;
            m_Velocity = smooth;
            if (lean.sqrMagnitude < 1e-6f && m_Slope.sqrMagnitude < 1e-7f && m_SlopeSpeed.sqrMagnitude < 1e-6f)
                return;

            m_SlopeSpeed += ((Vector2.ClampMagnitude(lean, 1f) - m_Slope) * m_Stiffness - m_SlopeSpeed * m_Damping) * dt;
            m_Slope = Vector2.ClampMagnitude(m_Slope + m_SlopeSpeed * dt, m_MaxSlope);
            m_Liquid.GetPropertyBlock(m_Block);
            m_Block.SetFloat(s_WobbleX, m_Slope.x);
            m_Block.SetFloat(s_WobbleZ, m_Slope.y);
            m_Liquid.SetPropertyBlock(m_Block);
        }
    }
}
