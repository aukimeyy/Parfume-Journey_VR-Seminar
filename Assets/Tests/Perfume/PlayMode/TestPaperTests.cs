using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Phase 3c, inside the Mojave Ghost world: the test paper on its rest, a puff from the held bottle that reaches
    /// it, the smell moment (one key_moment line in the session file) and the strip floating home.
    /// </summary>
    public class TestPaperTests : PerfumeRoomFixture
    {
        TestPaper m_Paper;

        XRGrabInteractable PaperGrab() => m_Paper.GetComponent<XRGrabInteractable>();

        [UnitySetUp]
        public IEnumerator EnterTheWorld()
        {
            yield return HoldAndEnter();
            ParkCap();
            m_Paper = Object.FindFirstObjectByType<TestPaper>();
            Assert.IsNotNull(m_Paper, "the world has a test paper");
        }

        /// <summary>Picks the strip up with hand B and moves it (by moving the hand) so its middle is at <paramref name="at"/>.</summary>
        IEnumerator HoldPaperAt(Vector3 at)
        {
            if (!m_Paper.IsHeld)
            {
                m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, PaperGrab());
                // XRI eases a new grab into the hand (attachEaseInTime, 0.15 s); let it settle first.
                yield return Wait(0.3f);
            }

            m_HandB.transform.position += at - m_Paper.transform.position;
            // The held strip follows through physics steps: wait until it is there, not a fixed number of frames.
            yield return WaitFor(() => Vector3.Distance(m_Paper.transform.position, at) < 0.01f, 1f, "the strip in the hand reaches the spot");
        }

        int KeyMomentLines()
        {
            using var stream = new FileStream(m_Log.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd().Split('\n').Count(l => l.Contains(",key_moment,test_paper,"));
        }

        [UnityTest]
        public IEnumerator Paper_StandsOnItsRest_RightOfTheBottle()
        {
            yield return null;
            Assert.IsTrue(m_Paper.IsAtRest);
            Assert.IsFalse(m_Paper.IsSprayed);
            var p = m_Paper.transform.position;
            Assert.AreEqual(0.15f, p.x, 0.01f);
            Assert.AreEqual(0.62f, p.z, 0.01f);
            Assert.AreEqual(1f, p.y, 0.01f, "standing upright in the rest's top");
        }

        [UnityTest]
        public IEnumerator Sprayed_ThenAtTheNose_LogsOneKeyMoment()
        {
            var nozzle = m_Bottle.GetComponentInChildren<ParticleSystem>().transform;
            yield return HoldPaperAt(nozzle.position + nozzle.forward * 0.1f);
            Assert.IsTrue(m_Bottle.Spray(), "a puff from the held bottle");
            yield return null;
            Assert.IsTrue(m_Paper.IsSprayed, "the puff reached the strip");

            var head = Camera.main.transform;
            yield return HoldPaperAt(head.position + head.forward * 0.08f);
            yield return Wait(0.3f);
            Assert.AreEqual(1, m_Paper.KeyMoments);
            Assert.IsTrue(m_Paper.IsGlowing, "glows at the face for the cast view");
            Assert.Greater(m_Session.Worlds.Rig.SwellAmount, 0f, "the world swells");
            yield return Wait(1f);
            Assert.AreEqual(1, m_Paper.KeyMoments, "the same smell is counted once");
            Assert.AreEqual(1, KeyMomentLines(), "one key_moment,test_paper line in the session file");
        }

        [UnityTest]
        public IEnumerator Unsprayed_AtTheNose_NoKeyMoment()
        {
            var head = Camera.main.transform;
            yield return HoldPaperAt(head.position + head.forward * 0.08f);
            yield return Wait(0.5f);
            Assert.AreEqual(0, m_Paper.KeyMoments);
            Assert.AreEqual(0, KeyMomentLines());
        }

        [UnityTest]
        public IEnumerator SprayElsewhere_LeavesThePaperDry()
        {
            var nozzle = m_Bottle.GetComponentInChildren<ParticleSystem>().transform;
            yield return HoldPaperAt(nozzle.position - nozzle.forward * 0.1f);
            Assert.IsTrue(m_Bottle.Spray());
            yield return null;
            Assert.IsFalse(m_Paper.IsSprayed, "the strip was behind the nozzle");
        }

        [UnityTest]
        public IEnumerator LetGo_HangsAMoment_ThenFloatsHome()
        {
            var rest = m_Paper.transform.position;
            yield return HoldPaperAt(rest + new Vector3(-0.15f, 0.2f, -0.2f));
            var left = m_Paper.transform.position;
            yield return Let(m_HandB, PaperGrab());
            yield return Wait(0.5f);
            Assert.Less(Vector3.Distance(m_Paper.transform.position, left), 0.002f, "stays where the fingers left it");
            yield return WaitFor(() => m_Paper.IsAtRest, 3f, "floats back to its rest");
            Assert.Less(Vector3.Distance(m_Paper.transform.position, rest), 0.002f);
        }

        [UnityTest]
        public IEnumerator LostTracking_HangsTwoSeconds_ThenFloatsHome()
        {
            var hand = new GameObject("Test Hand Root").AddComponent<TrackedHand>();
            m_HandB.transform.SetParent(hand.transform, true);
            var rest = m_Paper.transform.position;
            yield return HoldPaperAt(rest + new Vector3(-0.15f, 0.2f, -0.2f));
            var left = m_Paper.transform.position;
            hand.OnTrackingChanged(false);
            yield return Let(m_HandB, PaperGrab());
            yield return Wait(1.5f);
            Assert.IsTrue(m_Paper.IsFrozen);
            Assert.Less(Vector3.Distance(m_Paper.transform.position, left), 0.002f);
            yield return WaitFor(() => m_Paper.IsAtRest, 3f, "floats back after the 2 s");
        }

        /// <summary>What the rig's own hand would take with its pinch point at <paramref name="at"/>, nearest first as XRI sorts it.</summary>
        IXRInteractable Takes(HandSide side, Vector3 at)
        {
            var hand = OnRigHand(side, m_HandB);
            var reach = hand.GetComponentInChildren<HandReach>(true);
            var before = reach.castOrigin;
            var probe = new GameObject("Probe").transform;
            probe.position = at;
            reach.castOrigin = probe;
            var found = new System.Collections.Generic.List<Collider>();
            Physics.SyncTransforms();
            reach.TryGetColliderTargets(m_Manager, found);
            reach.castOrigin = before;
            Object.Destroy(probe.gameObject);
            IXRInteractable nearest = null;
            var least = float.PositiveInfinity;
            foreach (var one in found)
            {
                var distance = Vector3.Distance(one.ClosestPoint(at), at);
                if (distance < least && m_Manager.TryGetInteractableForCollider(one, out var thing))
                    (nearest, least) = (thing, distance);
            }

            return nearest;
        }

        /// <summary>
        /// A hand that reaches near the rock, the land or the strip's stone asks none of them for its nearest point: Unity
        /// complains about such a shape in the log, each time.
        /// </summary>
        [UnityTest]
        public IEnumerator ReachingForTheBottleOnTheRock_LogsNoError([Values] HandSide side)
        {
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return WaitFor(() => m_Bottle.IsAway, 3f, "on the rock");
            var reach = OnRigHand(side, m_HandB).GetComponentInChildren<HandReach>(true);
            var before = reach.castOrigin;
            var probe = new GameObject("Probe").transform;
            reach.castOrigin = probe;
            var found = new System.Collections.Generic.List<Collider>();
            var complaints = 0;
            void Listen(string message, string stack, LogType type) => complaints += message.Contains("ClosestPoint") ? 1 : 0;
            Application.logMessageReceived += Listen;
            foreach (var at in new[] { m_Bottle.transform.position + Vector3.up * 0.02f, m_Paper.EndA, m_Paper.EndB })
            {
                probe.position = at;
                Physics.SyncTransforms();
                Assert.IsTrue(reach.TryGetColliderTargets(m_Manager, found), "something is within reach");
            }

            Application.logMessageReceived -= Listen;
            reach.castOrigin = before;
            Object.Destroy(probe.gameObject);
            Assert.AreEqual(0, complaints);
        }

        /// <summary>Phase 6.3: round the strip is a zone, 5 x 5 cm and 2 cm longer than the strip at each end, where a hand takes the strip.</summary>
        [UnityTest]
        public IEnumerator BesideTheStrip_TheHandTakesTheStrip_EvenWithTheBottleNearer([Values] HandSide side, [Values(-1, 1)] int beside)
        {
            var strip = m_Paper.transform;
            var glass = Grab(m_Bottle).colliders[0];
            // At the upper half of the strip: lower down the return rock, left of it, pushes the bottle.
            var at = strip.position + strip.right * (0.02f * beside) + Vector3.up * 0.03f;
            // The bottle in the other hand, its glass 1 cm past the fingers.
            var gap = glass.bounds.extents.magnitude + 0.01f;
            m_HandA.transform.position += at + strip.right * (gap * beside) - glass.bounds.center;
            yield return Wait(0.4f);
            var bottleAway = Vector3.Distance(glass.ClosestPoint(at), at);
            m_HandA.transform.position -= strip.right * ((bottleAway - 0.01f) * beside);
            yield return Wait(0.4f);
            bottleAway = Vector3.Distance(glass.ClosestPoint(at), at);
            Assert.That(bottleAway, Is.InRange(0.003f, 0.015f), "the bottle is nearer than the strip, but not touched");
            Assert.AreSame(PaperGrab(), Takes(side, at));
        }

        [UnityTest]
        public IEnumerator TouchingTheBottle_BesideTheStrip_TheHandTakesTheBottle([Values] HandSide side)
        {
            var strip = m_Paper.transform;
            var glass = Grab(m_Bottle).colliders[0];
            var at = strip.position + strip.right * 0.02f;
            m_HandA.transform.position += at - glass.bounds.center;
            yield return Wait(0.4f);
            Assert.AreSame(Grab(m_Bottle), Takes(side, at));
        }

        [UnityTest]
        public IEnumerator TheZone_IsFiveByFiveBySixteenCentimetres_AndPushesNothing()
        {
            yield return null;
            var strip = m_Paper.transform;
            Assert.IsTrue(m_Paper.InGrabZone(strip.TransformPoint(0.0249f, 0.0799f, -0.0249f)));
            Assert.IsFalse(m_Paper.InGrabZone(strip.TransformPoint(0.0255f, 0f, 0f)));
            Assert.IsFalse(m_Paper.InGrabZone(strip.TransformPoint(0f, 0.081f, 0f)));
            Assert.IsFalse(m_Paper.InGrabZone(strip.TransformPoint(0f, 0f, 0.0255f)));
            var solid = m_Paper.GetComponentsInChildren<Collider>(true);
            Assert.AreEqual(1, solid.Length, "nothing but the strip itself can push");
            Assert.Less(solid[0].bounds.size.x, 0.012f);
        }

        /// <summary>The tray's items keep every grab meant for them.</summary>
        [UnityTest]
        public IEnumerator OnTheTray_TheHandTakesTheItem([Values] HandSide side)
        {
            yield return null;
            var shown = Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).Where(i => i.GetComponent<XRGrabInteractable>().enabled).ToArray();
            Assert.IsNotEmpty(shown);
            foreach (var item in shown)
            {
                foreach (var box in item.GetComponents<BoxCollider>())
                {
                    Assert.IsFalse(m_Paper.InGrabZone(box.bounds.center), item.name);
                    Assert.AreSame(item.GetComponent<XRGrabInteractable>(), Takes(side, box.transform.TransformPoint(box.center)), item.name);
                }
            }
        }
    }
}
