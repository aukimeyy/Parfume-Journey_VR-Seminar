using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Phase 6.0: when the time in the world is up, a running smell or an opening flower may finish, 5 s at most;
    /// otherwise the world ends at once. The session file has the real time.
    /// </summary>
    public class TimeLimitTests : IngredientHandFixture
    {
        protected override bool LeavingEndsTheVisit => true;

        const float k_AtMost = 5f;

        /// <summary>The time is up <paramref name="seconds"/> from now.</summary>
        float TimeIsUpIn(float seconds) => m_Visit.WorldSeconds = m_Visit.WorldTime + seconds;

        float LoggedTime()
        {
            using var reader = new StreamReader(new FileStream(m_Log.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
            var end = reader.ReadToEnd().Split('\n').Select(l => l.Trim().Split(',')).Single(c => c.Length > 3 && c[1] == "world_end");
            return float.Parse(end[3], CultureInfo.InvariantCulture);
        }

        void AssertLogged(float real) => Assert.AreEqual(real, LoggedTime(), 0.06f, "world_end holds the real time in the world");

        /// <summary>The strip, damp, in the stand-in hand <paramref name="side"/>, at the nose: the smell moment happens.</summary>
        IEnumerator Smell(HandSide side)
        {
            OnRigHand(side, m_HandB);
            ParkCap();
            var paper = Object.FindFirstObjectByType<TestPaper>();
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, paper.GetComponent<XRGrabInteractable>());
            yield return Wait(0.3f);
            var nozzle = m_Bottle.GetComponentInChildren<ParticleSystem>().transform;
            var spot = nozzle.position + nozzle.forward * 0.1f;
            m_HandB.transform.position += spot - paper.transform.position;
            yield return WaitFor(() => Vector3.Distance(paper.transform.position, spot) < 0.01f, 1f, "the strip is at the nozzle");
            Assert.IsTrue(m_Bottle.Spray());
            yield return null;
            var head = Camera.main.transform;
            m_HandB.transform.position += head.position + head.forward * 0.08f - paper.transform.position;
            yield return WaitFor(() => paper.KeyMoments == 1, 1f, "the smell moment");
        }

        [UnityTest]
        public IEnumerator NothingRunning_EndsAtOnce()
        {
            var limit = TimeIsUpIn(0.5f);
            yield return WaitFor(() => m_Visit.Ended, 1.5f, "the time is up");
            Assert.That(m_Visit.WorldTime, Is.InRange(limit, limit + 0.2f), "no waiting when nothing runs");
            AssertLogged(m_Visit.WorldTime);
        }

        [UnityTest]
        public IEnumerator DuringASmell_ItMayFinish([Values] HandSide side)
        {
            yield return Smell(side);
            // Away from the nose again: only the swell of the smell moment (4 s) is still running.
            m_HandB.transform.position += Vector3.down * 0.5f;
            var limit = TimeIsUpIn(0.3f);
            yield return WaitFor(() => m_Visit.WorldTime > limit + 1.5f || m_Visit.Ended, 3f, "the time is up");
            Assert.IsFalse(m_Visit.Ended, "the world ended in the middle of the smell");
            Assert.Greater(Rig.SwellAmount, 0f, "the smell is still running");
            yield return WaitFor(() => m_Visit.Ended, 4f, "it ends when the smell is over");
            Assert.AreEqual(0f, Rig.SwellAmount, "not before");
            Assert.Less(m_Visit.WorldTime, limit + k_AtMost);
            AssertLogged(m_Visit.WorldTime);
        }

        [UnityTest]
        public IEnumerator StripKeptAtTheNose_EndsAfter5SecondsAtMost([Values] HandSide side)
        {
            yield return Smell(side);
            yield return Wait(4.2f);
            Assert.AreEqual(0f, Rig.SwellAmount, "the swell is over, the strip is still at the nose");
            var limit = TimeIsUpIn(0.3f);
            yield return WaitFor(() => m_Visit.Ended, k_AtMost + 2f, "it ends all the same");
            Assert.That(m_Visit.WorldTime, Is.InRange(limit + k_AtMost - 0.05f, limit + k_AtMost + 0.2f), "5 s at most");
            AssertLogged(m_Visit.WorldTime);
        }

        [UnityTest]
        public IEnumerator WhileTheFlowerOpens_ItMayFinish([Values] HandSide side)
        {
            FistOn(side);
            m_Session.ChooseLayer(1);
            yield return Wait(0.3f);
            var magnolia = Ingredient("Magnolia");
            var bloom = magnolia.GetComponent<IngredientBloom>();
            yield return PickUp(magnolia);
            yield return WaitFor(() => bloom.HasStarted, 1f, "the flower begins to open");
            var limit = TimeIsUpIn(0.3f);
            yield return WaitFor(() => bloom.IsOpen || m_Visit.Ended, 6f, "the flower opens");
            Assert.IsTrue(bloom.IsOpen && m_Visit.WorldTime > limit + 1f, "the world ended before the flower was open");
            yield return WaitFor(() => m_Visit.Ended, 0.5f, "then it ends");
            Assert.Less(m_Visit.WorldTime, limit + k_AtMost);
            AssertLogged(m_Visit.WorldTime);
        }

        [UnityTest]
        public IEnumerator FlowerOfAHiddenTone_DoesNotHoldTheVisitorBack()
        {
            m_Session.ChooseLayer(1);
            yield return Wait(0.3f);
            var magnolia = Ingredient("Magnolia");
            var bloom = magnolia.GetComponent<IngredientBloom>();
            yield return PickUp(magnolia);
            yield return WaitFor(() => bloom.HasStarted, 1f, "the flower begins to open");
            m_Session.ChooseLayer(0);
            var limit = TimeIsUpIn(0.3f);
            yield return WaitFor(() => m_Visit.Ended, 1.5f, "the time is up");
            Assert.IsFalse(bloom.IsOpen, "it was still opening, out of sight");
            Assert.Less(m_Visit.WorldTime, limit + 0.2f, "nobody sees it, so nothing waits");
        }
    }
}
