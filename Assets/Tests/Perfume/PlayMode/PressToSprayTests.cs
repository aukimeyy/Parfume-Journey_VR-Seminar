using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Phase 3b: a fingertip (a real XRI poke interactor, moved through the scene) pressing the bottle's top sprays
    /// one puff, with the cap off; a sideways brush, a grab, the holding hand and the controller-only trigger on a hand do not.
    /// </summary>
    public class PressToSprayTests : PerfumeRoomFixture
    {
        int m_Sprays;

        void Count(string evt, PerfumeBottle bottle, int layer, float held)
        {
            if (evt == "spray")
                m_Sprays++;
        }

        Transform Press() => m_Bottle.GetComponentInChildren<PressToSpray>().transform;

        static XRPokeInteractor Fingertip(string name, Vector3 at, Transform hand = null)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            if (hand != null)
                go.transform.SetParent(hand, true);
            return go.AddComponent<XRPokeInteractor>();
        }

        static TrackedHand NewHand(string name)
        {
            var go = new GameObject(name);
            return go.AddComponent<TrackedHand>();
        }

        /// <summary>
        /// Moves a fingertip from <paramref name="from"/> to <paramref name="to"/> at 0.15 m/s, a little every frame
        /// as a tracked hand does (XRI reads the poke's speed from the last 20 frames).
        /// </summary>
        static IEnumerator Move(Transform tip, Vector3 from, Vector3 to)
        {
            tip.position = from;
            yield return null;
            yield return null;
            var seconds = Vector3.Distance(from, to) / 0.15f;
            for (var t = 0f; t < seconds;)
            {
                t = Mathf.Min(seconds, t + Time.unscaledDeltaTime);
                tip.position = Vector3.Lerp(from, to, t / seconds);
                yield return null;
            }
        }

        [UnitySetUp]
        public IEnumerator CountSprays()
        {
            m_Sprays = 0;
            m_Session.Logged += Count;
            yield return Wait(0.6f);
        }

        [UnityTearDown]
        public IEnumerator StopCounting()
        {
            m_Session.Logged -= Count;
            yield return null;
        }

        [UnityTest]
        public IEnumerator PressFromAbove_OnTheRestingBottle_SpraysOnce()
        {
            ParkCap();
            yield return null;
            var top = Press().position + Vector3.up * 0.006f;
            var tip = Fingertip("Test Fingertip", top + Vector3.up * 0.05f);
            yield return Move(tip.transform, top + Vector3.up * 0.05f, top - Vector3.up * 0.009f);
            yield return Wait(0.1f);
            Assert.AreEqual(1, m_Sprays, "one downward press is one puff");
            Assert.Greater(m_Bottle.GetComponentInChildren<ParticleSystem>().particleCount, 0, "mist");

            yield return Move(tip.transform, top - Vector3.up * 0.009f, top + Vector3.up * 0.05f);
            Assert.AreEqual(1, m_Sprays, "lifting the finger does not spray");
        }

        /// <summary>Phase 6.0: with the cap on, a press on it does nothing, whichever hand presses; with the cap off it sprays.</summary>
        [UnityTest]
        public IEnumerator CapOn_APressDoesNothing_CapOff_ItSprays([Values] HandSide holding)
        {
            OnRigHand(holding, m_HandA);
            var presser = OnRigHand(OtherSide(holding), m_HandB);
            yield return Hold();
            yield return Wait(0.6f);
            Assert.IsTrue(m_Bottle.Cap.IsOn);

            var top = Press().position + Vector3.up * 0.006f;
            var tip = Fingertip("Test Fingertip", top + Vector3.up * 0.05f, presser.transform);
            yield return Move(tip.transform, top + Vector3.up * 0.05f, top - Vector3.up * 0.009f);
            yield return Wait(0.1f);
            Assert.AreEqual(0, m_Sprays, "a press on the cap sprays nothing");
            Assert.AreEqual(0, m_Bottle.GetComponentInChildren<ParticleSystem>().particleCount, "no mist");
            Assert.IsTrue(m_Bottle.Cap.IsOn, "the cap stays on");
            Object.Destroy(tip.gameObject);

            ParkCap();
            yield return Wait(0.6f);
            top = Press().position + Vector3.up * 0.006f;
            tip = Fingertip("Test Fingertip", top + Vector3.up * 0.05f, presser.transform);
            yield return Move(tip.transform, top + Vector3.up * 0.05f, top - Vector3.up * 0.009f);
            yield return Wait(0.1f);
            Assert.AreEqual(1, m_Sprays, "with the cap off the same press sprays");
        }

        [UnityTest]
        public IEnumerator SidewaysBrush_DoesNotSpray()
        {
            ParkCap();
            yield return null;
            var middle = Press().position + Vector3.up * 0.002f;
            var tip = Fingertip("Test Fingertip", middle + Vector3.right * 0.06f);
            yield return Move(tip.transform, middle + Vector3.right * 0.06f, middle - Vector3.right * 0.06f);
            yield return Wait(0.1f);
            Assert.AreEqual(0, m_Sprays, "a finger passing sideways is not a press");
        }

        [UnityTest]
        public IEnumerator GrabAndRelease_NeverSpray()
        {
            ParkCap();
            yield return Hold();
            yield return Wait(0.3f);
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return Wait(0.3f);
            Assert.AreEqual(0, m_Sprays);
        }

        [UnityTest]
        public IEnumerator HoldingHand_CannotPress_OtherHandCan()
        {
            var holding = NewHand("Test Holding Hand");
            m_HandA.transform.SetParent(holding.transform, true);
            var other = NewHand("Test Other Hand");
            ParkCap();
            yield return Hold();
            yield return Wait(0.6f);

            var top = Press().position + Vector3.up * 0.006f;
            var own = Fingertip("Own Fingertip", top + Vector3.up * 0.05f, holding.transform);
            yield return Move(own.transform, top + Vector3.up * 0.05f, top - Vector3.up * 0.009f);
            yield return Wait(0.1f);
            Assert.AreEqual(0, m_Sprays, "the holding hand's own finger is busy with the pinch");
            Object.Destroy(own.gameObject);
            yield return null;

            top = Press().position + Vector3.up * 0.006f;
            var tip = Fingertip("Other Fingertip", top + Vector3.up * 0.05f, other.transform);
            yield return Move(tip.transform, top + Vector3.up * 0.05f, top - Vector3.up * 0.009f);
            yield return Wait(0.1f);
            Assert.AreEqual(1, m_Sprays, "the other hand presses the top");
        }

        [UnityTest]
        public IEnumerator TriggerFromATrackedHand_DoesNotSpray()
        {
            var hand = NewHand("Test Hand Root");
            ParkCap();
            m_HandA.transform.SetParent(hand.transform, true);
            yield return Hold();
            yield return Wait(0.7f);
            Grab(m_Bottle).activated.Invoke(new ActivateEventArgs { interactorObject = m_HandA, interactableObject = Grab(m_Bottle) });
            yield return null;
            Assert.AreEqual(0, m_Sprays, "hands spray by pressing the top, never by the trigger action");
        }
    }
}
