using System.Collections;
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
    /// Inside the Mojave Ghost world: no tone fills the air with motes, but a spray still makes its puff of the tone's
    /// motes, and the smell moment still raises motes at the test paper.
    /// </summary>
    public class AmbientMotesTests : PerfumeRoomFixture
    {
        ParticleSystem[] WorldSystems() => m_Session.Worlds.Rig.GetComponentsInChildren<ParticleSystem>();

        int Alive() => WorldSystems().Sum(p => p.particleCount);

        static ParticleSystem.Particle[] Particles(ParticleSystem system)
        {
            var buffer = new ParticleSystem.Particle[system.main.maxParticles];
            return buffer.Take(system.GetParticles(buffer)).ToArray();
        }

        [UnityTest]
        public IEnumerator EveryTone_TheAirStaysClear_AndASprayStillPuffsTheTonesMotes()
        {
            yield return HoldAndEnter();
            ParkCap();
            var profile = m_Bottle.Profile;
            for (var layer = 0; layer < 3; layer++)
            {
                m_Session.ChooseLayer(layer);
                // Longer than the 2.5 s tone blend, so a rate would have ramped up.
                yield return Wait(3f);
                Assert.IsTrue(WorldSystems().All(p => p.emission.rateOverTimeMultiplier == 0f), $"tone {layer}: no continuous emission");
                Assert.AreEqual(0, Alive(), $"tone {layer}: no motes in the air");

                Assert.IsTrue(m_Bottle.Spray(), $"tone {layer}: the held bottle sprays");
                yield return null;
                var puff = WorldSystems().Where(p => p.particleCount > 0).ToArray();
                Assert.AreEqual(1, puff.Length, $"tone {layer}: one system puffs");
                var motes = Particles(puff[0]);
                Assert.AreEqual(40, motes.Length, $"tone {layer}: a puff of 40 motes");
                var preset = profile.World(layer).particles;
                Assert.AreEqual(preset.lifetime, motes[0].startLifetime, 0.001f, $"tone {layer}: the tone's lifetime");
                Assert.AreEqual(preset.color.r, ((Color)motes[0].startColor).r, 0.01f, $"tone {layer}: the tone's colour");
                Assert.AreEqual(preset.color.g, ((Color)motes[0].startColor).g, 0.01f, $"tone {layer}: the tone's colour");
                Assert.AreEqual(preset.color.b, ((Color)motes[0].startColor).b, 0.01f, $"tone {layer}: the tone's colour");
                Assert.IsTrue(motes.All(m => m.startSize >= preset.size * 0.69f && m.startSize <= preset.size * 1.31f), $"tone {layer}: the tone's size");
                Assert.AreEqual(preset.color.a, ((Color)motes[0].startColor).a, 0.01f, $"tone {layer}: the tone's opacity (the motes fade in from 0 over their life)");
                puff[0].Clear();
            }
        }

        [UnityTest]
        public IEnumerator SmellMoment_StillRaisesMotesAtThePaper()
        {
            yield return HoldAndEnter();
            ParkCap();
            var paper = Object.FindFirstObjectByType<TestPaper>();
            var paperGrab = paper.GetComponent<XRGrabInteractable>();
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, paperGrab);
            yield return Wait(0.3f);
            var nozzle = m_Bottle.GetComponentInChildren<ParticleSystem>().transform;
            var spot = nozzle.position + nozzle.forward * 0.1f;
            m_HandB.transform.position += spot - paper.transform.position;
            // The held strip follows through physics steps: wait until it is there, not a fixed number of frames.
            yield return WaitFor(() => Vector3.Distance(paper.transform.position, spot) < 0.01f, 1f, "the strip in the hand reaches the spot");
            Assert.IsTrue(m_Bottle.Spray(), "a puff from the held bottle");
            yield return null;
            Assert.IsTrue(paper.IsSprayed, "the puff reached the strip");
            var afterSpray = Alive();
            Assert.AreEqual(40, afterSpray, "only the spray's puff is in the air");

            var head = Camera.main.transform;
            m_HandB.transform.position += head.position + head.forward * 0.08f - paper.transform.position;
            yield return WaitFor(() => paper.KeyMoments == 1, 1f, "the smell moment");
            var at = paper.transform.position;
            yield return null;
            Assert.AreEqual(afterSpray + 40, Alive(), "the smell moment adds 40 motes");
            var rising = WorldSystems().SelectMany(Particles).Where(m => Vector3.Distance(m.position, at) < 0.1f && m.velocity.y > 0.1f).ToArray();
            Assert.GreaterOrEqual(rising.Length, 40, "they rise from the paper");
        }
    }
}
