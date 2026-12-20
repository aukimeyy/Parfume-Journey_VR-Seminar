namespace Perfume
{
    /// <summary>
    /// Decides from finger curl whether a tracked hand is closed (a fist or a firm grab), as opposed to a pinch or an
    /// open hand. A pinch bends the index finger and thumb; a closed hand also bends the middle, ring and little
    /// fingers, so only those three count. Curl runs from 0 (straight) to 1 (fully bent), as XR Hands gives it.
    /// The hand closes when enough of them pass <see cref="CloseCurl"/>, and opens again only when fewer than that
    /// stay above the lower <see cref="OpenCurl"/>, so a hand resting near one value does not flicker.
    /// The numbers are first guesses: tune them on a Quest.
    /// </summary>
    public sealed class FistDetector
    {
        public float CloseCurl { get; set; } = 0.6f;
        public float OpenCurl { get; set; } = 0.4f;
        /// <summary>How many of the middle, ring and little fingers must be bent.</summary>
        public int FingersNeeded { get; set; } = 2;

        public bool IsClosed { get; private set; }

        /// <summary>New curl values (0–1) for the middle, ring and little fingers; returns <see cref="IsClosed"/>.</summary>
        public bool Update(float middle, float ring, float little)
        {
            var threshold = IsClosed ? OpenCurl : CloseCurl;
            var bent = (middle >= threshold ? 1 : 0) + (ring >= threshold ? 1 : 0) + (little >= threshold ? 1 : 0);
            IsClosed = bent >= FingersNeeded;
            return IsClosed;
        }

        /// <summary>The hand lost tracking: forget it was closed.</summary>
        public void Reset() => IsClosed = false;
    }
}
