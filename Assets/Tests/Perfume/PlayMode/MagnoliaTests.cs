using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Perfume.Tests
{
    /// <summary>
    /// The magnolia in the Mojave world at midday: a glowing bud that opens once, in about 4 s, at its first pick-up; its
    /// card and its response wait for the open flower; the response is over for the visit once midday is left.
    /// </summary>
    public class MagnoliaTests : IngredientHandFixture
    {
        const float k_BloomSeconds = 4f;

        BaseIngredient m_Magnolia;
        IngredientBloom m_Bloom;
        IngredientCard m_Card;
        IngredientResponse m_Data;

        [UnitySetUp]
        public IEnumerator AtMidday()
        {
            m_Session.ChooseLayer(1);
            yield return Wait(0.3f);
            Find();
        }

        void Find()
        {
            m_Magnolia = Ingredient("Magnolia");
            m_Bloom = m_Magnolia.GetComponent<IngredientBloom>();
            m_Card = CardOf(m_Magnolia);
            m_Data = Data("Magnolia");
        }

        bool PartShown(string part) => m_Magnolia.transform.Find(part).gameObject.activeInHierarchy;

        void AssertOpenFlower(string when)
        {
            Assert.IsTrue(m_Bloom.IsOpen, $"{when}: open");
            Assert.IsTrue(PartShown("Open Flower"), $"{when}: the open flower shows");
            Assert.IsFalse(PartShown("Bud"), $"{when}: no bud");
            Assert.IsFalse(m_Bloom.PieceRoot.gameObject.activeInHierarchy, $"{when}: no loose petals");
        }

        [UnityTest]
        public IEnumerator FirstPickUp_OpensTheBudOnce_CardAndResponseWaitForTheOpenFlower()
        {
            Assert.IsFalse(m_Bloom.HasStarted, "closed before anyone picks it up");
            Assert.IsTrue(PartShown("Bud") && !PartShown("Open Flower"));
            Assert.IsTrue(m_Magnolia.IsGlowing, "the bud glows");
            var halo = m_Magnolia.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "Hint Halo");
            Assert.IsTrue(halo.enabled, "with its halo");

            yield return PickUp(m_Magnolia);
            var start = Time.time;
            yield return null;
            yield return null;
            Assert.IsTrue(m_Bloom.HasStarted, "it begins to open");
            Assert.IsFalse(m_Magnolia.IsGlowing);
            Assert.AreEqual(2, m_Magnolia.SoundsPlayed, "a breath of air and the bloom's tone");

            // The bud stays 0.9 s and then fades over 1.1 s.
            yield return Wait(2.2f);
            Assert.AreEqual(0f, m_Magnolia.GlowStrength, 1e-4f, "the glow has faded with the bud");
            Assert.IsFalse(halo.enabled, "and the halo");
            Assert.IsFalse(PartShown("Bud"), "the bud is gone");
            Assert.IsTrue(m_Bloom.PieceRoot.gameObject.activeInHierarchy, "the petals are opening");
            while (!m_Bloom.IsOpen && Time.time - start < k_BloomSeconds + 1f)
            {
                Assert.IsFalse(m_Card.Showing, "no card while it still opens");
                Assert.AreEqual(0, Rig.Responses.Count, "no response while it still opens");
                yield return null;
            }

            Assert.AreEqual(k_BloomSeconds, Time.time - start, 0.5f, "the bloom takes about 4 s");
            AssertOpenFlower("after the bloom");
            yield return null;
            yield return null;
            Assert.IsTrue(m_Card.Showing, "the open flower in the hand: its card");
            Assert.AreEqual(m_Data.cardTitle, m_Card.Title);
            Assert.AreEqual(m_Data.cardBody, m_Card.Body);
            Assert.IsTrue(Rig.Responses.Has("Magnolia"), "and its response");

            yield return LetGo(m_Magnolia);
            yield return WaitFor(() => m_Card.Alpha <= 0f, 0.5f, "let go: the card fades out");
            yield return WaitFor(() => m_Magnolia.IsHome, 3f, "it floats home");

            yield return PickUp(m_Magnolia);
            yield return null;
            yield return null;
            AssertOpenFlower("picked up again");
            Assert.IsTrue(m_Card.Showing, "the card at once");
            Assert.AreEqual(2, m_Magnolia.SoundsPlayed, "no second bloom, no second sound");
            Assert.AreEqual(1, m_Session.PickedIngredients.Count, "one record for two pick-ups");
            Assert.AreEqual(2, GrabLines("Magnolia"), "a grab line for each");
        }

        /// <summary>Its quiet pad fades with the rest of the world's sound instead of stopping dead at the end.</summary>
        [UnityTest]
        public IEnumerator LeavingTheWorld_FadesItsPadOut()
        {
            yield return PickUp(m_Magnolia);
            yield return WaitFor(() => m_Bloom.IsOpen, k_BloomSeconds + 1f, "open");
            yield return Wait(m_Data.blendSeconds + 0.5f);
            Assert.AreEqual(m_Data.loopVolume, m_Magnolia.LoopVolume, 0.005f, "the pad plays");
            m_Menu.LeaveButton.onClick.Invoke();
            var last = m_Magnolia.LoopVolume;
            yield return WaitFor(() =>
            {
                if (m_Magnolia != null)
                    last = m_Magnolia.LoopVolume;
                return m_Magnolia == null;
            }, m_Worlds.ExitSeconds + 10f, "the world is gone");
            Assert.Less(last, 0.1f * m_Data.loopVolume, "nearly silent when the world went");
        }

        [UnityTest]
        public IEnumerator LetGoWhileItOpens_ItOpensOnTheTray_AndIsStillOpenInTheNextWorldVisit()
        {
            yield return PickUp(m_Magnolia);
            yield return Wait(1f);
            yield return LetGo(m_Magnolia);
            Assert.IsFalse(m_Bloom.IsOpen);
            yield return WaitFor(() => m_Bloom.IsOpen, k_BloomSeconds, "it goes on opening without the hand");
            yield return WaitFor(() => m_Magnolia.IsHome, 3f, "on the tray");
            AssertOpenFlower("on the tray");
            Assert.IsFalse(m_Card.Showing, "nobody holds it: no card");

            m_Menu.LeaveButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.Entrance, m_Worlds.ExitSeconds + 6f, "back in the entrance");
            yield return WaitForBottleHome();
            yield return HoldAndEnter();
            m_Session.ChooseLayer(1);
            yield return Wait(0.3f);
            Find();
            AssertOpenFlower("the world entered again in this visit");
            Assert.IsFalse(m_Magnolia.IsGlowing, "no hint any more");
            Assert.AreEqual(0, m_Magnolia.SoundsPlayed);
        }

        [UnityTest]
        public IEnumerator Response_AtMiddayOnly_AndOverOnceMiddayIsLeft()
        {
            yield return PickUp(m_Magnolia);
            yield return LetGo(m_Magnolia);
            Assert.AreEqual(0f, m_Magnolia.LoopVolume, "silent while it opens");
            yield return WaitFor(() => m_Bloom.IsOpen, k_BloomSeconds + 0.5f, "open");
            yield return Wait(m_Data.blendSeconds + 0.5f);
            Assert.AreEqual(1f, Rig.Responses.Weight("Magnolia"), 1e-4f, "fully there");
            Assert.AreEqual(m_Data.loopVolume, m_Magnolia.LoopVolume, 1e-3f, "the soft pad");
            Assert.That(Motes, Is.InRange(3, 30), "a white mist");

            m_Session.ChooseLayer(2);
            yield return Wait(m_Data.fadeOutSeconds + 0.4f);
            Assert.AreEqual(0f, Rig.Responses.Weight("Magnolia"), 1e-4f, "gone at sunset");
            Assert.AreEqual(0f, m_Magnolia.LoopVolume, "the pad has stopped");
            Assert.IsTrue(m_Session.ResponseEnded("Magnolia"));
            Assert.AreEqual(0, Motes, "the mist went with it");

            m_Session.ChooseLayer(1);
            yield return Wait(1f);
            AssertOpenFlower("back at midday");
            Assert.AreEqual(0f, Rig.Responses.Weight("Magnolia"), 1e-4f, "but its response is over for this visit");
            Assert.AreEqual(0f, m_Magnolia.LoopVolume);
        }
    }
}
