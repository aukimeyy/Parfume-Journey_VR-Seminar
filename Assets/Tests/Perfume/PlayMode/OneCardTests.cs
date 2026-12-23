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

        [UnityTest]
        public IEnumerator BottleAndIngredient_TheIngredientsCardGoesBeforeTheHint([Values] HandSide holding)
        {
            OnRigHand(holding, m_HandA);
            OnRigHand(OtherSide(holding), m_HandB);
            yield return TakeCapOff(m_HandB.transform.position);
            yield return Let(m_HandB, CapGrab);
            yield return OnlyThis(Hint(SprayHintCard.Kind.Aim), "bottle held, cap off");
            var ambrette = Ingredient("Ambrette");
            Take(m_HandB, ambrette);
            yield return OnlyThis(CardOf(ambrette), "ambrette in the other hand");
            yield return Let(m_HandB, Of(ambrette));
            yield return OnlyThis(Hint(SprayHintCard.Kind.Aim), "ambrette let go");
        }
    }
}
