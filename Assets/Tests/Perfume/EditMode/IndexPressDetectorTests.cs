using NUnit.Framework;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>Phase 6.1: when the index finger of the holding hand has pressed, as plain numbers over time (90 frames per second).</summary>
    public class IndexPressDetectorTests
    {
        float m_Frame;
        IndexPressDetector m_Press;
        float m_Now, m_Height, m_Curl;

        [SetUp]
        public void Start()
        {
            m_Press = new IndexPressDetector(null);
            m_Frame = 1f / 90f;
            m_Now = 5f;
            m_Height = 0.03f;
            m_Curl = 0.2f;
        }

        /// <summary>Moves the finger evenly over <paramref name="seconds"/>; the number of presses on the way.</summary>
        int Go(float height, float curl, float seconds, bool inPlace = true, bool atNozzle = true)
        {
            var presses = 0;
            var frames = Mathf.Max(1, Mathf.RoundToInt(seconds / m_Frame));
            float h = m_Height, c = m_Curl;
            for (var i = 1; i <= frames; i++)
            {
                m_Now += m_Frame;
                m_Height = Mathf.Lerp(h, height, i / (float)frames);
                m_Curl = Mathf.Lerp(c, curl, i / (float)frames);
                if (m_Press.Update(m_Now, inPlace, m_Height, m_Curl, atNozzle))
                    presses++;
            }

            return presses;
        }

        int Rest(float seconds = 0.3f) => Go(m_Height, m_Curl, seconds);

        [Test]
        public void Ready_OnlyAfterTheFingerRested()
        {
            Rest(0.1f);
            Assert.IsFalse(m_Press.IsReady, "0.1 s is too short");
            Rest(0.1f);
            Assert.IsTrue(m_Press.IsReady);
        }

        /// <summary>One long frame while the finger moves: nobody saw it rest.</summary>
        [Test]
        public void AStall_IsNoRest()
        {
            Go(0.02f, m_Curl, 0.05f);
            m_Frame = 0.3f;
            Go(0.03f, m_Curl, 0.3f);
            Assert.IsFalse(m_Press.IsReady);
        }

        [Test]
        public void TipGoesDown12mm_IsOnePress([Values(0.1f, 0.2f, 0.45f)] float seconds)
        {
            Rest();
            Assert.AreEqual(1, Go(0.018f, 0.2f, seconds) + Rest());
        }

        [Test]
        public void WorksAtAnyFrameRate([Values(30f, 72f, 120f, 1000f)] float perSecond)
        {
            m_Frame = 1f / perSecond;
            Rest();
            Assert.AreEqual(1, Go(0.018f, 0.2f, 0.3f) + Rest());
        }

        [Test]
        public void FingerBends_IsOnePress([Values(0.1f, 0.2f, 0.45f)] float seconds)
        {
            Rest();
            Assert.AreEqual(1, Go(0.03f, 0.35f, seconds) + Rest());
        }

        [Test]
        public void SmallOrSlowMovement_IsNoPress()
        {
            Rest();
            Assert.AreEqual(0, Go(0.022f, 0.28f, 0.2f) + Rest(0.6f), "8 mm and 0.08 are too little");
            Assert.AreEqual(0, Go(0.004f, 0.28f, 1.8f), "18 mm in 1.8 s is a hand that settles, not a press");
        }

        [Test]
        public void AJumpThatIsGoneAtOnce_IsNoPress()
        {
            Rest();
            Assert.AreEqual(0, Go(0.01f, 0.6f, m_Frame) + Rest(0.04f) + Go(0.03f, 0.2f, m_Frame) + Rest(), "a tracking glitch shorter than 0.08 s");
        }

        /// <summary>The headset finds the finger again a little further down, in a single frame, and it stays there.</summary>
        [Test]
        public void AJumpThatStays_IsNoPress()
        {
            Rest();
            Assert.AreEqual(0, Go(0.018f, 0.2f, m_Frame) + Rest(), "the tip jumped");
            Assert.AreEqual(0, Go(0.018f, 0.35f, m_Frame) + Rest(), "the curl jumped");
            Assert.AreEqual(1, Go(0.006f, 0.35f, 0.2f), "a real press after it");
        }

        [Test]
        public void InTheAirAboveTheNozzle_CountsOnlyWhenTheFingerArrives()
        {
            Rest();
            Assert.AreEqual(0, Go(0.015f, 0.2f, 0.15f, atNozzle: false));
            Assert.AreEqual(0f, m_Press.Progress, "the nozzle does not move under a finger in the air");
            Assert.AreEqual(1, Go(0.01f, 0.2f, 0.05f));
        }

        [Test]
        public void ComingDownOntoTheNozzle_IsNoPress()
        {
            m_Height = 0.06f;
            Assert.AreEqual(0, Go(0.03f, 0.2f, 0.25f) + Rest(), "laying the finger on the nozzle");
            Assert.AreEqual(1, Go(0.018f, 0.2f, 0.2f), "the press after it");
        }

        [Test]
        public void NextPress_OnlyAfterTheFingerCameBackHalfWay()
        {
            Rest();
            Assert.AreEqual(1, Go(0.018f, 0.2f, 0.2f) + Rest());
            Assert.IsTrue(m_Press.IsDown);
            Assert.AreEqual(0, Go(0.021f, 0.2f, 0.1f) + Go(0.01f, 0.2f, 0.2f), "back only a little, then down again");
            Assert.AreEqual(0, Go(0.03f, 0.2f, 0.2f) + Rest());
            Assert.IsFalse(m_Press.IsDown);
            Assert.AreEqual(1, Go(0.018f, 0.2f, 0.2f), "a second real press");
        }

        [Test]
        public void OutOfTheBoxOrLost_StartsAgain()
        {
            Rest();
            Assert.AreEqual(0, Go(0.024f, 0.2f, 0.1f));
            Go(0.024f, 0.2f, m_Frame, inPlace: false);
            Assert.IsFalse(m_Press.IsReady);
            Assert.AreEqual(0, Go(0.012f, 0.2f, 0.12f), "the rest of the movement alone does not count");
        }

        [Test]
        public void Progress_FollowsTheFinger_From0To1AndBack()
        {
            Rest();
            Assert.AreEqual(0f, m_Press.Progress, 0.01f);
            Go(0.025f, 0.2f, 0.1f);
            Assert.AreEqual(0.5f, m_Press.Progress, 0.05f);
            Go(0.019f, 0.2f, 0.1f);
            Assert.AreEqual(1f, m_Press.Progress, 0.01f);
            Go(0.03f, 0.2f, 0.2f);
            Assert.AreEqual(0f, m_Press.Progress, 0.05f);
        }

        [Test]
        public void Update_AllocatesNothing()
        {
            Rest(1f);
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            Rest(1f);
            Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
