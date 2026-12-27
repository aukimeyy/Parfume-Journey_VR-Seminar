namespace Perfume
{
    /// <summary>
    /// Decides from finger curl whether a tracked hand is closed (a fist or a firm grab), as opposed to a pinch, a
    /// poke or an open hand. A pinch bends the index finger but leaves the middle, ring and little fingers mostly
    /// straight; a poke bends those three but keeps the index straight. A closed hand bends both: the index past
    /// <see cref="IndexCloseCurl"/> and enough of the other three past <see cref="CloseCurl"/>. Curl runs from 0
    /// (straight) to 1 (fully bent), as XR Hands gives it. Once closed, the hand opens only when a finger falls below
    /// the lower open values, so a hand resting near one value does not flicker. Around a bottle or an ingredient
    /// the index is free (<see cref="IndexFree"/>): it lies on the nozzle to spray, or points, and only the other three keep hold.
    /// The numbers are first guesses, checked against the XRI simulator's poses: tune them on a Quest.
    /// </summary>
    public sealed class FistDetector
    {
        public float CloseCurl { get; set; } = 0.6f;
        public float OpenCurl { get; set; } = 0.4f;
        /// <summary>The index finger lies looser around an object than the others, so it has its own values.</summary>
        public float IndexCloseCurl { get; set; } = 0.5f;
        public float IndexOpenCurl { get; set; } = 0.3f;
        /// <summary>How many of the middle, ring and little fingers must be bent.</summary>
        public int FingersNeeded { get; set; } = 2;

        /// <summary>The hand holds a bottle or an ingredient: a closed hand stays closed whatever the index does.</summary>
        public bool IndexFree { get; set; }
        /// <summary>Middle, ring and little finger must stay bent this much while <see cref="IndexFree"/>.</summary>
        public float IndexFreeOpenCurl { get; set; } = 0.4f;

        public bool IsClosed { get; private set; }

        /// <summary>Closed far enough to pick up right now, whatever it did before.</summary>
        public bool IsTight { get; private set; }

        /// <summary>New curl values (0–1) for the index, middle, ring and little fingers; returns <see cref="IsClosed"/>.</summary>
        public bool Update(float index, float middle, float ring, float little)
        {
            IsTight = index >= IndexCloseCurl && Bent(CloseCurl) >= FingersNeeded;
            var indexFree = IsClosed && IndexFree;
            var threshold = indexFree ? IndexFreeOpenCurl : IsClosed ? OpenCurl : CloseCurl;
            var indexThreshold = IsClosed ? IndexOpenCurl : IndexCloseCurl;
            IsClosed = (indexFree || index >= indexThreshold) && Bent(threshold) >= FingersNeeded;
            return IsClosed;

            int Bent(float least) => (middle >= least ? 1 : 0) + (ring >= least ? 1 : 0) + (little >= least ? 1 : 0);
        }

        /// <summary>The hand lost tracking: forget it was closed.</summary>
        public void Reset() => IsClosed = IsTight = false;
    }
}
