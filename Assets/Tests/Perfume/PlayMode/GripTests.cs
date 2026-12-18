using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Perfume.Tests
{
    /// <summary>
    /// Phase 3a: the bottle is held where the fingers touch it (not by the middle of the glass), the hand fades
    /// while it holds something, and a bottle whose hand lost tracking hangs still for 2 s before it floats home.
    /// The stand-in hand sits under a <see cref="TrackedHand"/>, as the real interactors do in Core.
    /// </summary>
    public class GripTests : PerfumeRoomFixture
    {
        TrackedHand UnderTrackedHand()
        {
            var root = new GameObject("Test Tracked Hand");
            root.transform.position = m_HandA.transform.position;
            m_HandA.transform.SetParent(root.transform, true);
            return root.AddComponent<TrackedHand>();
        }

        [UnityTest]
        public IEnumerator Bottle_IsHeldAtTheGlass_NotByItsMiddle()
        {
            var grab = Grab(m_Bottle);
            Assert.IsTrue(grab.useDynamicAttach, "dynamic attach is off: the hand would jump to the middle of the glass");
            Assert.AreEqual(XRBaseInteractable.MovementType.VelocityTracking, grab.movementType);

            yield return Hold();
            yield return Wait(0.6f);
            var glass = grab.colliders[0];
            var hand = m_HandA.transform.position;
            var surface = glass.ClosestPoint(hand);
            Assert.Less(Vector3.Distance(surface, hand), 0.01f, "the grab point is not on the glass");
            Assert.Greater(Vector3.Distance(glass.bounds.center, hand), 0.02f, "the hand sits in the middle of the glass");
        }

        [UnityTest]
        public IEnumerator Hand_FadesWhileHolding_AndComesBack()
        {
            var tracked = UnderTrackedHand();
            var shown = tracked.Opacity;
            yield return Hold();
            Assert.IsTrue(tracked.IsHolding);
            yield return Wait(0.4f);
            Assert.Less(tracked.Opacity, shown - 0.3f, "the hand did not fade while holding");

            yield return Let(m_HandA, Grab(m_Bottle));
            Assert.IsFalse(tracked.IsHolding);
            yield return Wait(0.4f);
            Assert.AreEqual(shown, tracked.Opacity, 0.01f, "the hand did not come back after letting go");
        }

        [UnityTest]
        public IEnumerator LostTracking_BottleHangsStill_ThenFloatsHome()
        {
            var tracked = UnderTrackedHand();
            yield return Hold();
            yield return Wait(0.3f);
            var where = m_Bottle.transform.position;

            tracked.OnTrackingChanged(false);
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return Wait(1.2f);
            Assert.IsTrue(m_Bottle.IsFrozen, "the bottle did not hold still after the hand vanished");
            Assert.Less(Vector3.Distance(where, m_Bottle.transform.position), 0.002f, "the bottle moved while its hand was lost");

            yield return WaitFor(() => m_Bottle.IsHome, 4f, "the bottle floats to its place after about 2 s");
            Assert.IsFalse(m_Bottle.IsFrozen);
        }

        [UnityTest]
        public IEnumerator LetGo_WithTrackedHand_DoesNotHangStill()
        {
            UnderTrackedHand();
            yield return Hold();
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return null;
            Assert.IsFalse(m_Bottle.IsFrozen, "an ordinary release must not freeze the bottle");
            yield return WaitFor(() => m_Bottle.IsHome, 4f, "the bottle floats home as before");
        }
    }
}
