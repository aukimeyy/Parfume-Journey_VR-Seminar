using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Perfume.Tests
{
    /// <summary>
    /// The naseberry in the Mojave world at dawn: two halves, each with its own glow and card; the response (light, plants,
    /// motes, one sound) starts once both have been picked up and shows only at dawn; the look-around card shows once.
    /// </summary>
    public class NaseberryTests : IngredientHandFixture
    {
        static readonly int s_Revive = Shader.PropertyToID("_PerfumeRevive");

        BaseIngredient m_A;
        BaseIngredient m_B;
        IngredientCard m_LookAround;
        IngredientResponse m_Data;

        [UnitySetUp]
        public IEnumerator FindTheHalves()
        {
            var halves = Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).Where(i => i.IngredientName == "Naseberry").OrderBy(i => i.name).ToArray();
            Assert.AreEqual(2, halves.Length, "two halves");
            m_A = halves[0];
            m_B = halves[1];
            m_LookAround = Object.FindObjectsByType<IngredientCard>(FindObjectsSortMode.None).Single(c => c.Kind == IngredientCard.CardKind.FollowUp);
            m_Data = Data("Naseberry");
            Assert.AreEqual(0, m_Session.Layer, "a visit starts at dawn");
            yield return Wait(0.2f);
        }

        int Sounds => m_A.SoundsPlayed + m_B.SoundsPlayed;

        /// <summary>How far the plants are turned to their fresh colour, as the plant shader gets it (0..1).</summary>
        static float Revived => Shader.GetGlobalVector(s_Revive).y;

        IEnumerator PickUpBothAndLetGo()
        {
            yield return PickUp(m_A);
            yield return LetGo(m_A);
            yield return PickUp(m_B);
            yield return LetGo(m_B);
        }

        [UnityTest]
        public IEnumerator EachHalf_HasItsOwnGlowAndCard_TheResponseWaitsForBoth()
        {
            Assert.IsTrue(m_A.IsGlowing && m_B.IsGlowing, "both glow before any pick-up");

            yield return PickUp(m_A);
            yield return null;
            yield return null;
            Assert.IsFalse(m_A.IsGlowing, "the half in the hand has stopped glowing");
            Assert.IsTrue(m_B.IsGlowing, "the other still asks to be picked up");
            Assert.IsTrue(CardOf(m_A).Showing, "the card of the held half");
            Assert.IsFalse(CardOf(m_B).Showing, "not the other's");
            Assert.AreEqual(m_Data.cardTitle, CardOf(m_A).Title);
            Assert.AreEqual(m_Data.cardBody, CardOf(m_A).Body);
            yield return LetGo(m_A);
            yield return WaitFor(() => m_A.IsHome, 3f, "it floats home");

            // The same half once more: still only one of the two.
            yield return PickUp(m_A);
            yield return LetGo(m_A);
            yield return Wait(0.3f);
            Assert.IsFalse(m_Session.HasPicked("Naseberry"), "one half, twice, is not the naseberry");
            Assert.AreEqual(0, Rig.Responses.Count, "no response yet");
            Assert.AreEqual(0, Sounds, "and no sound");

            yield return PickUp(m_B);
            yield return null;
            yield return null;
            Assert.IsFalse(m_B.IsGlowing);
            Assert.IsTrue(m_Session.HasPicked("Naseberry"), "both halves: the naseberry is in the visit's record");
            Assert.IsTrue(Rig.Responses.Has("Naseberry"), "the response starts");
            Assert.AreEqual(1, Sounds, "one sound, not one per half");
            Assert.AreSame(m_Data.sound, m_B.LastSound, "from the half in the hand");
            Assert.AreEqual(3, GrabLines("Naseberry"), "a grab line for every pick-up");
        }

        [UnityTest]
        public IEnumerator Response_ShowsOnlyAtDawn_ComesBackWithoutTheSound()
        {
            // The tone's own light settles first, so the change after this is the naseberry's.
            yield return Wait(4f);
            var dawn = m_Session.Worlds.ActiveProfile.World(0).sunColor;
            Assert.AreEqual(0f, Revived, 1e-4f, "the plants as they are");

            yield return PickUpBothAndLetGo();
            yield return Wait(m_Data.blendSeconds + 0.5f);
            Assert.AreEqual(1f, Rig.Responses.Weight("Naseberry"), 1e-4f, "fully there");
            Assert.AreEqual(m_Data.reviveAmount, Revived, 0.01f, "the plants turn fresh");
            Assert.AreEqual(m_Data.reviveRadius, Shader.GetGlobalVector(s_Revive).x, 0.01f);
            Assert.AreEqual(dawn.b * m_Data.sunTint.b, Rig.Sun.color.b, 0.01f, "a warmer gold sun");
            yield return Wait(1.5f);
            Assert.That(Motes, Is.InRange(5, 30), "gold motes rise");

            m_Session.ChooseLayer(1);
            yield return Wait(m_Data.fadeOutSeconds + 0.4f);
            Assert.AreEqual(0f, Rig.Responses.Weight("Naseberry"), 1e-4f, "gone at midday");
            Assert.AreEqual(0f, Revived, 1e-4f, "the plants are back");
            Assert.AreEqual(0, Motes, "its motes went with it");

            m_Session.ChooseLayer(0);
            yield return Wait(m_Data.blendSeconds + 0.4f);
            Assert.AreEqual(1f, Rig.Responses.Weight("Naseberry"), 1e-4f, "back at dawn it is there again");
            Assert.AreEqual(1, Sounds, "without a second sound");
        }

        /// <summary>The visit ends at midday: while the boutique loads, the dawn effect must not come back.</summary>
        [UnityTest]
        public IEnumerator LeavingTheWorld_DoesNotBringTheDawnEffectBack()
        {
            yield return PickUpBothAndLetGo();
            yield return Wait(m_Data.blendSeconds + 0.3f);
            m_Session.ChooseLayer(1);
            yield return Wait(m_Data.fadeOutSeconds + 0.4f);
            var rig = Rig;
            Assert.AreEqual(0f, rig.Responses.Weight("Naseberry"), 1e-4f, "gone at midday");
            var most = 0f;
            m_Menu.LeaveButton.onClick.Invoke();
            yield return WaitFor(() =>
            {
                most = Mathf.Max(most, rig.Responses.Weight("Naseberry"));
                return m_Worlds.Current == PerfumeWorldManager.State.Entrance;
            }, m_Worlds.ExitSeconds + 10f, "back in the boutique");
            Assert.AreEqual(0f, most, 1e-4f);
        }

        [UnityTest]
        public IEnumerator LookAroundCard_WaitsForAnEmptyHand_ShowsOnce_HidesItself()
        {
            yield return PickUp(m_A);
            yield return LetGo(m_A);
            Assert.IsFalse(m_LookAround.Showing, "not after one half");
            yield return PickUp(m_B);
            yield return Wait(m_Data.followUpDelay + 0.7f);
            Assert.IsFalse(m_LookAround.Showing, "it waits while a half is in the hand");

            yield return LetGo(m_B);
            yield return WaitFor(() => m_LookAround.Showing, 0.5f, "the hand is empty: it shows");
            Assert.AreEqual(m_Data.followUpBody, m_LookAround.Body);
            yield return WaitFor(() => m_LookAround.Alpha >= 1f, 1f, "it fades in");
            yield return Wait(m_Data.followUpSeconds - 1.5f);
            Assert.IsTrue(m_LookAround.Showing, "long enough to read");
            yield return WaitFor(() => m_LookAround.Alpha <= 0f, 2.5f, "it hides by itself");
            Assert.IsFalse(m_LookAround.GetComponent<Canvas>().enabled, "not drawn");

            m_Session.ChooseLayer(1);
            yield return Wait(0.3f);
            m_Session.ChooseLayer(0);
            yield return PickUp(m_B);
            yield return LetGo(m_B);
            yield return Wait(m_Data.followUpDelay + 0.5f);
            Assert.IsFalse(m_LookAround.Showing, "once per visit");
        }

        [UnityTest]
        public IEnumerator LookAroundCard_IsGivenUp_WhenDawnIsLeftBeforeItAppears()
        {
            yield return PickUpBothAndLetGo();
            yield return Wait(0.3f);
            Assert.IsFalse(m_LookAround.Showing, "not yet");
            m_Session.ChooseLayer(1);
            yield return Wait(0.3f);
            Assert.IsTrue(m_Session.FollowUpDone("Naseberry"));
            m_Session.ChooseLayer(0);
            yield return Wait(m_Data.followUpDelay + 0.7f);
            Assert.IsFalse(m_LookAround.Showing, "it does not come later, out of place");
        }
    }
}
