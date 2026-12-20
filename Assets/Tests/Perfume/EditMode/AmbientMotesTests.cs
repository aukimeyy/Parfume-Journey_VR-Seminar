using NUnit.Framework;
using UnityEditor;

namespace Perfume.Tests
{
    /// <summary>
    /// The Mojave Ghost world has no floating motes in the air (since 2026-12-20). Each tone keeps its particle preset,
    /// because the spray's puff and the smell moment's rise of motes take their look from it.
    /// </summary>
    public class AmbientMotesTests
    {
        const string k_Profile = "Assets/Perfume/Profiles/MojaveGhost.asset";

        static PerfumeProfile Mojave()
        {
            var profile = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(k_Profile);
            Assert.IsNotNull(profile, k_Profile);
            Assert.AreEqual(3, profile.worldLayers.Length, "dawn, midday, sunset");
            return profile;
        }

        [Test]
        public void NoTone_HasAContinuousAmbientEmission()
        {
            foreach (var layer in Mojave().worldLayers)
            {
                Assert.IsNotNull(layer.particles, $"{layer.label}: has a particle preset");
                Assert.AreEqual(0f, layer.particles.rate, $"{layer.label}: no motes float in the air");
            }
        }

        [Test]
        public void EveryTone_KeepsAVisiblePresetForThePuffAndTheSmellMoment()
        {
            foreach (var layer in Mojave().worldLayers)
            {
                var p = layer.particles;
                Assert.Greater(p.size, 0f, $"{layer.label}: size");
                Assert.Greater(p.lifetime, 0f, $"{layer.label}: lifetime");
                Assert.Greater(p.color.a, 0f, $"{layer.label}: not invisible");
            }
        }
    }
}
