using NUnit.Framework;

namespace Perfume.Tests
{
    /// <summary>
    /// Base notes step 1a: a closed hand is told apart from a pinch, a poke and an open hand by finger curl
    /// (index, middle, ring, little).
    /// </summary>
    public class FistDetectorTests
    {
        // Full curl measured from the XRI Interaction Simulator's hand poses (20 Dec 2026, Editor):
        // index, middle, ring, little. Real hands differ; these keep the rule honest against known shapes.
        [TestCase(0.00f, 0.00f, 0.00f, 0.00f, false, TestName = "Simulator pose Open is not closed")]
        [TestCase(0.07f, 0.87f, 0.90f, 0.93f, false, TestName = "Simulator pose Poke is not closed")]
        [TestCase(0.58f, 0.18f, 0.10f, 0.06f, false, TestName = "Simulator pose Pinch is not closed")]
        [TestCase(0.40f, 0.40f, 0.41f, 0.41f, false, TestName = "Simulator pose Grab (loose claw) is not closed")]
        [TestCase(0.99f, 0.98f, 0.91f, 0.92f, true, TestName = "Simulator pose Thumb is closed")]
        [TestCase(0.72f, 0.86f, 0.84f, 0.83f, true, TestName = "Simulator pose Fist is closed")]
        public void SimulatorPoses(float index, float middle, float ring, float little, bool closed)
        {
            Assert.AreEqual(closed, new FistDetector().Update(index, middle, ring, little));
        }

        [Test]
        public void Poke_IndexStraight_IsNotClosed()
        {
            // Pressing the spray top or touching a menu card: the other fingers curl, the index stays straight.
            Assert.IsFalse(new FistDetector().Update(0.1f, 1f, 1f, 1f));
        }

        [Test]
        public void TwoOfThreeFingersBent_IsEnough()
        {
            Assert.IsTrue(new FistDetector().Update(0.8f, 0.8f, 0.7f, 0.1f), "the little finger often stays loose around a bottle");
            Assert.IsFalse(new FistDetector().Update(0.8f, 0.8f, 0.1f, 0.1f), "one bent finger besides the index is not a closed hand");
        }

        [Test]
        public void Closes_AtTheUpperValues_OpensOnlyBelowTheLowerOnes()
        {
            var fist = new FistDetector();
            Assert.IsFalse(fist.Update(0.6f, 0.55f, 0.55f, 0.55f), "between the two values, an open hand stays open");
            Assert.IsTrue(fist.Update(0.5f, 0.6f, 0.6f, 0.6f), "closes at the upper values");
            Assert.IsTrue(fist.Update(0.35f, 0.45f, 0.45f, 0.45f), "between the two values, a closed hand stays closed");
            Assert.IsTrue(fist.Update(0.3f, 0.4f, 0.4f, 0.1f), "index and two fingers still at the lower values");
            Assert.IsFalse(fist.Update(0.3f, 0.39f, 0.39f, 0.39f), "opens when the fingers fall below the lower value");
        }

        [Test]
        public void StraighteningTheIndex_OpensTheHand()
        {
            var fist = new FistDetector();
            Assert.IsTrue(fist.Update(1f, 1f, 1f, 1f));
            Assert.IsFalse(fist.Update(0.29f, 1f, 1f, 1f), "a fist that turns into a poke is open");
        }

        /// <summary>Phase 6.1: round a bottle the index is free; opening the other fingers lets go.</summary>
        [Test]
        public void IndexFree_AStraightIndexKeepsHold_TheOtherFingersLetGo()
        {
            var fist = new FistDetector { IndexFree = true };
            Assert.IsFalse(fist.Update(0f, 1f, 1f, 1f), "picking up still needs the index: a poke is no fist");
            Assert.IsTrue(fist.Update(1f, 1f, 1f, 1f));
            Assert.IsTrue(fist.Update(0f, 0.45f, 0.45f, 0.1f), "a straight index and two bent fingers keep hold");
            Assert.IsFalse(fist.Update(1f, 0.45f, 0.39f, 0.39f), "one bent finger besides the index does not");
        }

        [Test]
        public void Reset_ForgetsTheClosedHand()
        {
            var fist = new FistDetector();
            fist.Update(1f, 1f, 1f, 1f);
            fist.Reset();
            Assert.IsFalse(fist.IsClosed);
            Assert.IsFalse(fist.Update(0.45f, 0.5f, 0.5f, 0.5f), "after a reset the upper values count again");
        }

        [Test]
        public void Values_CanBeTuned()
        {
            var fist = new FistDetector { CloseCurl = 0.8f, OpenCurl = 0.6f, FingersNeeded = 3, IndexCloseCurl = 0.9f, IndexOpenCurl = 0.7f };
            Assert.IsFalse(fist.Update(0.95f, 0.9f, 0.9f, 0.7f));
            Assert.IsFalse(fist.Update(0.85f, 0.9f, 0.9f, 0.85f), "index below its tuned value");
            Assert.IsTrue(fist.Update(0.95f, 0.9f, 0.9f, 0.85f));
        }
    }
}
