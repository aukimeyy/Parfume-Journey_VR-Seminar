using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>
    /// The cedar card (2026-12-21): its final words on the Mojave profile, the rule for when it shows, where it goes, and
    /// that the world has exactly one, in the base tone's group, hidden and not touchable.
    /// </summary>
    public class IngredientCardTests
    {
        const string k_Profile = "Assets/Perfume/Profiles/MojaveGhost.asset";
        const string k_Mojave = "Assets/Scenes/Worlds/MojaveGhost_World.unity";

        [Test]
        public void Cedar_HasTheFinalCardText()
        {
            var cedar = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(k_Profile).Response("Cedar");
            Assert.IsNotNull(cedar);
            Assert.IsTrue(cedar.HasCard);
            Assert.AreEqual("CEDARWOOD", cedar.cardTitle);
            Assert.AreEqual("Base Note · Woody", cedar.cardSubtitle);
            Assert.AreEqual("Cedarwood adds dry, warm woody depth to Mojave Ghost, balancing its delicate floral notes and creating a lasting impression of the desert's quiet warmth.", cedar.cardBody);
        }

        [TestCase(true, true, 2, 2, true, true, TestName = "Card_HeldAtSunset_Shows")]
        [TestCase(false, true, 2, 2, true, false, TestName = "Card_Resting_Hidden")]
        [TestCase(true, true, 0, 2, true, false, TestName = "Card_AtDawn_Hidden")]
        [TestCase(true, true, 1, 2, true, false, TestName = "Card_AtMidday_Hidden")]
        [TestCase(true, false, 2, 2, true, false, TestName = "Card_OutsideTheWorld_Hidden")]
        [TestCase(true, true, 2, 2, false, false, TestName = "Card_WithoutText_Hidden")]
        public void Card_ShowsOnlyWhileHeldInItsTone(bool held, bool inWorld, int layer, int ingredientLayer, bool hasCard, bool expected)
        {
            Assert.AreEqual(expected, IngredientCard.ShouldShow(held, inWorld, layer, ingredientLayer, hasCard));
        }

        [Test]
        public void Card_SitsAboveTheIngredient_FacesTheHead_Upright()
        {
            var ingredient = new Vector3(0.3f, 1.1f, 0.5f);
            var head = new Vector3(0.1f, 1.6f, 0f);
            var pose = IngredientCard.Place(ingredient, head, 0.12f, 0.03f);
            Assert.AreEqual(ingredient.y + 0.12f, pose.position.y, 1e-5f, "above it");
            var flat = new Vector3(head.x - ingredient.x, 0f, head.z - ingredient.z).normalized;
            Assert.AreEqual(0.03f, Vector3.Dot(pose.position - ingredient, flat), 1e-5f, "a little towards the head");
            Assert.AreEqual(1f, Vector3.Dot(pose.rotation * Vector3.forward, (pose.position - head).normalized), 1e-5f, "it faces the head (a canvas reads from its back)");
            Assert.AreEqual(0f, (pose.rotation * Vector3.right).y, 1e-5f, "upright: no roll, however the ingredient is turned");
        }

        [Test]
        public void MojaveWorld_HasOneCedarCard_InTheBaseGroupOnly_HiddenAndNotTouchable()
        {
            var scene = EditorSceneManager.OpenScene(k_Mojave, OpenSceneMode.Single);
            var rig = scene.GetRootGameObjects().Select(g => g.GetComponent<WorldRig>()).First(r => r != null);
            var cards = rig.GetComponentsInChildren<IngredientCard>(true);
            Assert.AreEqual(1, cards.Length, "one card");
            var card = cards[0];
            Assert.IsNotNull(card.Ingredient);
            Assert.AreEqual("Cedar", card.Ingredient.IngredientName);
            Assert.AreSame(rig.SpawnGroup(2), card.transform.parent, "in Spawn Base");
            Assert.AreEqual(0, rig.SpawnGroup(0).GetComponentsInChildren<IngredientCard>(true).Length, "none at dawn");
            Assert.AreEqual(0, rig.SpawnGroup(1).GetComponentsInChildren<IngredientCard>(true).Length, "none at midday");
            Assert.IsFalse(card.GetComponent<Canvas>().enabled, "hidden until held");
            Assert.AreEqual(0f, card.GetComponent<CanvasGroup>().alpha);
            Assert.IsNull(card.GetComponent<UnityEngine.EventSystems.BaseRaycaster>(), "nothing to point at");
            Assert.IsNull(card.GetComponentInChildren<Collider>(true), "nothing to touch");
            Assert.IsNull(card.GetComponentInChildren<Light>(true));
            Assert.IsNull(card.GetComponentInChildren<AudioSource>(true));
            Assert.IsNull(card.GetComponentInChildren<ParticleSystem>(true));
            foreach (var line in new[] { "Title", "Subtitle", "Body" })
            {
                var child = card.transform.Find(line);
                Assert.IsNotNull(child, line);
                var text = child.GetComponents<Component>().FirstOrDefault(c => c.GetType().Name == "TextMeshProUGUI");
                Assert.IsNotNull(text, $"{line} is a TextMeshPro text");
                var font = new SerializedObject(text).FindProperty("m_fontAsset").objectReferenceValue;
                Assert.IsNotNull(font, $"{line} has a font");
                Assert.AreEqual("Jost SDF", font.name, $"{line}: the project's font");
            }
        }
    }
}
