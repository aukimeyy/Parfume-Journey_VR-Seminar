using UnityEngine;
using UnityEngine.UI;

namespace Perfume
{
    /// <summary>
    /// Shown in front of the visitor when the time in the world is up. A placeholder: the post-survey comes
    /// here later. Its button ends the session and opens the start panel for the next visitor.
    /// </summary>
    public class EndPanel : MonoBehaviour
    {
        [SerializeField] SessionManager m_Manager;
        [SerializeField] CanvasGroup m_Panel;
        [SerializeField] Button m_Finish;
        [SerializeField, Tooltip("Metres in front of the eyes.")] float m_Distance = 0.7f;
        [SerializeField, Tooltip("Metres below eye height.")] float m_Drop = 0.1f;

        public bool Shown => m_Panel.gameObject.activeSelf;
        public Button FinishButton => m_Finish;

        void Awake()
        {
            m_Finish.onClick.AddListener(m_Manager.Finish);
            m_Panel.gameObject.SetActive(false);
        }

        public void Show()
        {
            var head = Camera.main.transform;
            PanelPlacement.Place(m_Panel.transform, head, PanelPlacement.Yaw(head), m_Distance, m_Drop);
            m_Panel.gameObject.SetActive(true);
        }
    }
}
