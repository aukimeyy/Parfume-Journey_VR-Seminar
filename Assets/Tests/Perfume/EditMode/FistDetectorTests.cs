using NUnit.Framework;

namespace Perfume.Tests
{
    /// <summary>Base notes step 1a: a closed hand is told apart from a pinch and an open hand by finger curl.</summary>
    public class FistDetectorTests
    {
        [Test]
        public void OpenHand_IsNotClosed()
        {
            Assert.IsFalse(new FistDetector().Update(0.05f, 0.1f, 0.1f));
        }

        [Test]
        public void Pinch_IsNotClosed()
        {
            // A pinch bends index and thumb; the other three stay mostly straight.
            Assert.IsFalse(new FistDetector().Update(0.25f, 0.2f, 0.15f));
        }

        [Test]
        public void Fist_IsClosed()
        {
            Assert.IsTrue(new FistDetector().Update(0.9f, 0.95f, 0.9f));
        }

        [Test]
        public void TwoOfThreeFingersBent_IsEnough()
        {
            Assert.IsTrue(new FistDetector().Update(0.8f, 0.7f, 0.1f), "the little finger often stays loose around a bottle");
            Assert.IsFalse(new FistDetector().Update(0.8f, 0.1f, 0.1f), "one bent finger is not a closed hand");
        }

        [Test]
        public void Closes_AtTheUpperValue_OpensOnlyBelowTheLowerOne()
        {
            var fist = new FistDetector();
            Assert.IsFalse(fist.Update(0.55f, 0.55f, 0.55f), "between the two values, an open hand stays open");
            Assert.IsTrue(fist.Update(0.6f, 0.6f, 0.6f), "closes at the upper value");
            Assert.IsTrue(fist.Update(0.45f, 0.45f, 0.45f), "between the two values, a closed hand stays closed");
            Assert.IsTrue(fist.Update(0.4f, 0.4f, 0.1f), "two fingers still at the lower value");
            Assert.IsFalse(fist.Update(0.39f, 0.39f, 0.39f), "opens below the lower value");
        }

        [Test]
        public void Reset_ForgetsTheClosedHand()
        {
            var fist = new FistDetector();
            fist.Update(1f, 1f, 1f);
            fist.Reset();
            Assert.IsFalse(fist.IsClosed);
            Assert.IsFalse(fist.Update(0.5f, 0.5f, 0.5f), "after a reset the upper value counts again");
        }

        [Test]
        public void Values_CanBeTuned()
        {
            var fist = new FistDetector { CloseCurl = 0.8f, OpenCurl = 0.6f, FingersNeeded = 3 };
            Assert.IsFalse(fist.Update(0.9f, 0.9f, 0.7f));
            Assert.IsTrue(fist.Update(0.9f, 0.9f, 0.85f));
        }
    }
}
