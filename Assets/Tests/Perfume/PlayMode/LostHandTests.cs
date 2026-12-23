using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Perfume.Tests
{
    /// <summary>
    /// Phase 6.0: an ingredient whose hand lost tracking hangs still for 2 s, as the bottle and the strip do, and then
    /// floats home; let go by an open hand it still leaves after 0.6 s. With the rig's own left and right hand.
    /// </summary>
    public class LostHandTests : IngredientHandFixture
    {
        IEnumerator TakeAndLift(BaseIngredient what, int layer)
        {
            m_Session.ChooseLayer(layer);
            yield return Wait(0.3f);
            yield return PickUp(what);
            yield return Wait(0.3f);
            MoveFist(new Vector3(-0.05f, 0.25f, -0.1f));
            yield return Wait(0.2f);
        }

        [UnityTest]
        public IEnumerator LostTracking_HangsTwoSeconds_ThenFloatsHome([Values("Cedar", "Naseberry", "Magnolia")] string name, [Values] HandSide side)
        {
            var hand = FistOn(side);
            // The naseberry has two halves: the same one all the way.
            var what = Ingredient(name);
            yield return TakeAndLift(what, name == "Naseberry" ? 0 : name == "Magnolia" ? 1 : 2);
            var where = what.transform.position;
            Assert.IsFalse(hand.LostWithin(0.25f), "tracked until now");

            LoseTracking(hand);
            yield return WaitFor(() => !what.IsHeld, 0.5f, "the lost hand holds nothing");
            yield return Wait(1.6f);
            Assert.Less(Vector3.Distance(where, what.transform.position), 0.002f, "it moved while its hand was lost");
            yield return WaitFor(() => what.IsHome, 2.5f, "it floats home after the 2 s");
        }

        /// <summary>Phase 6.3: the world closes with an item in the hand; an error in the log would fail this test.</summary>
        [UnityTest]
        public IEnumerator SwitchedOffWhileHeld_LogsNoError([Values("Cedar", "Naseberry", "Magnolia")] string name)
        {
            var hand = FistOn(HandSide.Right);
            var what = Ingredient(name);
            yield return TakeAndLift(what, name == "Naseberry" ? 0 : name == "Magnolia" ? 1 : 2);
            LoseTracking(hand);
            what.gameObject.SetActive(false);
            yield return null;
            Assert.IsFalse(what.IsHeld);
        }

        [UnityTest]
        public IEnumerator LetGo_ByATrackedHand_FloatsHomeAsBefore([Values] HandSide side)
        {
            var hand = FistOn(side);
            var cedar = Ingredient("Cedar");
            yield return TakeAndLift(cedar, 2);
            Assert.IsFalse(hand.LostWithin(0.25f), "the hand is tracked all the time");
            yield return LetGo(cedar);
            yield return WaitFor(() => cedar.IsHome, 1.8f, "home after 0.6 s of waiting and 0.8 s of floating");
        }
    }
}
