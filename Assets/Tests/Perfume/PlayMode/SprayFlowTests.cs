using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// The spray flow (2026-12-21), in the Mojave world with the bottle in hand A (a tracked hand): the cap comes off
    /// (held by a third stand-in hand), the resting strip flies to the bottle's aim point and the card asks for the free
    /// hand's index; that index sprays the strip, the bottle hand's index does not. A strip in a hand does not fly, a grab
    /// stops the flight, the cap going back on or the bottle being let go sends the strip home.
    /// </summary>
    public class SprayFlowTests : PerfumeRoomFixture
    {
        TestPaper m_Paper;
        SprayHintCard m_Card;
        TrackedHand m_Holding;
        XRDirectInteractor m_CapHand;
        int m_Sprays;

        XRGrabInteractable PaperGrab() => m_Paper.GetComponent<XRGrabInteractable>();
        XRGrabInteractable CapGrab() => m_Bottle.Cap.GetComponent<XRGrabInteractable>();
        Vector3 Aim() => m_Bottle.StripAim.position;

        void Count(string evt, PerfumeBottle bottle, int layer, float held)
        {
            if (evt == "spray")
                m_Sprays++;
        }

        [UnitySetUp]
        public IEnumerator EnterHoldingTheBottle()
        {
            // Hand A is a tracked hand, so the bottle knows which hand holds it (its index may not spray).
            // In hand A's own scene: the showroom (the active scene now) unloads when the world comes.
            m_Holding = new GameObject("Test Holding Hand").AddComponent<TrackedHand>();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(m_Holding.gameObject, m_HandA.gameObject.scene);
            m_HandA.transform.SetParent(m_Holding.transform, true);
            yield return HoldAndEnter();
            m_Paper = Object.FindFirstObjectByType<TestPaper>();
            m_Card = Object.FindFirstObjectByType<SprayHintCard>();
            Assert.IsNotNull(m_Paper);
            Assert.IsNotNull(m_Card);
            Assert.IsTrue(m_Paper.IsAtRest);
            var go = new GameObject("Test Cap Hand");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, m_HandA.gameObject.scene);
            go.AddComponent<SphereCollider>().isTrigger = true;
            m_CapHand = go.AddComponent<XRDirectInteractor>();
            m_Sprays = 0;
            m_Session.Logged += Count;
            yield return Wait(0.6f);
        }

        [UnityTearDown]
        public IEnumerator Drop()
        {
            m_Session.Logged -= Count;
            if (m_CapHand != null)
                Object.Destroy(m_CapHand.gameObject);
            yield return null;
        }

        IEnumerator CapOff()
        {
            m_Manager.SelectEnter((IXRSelectInteractor)m_CapHand, CapGrab());
            yield return null;
            Assert.IsFalse(m_Bottle.Cap.IsOn, "the cap is off, in the third hand");
        }

        IEnumerator CapOn()
        {
            yield return Let(m_CapHand, CapGrab());
            m_Bottle.Cap.SnapOn();
            yield return null;
            Assert.IsTrue(m_Bottle.Cap.IsOn);
        }

        IEnumerator TakePaper()
        {
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, PaperGrab());
            yield return Wait(0.3f);
        }

        static XRPokeInteractor Fingertip(string name, Vector3 at, Transform hand)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            go.transform.SetParent(hand, true);
            return go.AddComponent<XRPokeInteractor>();
        }

        /// <summary>A fingertip down onto the top at 0.15 m/s, a little every frame as a tracked hand does.</summary>
        IEnumerator PressTop(Transform hand, string name)
        {
            var top = m_Bottle.GetComponentInChildren<PressToSpray>().transform.position + Vector3.up * 0.006f;
            var from = top + Vector3.up * 0.05f;
            var to = top - Vector3.up * 0.009f;
            var tip = Fingertip(name, from, hand);
            yield return null;
            yield return null;
            var seconds = Vector3.Distance(from, to) / 0.15f;
            for (var t = 0f; t < seconds;)
            {
                t = Mathf.Min(seconds, t + Time.unscaledDeltaTime);
                tip.transform.position = Vector3.Lerp(from, to, t / seconds);
                yield return null;
            }

            yield return Wait(0.1f);
            Object.Destroy(tip.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CapOff_TheRestingStripFlies_ToTheAimPoint_AndTheCardShows()
        {
            var rest = m_Paper.transform.position;
            yield return CapOff();
            yield return null;
            Assert.IsTrue(m_Paper.IsFlying, "the flight starts when the cap comes off");
            yield return Wait(0.5f);
            var half = m_Paper.transform.position;
            Assert.Greater(Vector3.Distance(half, rest), 0.02f, "on its way");
            Assert.Greater(Vector3.Distance(half, Aim()), 0.02f, "not there yet: it flies, it does not jump");
            yield return Wait(0.8f);
            Assert.IsTrue(m_Paper.IsParked);
            Assert.Less(Vector3.Distance(m_Paper.transform.position, Aim()), 0.01f, "at the aim point");
            Assert.IsTrue(m_Card.Showing, "cap off, bottle held, strip at the aim point");
            Assert.AreEqual("Aim the bottle at the strip and press the top with your free hand's index finger.", m_Card.Text);

            // The strip follows the bottle while it waits.
            m_HandA.transform.position += new Vector3(0.05f, 0f, 0f);
            yield return Wait(0.6f);
            Assert.Less(Vector3.Distance(m_Paper.transform.position, Aim()), 0.01f, "follows the aim point");
        }

        [UnityTest]
        public IEnumerator StripInAHand_DoesNotFly()
        {
            yield return TakePaper();
            yield return CapOff();
            yield return Wait(1.2f);
            Assert.IsFalse(m_Paper.AtAim);
            Assert.IsTrue(m_Paper.IsHeld, "stays in the hand");
            Assert.IsFalse(m_Card.Showing, "no card while the strip is in a hand");
        }

        [UnityTest]
        public IEnumerator GrabbedMidFlight_TheFlightStops()
        {
            yield return CapOff();
            yield return Wait(0.4f);
            Assert.IsTrue(m_Paper.IsFlying);
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, PaperGrab());
            yield return Wait(0.8f);
            Assert.IsFalse(m_Paper.AtAim, "the flight stopped");
            Assert.IsTrue(m_Paper.IsHeld);
            Assert.Greater(Vector3.Distance(m_Paper.transform.position, Aim()), 0.02f, "it stays with the hand, not at the aim point");
        }

        [UnityTest]
        public IEnumerator CapBackOn_TheStripFloatsHome_AndTheCardHides()
        {
            var rest = m_Paper.transform.position;
            yield return CapOff();
            yield return Wait(1.3f);
            Assert.IsTrue(m_Paper.IsParked);
            yield return CapOn();
            Assert.IsFalse(m_Paper.AtAim);
            yield return null;
            Assert.IsFalse(m_Card.Showing, "cap on");
            yield return WaitFor(() => m_Paper.IsAtRest, 2f, "home again");
            Assert.Less(Vector3.Distance(m_Paper.transform.position, rest), 0.005f);
        }

        [UnityTest]
        public IEnumerator BottleLetGo_TheStripFloatsHome()
        {
            yield return CapOff();
            yield return Wait(1.3f);
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return null;
            Assert.IsFalse(m_Card.Showing, "bottle let go");
            yield return WaitFor(() => m_Paper.IsAtRest, 3f, "home after the bottle is put down");
        }

        [UnityTest]
        public IEnumerator FreeHandsIndex_SpraysTheStripAtTheAim_BottleHandsIndexDoesNot()
        {
            yield return CapOff();
            yield return Wait(1.3f);
            Assert.IsTrue(m_Paper.IsParked);

            yield return PressTop(m_Holding.transform, "Bottle Hand Index");
            Assert.AreEqual(0, m_Sprays, "the bottle hand's index cannot spray");
            Assert.IsFalse(m_Paper.IsSprayed);

            var free = new GameObject("Test Free Hand").AddComponent<TrackedHand>();
            yield return PressTop(free.transform, "Free Hand Index");
            Assert.AreEqual(1, m_Sprays, "the free hand's index sprays");
            Assert.IsTrue(m_Paper.IsSprayed, "the strip waiting at the aim point is hit");
            yield return null;
            Assert.IsFalse(m_Card.Showing, "the card hides on the spray");
            yield return Wait(0.5f);
            Assert.IsFalse(m_Card.Showing, "and stays hidden");
            Assert.IsTrue(m_Paper.IsParked, "the strip waits for the hand to take it");
        }

        [UnityTest]
        public IEnumerator StripOutsideTheCone_IsNotHit_AtTheAim_IsHit()
        {
            yield return TakePaper();
            var nozzle = m_Bottle.GetComponentInChildren<ParticleSystem>().transform;
            // Close to the aim point but well below the mist: outside the 25-degree cone.
            var low = nozzle.position + Vector3.down * 0.1f + nozzle.forward * 0.03f;
            m_HandB.transform.position += low - m_Paper.transform.position;
            yield return WaitFor(() => Vector3.Distance(m_Paper.transform.position, low) < 0.01f, 1f, "the strip below the nozzle");
            Assert.IsTrue(m_Bottle.Spray());
            yield return null;
            Assert.IsFalse(m_Paper.IsSprayed, "outside the cone");

            yield return Wait(0.7f);
            var aim = Aim();
            m_HandB.transform.position += aim - m_Paper.transform.position;
            yield return WaitFor(() => Vector3.Distance(m_Paper.transform.position, aim) < 0.01f, 1f, "the strip at the aim point");
            Assert.IsTrue(m_Bottle.Spray());
            yield return null;
            Assert.IsTrue(m_Paper.IsSprayed, "at the aim point");
        }
    }
}
