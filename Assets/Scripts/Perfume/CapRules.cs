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
        /// (it fell off the table or the rock). However far the bottle is carried, a cap that lies on something waits there.
        /// Without a known surface (NaN) it is lost when it is farther than <paramref name="maxDistance"/> from the seat.
        /// </summary>
        public static bool IsLost(Vector3 cap, Vector3 seat, float surfaceHeight, float fallBelow, float maxDistance) =>
            float.IsNaN(surfaceHeight) ? Vector3.Distance(cap, seat) > maxDistance : cap.y < surfaceHeight - fallBelow;

        /// <summary>
        /// A released cap snaps on only when it is within <paramref name="snapDistance"/> of the seat and its axis is
        /// within <paramref name="maxAngle"/> degrees of the seat's (the cap is round, so turning about its own axis does not count).
        /// </summary>
        public static bool CanSnap(Vector3 cap, Quaternion capRotation, Vector3 seat, Quaternion seatRotation, float snapDistance, float maxAngle) =>
            Vector3.Distance(cap, seat) <= snapDistance && Vector3.Angle(capRotation * Vector3.up, seatRotation * Vector3.up) <= maxAngle;
    }
}
