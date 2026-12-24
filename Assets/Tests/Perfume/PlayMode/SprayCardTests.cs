using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// The three spray cards in the world, in the order a visitor meets them: remove the cap (in the last tone, from 30 s after
    /// arriving, cap on), aim (cap off, strip dry), pick up the strip (strip damp, until it is first picked up).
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

        /// <summary>Goes on to this many seconds after the arrival, four times as fast; no spray card may show on the way.</summary>
        IEnumerator UntilSecondsInWorld(float seconds)
        {
            Time.timeScale = 4f;
            while (m_CapCard.SecondsInWorld < seconds)
            {
                yield return null;
                if (m_CapCard.SecondsInWorld < 30f)
                    Assert.IsFalse(m_CapCard.Wants, $"{m_CapCard.SecondsInWorld:F1} s after arriving: too early for the cap card");
            }

            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator CapCard_ComesAfterThirtySeconds_BottleInTheHand([Values] HandSide side)
        {
            OnRigHand(side, m_HandA);
            m_Session.ChooseLayer(2);
            yield return UntilSecondsInWorld(29f);
            yield return OnlyShown(null, "29 s, held, cap on");
            yield return UntilSecondsInWorld(30.5f);
            yield return OnlyShown(m_CapCard, "after 30 s");
        }

        /// <summary>2026-12-24, Ughurlu: the card comes in the last tone, not in the ones before it.</summary>
        [UnityTest]
        public IEnumerator CapCard_ComesOnlyInTheLastTone_BottleOnTheRock()
        {
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return UntilSecondsInWorld(31f);
            yield return OnlyShown(null, "first tone, after 30 s");
            m_Session.ChooseLayer(1);
            yield return Wait(0.5f);
            yield return OnlyShown(null, "second tone");
            m_Session.ChooseLayer(2);
            yield return OnlyShown(m_CapCard, "last tone, on the rock");
            var above = m_CapCard.transform.position - m_Bottle.transform.position;
            Assert.That(above.y, Is.InRange(0.1f, 0.4f), "above the resting bottle");
            m_Session.ChooseLayer(0);
            yield return OnlyShown(null, "back in the first tone");
        }

        [UnityTest]
        public IEnumerator CapCard_NeverComes_OnceTheStripWasSprayed()
        {
            yield return TakeCapOff(m_HandB.transform.position);
            yield return OnlyShown(m_AimCard, "the cap can come off at any time");
            m_Paper.Moment.Spray();
            yield return OnlyShown(m_StripCard, "sprayed");
            yield return Let(m_HandB, CapGrab);
            m_Bottle.Cap.PutBack();
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, m_Paper.GetComponent<XRGrabInteractable>());
            m_Session.ChooseLayer(2);
            yield return UntilSecondsInWorld(31f);
            yield return OnlyShown(null, "cap on again, last tone, 30 s are over");
        }

        [UnityTest]
        public IEnumerator CapCard_WaitsForAnIngredientsCard()
        {
            m_Session.ChooseLayer(2);
            yield return Wait(1f);
            var vetiver = Ingredient("Vetiver");
            m_HandB.transform.position = vetiver.Centre;
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, vetiver.GetComponent<XRGrabInteractable>());
            yield return UntilSecondsInWorld(31f);
            yield return OnlyShown(null, "an ingredient's card shows");
            Assert.IsTrue(m_CapCard.Wants, "the cap card waits");
            yield return Let(m_HandB, vetiver.GetComponent<XRGrabInteractable>());
            yield return OnlyShown(m_CapCard, "ingredient let go");
        }

        [UnityTest]
        public IEnumerator CapCard_HidesWhenTheCapComesOff_ThenTheAimCardTakesOver()
        {
            m_Session.ChooseLayer(2);
            yield return UntilSecondsInWorld(30.5f);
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
            yield return WaitFor(() => m_Bottle.IsAway, 3f, "on the rock");
            yield return OnlyShown(m_CapCard, "bottle let go");

            m_Menu.LeaveButton.onClick.Invoke();
            yield return OnlyShown(null, "the way back");
        }

        /// <summary>Phase 6.0: a try with the cap on leaves the strip dry and the cap card up.</summary>
        [UnityTest]
        public IEnumerator CapOn_SprayingAtTheStrip_LeavesItDry_AndTheCapCardStays()
        {
            m_Session.ChooseLayer(2);
            yield return UntilSecondsInWorld(30.5f);
            yield return OnlyShown(m_CapCard, "held, cap on");
            var nozzle = m_Bottle.GetComponentInChildren<ParticleSystem>().transform;
            m_HandA.transform.position += m_Paper.transform.position - nozzle.forward * 0.12f - nozzle.position;
            yield return WaitFor(() => Vector3.Distance(nozzle.position + nozzle.forward * 0.12f, m_Paper.transform.position) < 0.01f, 1f, "the nozzle is at the strip");
            Assert.IsFalse(m_Bottle.Spray(), "no puff with the cap on");
            yield return null;
            Assert.IsFalse(m_Paper.IsSprayed, "the strip stays dry");
            yield return OnlyShown(m_CapCard, "after the try");
        }

        /// <summary>Phase 6.1: 10 s without a spray add the other hand; a spray, the cap and letting go start them again.</summary>
        [UnityTest]
        public IEnumerator AimCard_NamesTheOtherHand_AfterTenSecondsWithoutASpray()
        {
            yield return TakeCapOff(m_HandB.transform.position);
            yield return OnlyShown(m_AimCard, "cap off");
            Assert.AreEqual(SprayHintCard.AimWords, m_AimCard.Text);
            yield return NamesTheOtherHandInTime("first");

            Assert.IsTrue(m_Bottle.Spray(), "a puff into the air");
            yield return null;
            Assert.IsFalse(m_Paper.IsSprayed, "past the strip");
            Assert.AreEqual(SprayHintCard.AimWords, m_AimCard.Text, "a spray: the 10 s start again");
            yield return NamesTheOtherHandInTime("after a spray");

            yield return Let(m_HandB, CapGrab);
            m_Bottle.Cap.PutBack();
            yield return OnlyShown(null, "cap on, first tone");
            yield return TakeCapOff(m_HandB.transform.position);
            yield return OnlyShown(m_AimCard, "cap off again");
            Assert.AreEqual(SprayHintCard.AimWords, m_AimCard.Text, "the cap: the 10 s start again");
            yield return NamesTheOtherHandInTime("after the cap");

            yield return Let(m_HandA, Grab(m_Bottle));
            yield return OnlyShown(null, "bottle let go");
            yield return WaitFor(() => m_Bottle.IsAway, 3f, "on the rock");
            yield return Hold();
            yield return OnlyShown(m_AimCard, "picked up again");
            Assert.AreEqual(SprayHintCard.AimWords, m_AimCard.Text, "letting go: the 10 s start again");
        }

        IEnumerator NamesTheOtherHandInTime(string when)
        {
            Time.timeScale = 4f;
            yield return Wait(8f);
            Assert.AreEqual(SprayHintCard.AimWords, m_AimCard.Text, $"{when}: not before 10 s");
            yield return WaitFor(() => m_AimCard.Text == SprayHintCard.AimWordsOtherHand, 3f, $"{when}: the other hand after 10 s");
            Time.timeScale = 1f;
            var text = m_AimCard.GetComponentInChildren<TMP_Text>();
            text.ForceMeshUpdate();
            Assert.AreEqual(10f, text.fontSize, 0.001f, "the font stays at 10 mm");
            Assert.IsFalse(text.isTextOverflowing, "and the board holds all of it");
        }

        /// <summary>
        /// Phase 6.1: seen from the eyes, the aim card never covers the strip, for three eye heights and three distances from
        /// the nozzle to the strip, with the bottle coming from the right or from the left; and it stays in view.
        /// </summary>
        [UnityTest]
        public IEnumerator AimCard_NeverCoversTheStrip([Values] HandSide from)
        {
            var head = Camera.main.transform;
            // The camera's pose driver would put the head back every frame; Core is loaded anew for every test.
            foreach (var driver in head.GetComponents<Behaviour>().Where(b => b.GetType().Name == "TrackedPoseDriver"))
                driver.enabled = false;
            yield return TakeCapOff(m_HandB.transform.position);
            yield return OnlyShown(m_AimCard, "cap off");

            var strip = m_Paper.transform.position;
            var feet = m_Worlds.Rig.transform.position;
            var nozzle = m_Bottle.GetComponentInChildren<ParticleSystem>().transform;
            var ahead = Quaternion.AngleAxis(from == HandSide.Right ? -20f : 20f, Vector3.up) * Flat(strip - feet);
            m_HandA.transform.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(Flat(nozzle.forward), ahead, Vector3.up), Vector3.up) * m_HandA.transform.rotation;
            yield return WaitFor(() => Vector3.Angle(Flat(nozzle.forward), ahead) < 2f, 1f, "the bottle turned to the strip");

            var corners = new Vector3[4];
            var moved = 0;
            foreach (var eyes in new[] { 1.45f, 1.6f, 1.8f })
            {
                head.position = feet + Vector3.up * eyes;
                head.LookAt(strip);
                foreach (var distance in new[] { 0.10f, 0.14f, 0.20f })
                {
                    var when = $"eyes at {eyes} m, nozzle {distance * 100f:F0} cm from the strip";
                    m_HandA.transform.position += strip - nozzle.forward * distance - nozzle.position;
                    yield return WaitFor(() => Vector3.Distance(nozzle.position + nozzle.forward * distance, strip) < 0.01f, 1f, when);
                    yield return Wait(0.6f);

                    ((RectTransform)m_AimCard.transform).GetWorldCorners(corners);
                    var board = Seen(head, corners);
                    var edge = m_Paper.transform.right * 0.005f;
                    var paper = Seen(head, m_Paper.EndA - edge, m_Paper.EndA + edge, m_Paper.EndB - edge, m_Paper.EndB + edge);
                    Assert.IsFalse(board.Overlaps(paper), $"{when}: the card is off the strip (card {board}, strip {paper})");
                    Assert.Greater(corners.Min(c => c.y), nozzle.position.y, $"{when}: above the bottle");
                    Assert.Less(corners.Max(c => Vector3.Angle(c - head.position, head.forward)), 35f, $"{when}: in view");
                    if (Mathf.Abs(Vector3.Dot(m_AimCard.transform.position - m_Bottle.transform.position, head.right)) > 0.02f)
                        moved++;
                }
            }

            Assert.Greater(moved, 0, "straight above the bottle it would have covered the strip");
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

        /// <summary>The rectangle around some points as the eyes see them.</summary>
        static Rect Seen(Transform head, params Vector3[] points)
        {
            var seen = points.Select(head.InverseTransformPoint).Select(p => new Vector2(p.x / p.z, p.y / p.z)).ToArray();
            return Rect.MinMaxRect(seen.Min(p => p.x), seen.Min(p => p.y), seen.Max(p => p.x), seen.Max(p => p.y));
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
            Assert.AreEqual("Want to smell it? Pick it up.", m_StripCard.Text);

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
