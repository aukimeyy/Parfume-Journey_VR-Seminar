using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// 2026-12-21, on the showroom table, with a stand-in tracked hand that holds things by a <see cref="GripAnchor"/>
    /// (as the hands in Core do): with the bottle in the closed hand, moving the pinch pose (the thumb pressing down)
    /// no longer moves the bottle, moving the palm does. Held by the pinch pose itself (the sample's way, before the fix),
    /// the bottle follows the thumb. A pinch hold (the cap) still follows the pinch pose.
    /// </summary>
    public class GripAnchorPlayTests : PerfumeRoomFixture
    {
        XRDirectInteractor m_Hand;
        HandGripInput m_Input;
        Transform m_Pinch;
        GripAnchor m_Anchor;
        Pose m_Palm;

        [UnitySetUp]
        public IEnumerator StandInHand()
        {
            var go = new GameObject("Test Tracked Hand Interactor");
            go.SetActive(false);
            go.transform.position = new Vector3(0f, 3f, 3f);
            go.AddComponent<SphereCollider>().isTrigger = true;
            go.GetComponent<SphereCollider>().radius = 0.03f;
            go.AddComponent<Rigidbody>().isKinematic = true;
            m_Hand = go.AddComponent<XRDirectInteractor>();
            m_Input = go.AddComponent<HandGripInput>();
            m_Input.Wire(m_Hand, null, null);
            m_Input.Pinch.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            m_Hand.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ObjectReference;
            m_Hand.selectInput.SetObjectReference(m_Input);
            m_Pinch = new GameObject("Test Pinch Pose").transform;
            go.SetActive(true);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator DropHand()
        {
            if (m_Hand != null)
            {
                m_Input.SetCurl(0f, 0f, 0f, 0f);
                yield return Wait(0.2f);
                Object.Destroy(m_Hand.gameObject);
            }

            if (m_Pinch != null)
                Object.Destroy(m_Pinch.gameObject);
            if (m_Anchor != null)
                Object.Destroy(m_Anchor.gameObject);
            yield return null;
        }

        void UseAnchor(bool gripAnchor)
        {
            if (!gripAnchor)
            {
                m_Hand.attachTransform = m_Pinch;
                return;
            }

            m_Anchor = new GameObject("Test Grip Anchor").AddComponent<GripAnchor>();
            m_Anchor.Wire(m_Pinch, m_Hand);
            m_Hand.attachTransform = m_Anchor.transform;
        }

        /// <summary>The hand at the bottle, pinch pose there too, palm 4 cm behind; then the fist closes.</summary>
        IEnumerator HoldTheBottle()
        {
            var at = m_Bottle.GetComponentInChildren<Collider>().bounds.center;
            m_Hand.transform.position = at;
            m_Pinch.position = at;
            m_Palm = new Pose(at + new Vector3(0f, 0f, -0.04f), Quaternion.identity);
            m_Anchor?.SetPalm(m_Palm);
            yield return Wait(0.1f);
            m_Input.SetCurl(1f, 1f, 1f, 1f);
            yield return WaitFor(() => m_Bottle.IsHeld, 1f, "the closed hand holds the bottle");
            yield return Wait(0.3f);
            // Lift it 15 cm off the table first, so nothing but the hand holds it up.
            var resting = m_Bottle.transform.position.y;
            for (var i = 1; i <= 15; i++)
            {
                var up = Vector3.up * 0.01f;
                m_Hand.transform.position += up;
                m_Pinch.position += up;
                m_Palm.position += up;
                m_Anchor?.SetPalm(m_Palm);
                yield return null;
            }

            yield return Wait(0.4f);
            Assert.Greater(m_Bottle.transform.position.y - resting, 0.13f, "lifted off the table");
        }

        IEnumerator MovePinch(Vector3 by)
        {
            var from = m_Pinch.position;
            for (var t = 0f; t < 1f; t += 0.1f)
            {
                m_Pinch.position = from + by * Mathf.Min(1f, t + 0.1f);
                yield return null;
            }

            yield return Wait(0.2f);
        }

        [UnityTest]
        public IEnumerator ClosedHandHold_ThumbPressingDown_DoesNotMoveTheBottle()
        {
            UseAnchor(true);
            yield return HoldTheBottle();
            Assert.IsTrue(m_Anchor.OnPalm, "a closed-hand hold keeps the point on the palm");
            var before = m_Bottle.transform.position;
            yield return MovePinch(Vector3.down * 0.012f);
            Assert.Less(Vector3.Distance(before, m_Bottle.transform.position), 0.001f, "the thumb pressing down leaves the bottle where it is");

            m_Palm.position += new Vector3(0.05f, 0f, 0f);
            m_Anchor.SetPalm(m_Palm);
            yield return Wait(0.3f);
            Assert.AreEqual(0.05f, m_Bottle.transform.position.x - before.x, 0.005f, "the bottle goes with the palm");
        }

        [UnityTest]
        public IEnumerator HeldByThePinchPose_TheBottleFollowsTheThumb_TheOldWay()
        {
            UseAnchor(false);
            yield return HoldTheBottle();
            var before = m_Bottle.transform.position;
            yield return MovePinch(Vector3.down * 0.012f);
            Assert.Greater(Vector3.Distance(before, m_Bottle.transform.position), 0.008f, "this is the bug the grip anchor fixes");
        }

        [UnityTest]
        public IEnumerator Released_TheAnchorFollowsThePinchPoseAgain()
        {
            UseAnchor(true);
            yield return HoldTheBottle();
            m_Input.SetCurl(0f, 0f, 0f, 0f);
            yield return WaitFor(() => !m_Bottle.IsHeld, 1f, "let go");
            yield return null;
            Assert.IsFalse(m_Anchor.OnPalm);
            m_Pinch.position += Vector3.up * 0.1f;
            yield return null;
            Assert.Less(Vector3.Distance(m_Pinch.position, m_Anchor.transform.position), 1e-4f);
        }

        /// <summary>
        /// Phase 6.1: wherever the fingers touch the bottle, its nozzle ends up at the same place in the hand, and the
        /// bottle does not turn.
        /// </summary>
        [UnityTest]
        public IEnumerator PickedUp_TheBottleSettlesInTheHand([Values(0f, 0.012f, 0.024f)] float higher)
        {
            UseAnchor(true);
            // The knuckle is so high that the bottle goes up: clear of the riser, nothing but the hand moves it.
            var at = m_Bottle.GetComponentInChildren<Collider>().bounds.center;
            m_Hand.transform.position = at;
            m_Pinch.position = at;
            // Palm on the bottle's right, facing it (XR Hands: the palm faces its own down).
            m_Palm = new Pose(at + new Vector3(0.05f, 0f, 0f), Quaternion.FromToRotation(Vector3.down, Vector3.left));
            var knuckle = new Vector3(m_Bottle.NozzleTop.x + 0.06f, m_Bottle.NozzleTop.y + higher, m_Bottle.NozzleTop.z + 0.01f);
            m_Anchor.SetPalm(m_Palm);
            m_Anchor.SetKnuckle(knuckle);
            yield return Wait(0.1f);
            var turned = m_Bottle.transform.rotation;
            m_Input.SetCurl(1f, 1f, 1f, 1f);
            yield return WaitFor(() => m_Bottle.IsHeld, 1f, "the closed hand holds the bottle");
            yield return Wait(0.4f);
            Assert.Less(Vector3.Distance(knuckle + new Vector3(-0.045f, 0.01f, 0f), m_Bottle.NozzleTop), 0.003f, "the nozzle's place in the hand");
            Assert.Less(Quaternion.Angle(turned, m_Bottle.transform.rotation), 1f, "it did not turn");
        }

        [UnityTest]
        public IEnumerator PinchHold_OfTheCap_StillFollowsThePinchPose()
        {
            UseAnchor(true);
            var cap = m_Bottle.Cap;
            Assert.IsNotNull(cap);
            m_Pinch.position = cap.transform.position;
            m_Anchor.SetPalm(new Pose(cap.transform.position + Vector3.back * 0.04f, Quaternion.identity));
            yield return null;
            m_Manager.SelectEnter((IXRSelectInteractor)m_Hand, cap.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>());
            yield return null;
            Assert.IsFalse(m_Anchor.OnPalm, "the cap is held by a pinch, by the pinch pose");
            m_Pinch.position += Vector3.up * 0.02f;
            yield return null;
            Assert.Less(Vector3.Distance(m_Pinch.position, m_Anchor.transform.position), 1e-4f);
        }
    }
}
