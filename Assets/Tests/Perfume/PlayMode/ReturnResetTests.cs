using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// The return button empties both hands at once, whatever they hold, and the bottle ends on its riser with its cap on.
    /// (The time limit takes the same way: <see cref="PostSurveyTests"/>.)
    /// </summary>
    public class ReturnResetTests : PerfumeRoomFixture
    {
        [UnitySetUp]
        public IEnumerator EnterTheWorld()
        {
            yield return HoldAndEnter();
        }

        void PressReturn()
        {
            m_Menu.LeaveButton.onClick.Invoke();
            Assert.IsFalse(m_Session.Entered);
            Assert.IsFalse(m_HandA.hasSelection || m_HandB.hasSelection, "both hands are empty at once");
        }

        void AssertCapSeated()
        {
            var cap = m_Bottle.Cap;
            Assert.IsTrue(cap.IsOn, "the cap is on");
            Assert.IsFalse(cap.IsLoose || cap.IsReturning, "and at rest");
            Assert.Less(Vector3.Distance(cap.Seat.position, cap.transform.position), 0.001f, "on its seat");
        }

        IEnumerator BackInTheBoutique()
        {
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.Entrance, m_Worlds.ExitSeconds + 6f, "back in the entrance");
            yield return WaitForBottleHome();
            AssertCapSeated();
        }

        [UnityTest]
        public IEnumerator CapInTheOtherHand_GoesBackOnTheBottleAtOnce()
        {
            yield return TakeCapOff(m_HandB.transform.position + Vector3.left * 0.1f);
            PressReturn();
            AssertCapSeated();
            yield return BackInTheBoutique();
        }

        [UnityTest]
        public IEnumerator CapLyingLoose_GoesBackOnTheBottleAtOnce()
        {
            yield return TakeCapOff(m_HandB.transform.position);
            yield return Let(m_HandB, CapGrab);
            Assert.IsTrue(m_Bottle.Cap.IsLoose, "let go in the air, it falls");
            PressReturn();
            AssertCapSeated();
            yield return BackInTheBoutique();
        }

        [UnityTest]
        public IEnumerator TestStripInTheOtherHand_IsBackOnItsStoneAtOnce()
        {
            var paper = Object.FindFirstObjectByType<TestPaper>();
            var rest = paper.transform.position;
            m_HandB.transform.position = rest;
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, paper.GetComponent<XRGrabInteractable>());
            yield return Wait(0.3f);
            m_HandB.transform.position += new Vector3(-0.15f, 0.2f, -0.2f);
            yield return WaitFor(() => Vector3.Distance(paper.transform.position, rest) > 0.2f, 1f, "the strip follows the hand");

            PressReturn();
            Assert.IsFalse(paper.IsHeld);
            Assert.IsTrue(paper.IsAtRest);
            Assert.Less(Vector3.Distance(rest, paper.transform.position), 0.001f, "on its stone");
            yield return BackInTheBoutique();
        }

        [UnityTest]
        public IEnumerator IngredientInTheOtherHand_IsLetGo()
        {
            yield return Wait(0.2f);
            var half = Ingredient("Naseberry");
            m_HandB.transform.position = half.transform.position;
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, half.GetComponent<XRGrabInteractable>());
            yield return Wait(0.2f);
            Assert.IsTrue(half.IsHeld);
            PressReturn();
            Assert.IsFalse(half.IsHeld);
            yield return BackInTheBoutique();
        }

        [UnityTest]
        public IEnumerator BottleTakenAgainDuringTheDissolve_StillGoesHome()
        {
            PressReturn();
            yield return Wait(0.2f);
            Assert.AreNotEqual(PerfumeWorldManager.State.Entrance, m_Worlds.Current, "still on the way back");
            yield return Hold();
            yield return BackInTheBoutique();
        }
    }
}
