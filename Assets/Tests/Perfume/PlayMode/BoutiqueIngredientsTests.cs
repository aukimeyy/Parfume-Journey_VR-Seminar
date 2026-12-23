using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Perfume.Tests
{
    /// <summary>
    /// Phase 6.2: the ingredients on the boutique table can be picked up before the visit and float back to their coasters.
    /// That is no pick-up in the world, and ENTER puts them back before the room fades.
    /// </summary>
    public class BoutiqueIngredientsTests : IngredientHandFixture
    {
        // As the session file names them: the cedarwood is the world's Cedar.
        static readonly string[] s_Names = { "Cedar", "Magnolia", "Naseberry", "Violet" };

        protected override bool EntersTheWorld => false;

        static BaseIngredient[] OnTheTable()
        {
            var items = Items().Where(i => i.gameObject.activeInHierarchy).OrderBy(i => i.IngredientName).ToArray();
            CollectionAssert.AreEqual(s_Names, items.Select(i => i.IngredientName).ToArray(), "the four on the table");
            return items;
        }

        [UnityTest]
        public IEnumerator Every_Ingredient_ComesWithEitherHand_AndGoesBackToItsCoaster([Values] HandSide side)
        {
            FistOn(side);
            yield return Wait(0.2f);
            foreach (var item in OnTheTable())
            {
                yield return PickUp(item);
                Assert.AreEqual(1, Items().Count(i => i.IsHeld), "one hand holds one thing");
                MoveFist(new Vector3(0f, 0.25f, -0.1f));
                yield return Wait(0.3f);
                yield return LetGo(item);
                Assert.IsFalse(item.IsHome, $"{item.name} waits a moment where the hand let go");
                yield return WaitFor(() => item.IsHome, 3f, $"{item.name} floats back to its coaster");
                Assert.AreEqual(1, GrabLines(item.IngredientName, ",boutique"), "one grab line, in the boutique");
                Assert.IsFalse(item.IsGlowing);
            }

            Assert.IsEmpty(m_Session.PickedIngredients, "nothing in the visit's record");
            Assert.IsEmpty(Object.FindObjectsByType<IngredientCard>(FindObjectsInactive.Include, FindObjectsSortMode.None), "no cards in the boutique");
            Assert.IsNull(m_Session.Active, "no bottle was taken");
        }

        [UnityTest]
        public IEnumerator PickedUpHere_StillGlowsAndRespondsInTheWorld()
        {
            foreach (var item in OnTheTable())
            {
                yield return PickUp(item);
                yield return LetGo(item);
                yield return WaitFor(() => item.IsHome, 3f, "back");
            }

            yield return HoldAndEnter();
            foreach (var (name, tone) in new[] { ("Naseberry", 0), ("Magnolia", 1), ("Cedar", 2) })
            {
                m_Session.ChooseLayer(tone);
                yield return Wait(0.2f);
                Assert.AreEqual(0, GrabLines(name, ",world"));
                Assert.IsFalse(Rig.Responses.Has(name), $"{name} has not responded yet");
                foreach (var item in Items().Where(i => i.IngredientName == name))
                {
                    Assert.IsTrue(item.IsGlowing, $"{item.name} still asks to be picked up");
                    yield return PickUp(item);
                    yield return LetGo(item);
                    yield return WaitFor(() => item.IsHome, 3f, "home");
                }

                yield return WaitFor(() => Rig.Responses.Has(name), 6f, $"the response of {name}");
            }
        }

        [UnityTest]
        public IEnumerator Enter_WhileHolding_PutsEverythingBackBeforeTheRoomFades()
        {
            var items = OnTheTable();
            var floating = items[0];
            var held = items[1];
            yield return PickUp(floating);
            MoveFist(Vector3.up * 0.2f);
            yield return Wait(0.3f);
            yield return LetGo(floating);
            yield return PickUp(held);
            MoveFist(Vector3.up * 0.2f);
            yield return Hold();
            yield return WaitFor(() => m_Menu.PromptShown, 1f, "the Enter prompt");
            Assert.IsTrue(held.IsHeld && !floating.IsHome, "one in the hand, one on its way back");
            m_Menu.EnterButton.onClick.Invoke();
            Assert.IsTrue(m_Session.Entered);
            Assert.IsFalse(held.IsHeld, "the hand let go");
            Assert.IsTrue(items.All(i => i.IsHome), "all on their coasters at once");
            Assert.IsTrue(m_Bottle.IsHeld, "the bottle stays in the other hand");
            yield return null;
            yield return null;
            Assert.IsTrue(items.All(i => i.IsHome && !i.CanTake), "they stay there, and cannot be taken again");
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.InWorld && !ShowroomLoaded(), 20f, "in the world");
        }

        [UnityTest]
        public IEnumerator TheSecondVisit_StartsClean()
        {
            var first = OnTheTable()[0];
            var home = first.transform.position;
            yield return PickUp(first);
            yield return HoldAndEnter();
            var ambrette = Ingredient("Ambrette");
            yield return PickUp(ambrette);
            Assert.IsTrue(m_Session.HasPicked("Ambrette"));

            yield return DropFist();
            m_Log.Close("test");
            yield return LoadCore();
            yield return StartVisit(WorldCode);
            Assert.IsEmpty(m_Session.PickedIngredients);
            Assert.IsTrue(OnTheTable().All(i => i.IsHome && !i.IsHeld), "everything stands in its place");
            Assert.Less(Vector3.Distance(home, OnTheTable()[0].transform.position), 0.001f);
            yield return HoldAndEnter();
            yield return Wait(0.2f);
            Assert.IsTrue(Ingredient("Ambrette").IsGlowing && Ingredient("Ambrette").IsHome, "the next visitor finds it untouched");
        }

        [UnityTest]
        public IEnumerator Boxes_NeverReachIntoANeighbourOrTheBottle()
        {
            yield return Wait(0.2f);
            AssertApart(OnTheTable().Select(i => (i.name, i.GetComponents<Collider>()))
                .Append(("the bottle", m_Bottle.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).ToArray())).ToArray());
        }
    }
}
