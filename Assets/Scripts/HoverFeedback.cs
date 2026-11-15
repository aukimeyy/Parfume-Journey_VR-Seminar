using UnityEngine;

/// <summary>
/// Tints a product while an XR interactor hovers it. Highlight() and ResetColor() take no
/// arguments so they can be wired as persistent UnityEvent listeners on hoverEntered / hoverExited.
/// </summary>
public class HoverFeedback : MonoBehaviour
{
    static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int k_Color = Shader.PropertyToID("_Color");

    [SerializeField]
    Renderer m_Renderer;

    [SerializeField]
    Color m_HighlightColor = new Color(1f, 0.82f, 0.2f);

    Material m_Material;
    Color m_OriginalColor;
    int m_ColorProperty = -1;

    void Awake()
    {
        if (m_Renderer == null)
            m_Renderer = GetComponentInChildren<Renderer>();
        if (m_Renderer == null)
            return;

        // .material gives this object its own instance, so the shared asset is never tinted.
        m_Material = m_Renderer.material;
        if (m_Material.HasProperty(k_BaseColor))
            m_ColorProperty = k_BaseColor;
        else if (m_Material.HasProperty(k_Color))
            m_ColorProperty = k_Color;

        if (m_ColorProperty != -1)
            m_OriginalColor = m_Material.GetColor(m_ColorProperty);
    }

    public void Highlight()
    {
        if (m_ColorProperty != -1)
            m_Material.SetColor(m_ColorProperty, m_HighlightColor);
    }

    public void ResetColor()
    {
        if (m_ColorProperty != -1)
            m_Material.SetColor(m_ColorProperty, m_OriginalColor);
    }

    void OnDestroy()
    {
        if (m_Material != null)
            Destroy(m_Material);
    }
}
