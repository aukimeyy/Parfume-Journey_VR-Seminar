using NUnit.Framework;

namespace Perfume.Tests
{
    /// <summary>Phase 3b: when a press on the bottle's top may spray.</summary>
    public class SprayGuardTests
    {
        [Test]
        public void Press_Sprays_ThenWaitsForTheCooldown()
        {
            var guard = new SprayGuard();
            Assert.IsTrue(guard.TryPress(10f, false));
            Assert.IsFalse(guard.TryPress(10.3f, false), "a second press within 0.6 s");
            Assert.IsTrue(guard.TryPress(10.61f, false), "after the cooldown");
        }

        [Test]
        public void HoldingHand_NeverSprays()
        {
            var guard = new SprayGuard();
            Assert.IsFalse(guard.TryPress(10f, byHoldingHand: true));
            Assert.IsTrue(guard.TryPress(10f, byHoldingHand: false), "a refused press does not start the cooldown");
        }

        [Test]
        public void JustAfterGrabOrRelease_NoSpray()
        {
            var guard = new SprayGuard();
            guard.Handled(10f);
            Assert.IsFalse(guard.TryPress(10.2f, false), "fingers brushing the top while grabbing");
            Assert.IsTrue(guard.TryPress(10.51f, false));
        }

        [Test]
        public void ControllerTrigger_SkipsTheHandlingPause_ButNotTheCooldown()
        {
            var guard = new SprayGuard();
            guard.Handled(10f);
            Assert.IsTrue(guard.TryPress(10.1f, false, afterHandling: false));
            Assert.IsFalse(guard.TryPress(10.2f, false, afterHandling: false));
        }
    }
}
