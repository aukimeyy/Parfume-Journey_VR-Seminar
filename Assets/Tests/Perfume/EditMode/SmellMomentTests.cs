using NUnit.Framework;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>Phase 3c: when a puff reaches the test paper, and when the smell moment fires and re-arms.</summary>
    public class SmellMomentTests
    {
        static readonly Vector3 s_Nozzle = Vector3.zero;
        static readonly Vector3 s_Forward = Vector3.forward;

        static (Vector3, Vector3) Strip(Vector3 centre) => (centre + Vector3.down * 0.06f, centre + Vector3.up * 0.06f);

        [Test]
        public void Spray_StraightAtTheStrip_Hits()
        {
            var (a, b) = Strip(new Vector3(0f, 0f, 0.12f));
            Assert.IsTrue(SprayHit.Hits(s_Nozzle, s_Forward, a, b));
        }

        [Test]
        public void Spray_TooFar_Misses()
        {
            var (a, b) = Strip(new Vector3(0f, 0f, 0.25f));
            Assert.IsFalse(SprayHit.Hits(s_Nozzle, s_Forward, a, b));
        }

        [Test]
        public void Spray_OffToTheSide_Misses()
        {
            var (a, b) = Strip(new Vector3(0.1f, 0f, 0.1f));
            Assert.IsFalse(SprayHit.Hits(s_Nozzle, s_Forward, a, b), "45 degrees off the spray");
        }

        [Test]
        public void Spray_CatchesTheStripsEnd_Hits()
        {
            // Strip mostly above the spray, its lower end in the cone.
            var (a, b) = Strip(new Vector3(0f, 0.07f, 0.15f));
            Assert.IsTrue(SprayHit.Hits(s_Nozzle, s_Forward, a, b));
        }

        [Test]
        public void Spray_Backwards_Misses()
        {
            var (a, b) = Strip(new Vector3(0f, 0f, 0.12f));
            Assert.IsFalse(SprayHit.Hits(s_Nozzle, Vector3.back, a, b));
        }

        [Test]
        public void Moment_NeedsSprayHeldAndNear()
        {
            var m = new SmellMoment();
            Assert.IsFalse(m.Step(1f, true, 0.1f), "not sprayed yet");
            m.Spray();
            Assert.IsFalse(m.Step(2f, false, 0.1f), "lying on its rest");
            Assert.IsFalse(m.Step(3f, true, 0.3f), "held, but not at the nose");
            Assert.IsTrue(m.Step(4f, true, 0.12f));
        }

        [Test]
        public void Moment_FiresOnce_WhileTheStripStaysClose()
        {
            var m = new SmellMoment();
            m.Spray();
            Assert.IsTrue(m.Step(1f, true, 0.1f));
            for (var t = 1.1f; t < 6f; t += 0.1f)
                Assert.IsFalse(m.Step(t, true, t < 3f ? 0.1f : 0.3f), "same smell, not a new one");
        }

        [Test]
        public void Moment_ReArms_AfterThreeSecondsAway()
        {
            var m = new SmellMoment();
            m.Spray();
            Assert.IsTrue(m.Step(1f, true, 0.1f));
            m.Step(2f, true, 0.5f);
            m.Step(4f, true, 0.5f);
            Assert.IsFalse(m.Armed, "only 2 s away");
            m.Step(4.5f, true, 0.3f);
            m.Step(5f, true, 0.5f);
            m.Step(7.9f, true, 0.5f);
            Assert.IsFalse(m.Armed, "coming back within 0.4 m restarts the 3 s");
            m.Step(8f, true, 0.5f);
            Assert.IsTrue(m.Armed);
            Assert.IsTrue(m.Step(9f, true, 0.1f), "a second, deliberate smell");
        }
    }
}
