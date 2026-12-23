using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perfume.Tests
{
    /// <summary>
    /// Phase 5.3: beyond 130 m the Mojave is a picture on a ring, one per tone. A missing picture, a sun that moved in the
    /// profile without the ring following, or land left behind the ring would only show in the headset.
    /// </summary>
    public class DistanceRingTests
    {
        const float k_FadedIn = 130f;
        Scene m_World;

        [OneTimeSetUp]
        public void OpenWorld() => m_World = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Worlds/MojaveGhost_World.unity");

        [OneTimeTearDown]
        public void CloseWorld() => EditorSceneManager.ClosePreviewScene(m_World);

        MeshFilter[] Parts => m_World.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true)).ToArray();

        Material Ring => Parts.Single(f => f.name == "Distance Ring").GetComponent<MeshRenderer>().sharedMaterial;

        [Test]
        public void EveryTone_HasItsOwnTwoPictures()
        {
            var pictures = new[] { "Dawn", "Midday", "Sunset" }.SelectMany(t => new[] { $"_{t}Left", $"_{t}Right" }).Select(p => Ring.GetTexture(p)).ToArray();
            Assert.IsTrue(pictures.All(p => p != null));
            Assert.AreEqual(6, pictures.Distinct().Count());
            // Without clamping, the mountains' feet would wrap round into the sky.
            Assert.IsTrue(pictures.All(p => p.wrapMode == TextureWrapMode.Clamp));
            Assert.AreEqual(new Vector4(1f, 1f, 1f, 0f), Ring.GetVector("_HasTone"));
        }

        [Test]
        public void ThePictures_KnowTheSunTheyWereMadeFor()
        {
            var layers = AssetDatabase.LoadAssetAtPath<PerfumeProfile>("Assets/Perfume/Profiles/MojaveGhost.asset").worldLayers;
            for (var tone = 0; tone < 3; tone++)
            {
                Color made = Ring.GetColor("_SunRef" + new[] { "Dawn", "Midday", "Sunset" }[tone]), now = layers[tone].sunColor;
                Assert.Less(Mathf.Abs(made.r - now.r) + Mathf.Abs(made.g - now.g) + Mathf.Abs(made.b - now.b), 0.01f, $"tone {tone}");
                Assert.AreEqual(layers[tone].sunIntensity, Ring.GetVector("_SunRefIntensity")[tone], 0.01f, $"tone {tone}");
            }
        }

        [Test]
        public void TheRing_GoesAllTheWayRound_AndNothingStandsBehindIt()
        {
            var ring = Parts.Single(f => f.name == "Distance Ring").sharedMesh;
            var bearings = ring.vertices.Select(v => Mathf.RoundToInt(Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg / 10f)).Distinct().Count();
            Assert.GreaterOrEqual(bearings, 36);
            foreach (var part in Parts.Where(f => f.name.StartsWith("Plants") || f.name.StartsWith("Stones") || f.name.StartsWith("Granite")))
                Assert.Less(part.sharedMesh.vertices.Max(v => new Vector2(v.x, v.z).magnitude), k_FadedIn + 15f, part.name);
        }
    }
}
