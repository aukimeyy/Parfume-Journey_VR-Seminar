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
            Assert.AreEqual(0.3f, p.x, 0.01f);
            Assert.AreEqual(0.66f, p.z, 0.01f);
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
    }
}
