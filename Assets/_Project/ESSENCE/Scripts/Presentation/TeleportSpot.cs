using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Essence
{
    /// <summary>
    /// A marked spot on the floor: point at it with a hand and pinch (or aim a controller's teleport arc
    /// at it) to move there. The ring brightens while it is pointed at and disappears while the user is
    /// standing on it, so only the places you can go to are shown.
    /// </summary>
    [RequireComponent(typeof(TeleportationAnchor))]
    public class TeleportSpot : MonoBehaviour
    {
        static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int s_EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Renderer m_Ring;
        [SerializeField] Transform m_Head;
        [SerializeField] float m_HideRadius = 0.55f;
        [SerializeField] Color m_IdleColor = new Color(0.75f, 0.62f, 0.42f);
        [SerializeField] Color m_IdleEmission = new Color(0.35f, 0.27f, 0.16f);
        [SerializeField] Color m_HoverColor = new Color(1f, 0.88f, 0.62f);
        [SerializeField] Color m_HoverEmission = new Color(1.6f, 1.25f, 0.8f);

        TeleportationAnchor m_Anchor;
        Collider m_Collider;
        MaterialPropertyBlock m_Block;
        bool m_Hovered;

        void Awake()
        {
            m_Anchor = GetComponent<TeleportationAnchor>();
            m_Collider = GetComponent<Collider>();
            m_Block = new MaterialPropertyBlock();
        }

        void OnEnable()
        {
            m_Anchor.hoverEntered.AddListener(OnHoverEntered);
            m_Anchor.hoverExited.AddListener(OnHoverExited);
            m_Hovered = false;
            ApplyColor();
        }

        void OnDisable()
        {
            m_Anchor.hoverEntered.RemoveListener(OnHoverEntered);
            m_Anchor.hoverExited.RemoveListener(OnHoverExited);
        }

        void Update()
        {
            if (m_Head == null)
                return;

            var offset = m_Head.position - transform.position;
            offset.y = 0f;
            var occupied = offset.sqrMagnitude < m_HideRadius * m_HideRadius;
            if (m_Ring != null)
                m_Ring.enabled = !occupied;
            if (m_Collider != null)
                m_Collider.enabled = !occupied;
        }

        void OnHoverEntered(HoverEnterEventArgs args) => SetHovered(m_Anchor.isHovered);

        void OnHoverExited(HoverExitEventArgs args) => SetHovered(m_Anchor.isHovered);

        void SetHovered(bool hovered)
        {
            if (m_Hovered == hovered)
                return;

            m_Hovered = hovered;
            ApplyColor();
        }

        void ApplyColor()
        {
            if (m_Ring == null)
                return;

            m_Ring.GetPropertyBlock(m_Block);
            m_Block.SetColor(s_BaseColor, m_Hovered ? m_HoverColor : m_IdleColor);
            m_Block.SetColor(s_EmissionColor, m_Hovered ? m_HoverEmission : m_IdleEmission);
            m_Ring.SetPropertyBlock(m_Block);
        }
    }
}
