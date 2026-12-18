using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// The soft dark spot under a bottle that stands somewhere: shown while it rests on its riser or on the world's
    /// rock, hidden while it is held, floats or is out of view. Without it the bottle looks pasted onto the stone.
    /// </summary>
    public class ContactShadow : MonoBehaviour
    {
        [SerializeField] PerfumeBottle m_Bottle;
        [SerializeField] GameObject m_Shadow;

        public bool IsVisible => m_Shadow.activeSelf;

        void LateUpdate()
        {
            var rests = m_Bottle.IsShown && !m_Bottle.IsHeld && (m_Bottle.IsHome || m_Bottle.IsAway);
            if (m_Shadow.activeSelf != rests)
                m_Shadow.SetActive(rests);
        }
    }
}
