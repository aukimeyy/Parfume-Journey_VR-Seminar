using NUnit.Framework;

namespace Perfume.Tests
{
    /// <summary>Phase 6.3: how the tray's light is put together from the bare tray and what each ingredient lets through.</summary>
    public class TrayShadeRuleTests
    {
        static readonly byte[] s_Through = { 0, 128, 255 };

        [TestCase(0f, 0f)]
        [TestCase(0.05f, 0.5f)]
        [TestCase(0.1f, 1f)]
        [TestCase(2f, 1f)]
        public void Lifted_FollowsTheDistance(float distance, float expected) => Assert.AreEqual(expected, TrayShade.Lifted(distance), 1e-4f);

        [Test]
        public void Light_EachItemGivesBackOnlyItsOwnShadow()
        {
            Assert.AreEqual(0, TrayShade.Light(200, s_Through, 0, 1, new[] { 0f, 0f, 0f }), "all at rest: the first one's full shadow");
            Assert.AreEqual(100, TrayShade.Light(200, s_Through, 0, 1, new[] { 1f, 0f, 0f }), 1, "the first lifted: the second's half shadow stays");
            Assert.AreEqual(200, TrayShade.Light(200, s_Through, 0, 1, new[] { 1f, 1f, 1f }), "all lifted: the bare tray");
        }
    }
}
