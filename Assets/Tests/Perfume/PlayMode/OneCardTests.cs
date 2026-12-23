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
    /// Phase 6.3: never more than one card. The item picked up last wins, an ingredient's card goes before a spray hint, and
    /// what was hidden comes back when the other thing is let go.
    /// </summary>
    public class OneCardTests : PerfumeRoomFixture
    {
        WorldCard[] m_Cards;

        [UnitySetUp]
        public IEnumerator EnterTheWorld()
        {
            yield return HoldAndEnter();
            m_Cards = Object.FindObjectsByType<WorldCard>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        static XRGrabInteractable Of(BaseIngredient item) => item.GetComponent<XRGrabInteractable>();

        WorldCard CardOf(BaseIngredient item) => m_Cards.OfType<IngredientCard>().Single(c => c.Ingredient == item && c.Kind == IngredientCard.CardKind.WhileHeld);
        WorldCard Hint(SprayHintCard.Kind kind) => m_Cards.OfType<SprayHintCard>().Single(c => c.CardKind == kind);

        void Take(XRDirectInteractor hand, BaseIngredient item)
        {
            hand.transform.position = item.Centre;
            m_Manager.SelectEnter((IXRSelectInteractor)hand, Of(item));
            hand.transform.position = new Vector3(hand == m_HandA ? 0.16f : -0.16f, 1.3f, 0.42f);
        }

        /// <summary>For one second no frame draws two cards; then only this one shows, fully.</summary>
        IEnumerator OnlyThis(WorldCard card, string when)
        {
            for (var t = 0f; t < 1f; t += Time.deltaTime)
            {
                yield return null;
                Assert.LessOrEqual(m_Cards.Count(c => c.GetComponent<Canvas>().enabled), 1, $"{when}: two cards at once");
            }

            Assert.AreEqual(1f, card.Alpha, $"{when}: {card.name} shows");
            Assert.IsTrue(card.Showing);
        }

        [UnityTest]
        public IEnumerator AHalfInEachHand_TheLastPickedUpShows_ThenTheOtherAgain([Values] HandSide first)
        {
            OnRigHand(first, m_HandA);
            OnRigHand(OtherSide(first), m_HandB);
            yield return Let(m_HandA, Grab(m_Bottle));
            var halves = Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).Where(i => i.IngredientName == "Naseberry").OrderBy(i => i.name).ToArray();
            Take(m_HandA, halves[0]);
            yield return OnlyThis(CardOf(halves[0]), "the first half");
            Take(m_HandB, halves[1]);
            yield return OnlyThis(CardOf(halves[1]), "the second half");
            yield return Let(m_HandB, Of(halves[1]));
            yield return OnlyThis(CardOf(halves[0]), "the second half let go");
        }

        /// <summary>
        /// The bottle, the tone panel or the strip is right behind the place the card wants: as the eyes see it, the card
        /// goes elsewhere, and it leaves the held item free too.
        /// </summary>
        [UnityTest]
        public IEnumerator HeldCard_CoversNothing([Values("bottle", "panel", "strip")] string behind, [Values] HandSide side)
        {
            OnRigHand(OtherSide(side), m_HandA);
            OnRigHand(side, m_HandB);
            var head = Camera.main.transform;
            var ambrette = Ingredient("Ambrette");
            Take(m_HandB, ambrette);
            var paper = Object.FindFirstObjectByType<TestPaper>();
            var glass = Grab(m_Bottle).colliders[0];
            Vector3 Thing() => behind == "bottle" ? glass.bounds.center : behind == "panel" ? m_Menu.TonePanel.position : paper.transform.position;
            if (behind == "bottle")
                m_HandA.transform.position += head.position + new Vector3(0f, -0.2f, 0.6f) - Thing();
            yield return Wait(0.4f);
            // The card wants to be 13 cm above the item: the item goes there from the line between the eyes and the thing.
            var line = Vector3.Lerp(head.position, Thing(), 0.7f);
            m_HandB.transform.position += line - Vector3.up * 0.13f - ambrette.Centre;
            yield return Wait(1f);

            var card = CardOf(ambrette);
            Assert.AreEqual(1f, card.Alpha);
            var wanted = WorldCard.Place(ambrette.Centre, head.position, 0.13f, 0.03f).position;
            Assert.Less(Vector3.Angle(wanted - head.position, Thing() - head.position), 6f, "the test puts the thing behind the card's own place");
            var corners = new Vector3[4];
            ((RectTransform)card.transform).GetWorldCorners(corners);
            var board = Seen(head.position, corners);
            Assert.IsFalse(board.Overlaps(Seen(head.position, Box(glass.bounds))), "off the bottle");
            Assert.IsFalse(board.Overlaps(Seen(head.position, paper.EndA, paper.EndB)), "off the strip");
            ((RectTransform)m_Menu.TonePanel).GetWorldCorners(corners);
            Assert.IsFalse(board.Overlaps(Seen(head.position, corners)), "off the tone panel");
            foreach (var box in ambrette.Boxes)
                Assert.IsFalse(board.Overlaps(Seen(head.position, Box(box.bounds, 0.5f))), "off the item");
        }

        static Vector3[] Box(Bounds box, float size = 1f) =>
            Enumerable.Range(0, 8).Select(i => box.center + size * Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))).ToArray();

        /// <summary>The rectangle around some points as eyes that look level ahead see them.</summary>
        static Rect Seen(Vector3 eyes, params Vector3[] points)
        {
            var seen = points.Select(p => p - eyes).Select(p => new Vector2(p.x / p.z, p.y / p.z)).ToArray();
            return Rect.MinMaxRect(seen.Min(p => p.x), seen.Min(p => p.y), seen.Max(p => p.x), seen.Max(p => p.y));
        }

        [UnityTest]
        public IEnumerator BottleAndIngredient_TheIngredientsCardGoesBeforeTheHint([Values] HandSide holding)
        {
            OnRigHand(holding, m_HandA);
            OnRigHand(OtherSide(holding), m_HandB);
            // A third hand keeps the cap: dropped, it would float back onto the bottle.
            var capHand = StandIn("Cap Hand", new Vector3(-0.5f, 1.2f, -0.3f));
            yield return WaitFor(() => CapGrab.enabled, 1f, "the cap can come off");
            m_Manager.SelectEnter((IXRSelectInteractor)capHand, CapGrab);
            yield return OnlyThis(Hint(SprayHintCard.Kind.Aim), "bottle held, cap off");
            var ambrette = Ingredient("Ambrette");
            Take(m_HandB, ambrette);
            yield return OnlyThis(CardOf(ambrette), "ambrette in the other hand");
            yield return Let(m_HandB, Of(ambrette));
            yield return OnlyThis(Hint(SprayHintCard.Kind.Aim), "ambrette let go");
            Object.Destroy(capHand.gameObject);
        }
    }
}
