using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Base notes step 1b: a tracked hand picks up the bottle with a closed hand, not a pinch, and lets go when it
    /// opens; things without <see cref="ClosedHandGrip"/> still take a pinch; controllers grab the bottle as before.
    /// The stand-in hand is a small direct interactor whose select input is a <see cref="HandGripInput"/>; the pinch
    /// is a manual value and the fist is set as finger curl, the same call the joint data makes.
    /// </summary>
    public class ClosedHandGripTests : PerfumeRoomFixture
    {
        XRDirectInteractor m_Hand;
        HandGripInput m_Input;
        NearFarInteractor m_CapHand;

        XRGrabInteractable CapGrab => m_Bottle.Cap.GetComponent<XRGrabInteractable>();

        static readonly WaitForSeconds s_Settle = new WaitForSeconds(0.2f);

        [UnitySetUp]
        public IEnumerator MakeHand()
        {
            if (m_Bottle.GetComponent<ClosedHandGrip>() == null)
                m_Bottle.gameObject.AddComponent<ClosedHandGrip>();

            var go = new GameObject("Test Tracked Hand Interactor");
            go.SetActive(false);
            go.transform.position = new Vector3(0f, 3f, 3f);
            go.AddComponent<SphereCollider>().isTrigger = true;
            go.GetComponent<SphereCollider>().radius = 0.03f;
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            m_Hand = go.AddComponent<XRDirectInteractor>();
            m_Input = go.AddComponent<HandGripInput>();
            m_Input.Wire(m_Hand, null, null);
            m_Input.Pinch.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            m_Hand.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ObjectReference;
            m_Hand.selectInput.SetObjectReference(m_Input);
            go.SetActive(true);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator DropHand()
        {
            if (m_Hand != null)
                Object.Destroy(m_Hand.gameObject);
            yield return null;
        }

        IEnumerator HandAt(Transform target)
        {
            var glass = target.GetComponent<XRBaseInteractable>().colliders[0];
            m_Hand.transform.position = glass.bounds.center;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return null;
        }

        void Pinch(bool on) => m_Input.Pinch.manualPerformed = on;
        void Fist() => m_Input.SetCurl(1f, 1f, 1f, 1f);
        void Open() => m_Input.SetCurl(0f, 0f, 0f, 0f);

        bool HandHolds(IXRSelectInteractable interactable) => m_Hand.IsSelecting(interactable);

        [UnityTest]
        public IEnumerator HandAtTheBottle_PointsAtIt_AndWantsAClosedHand()
        {
            yield return HandAt(m_Bottle.transform);
            Assert.IsTrue(m_Input.WantsClosedHand, "the stand-in hand does not reach the bottle");
        }

        [UnityTest]
        public IEnumerator Pinch_DoesNotPickUpTheBottle()
        {
            yield return HandAt(m_Bottle.transform);
            Pinch(true);
            yield return s_Settle;
            Assert.IsFalse(m_Bottle.IsHeld, "a pinch picked up the bottle");
        }

        [UnityTest]
        public IEnumerator Fist_PicksUpTheBottle()
        {
            yield return HandAt(m_Bottle.transform);
            Fist();
            yield return WaitFor(() => m_Bottle.IsHeld, 1f, "a fist picks up the bottle");
            Assert.IsTrue(HandHolds(Grab(m_Bottle)));
        }

        [UnityTest]
        public IEnumerator Poke_DoesNotPickUpTheBottle()
        {
            // The other hand presses the spray top with a straight index; that must not take the bottle.
            yield return HandAt(m_Bottle.transform);
            m_Input.SetCurl(0.07f, 0.87f, 0.9f, 0.93f);
            yield return s_Settle;
            Assert.IsFalse(m_Bottle.IsHeld, "a poke picked up the bottle");
        }

        [UnityTest]
        public IEnumerator PinchFirst_ThenFist_StillPicksUpTheBottle()
        {
            // Closing the hand often reads as a pinch a moment before the fist.
            yield return HandAt(m_Bottle.transform);
            Pinch(true);
            yield return s_Settle;
            Fist();
            yield return WaitFor(() => m_Bottle.IsHeld, 1f, "the fist after a pinch picks up the bottle");
        }

        /// <summary>Phase 6.1: laying the index on the nozzle does not drop the bottle; opening the other fingers does.</summary>
        [UnityTest]
        public IEnumerator StraightIndex_KeepsTheBottle_OpeningTheOtherFingersDropsIt()
        {
            yield return HandAt(m_Bottle.transform);
            Fist();
            yield return WaitFor(() => m_Bottle.IsHeld, 1f, "a fist picks up the bottle");

            m_Input.SetCurl(0.02f, 0.8f, 0.8f, 0.8f);
            yield return s_Settle;
            Assert.IsTrue(m_Bottle.IsHeld, "a straight index dropped the bottle");

            m_Input.SetCurl(0.02f, 0.3f, 0.3f, 0.3f);
            yield return WaitFor(() => !m_Bottle.IsHeld, 1f, "the other fingers open and the bottle is let go");
        }

        /// <summary>The free hand comes to press the nozzle with a straight index: the bottle stays in the hand that holds it.</summary>
        [UnityTest]
        public IEnumerator PointingFreeHand_NeverTakesTheBottle()
        {
            yield return Hold();
            yield return HandAt(m_Bottle.transform);
            m_Input.SetCurl(0.05f, 0.9f, 0.9f, 0.9f);
            yield return s_Settle;
            Assert.IsFalse(HandHolds(Grab(m_Bottle)), "the pointing hand took the bottle");
            Assert.IsTrue(m_HandA.IsSelecting((IXRSelectInteractable)Grab(m_Bottle)), "the first hand still holds it");
        }

        [UnityTest]
        public IEnumerator OpeningTheHand_LetsGo_ALooserFistDoesNot()
        {
            yield return HandAt(m_Bottle.transform);
            Fist();
            yield return WaitFor(() => m_Bottle.IsHeld, 1f, "a fist picks up the bottle");

            m_Input.SetCurl(0.4f, 0.5f, 0.5f, 0.5f);
            yield return s_Settle;
            Assert.IsTrue(m_Bottle.IsHeld, "a slightly looser fist dropped the bottle");

            Open();
            yield return WaitFor(() => !m_Bottle.IsHeld, 1f, "an open hand lets go");
        }

        [UnityTest]
        public IEnumerator PinchWhileHolding_DoesNotKeepTheBottle()
        {
            yield return HandAt(m_Bottle.transform);
            Fist();
            yield return WaitFor(() => m_Bottle.IsHeld, 1f, "a fist picks up the bottle");
            Pinch(true);
            Open();
            yield return WaitFor(() => !m_Bottle.IsHeld, 1f, "the open hand lets go, pinch or not");
        }

        [UnityTest]
        public IEnumerator OtherThings_StillTakeAPinch_NotAFist()
        {
            var thing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            thing.name = "Test Pinch Thing";
            thing.transform.localScale = Vector3.one * 0.05f;
            thing.transform.position = new Vector3(2f, 1.2f, 2f);
            thing.AddComponent<Rigidbody>().isKinematic = true;
            var grab = thing.AddComponent<XRGrabInteractable>();
            try
            {
                yield return HandAt(thing.transform);
                Assert.IsFalse(m_Input.WantsClosedHand);
                Fist();
                yield return s_Settle;
                Assert.IsFalse(HandHolds(grab), "a fist alone picked up a pinch object");

                Open();
                Pinch(true);
                yield return WaitFor(() => HandHolds(grab), 1f, "a pinch picks up an object without ClosedHandGrip");
                Pinch(false);
                yield return WaitFor(() => !HandHolds(grab), 1f, "letting the pinch go drops it");
            }
            finally
            {
                Object.Destroy(thing);
            }
        }

        /// <summary>The rig's own right hand (with its own reach) at the cap of a bottle that the other hand holds.</summary>
        IEnumerator HandAtTheCap()
        {
            yield return Hold();
            yield return WaitFor(() => CapGrab.enabled, 1f, "the cap can be taken while the bottle is held");
            // XRI eases the bottle into the hand in 0.15 s, and the cap with it.
            yield return Wait(0.3f);
            m_CapHand = OnRigHand(HandSide.Right, m_HandB).GetComponentInChildren<NearFarInteractor>(true);
            m_Input = m_CapHand.GetComponent<HandGripInput>();
            m_Input.Pinch.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            Open();
            var fingers = new GameObject("Fingers").transform;
            fingers.SetParent(m_CapHand.transform, false);
            fingers.position = CapGrab.colliders[0].bounds.center + Vector3.up * 0.02f;
            m_CapHand.nearInteractionCaster.castOrigin = fingers;
            for (var i = 0; i < 4; i++)
                yield return null;
        }

        bool HoldsCap => m_CapHand.IsSelecting((IXRSelectInteractable)CapGrab);

        /// <summary>Quest test of 26 Dec: a pinch alone was too exact for the cap; closing the hand takes it too.</summary>
        [UnityTest]
        public IEnumerator Fist_TakesTheCap_AndOpeningTheHandLetsItGo()
        {
            yield return HandAtTheCap();
            Fist();
            yield return WaitFor(() => HoldsCap, 1f, "a closed hand takes the cap");
            m_Input.SetCurl(0.4f, 0.5f, 0.5f, 0.5f);
            yield return s_Settle;
            Assert.IsTrue(HoldsCap, "a slightly looser hand dropped the cap");
            Open();
            yield return WaitFor(() => !HoldsCap, 1f, "an open hand lets go");
        }

        /// <summary>Many people pinch with the other fingers bent. Opening thumb and index must be enough to let go.</summary>
        [UnityTest]
        public IEnumerator CapTakenByAPinch_LetsGoWithThePinch_ThoughTheOtherFingersStayBent()
        {
            yield return HandAtTheCap();
            m_Input.SetCurl(0.45f, 0.8f, 0.8f, 0.8f);
            Pinch(true);
            yield return WaitFor(() => HoldsCap, 1f, "a pinch takes the cap");
            Pinch(false);
            yield return WaitFor(() => !HoldsCap, 1f, "the pinch opens and the cap is let go");
            yield return s_Settle;
            Assert.IsFalse(HoldsCap, "and it does not stick to the hand");
        }

        /// <summary>The whole hand closes round the cap: the pinch comes first and may waver, the cap stays.</summary>
        [UnityTest]
        public IEnumerator CapInAClosedHand_StaysThough_ThePinchWavers()
        {
            yield return HandAtTheCap();
            Pinch(true);
            yield return WaitFor(() => HoldsCap, 1f, "a pinch takes the cap");
            Fist();
            Pinch(false);
            yield return s_Settle;
            Assert.IsTrue(HoldsCap);
        }

        [UnityTest]
        public IEnumerator Controller_StillGrabsTheBottle()
        {
            // The fixture's stand-in hands have no HandGripInput, like a controller's interactor.
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandA, Grab(m_Bottle));
            yield return null;
            Assert.IsTrue(m_Bottle.IsHeld, "the closed-hand filter refused an interactor that is not a tracked hand");
        }

        [UnityTest]
        public IEnumerator Filter_RefusesAnOpenTrackedHand_PassesAClosedOne()
        {
            yield return null;
            var grip = m_Bottle.GetComponent<ClosedHandGrip>();
            Open();
            Assert.IsFalse(grip.Process(m_Hand, Grab(m_Bottle)));
            Fist();
            Assert.IsTrue(grip.Process(m_Hand, Grab(m_Bottle)));
            Assert.IsTrue(grip.Process(m_HandA, Grab(m_Bottle)), "an interactor without HandGripInput");
        }
    }
}
