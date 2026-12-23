using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// The thumb press, third version (2026-12-21), on the showroom table: with the bottle held, the holding hand's thumb
    /// tip pushing down 6 mm (cap off) within 8 cm of the top (on it, over the shoulder, or standing up beside the bottle) sprays one puff; outside the zone,
    /// too slowly, while pinching (the cap), without the bottle or right after the grab it does not; the holding hand's
    /// index still cannot press the pad and the other hand's index still sprays the resting bottle.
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

        PressToSpray PressPad() => m_Bottle.GetComponentInChildren<PressToSpray>();

        /// <summary>The middle of the top in world space.</summary>
        Vector3 Top() => m_Bottle.transform.TransformPoint(PressPad().TopLocal);

        [UnitySetUp]
        public IEnumerator HandsAndCounter()
        {
            m_Sprays = 0;
            m_Session.Logged += Count;
            m_Holding = new GameObject("Test Holding Hand").AddComponent<TrackedHand>();
            m_HandA.transform.SetParent(m_Holding.transform, true);
            m_Grip = new GameObject("Test Grip").AddComponent<HandGripInput>();
            m_Grip.transform.SetParent(m_Holding.transform, false);
            m_Grip.Pinch.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            ParkCap();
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

        ThumbPress Thumb(Vector3 at)
        {
            var go = new GameObject("Test Thumb");
            go.SetActive(false);
            go.transform.SetParent(m_Holding.transform, true);
            var thumb = go.AddComponent<ThumbPress>();
            thumb.Wire(m_Grip);
            go.SetActive(true);
            thumb.SetThumbTip(at);
            return thumb;
        }

        /// <summary>The thumb tip from <paramref name="from"/> down by <paramref name="depth"/> at <paramref name="speed"/> m/s, every frame.</summary>
        static IEnumerator Push(ThumbPress thumb, Vector3 from, float depth, float speed = 0.06f)
        {
            thumb.SetThumbTip(from);
            yield return null;
            yield return null;
            var seconds = depth / speed;
            for (var t = 0f; t < seconds;)
            {
                t = Mathf.Min(seconds, t + Time.deltaTime);
                thumb.SetThumbTip(from + Vector3.down * depth * (t / seconds));
                yield return null;
            }

            yield return Wait(0.1f);
        }

        IEnumerator HoldAndSettle()
        {
            yield return Hold();
            yield return Wait(0.6f);
        }

        [UnityTest]
        public IEnumerator Thumb_PushingDownOnTheTop_SpraysOnce()
        {
            yield return HoldAndSettle();
            var from = Top() + Vector3.up * 0.012f;
            var thumb = Thumb(from);
            yield return Push(thumb, from, 0.01f);
            Assert.IsTrue(thumb.InZone);
            Assert.AreEqual(1, m_Sprays, "one push is one puff");
            Assert.AreEqual(1, thumb.Sprays);
        }

        [UnityTest]
        public IEnumerator Thumb_OverTheShoulder_BesideTheNozzle_AlsoSprays()
        {
            yield return HoldAndSettle();
            // Where a thumb of a hand closed round the body ends up: 3 cm off the axis, 1 cm below the top.
            var from = Top() + new Vector3(-0.03f, -0.01f, 0f);
            var thumb = Thumb(from);
            yield return Push(thumb, from, 0.008f);
            Assert.AreEqual(1, m_Sprays);
        }

        [UnityTest]
        public IEnumerator Thumb_StandingUpBesideTheBottle_AsOnTheQuest_Sprays()
        {
            yield return HoldAndSettle();
            // The Quest screenshot of 2026-12-21: the thumb stands up beside the bottle, about 5.5 cm from the top.
            var from = Top() + new Vector3(0.055f, 0.02f, 0.01f);
            var thumb = Thumb(from);
            yield return Push(thumb, from, 0.01f);
            Assert.IsTrue(thumb.InZone);
            Assert.AreEqual(1, m_Sprays);
            Assert.AreEqual(1, thumb.Pushes);
            Assert.Greater(thumb.RecentDrop, 0.006f, "the readout sees the push");
        }

        [UnityTest]
        public IEnumerator Thumb_OutsideTheZone_DoesNotSpray()
        {
            yield return HoldAndSettle();
            var from = Top() + new Vector3(0.1f, 0f, 0f);
            var thumb = Thumb(from);
            yield return Push(thumb, from, 0.01f);
            Assert.IsFalse(thumb.InZone);
            Assert.AreEqual(0, m_Sprays, "10 cm beside the top");
        }

        [UnityTest]
        public IEnumerator Thumb_SlowlySettling_DoesNotSpray()
        {
            yield return HoldAndSettle();
            var from = Top() + Vector3.up * 0.012f;
            var thumb = Thumb(from);
            yield return Push(thumb, from, 0.01f, speed: 0.006f);
            Assert.AreEqual(0, m_Sprays, "1 cm over 1.7 s is the grip settling, not a press");
        }

        [UnityTest]
        public IEnumerator Thumb_WhilePinching_TheCap_DoesNotSpray()
        {
            yield return HoldAndSettle();
            m_Grip.Pinch.manualPerformed = true;
            var from = Top() + Vector3.up * 0.012f;
            var thumb = Thumb(from);
            yield return Push(thumb, from, 0.01f);
            Assert.AreEqual(0, m_Sprays, "a pinch is the cap, not a press");
        }

        [UnityTest]
        public IEnumerator Thumb_WithoutTheBottleInThatHand_DoesNotSpray()
        {
            var from = Top() + Vector3.up * 0.012f;
            var thumb = Thumb(from);
            yield return Push(thumb, from, 0.01f);
            Assert.AreEqual(0, m_Sprays, "the bottle rests on the table");
        }

        [UnityTest]
        public IEnumerator Thumb_RightAfterTheGrab_DoesNotSpray()
        {
            var from = Top() + Vector3.up * 0.012f;
            var thumb = Thumb(from);
            yield return Hold();
            // Two frames and about 0.17 s of push: well inside the 0.5 s pause after picking it up.
            yield return Push(thumb, from, 0.01f);
            Assert.AreEqual(0, m_Sprays, "no puff right after picking the bottle up");
        }

        [UnityTest]
        public IEnumerator Thumb_TwoPushes_WithALiftBetween_TwoPuffs()
        {
            yield return HoldAndSettle();
            var from = Top() + Vector3.up * 0.012f;
            var thumb = Thumb(from);
            yield return Push(thumb, from, 0.01f);
            yield return Wait(0.7f);
            yield return Push(thumb, from, 0.01f);
            Assert.AreEqual(2, m_Sprays);
        }

        static XRPokeInteractor Fingertip(string name, Vector3 at, Transform hand)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            go.transform.SetParent(hand, true);
            return go.AddComponent<XRPokeInteractor>();
        }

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

            yield return Wait(0.1f);
        }

        [UnityTest]
        public IEnumerator HoldingHandsIndex_StillCannotPressThePad()
        {
            yield return HoldAndSettle();
            var pad = PressPad().transform.position + Vector3.up * 0.006f;
            var index = Fingertip("Own Index", pad + Vector3.up * 0.05f, m_Holding.transform);
            yield return Move(index.transform, pad + Vector3.up * 0.05f, pad - Vector3.up * 0.009f);
            Assert.AreEqual(0, m_Sprays, "only the thumb of the holding hand presses");
        }

        [UnityTest]
        public IEnumerator OtherHandsIndex_StillSpraysTheRestingBottle()
        {
            var other = new GameObject("Test Other Hand").AddComponent<TrackedHand>();
            var pad = PressPad().transform.position + Vector3.up * 0.006f;
            var index = Fingertip("Other Index", pad + Vector3.up * 0.05f, other.transform);
            yield return Move(index.transform, pad + Vector3.up * 0.05f, pad - Vector3.up * 0.009f);
            Assert.AreEqual(1, m_Sprays);
        }
    }
}
