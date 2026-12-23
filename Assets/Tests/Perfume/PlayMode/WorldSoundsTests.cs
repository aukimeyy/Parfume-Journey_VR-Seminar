using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.TestTools;

namespace Perfume.Tests
{
    /// <summary>Phase 5.6: the visitor's steps and the single calls in the real Mojave Ghost world.</summary>
    public class WorldSoundsTests : PerfumeRoomFixture
    {
        WorldSounds m_Sounds;

        IEnumerator Arrive()
        {
            yield return HoldAndEnter();
            m_Sounds = Object.FindFirstObjectByType<WorldSounds>();
            Assert.IsNotNull(m_Sounds, "World Sounds");
            Assert.AreEqual(0, m_Sounds.StepCount, "arriving makes no step");
            yield return new WaitForSeconds(2f);
        }

        [UnityTest]
        public IEnumerator Walking_And_Teleporting_AreHeard_Standing_IsNot()
        {
            yield return Arrive();
            Assert.AreEqual(0, m_Sounds.StepCount, "standing still");

            var origin = Object.FindFirstObjectByType<XROrigin>().transform;
            origin.position += new Vector3(1.6f, 0f, -1.2f);
            yield return null;
            yield return null;
            Assert.AreEqual(1, m_Sounds.StepCount, "one step on landing");
            var clips = m_Worlds.ActiveProfile.stepSurfaces.SelectMany(s => s.clips).ToArray();
            CollectionAssert.Contains(clips, m_Sounds.LastStep, "a step of this world");
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(1, m_Sounds.StepCount, "and nothing after it");

            for (var walked = 0f; walked < 2.7f; walked += 1.2f * Time.deltaTime)
            {
                origin.position += Vector3.back * (1.2f * Time.deltaTime);
                yield return null;
            }

            Assert.That(m_Sounds.StepCount, Is.InRange(4, 5), "three or four strides in 2.7 m");
        }

        [UnityTest]
        public IEnumerator Leaving_SilencesTheWorld()
        {
            yield return Arrive();
            m_Worlds.SetLayer(1);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(m_Worlds.ActiveProfile.World(1).calls.Length > 0, "midday has its calls");
            m_Worlds.Rig.FadeOut(1f);
            Assert.AreEqual(0f, m_Sounds.Steps.volume, "steps");
            Assert.AreEqual(0f, m_Sounds.Calls.volume, "calls");
        }
    }
}
