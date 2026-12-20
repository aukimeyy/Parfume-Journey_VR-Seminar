using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// The cap's decisions as plain functions, so they can be tested without physics: when a loose cap counts as lost
    /// (and floats back to the bottle), and when a released cap may snap onto its seat.
    /// </summary>
    public static class CapRules
    {
        /// <summary>
        /// A loose cap is lost when it lies more than <paramref name="fallBelow"/> below the surface the bottle stands on
        /// (it fell off the table or the rock), or is farther than <paramref name="maxDistance"/> from the seat.
        /// Without a known surface (NaN) only the distance counts.
        /// </summary>
        public static bool IsLost(Vector3 cap, Vector3 seat, float surfaceHeight, float fallBelow, float maxDistance) =>
            (!float.IsNaN(surfaceHeight) && cap.y < surfaceHeight - fallBelow) || Vector3.Distance(cap, seat) > maxDistance;
    }
}
