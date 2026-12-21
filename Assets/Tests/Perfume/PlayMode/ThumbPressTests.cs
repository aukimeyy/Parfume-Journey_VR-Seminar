using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Minimal spray fix (2026-12-21), on the showroom table: with the bottle held, a thumb poke of the holding hand
    /// (a real XRI poke interactor with <see cref="ThumbPress"/>, moved down onto the top) sprays one puff; a bent thumb,
    /// a pinch (the cap), the holding hand's index and a press right after the grab do not; the other hand's index still
    /// sprays the resting bottle.
    /// </summary>
    public class ThumbPressTests : PerfumeRoomFixture
    {
        int m_Sprays;
        TrackedHand m_Holding;
        HandGripInput m_Grip;

        void Count(string evt, PerfumeBottle bottle, int layer, float held)
        {
            if (evt == "spray")
                m_Sprays++;
        }

        Transform Press() => m_Bottle.GetComponentInChildren<PressToSpray>().transform;

        [UnitySetUp]
        public IEnumerator HandsAndCounter()
        {
            m_Sprays = 0;
            m_Session.Logged += Count;
            m_Holding = new GameObject("Test Holding Hand").AddComponent<TrackedHand>();
            m_HandA.transform.SetParent(m_Holding.transform, true);
            // The hand's grip input, for its pinch (no interactor of its own here).
            m_Grip = new GameObject("Test Grip").AddComponent<HandGripInput>();
            m_Grip.transform.SetParent(m_Holding.transform, false);
            m_Grip.Pinch.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            yield return Wait(0.6f);
        }

        [UnityTearDown]
        public IEnumerator StopCounting()
        {
            m_Session.Logged -= Count;
            if (m_Grip != null)
                Object.Destroy(m_Grip.gameObject);
            yield return null;
        }

        ThumbPress Thumb(float curl, Vector3 at)
        {
            var go = new GameObject("Test Thumb");
            go.SetActive(false);
            go.transform.position = at;
            go.transform.SetParent(m_Holding.transform, true);
            var poke = go.AddComponent<XRPokeInteractor>();
            var thumb = go.AddComponent<ThumbPress>();
            thumb.Wire(poke, m_Grip);
            thumb.SetThumbCurl(curl);
            go.SetActive(true);
            return thumb;
        }

        static XRPokeInteractor Fingertip(string name, Vector3 at, Transform hand)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            go.transform.SetParent(hand, true);
            return go.AddComponent<XRPokeInteractor>();
        }

        /// <summary>Down onto the top at 0.15 m/s, a little every frame as a tracked hand does.</summary>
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

        IEnumerator PressDown(Transform tip)
        {
            var top = Press().position + Vector3.up * 0.006f;
            yield return Move(tip, top + Vector3.up * 0.05f, top - Vector3.up * 0.009f);
            yield return Wait(0.1f);
        }

        [UnityTest]
        public IEnumerator Thumb_WhileHolding_PressesDown_SpraysOnce()
        {
            yield return Hold();
            yield return Wait(0.6f);
            var thumb = Thumb(0.1f, Press().position + Vector3.up * 0.06f);
            yield return null;
            Assert.IsTrue(thumb.PokeOn, "a straight thumb of the holding hand may press");
            yield return PressDown(thumb.transform);
            Assert.AreEqual(1, m_Sprays, "one thumb press is one puff");
        }

        [UnityTest]
        public IEnumerator Thumb_Bent_DoesNotSpray()
        {
            yield return Hold();
            yield return Wait(0.6f);
            var thumb = Thumb(0.9f, Press().position + Vector3.up * 0.06f);
            yield return null;
            Assert.IsFalse(thumb.PokeOn);
            yield return PressDown(thumb.transform);
            Assert.AreEqual(0, m_Sprays, "a thumb curled round the bottle is not a press");
        }

        [UnityTest]
        public IEnumerator Thumb_WhilePinching_TheCap_DoesNotSpray()
        {
            yield return Hold();
            yield return Wait(0.6f);
            m_Grip.Pinch.manualPerformed = true;
            var thumb = Thumb(0.1f, Press().position + Vector3.up * 0.06f);
            yield return null;
            Assert.IsFalse(thumb.PokeOn, "a pinch is the cap, not a press");
            yield return PressDown(thumb.transform);
            Assert.AreEqual(0, m_Sprays);
        }

        [UnityTest]
        public IEnumerator Thumb_WithoutTheBottleInThatHand_IsOff()
        {
            var thumb = Thumb(0.1f, Press().position + Vector3.up * 0.06f);
            yield return null;
            Assert.IsFalse(thumb.PokeOn, "the bottle rests on the table");
            yield return PressDown(thumb.transform);
            Assert.AreEqual(0, m_Sprays);
        }

        [UnityTest]
        public IEnumerator Thumb_RightAfterTheGrab_DoesNotSpray()
        {
            var thumb = Thumb(0.1f, Press().position + Vector3.up * 0.06f);
            yield return Hold();
            // The press lands about 0.4 s after the grab (0.05 m at 0.15 m/s): inside the 0.5 s pause.
            yield return PressDown(thumb.transform);
            Assert.AreEqual(0, m_Sprays, "no puff right after picking the bottle up");
        }

        [UnityTest]
        public IEnumerator HoldingHandsIndex_StillCannotPress()
        {
            yield return Hold();
            yield return Wait(0.6f);
            Thumb(0.1f, Press().position + Vector3.up * 0.2f);
            var index = Fingertip("Own Index", Press().position + Vector3.up * 0.06f, m_Holding.transform);
            yield return PressDown(index.transform);
            Assert.AreEqual(0, m_Sprays, "only the thumb of the holding hand presses");
        }

        [UnityTest]
        public IEnumerator OtherHandsIndex_StillSpraysTheRestingBottle()
        {
            var other = new GameObject("Test Other Hand").AddComponent<TrackedHand>();
            var index = Fingertip("Other Index", Press().position + Vector3.up * 0.06f, other.transform);
            yield return PressDown(index.transform);
            Assert.AreEqual(1, m_Sprays);
        }
    }
}
