using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// Twice a second, notes whether the visitor's head points at their bottle: a ray straight out of the head
    /// camera, value 1 if the first thing it meets is the bottle, else 0. It only meets solid things on the
    /// Default layer, so particles, haze and panels never get in the way. Head direction, not eye tracking.
    /// </summary>
    public class GazeSampler : MonoBehaviour
    {
        [SerializeField] SessionLogger m_Log;
        [SerializeField] PerfumeSession m_Session;
        [SerializeField, Tooltip("Samples per second.")] float m_Rate = 2f;
        [SerializeField] float m_MaxDistance = 10f;
        [SerializeField] LayerMask m_Solid = 1;

        Transform m_Head;
        float m_Next;

        void Update()
        {
            if (!m_Log.IsOpen || m_Session.Assigned == null || m_Session.Ended || Time.unscaledTime < m_Next)
                return;
            m_Next = Time.unscaledTime + 1f / m_Rate;
            if (m_Head == null)
            {
                if (Camera.main == null)
                    return;
                m_Head = Camera.main.transform;
            }

            m_Log.Write("gaze", m_Session.Assigned.Profile.displayName, IsOnBottle() ? "1" : "0");
        }

        bool IsOnBottle()
        {
            if (!Physics.Raycast(m_Head.position, m_Head.forward, out var hit, m_MaxDistance, m_Solid, QueryTriggerInteraction.Ignore))
                return false;
            var bottle = m_Session.Assigned;
            // The cap counts only while it is on the bottle: a cap lying on the table or rock is not the bottle.
            return hit.collider.transform.IsChildOf(bottle.transform) || (bottle.Cap != null && bottle.Cap.IsOn && hit.collider.transform.IsChildOf(bottle.Cap.transform));
        }
    }
}
