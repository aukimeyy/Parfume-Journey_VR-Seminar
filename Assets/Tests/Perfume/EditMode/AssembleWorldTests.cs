using NUnit.Framework;

namespace Perfume.Tests
{
    /// <summary>Phase 5.7: a teammate's world folder may only hold files whose licence is written down and allowed.</summary>
    public class AssembleWorldTests
    {
        const string k_Sources = "file,link,author,licence,use\n"
            + "models/Rock,https://example.org/rock,\"Someone, Someone Else\",CC0,\"grey rock, small\"\n"
            + "textures/Rock.png,https://example.org/rock,Someone,CC0 1.0,its picture\n"
            + "sounds/Bird.wav,https://example.org/bird,Someone,CC BY 4.0,a bird\n"
            + "models/Own.fbx,,Us,own work,\n"
            + "models/Photo.fbx,https://example.org,A park,Public domain (NPS),\n";

        [Test]
        public void ClearLicences_Pass_WithOrWithoutTheFileEnding() =>
            CollectionAssert.IsEmpty(WorldSources.WithoutLicence(new[] { "models/Rock.fbx", "textures/Rock.png", "models/Own.fbx", "models/Photo.fbx" }, k_Sources));

        [Test]
        public void MissingOrOtherLicences_AreNamed() =>
            CollectionAssert.AreEqual(new[] { "sounds/Bird.wav", "models/Unknown.fbx" },
                WorldSources.WithoutLicence(new[] { "models/Rock.fbx", "sounds/Bird.wav", "models/Unknown.fbx" }, k_Sources));
    }
}
