using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// The cap's decisions as plain functions, so they can be tested without physics: when a loose cap counts as lost
    /// (and floats back to the bottle), when a released cap may snap onto its seat, and when it would fall through the
    /// bottle and slides off beside it instead (Phase 6.0; the two never collide).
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

        /// <summary>Kept free between the cap and the glass when it has slid off.</summary>
        const float k_Gap = 0.005f;

        /// <summary>
        /// A cap let go here (its middle; <paramref name="radius"/> reaches its farthest corner) would fall through the
        /// bottle: it is within <paramref name="near"/> of the nozzle, or over or in the glass (its box in the world) up to
        /// <paramref name="above"/> over the nozzle.
        /// </summary>
        public static bool InTheWay(Vector3 cap, float radius, Vector3 nozzle, Bounds glass, float near, float above)
        {
            if (Vector3.Distance(cap, nozzle) <= near)
                return true;
            return Mathf.Abs(cap.x - glass.center.x) < glass.extents.x + radius && Mathf.Abs(cap.z - glass.center.z) < glass.extents.z + radius &&
                   cap.y > glass.min.y && cap.y <= nozzle.y + above;
        }

        /// <summary>
        /// The level direction in which a cap slides off: the side of the bottle it is on already, else the side it leans
        /// to, else <paramref name="side"/>.
        /// </summary>
        public static Vector3 SlideDirection(Vector3 fromGlass, Vector3 capUp, Vector3 side)
        {
            fromGlass.y = capUp.y = side.y = 0f;
            if (fromGlass.magnitude > 0.003f)
                return fromGlass.normalized;
            if (capUp.magnitude > 0.1f)
                return capUp.normalized;
            return side.magnitude > 0.1f ? side.normalized : Vector3.left;
        }

        /// <summary>
        /// How far a cap slides: first up by <paramref name="lift"/>, clear of the nozzle (none when it is beside the
        /// glass, not above it), then <paramref name="across"/> along <paramref name="direction"/>, clear of the glass.
        /// </summary>
        public static void SlidePath(Vector3 cap, float radius, Vector3 nozzle, Bounds glass, Vector3 direction, out float lift, out float across)
        {
            lift = cap.y > glass.max.y ? Mathf.Max(0f, nozzle.y + radius - cap.y) : 0f;
            across = Mathf.Max(0f, Mathf.Min(
                ToTheEdge(cap.x - glass.center.x, direction.x, glass.extents.x + radius + k_Gap),
                ToTheEdge(cap.z - glass.center.z, direction.z, glass.extents.z + radius + k_Gap)));
        }

        static float ToTheEdge(float offset, float direction, float half) =>
            Mathf.Abs(direction) < 1e-4f ? float.PositiveInfinity : (half - Mathf.Sign(direction) * offset) / Mathf.Abs(direction);

        /// <summary>Where the sliding cap is after <paramref name="share"/> (0..1) of its path from <paramref name="from"/>.</summary>
        public static Vector3 SlideAt(Vector3 from, Vector3 direction, float lift, float across, float share)
        {
            var gone = Mathf.Clamp01(share) * (lift + across);
            return from + Vector3.up * Mathf.Min(gone, lift) + direction * Mathf.Max(0f, gone - lift);
        }
    }
}
