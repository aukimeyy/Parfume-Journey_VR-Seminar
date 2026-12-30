using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perfume.Tests
{
    /// <summary>
    /// The Blanche world (code 3, slot Perfume 4), built by "5h Build Blanche World": its notes and ingredients, what is in
    /// reach, one sun for all tones (its shadows are baked), and the budget of a world.
    /// </summary>
    public class BlancheWorldTests
    {
        const string k_World = "Assets/Scenes/Worlds/Perfume4_World.unity";
        static PerfumeProfile Profile => AssetDatabase.LoadAssetAtPath<PerfumeProfile>("Assets/Perfume/Profiles/Perfume4.asset");

        Scene m_Scene;
        WorldRig m_Rig;

        [SetUp]
        public void Open()
        {
            m_Scene = EditorSceneManager.OpenPreviewScene(k_World);
            m_Rig = m_Scene.GetRootGameObjects().Select(g => g.GetComponent<WorldRig>()).First(r => r != null);
        }

        [TearDown]
        public void Close() => EditorSceneManager.ClosePreviewScene(m_Scene);

        [Test]
        public void Code3_IsBlanche_InSlotFour()
        {
            var registry = AssetDatabase.LoadAssetAtPath<WorldRegistry>("Assets/Perfume/WorldRegistry.asset");
            Assert.AreEqual("Blanche", registry.Find(3).fragranceName);
            Assert.AreEqual(k_World, registry.Find(3).scenePath);
            Assert.AreEqual("Rose of No Man's Land", registry.Find(4).fragranceName, "the codes stay with their fragrances");
            Assert.AreEqual(4, registry.worlds.Select(w => w.scenePath).Distinct().Count());
            Assert.AreEqual(k_World, Profile.worldScenePath);
        }

        [Test]
        public void Notes_AreTheBrief()
        {
            CollectionAssert.AreEqual(new[] { "Aldehyde", "Rose Centifolia" }, Profile.topNotes);
            CollectionAssert.AreEqual(new[] { "Peony", "Violet" }, Profile.heartNotes);
            CollectionAssert.AreEqual(new[] { "Musks", "Sandalwood" }, Profile.baseNotes);
        }

        [Test]
        public void EachTone_HasItsTwoIngredients_WithACard_InReach()
        {
            var expected = new[] { new[] { "Aldehyde", "Rose Centifolia" }, new[] { "Peony", "Violet" }, new[] { "Musk", "Sandalwood" } };
            for (var tone = 0; tone < 3; tone++)
            {
                var items = m_Rig.SpawnGroup(tone).GetComponentsInChildren<BaseIngredient>(true);
                CollectionAssert.AreEquivalent(expected[tone], items.Select(i => i.IngredientName).ToArray(), $"tone {tone}");
                foreach (var item in items)
                {
                    Assert.IsTrue(Profile.Response(item.IngredientName).HasCard, item.name);
                    var at = item.transform.position;
                    Assert.Less(new Vector2(at.x, at.z).magnitude, 1.12f, $"{item.name}: within an arm's reach");
                    Assert.That(at.y, Is.InRange(0.9f, 1.1f), $"{item.name}: at hand height");
                    Assert.AreEqual(4f + 1f + tone, item.GetComponent<Renderer>().sharedMaterial.GetFloat("_Group"), $"{item.name}: only during its tone");
                }
            }
        }

        [Test]
        public void TheSunStandsStill_BecauseItsShadowsAreBaked()
        {
            foreach (var layer in Profile.worldLayers)
            {
                Assert.AreEqual(Profile.World(0).sunPitch, layer.sunPitch, 0.001f, layer.label);
                Assert.AreEqual(Profile.World(0).sunYaw, layer.sunYaw, 0.001f, layer.label);
                Assert.AreEqual(0f, layer.particles.rate, "no floating motes, as in every world");
                Assert.IsNotNull(layer.ambientClip, $"{layer.label}: its sound");
            }

            Assert.AreEqual(3, Profile.worldLayers.Select(l => l.sunColor).Distinct().Count(), "but each tone has its own light");
        }

        [Test]
        public void TheWorld_StaysInTheBudget_AndLeavesTheStripFree()
        {
            var filters = m_Rig.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).ToArray();
            Assert.Less(filters.Sum(f => f.sharedMesh.triangles.Length / 3), 150000);
            var strip = m_Rig.GetComponentInChildren<TestPaper>(true).transform.position;
            var table = m_Rig.transform.Find("Landscape/Table Solid").GetComponent<BoxCollider>();
            var edge = table.center - table.size / 2f;
            Assert.Greater(edge.x - strip.x, 0.1f, "10 cm beside the strip");
            Assert.AreEqual(0.953f, table.center.y + table.size.y / 2f, 0.001f, "as high as the Mojave's tray");
        }

        [Test]
        public void TheLongSounds_LoadInTheBackground_SoATonesChangeDoesNotStall()
        {
            foreach (var clip in Profile.worldLayers.Select(l => l.ambientClip))
            {
                Assert.AreEqual(AudioClipLoadType.CompressedInMemory, clip.loadType, clip.name);
                Assert.IsTrue(clip.loadInBackground, clip.name);
            }
        }

        [Test]
        public void Steps_SoundOfBoardsOnTheDeck_AndOfGrassBesideIt()
        {
            var sounds = m_Rig.GetComponentInChildren<WorldSounds>(true);
            Assert.AreEqual("Deck", Profile.stepSurfaces[sounds.SurfaceAt(Vector3.zero)].name);
            Assert.AreEqual("Meadow", Profile.stepSurfaces[sounds.SurfaceAt(new Vector3(4f, 0f, 0f))].name);
            Assert.IsTrue(Profile.stepSurfaces.All(s => s.clips.Length >= 8 && s.clips.All(c => c != null)));
        }
    }
}
