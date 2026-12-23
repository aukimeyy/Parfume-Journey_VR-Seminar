using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Perfume.Tests
{
    /// <summary>The course of one puff: there at once, a short stream that brakes, a cloud that is gone within 2 s.</summary>
    public class SprayMistTests : PerfumeRoomFixture
    {
        readonly ParticleSystem.Particle[] m_Buffer = new ParticleSystem.Particle[150];
        SprayMist m_Mist;
        ParticleSystem[] m_Systems;

        /// <summary>The bottle's own mist, copied into free air: no hand, no physics, 72 even frames per second.</summary>
        IEnumerator CopyMist()
        {
            m_Mist = Object.Instantiate(m_Bottle.GetComponentInChildren<SprayMist>(), new Vector3(0f, 1.3f, 0f), Quaternion.identity);
            m_Systems = m_Mist.GetComponentsInChildren<ParticleSystem>();
            Time.captureFramerate = 72;
            yield return null;
        }

        [TearDown]
        public void NormalTime()
        {
            Time.captureFramerate = 0;
            if (m_Mist != null)
                Object.Destroy(m_Mist.gameObject);
        }

        int Alive => m_Systems.Sum(s => s.particleCount);

        [UnityTest]
        public IEnumerator Bottle_PuffsItsMist()
        {
            yield return Hold();
            ParkCap();
            var mist = m_Bottle.GetComponentInChildren<SprayMist>();
            Assert.IsTrue(m_Bottle.Spray());
            yield return null;
            Assert.IsTrue(mist.IsStreaming, "a spray is a whole puff, not one burst");
        }

        /// <summary>A teammate's bottle whose Mist is only a particle system must not spray invisibly.</summary>
        [UnityTest]
        public IEnumerator BottleWithAPlainMist_StillShowsIt()
        {
            var mist = m_Bottle.GetComponentInChildren<SprayMist>();
            var plain = mist.GetComponent<ParticleSystem>();
            Object.DestroyImmediate(mist);
            yield return Hold();
            ParkCap();
            Assert.IsTrue(m_Bottle.Spray());
            yield return null;
            Assert.Greater(plain.particleCount, 50);
        }

        [UnityTest]
        public IEnumerator Puff_ShowsInTheFirstFrame_StreamsShortly_AndIsGoneWithin2s()
        {
            yield return CopyMist();
            m_Mist.Puff();
            yield return null;
            Assert.Greater(m_Systems[0].particleCount, 0, "mist in the first frame");
            yield return Wait(0.1f);
            Assert.IsTrue(m_Mist.IsStreaming, "still streaming after 0.1 s");
            Assert.Greater(m_Systems[0].particleCount, 30, "a dense stream");
            Assert.Greater(m_Systems[1].particleCount, 0, "the cloud has begun");
            yield return Wait(0.25f);
            Assert.IsFalse(m_Mist.IsStreaming, "a short puff");
            yield return Wait(0.35f);
            Assert.AreEqual(0, m_Systems[0].particleCount, "the fine mist is spent after 0.7 s");
            Assert.Greater(m_Systems[1].particleCount, 0, "and the cloud hangs in the air");
            yield return Wait(1.3f);
            Assert.AreEqual(0, Alive, "all gone within 2 s");
        }

        [UnityTest]
        public IEnumerator Stream_Reaches15cm_AndBrakes()
        {
            yield return CopyMist();
            m_Mist.Puff();
            var reach = 0f;
            for (var end = Time.time + 0.7f; Time.time < end;)
            {
                yield return null;
                var count = m_Systems[0].GetParticles(m_Buffer);
                for (var i = 0; i < count; i++)
                    reach = Mathf.Max(reach, m_Buffer[i].position.z - m_Mist.transform.position.z);
            }

            Assert.That(reach, Is.InRange(0.15f, 0.5f), "the front of the stream, in metres");
        }

        [UnityTest]
        public IEnumerator Stream_FollowsAMovingNozzle()
        {
            yield return CopyMist();
            var start = m_Mist.transform.position;
            m_Mist.Puff();
            for (var end = Time.time + 0.12f; Time.time < end;)
            {
                yield return null;
                m_Mist.transform.position += Vector3.right * Time.deltaTime;
            }

            yield return null;
            Assert.IsTrue(m_Mist.IsStreaming);
            var nozzle = m_Mist.transform.position;
            Assert.Greater(nozzle.x - start.x, 0.1f, "the nozzle moved 10 cm");
            var count = m_Systems[0].GetParticles(m_Buffer);
            var byAge = m_Buffer.Take(count).OrderBy(p => p.startLifetime - p.remainingLifetime).ToArray();
            Assert.AreEqual(nozzle.x, byAge[0].position.x, 0.04f, "new mist leaves the nozzle where it is now");
            Assert.AreEqual(start.x, byAge[count - 1].position.x, 0.07f, "the first mist stays where it was sprayed");
        }

        [UnityTest]
        public IEnumerator SecondPuff_StreamsAgain_WhileTheFirstCloudIsStillThere()
        {
            yield return CopyMist();
            var most = 0;
            for (var puff = 0; puff < 4; puff++)
            {
                m_Mist.Puff();
                yield return Wait(0.1f);
                Assert.IsTrue(m_Mist.IsStreaming, $"puff {puff + 1} streams");
                Assert.Greater(m_Systems[0].particleCount, 30, $"puff {puff + 1} is dense");
                most = Mathf.Max(most, Alive);
                yield return Wait(0.5f);
                Assert.Greater(m_Systems[1].particleCount, 0, "its cloud is still there");
            }

            Assert.LessOrEqual(most, 300);
        }

        [UnityTest]
        public IEnumerator Clear_EndsThePuffAtOnce()
        {
            yield return CopyMist();
            m_Mist.Puff();
            yield return Wait(0.1f);
            m_Mist.Clear();
            Assert.AreEqual(0, Alive);
            yield return Wait(0.1f);
            Assert.AreEqual(0, Alive, "and nothing follows");
        }
    }
}
