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
    /// Phase 6.7, after the Quest test of 26 Dec: the hands have no far ray any more, so everything must be within an arm's
    /// reach, in the boutique and in every tone; and a held ingredient stays on top of the table and the stone.
    /// </summary>
    public class HandsWithoutRayTests : IngredientHandFixture
    {
        /// <summary>From shoulder to palm 0.65 m, a lean of 0.15 m, and the hand's own reach of 0.1 m.</summary>
        const float k_Arm = 0.9f;
        /// <summary>A visitor steps up to the table: its edge and the stone's are 0.6 m from where the visit starts.</summary>
        const float k_StandsAt = 0.3f;

        protected override bool EntersTheWorld => false;

        static float Below(BaseIngredient item) => item.Boxes.Min(b => b.bounds.min.y);

        /// <summary>The top of the table or stone below <paramref name="at"/>: the first thing from above that nobody can move.</summary>
        static float Surface(Vector3 at) =>
            Physics.RaycastAll(at + Vector3.up * 0.4f, Vector3.down, 1f, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => h.collider.attachedRigidbody == null).OrderBy(h => h.distance).First().point.y;

        IEnumerator PressIntoTheSurface(BaseIngredient item)
        {
            yield return PickUp(item);
            yield return Wait(0.3f);
            var surface = Surface(item.Centre);
            MoveFist(Vector3.down * 0.06f);
            yield return Wait(0.3f);
            Assert.IsTrue(item.IsHeld);
            Assert.Greater(Below(item), surface - 0.006f, $"{item.name} is in the surface");
            Assert.Less(Below(item), surface + 0.03f, $"{item.name} floats above the surface");
            MoveFist(Vector3.up * 0.3f);
            yield return Wait(0.3f);
            Assert.Greater(Below(item), surface + 0.1f, $"{item.name} follows the hand up again");
            yield return LetGo(item);
            yield return WaitFor(() => item.IsHome, 3f, "home");
        }

        /// <summary>Quest test of 26 Dec: beside the bottle's rock the stone was only a picture, and the cap fell through it.</summary>
        [UnityTest]
        public IEnumerator Cap_LandsOnTheStone_ButTheStoneNeverPushesTheHeldBottle()
        {
            yield return HoldAndEnter();
            var beside = new Vector3(-0.45f, 1.05f, 0.9f);
            var cap = m_Bottle.Cap;
            var grab = cap.GetComponent<XRGrabInteractable>();
            yield return WaitFor(() => grab.enabled, 1f, "the cap can be taken");
            m_HandB.transform.position = cap.transform.position;
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, grab);
            yield return Wait(0.3f);
            m_HandB.transform.position = beside;
            yield return WaitFor(() => Vector3.Distance(cap.transform.position, beside) < 0.01f, 1f, "the cap follows the hand");
            yield return Let(m_HandB, grab);
            yield return Wait(1f);
            Assert.AreEqual(0.935f, cap.GetComponent<Collider>().bounds.min.y, 0.006f, "on the stone's top");
            Assert.IsFalse(cap.IsReturning, "it is not lost");
            cap.PutBack();

            m_HandA.transform.position += beside + Vector3.down * 0.15f - m_Bottle.transform.position;
            yield return Wait(0.6f);
            Assert.Less(Vector3.Distance(m_Bottle.transform.position, beside + Vector3.down * 0.15f), 0.01f, "the bottle follows the hand");
            Assert.Less(Vector3.Angle(m_Bottle.transform.up, Vector3.up), 2f, "upright");
        }

        void AssertInReach(string name, Vector3 at)
        {
            var shoulder = new Vector3(Mathf.Sign(at.x) * 0.18f, 1.38f, k_StandsAt);
            Assert.Less(Vector3.Distance(shoulder, at), k_Arm, $"{name} at {at}");
        }

        [UnityTest]
        public IEnumerator HeldIngredient_StaysOnTopOfTheTable()
        {
            foreach (var item in Items().Where(i => i.gameObject.activeInHierarchy))
                yield return PressIntoTheSurface(item);
        }

        [UnityTest]
        public IEnumerator HeldIngredient_StaysOnTopOfTheStone([Values(0, 1, 2)] int tone)
        {
            yield return HoldAndEnter();
            m_Session.ChooseLayer(tone);
            yield return Wait(0.3f);
            foreach (var item in Items().Where(i => i.Layer == tone))
                yield return PressIntoTheSurface(item);
        }

        [UnityTest]
        public IEnumerator Everything_IsWithinAnArmsReach()
        {
            yield return null;
            // The tests show all four slots; in the app the visitor's own stands alone in the middle of the table.
            var slot = Object.FindObjectsByType<ShowroomSlot>(FindObjectsSortMode.None).Single(s => s.Profile == m_Bottle.Profile);
            var middle = Vector3.left * (0.14f + slot.CentreX);
            foreach (var item in Items())
                AssertInReach("boutique " + item.name, item.Centre + middle);
            AssertInReach("boutique bottle", m_Bottle.transform.position + middle);
            yield return HoldAndEnter();
            foreach (var item in Items())
                AssertInReach("world " + item.name, item.Centre);
            AssertInReach("strip", Object.FindFirstObjectByType<TestPaper>().transform.position);
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return WaitFor(() => m_Bottle.IsAway, 3f, "on the rock");
            AssertInReach("bottle on the rock", m_Bottle.transform.position);
        }
    }
}
