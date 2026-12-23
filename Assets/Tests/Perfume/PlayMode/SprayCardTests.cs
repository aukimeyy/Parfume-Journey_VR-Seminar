using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// The three spray cards in the world, in the order a visitor meets them: remove the cap (bottle held, cap on), aim (cap
    /// off, strip dry), pick up the strip (strip damp, until it is first picked up).
    /// </summary>
    public class SprayCardTests : PerfumeRoomFixture
    {
        SprayHintCard m_CapCard;
        SprayHintCard m_AimCard;
        SprayHintCard m_StripCard;
        TestPaper m_Paper;

        [UnitySetUp]
        public IEnumerator EnterTheWorld()
        {
            yield return HoldAndEnter();
            var cards = Object.FindObjectsByType<SprayHintCard>(FindObjectsSortMode.None);
            m_CapCard = cards.Single(c => c.CardKind == SprayHintCard.Kind.RemoveCap);
            m_AimCard = cards.Single(c => c.CardKind == SprayHintCard.Kind.Aim);
            m_StripCard = cards.Single(c => c.CardKind == SprayHintCard.Kind.PickUp);
            m_Paper = Object.FindFirstObjectByType<TestPaper>();
            yield return null;
        }

        /// <summary>Waits until <paramref name="card"/> (null: none) is the only one fully shown.</summary>
        IEnumerator OnlyShown(SprayHintCard card, string when)
        {
            var all = new[] { m_CapCard, m_AimCard, m_StripCard };
            yield return WaitFor(() => all.All(c => c.Alpha == (c == card ? 1f : 0f)), 1f, $"{when}: only {(card != null ? card.name : "no card")} shows");
            foreach (var c in all)
            {
                Assert.AreEqual(c == card, c.Showing, $"{when}: {c.name}");
                Assert.AreEqual(c == card, c.GetComponent<Canvas>().enabled, $"{when}: {c.name} drawn");
            }
        }

        [UnityTest]
        public IEnumerator CapCard_EveryTimeTheBottleIsHeldWithItsCapOn_ThenTheAimCardTakesOver()
        {
            yield return OnlyShown(m_CapCard, "held, cap on");
            Assert.AreEqual("Remove the cap.", m_CapCard.Text);
            var above = m_CapCard.transform.position - m_Bottle.transform.position;
            Assert.That(above.y, Is.InRange(0.1f, 0.35f), "above the bottle");
            Assert.Less(new Vector2(above.x, above.z).magnitude, 0.1f);

            yield return TakeCapOff(m_HandB.transform.position);
            yield return OnlyShown(m_AimCard, "cap off");

            m_Bottle.Cap.PutBack();
            yield return OnlyShown(m_CapCard, "cap on again");

            yield return Let(m_HandA, Grab(m_Bottle));
            yield return OnlyShown(null, "bottle let go");
            yield return WaitFor(() => m_Bottle.IsAway, 3f, "on the rock");
            yield return Hold();
            yield return OnlyShown(m_CapCard, "picked up again");

            m_Menu.LeaveButton.onClick.Invoke();
            yield return OnlyShown(null, "the way back");
        }

        /// <summary>Phase 6.0: a try with the cap on leaves the strip dry and the cap card up.</summary>
        [UnityTest]
        public IEnumerator CapOn_SprayingAtTheStrip_LeavesItDry_AndTheCapCardStays()
        {
            yield return OnlyShown(m_CapCard, "held, cap on");
            var nozzle = m_Bottle.GetComponentInChildren<ParticleSystem>().transform;
            m_HandA.transform.position += m_Paper.transform.position - nozzle.forward * 0.12f - nozzle.position;
            yield return WaitFor(() => Vector3.Distance(nozzle.position + nozzle.forward * 0.12f, m_Paper.transform.position) < 0.01f, 1f, "the nozzle is at the strip");
            Assert.IsFalse(m_Bottle.Spray(), "no puff with the cap on");
            yield return null;
            Assert.IsFalse(m_Paper.IsSprayed, "the strip stays dry");
            yield return OnlyShown(m_CapCard, "after the try");
        }

        [UnityTest]
        public IEnumerator StripCard_OnceTheStripIsDamp_UntilItsFirstPickUp()
        {
            yield return TakeCapOff(m_HandB.transform.position);
            yield return OnlyShown(m_AimCard, "cap off, strip dry");

            // The visitor brings the nozzle to the strip on its stone, then sprays.
            var nozzle = m_Bottle.GetComponentInChildren<ParticleSystem>().transform;
            var move = m_Paper.transform.position - nozzle.forward * 0.12f - nozzle.position;
            m_HandA.transform.position += move;
            yield return WaitFor(() => Vector3.Distance(nozzle.position + nozzle.forward * 0.12f, m_Paper.transform.position) < 0.01f, 1f, "the nozzle is at the strip");
            Assert.IsTrue(m_Bottle.Spray());
            Assert.IsTrue(m_Paper.IsSprayed, "the puff reached the strip on its stone");
            yield return OnlyShown(m_StripCard, "strip damp");
            Assert.AreEqual("Pick up the damp test strip.", m_StripCard.Text);

            yield return Let(m_HandB, CapGrab);
            m_Bottle.Cap.PutBack();
            yield return Let(m_HandA, Grab(m_Bottle));
            var strip = m_Paper.GetComponent<XRGrabInteractable>();
            m_HandB.transform.position = m_Paper.transform.position;
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, strip);
            yield return OnlyShown(null, "strip in the hand");
            yield return Let(m_HandB, strip);
            yield return Wait(0.5f);
            yield return OnlyShown(null, "strip put back: not again");
        }
    }
}
