namespace Perfume
{
    /// <summary>
    /// Decides whether a press on the bottle's top may spray. Never for a poke by the hand that holds the bottle (its
    /// index presses in its own way, <see cref="OneHandPress"/>), never in the half second after the bottle was
    /// picked up or let go (fingers brush the top while grabbing), and at most one puff per cooldown.
    /// </summary>
    public sealed class SprayGuard
    {
        public float Cooldown { get; set; } = 0.6f;
        public float AfterHandling { get; set; } = 0.5f;

        float m_LastSpray = float.NegativeInfinity;
        float m_LastHandling = float.NegativeInfinity;

        /// <summary>Forgets the last puff and the last handling (the return to the showroom resets the bottle).</summary>
        public void Reset()
        {
            m_LastSpray = float.NegativeInfinity;
            m_LastHandling = float.NegativeInfinity;
        }

        /// <summary>The bottle was picked up or let go at <paramref name="now"/>.</summary>
        public void Handled(float now) => m_LastHandling = now;

        /// <summary>
        /// A press at <paramref name="now"/>; None if it sprays (and starts the cooldown), else why not. A controller's trigger is
        /// its own button, so it skips the pause after handling (<paramref name="afterHandling"/> false).
        /// </summary>
        public SprayRefusal TryPress(float now, bool byHoldingHand, bool afterHandling = true)
        {
            if (byHoldingHand)
                return SprayRefusal.HoldingHand;
            if (afterHandling && now - m_LastHandling < AfterHandling)
                return SprayRefusal.JustHandled;
            if (now - m_LastSpray < Cooldown)
                return SprayRefusal.Cooldown;
            m_LastSpray = now;
            return SprayRefusal.None;
        }
    }
}
