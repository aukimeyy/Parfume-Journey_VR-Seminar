using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// Whether a puff of spray reaches the test paper: some part of the strip lies within <c>range</c> of the nozzle
    /// and within <c>halfAngle</c> of the spray direction. Pure geometry, no particle collisions, so it behaves the
    /// same on every frame rate.
    /// </summary>
    public static class SprayHit
    {
        public const float Range = 0.2f;
        public const float HalfAngle = 25f;

        /// <param name="a">One end of the strip.</param>
        /// <param name="b">The other end.</param>
        public static bool Hits(Vector3 nozzle, Vector3 direction, Vector3 a, Vector3 b, float range = Range, float halfAngle = HalfAngle)
        {
            if (direction.sqrMagnitude < 1e-8f)
                return false;
            const int samples = 7;
            for (var i = 0; i < samples; i++)
            {
                var toPoint = Vector3.Lerp(a, b, i / (samples - 1f)) - nozzle;
                var distance = toPoint.magnitude;
                if (distance <= range && (distance < 0.005f || Vector3.Angle(direction, toPoint) <= halfAngle))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Whether a puff reaches the strip, judged from the bottle's aim point for the strip (2026-12-21), apart from where
        /// the visible mist goes (up and away from the face): some part of the strip lies within <paramref name="range"/> of
        /// <paramref name="aim"/> and within <paramref name="halfAngle"/> of the line from the nozzle through the aim point.
        /// </summary>
        public static bool HitsAround(Vector3 nozzle, Vector3 aim, Vector3 a, Vector3 b, float range = Range, float halfAngle = HalfAngle)
        {
            var direction = aim - nozzle;
            if (direction.sqrMagnitude < 1e-8f)
                return false;
            const int samples = 7;
            for (var i = 0; i < samples; i++)
            {
                var point = Vector3.Lerp(a, b, i / (samples - 1f));
                var toPoint = point - nozzle;
                if (Vector3.Distance(point, aim) <= range && (toPoint.magnitude < 0.005f || Vector3.Angle(direction, toPoint) <= halfAngle))
                    return true;
            }

            return false;
        }
    }

    /// <summary>
    /// The smell moment: the sprayed strip, held in a hand, comes within <see cref="Near"/> metres of the head. It
    /// fires once; it fires again only after the strip has been more than <see cref="Away"/> metres from the head
    /// for <see cref="AwaySeconds"/> seconds in a row (a second, deliberate smell, not the same one counted twice).
    /// </summary>
    public sealed class SmellMoment
    {
        public float Near { get; set; } = 0.15f;
        public float Away { get; set; } = 0.4f;
        public float AwaySeconds { get; set; } = 3f;

        public bool Sprayed { get; private set; }
        public bool Armed { get; private set; } = true;
        float m_AwaySince = -1f;

        public void Spray() => Sprayed = true;

        /// <summary>One frame. True on the frame the smell moment happens.</summary>
        public bool Step(float now, bool held, float headDistance)
        {
            if (!Armed)
            {
                if (headDistance <= Away)
                {
                    m_AwaySince = -1f;
                    return false;
                }

                if (m_AwaySince < 0f)
                    m_AwaySince = now;
                if (now - m_AwaySince >= AwaySeconds)
                {
                    Armed = true;
                    m_AwaySince = -1f;
                }

                return false;
            }

            if (!held || !Sprayed || headDistance > Near)
                return false;
            Armed = false;
            m_AwaySince = -1f;
            return true;
        }
    }
}
