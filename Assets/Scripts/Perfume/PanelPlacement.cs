using UnityEngine;

namespace Perfume
{
    /// <summary>Where the floating panels stand: at a direction around the visitor's head, turned to face them.</summary>
    public static class PanelPlacement
    {
        /// <summary>The direction the head faces, in degrees around the vertical.</summary>
        public static float Yaw(Transform head)
        {
            var forward = head.forward;
            return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        }

        public static void Place(Transform panel, Transform head, float yaw, float distance, float drop)
        {
            var position = head.position + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * distance + Vector3.down * drop;
            panel.SetPositionAndRotation(position, Quaternion.LookRotation(position - head.position, Vector3.up));
        }
    }
}
