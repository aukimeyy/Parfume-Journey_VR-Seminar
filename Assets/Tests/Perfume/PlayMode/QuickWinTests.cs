using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Perfume.Tests
{
    /// <summary>Phase 4 F quick wins inside the Mojave world: the tone panel's place, the label's colour, motes off the line to the bottle.</summary>
    public class QuickWinTests : PerfumeRoomFixture
    {
        [UnityTest]
        public IEnumerator TonePanel_StandsBelowEyeHeight_LeftOfTheSlab_AndStaysPut()
        {
            yield return HoldAndEnter();
            yield return WaitFor(() => m_Menu.TonesShown, 2f, "tone panel");
            var panel = m_Menu.TonePanel;
            Assert.Less(Vector3.Distance(panel.position, new Vector3(-0.35f, 1.2f, 0.4f)), 0.001f, "the template position");
            var size = ((RectTransform)panel).rect.size * panel.lossyScale.x;
            Assert.AreEqual(0.165f, size.x, 0.002f, "16.5 cm wide");
            Assert.AreEqual(0.24f, size.y, 0.002f, "24 cm high");
            var eye = new Vector3(0f, 1.6f, 0f);
            Assert.Greater(Vector3.Dot(panel.forward, panel.position - eye), 0.99f * Vector3.Distance(panel.position, eye), "turned to face the standing spot");

            var head = Camera.main.transform;
            head.rotation = Quaternion.Euler(0f, 120f, 0f);
            yield return Wait(1.5f);
            Assert.Less(Vector3.Distance(panel.position, new Vector3(-0.35f, 1.2f, 0.4f)), 0.001f, "does not follow the head");
            foreach (var text in panel.GetComponentsInChildren<TMPro.TMP_Text>(true))
                Assert.IsFalse((text.fontStyle & TMPro.FontStyles.Italic) != 0, $"{text.name} is not italic");
        }

        [UnityTest]
        public IEnumerator Ring_GlowsOnlyWhileTheBottleIsHeldNearIt()
        {
            yield return HoldAndEnter();
            var rig = m_Session.Worlds.Rig;
            m_HandA.transform.position = new Vector3(0f, 1.8f, 0.2f);
            yield return Wait(0.6f);
            Assert.Less(rig.RingGlow, 0.05f, "held, but far from the ring");
            m_HandA.transform.position = rig.ReturnRock.position + new Vector3(0f, 1.1f, 0f);
            yield return Wait(0.8f);
            Assert.Greater(rig.RingGlow, 0.9f, "held near the ring");
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return Wait(0.8f);
            Assert.Less(rig.RingGlow, 0.05f, "let go: the glow fades");
        }

        [UnityTest]
        public IEnumerator Label_KeepsItsColourInEveryTone()
        {
            yield return null;
            var label = m_Bottle.GetComponentsInChildren<Renderer>(true).First(r => r.name == "Label");
            Assert.AreEqual(1f, label.sharedMaterial.GetFloat("_NeutralLight"), "the label's light has no hue");
        }

        [UnityTest]
        public IEnumerator Motes_StayOffTheLineFromTheEyesToTheBottle()
        {
            yield return HoldAndEnter();
            var rig = m_Session.Worlds.Rig;
            var rock = rig.ReturnRock.position + Vector3.up * 1.0f;
            var eye = Camera.main.transform.position;
            yield return Wait(4.5f);
            var system = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).First(p => p.transform.IsChildOf(rig.transform) && p.emission.rateOverTimeMultiplier > 0f);
            var middle = Vector3.Lerp(eye, rock, 0.5f);
            system.Emit(new ParticleSystem.EmitParams { position = middle, applyShapeToPosition = false, startLifetime = 10f }, 5);
            yield return null;
            yield return null;
            var particles = new ParticleSystem.Particle[system.main.maxParticles];
            var count = system.GetParticles(particles);
            var inLine = particles.Take(count).Where(p => Vector3.Distance(p.position, middle) < 0.05f).ToArray();
            Assert.Greater(inLine.Length, 0, "the test motes exist");
            Assert.IsTrue(inLine.All(p => p.remainingLifetime <= 0.41f), "motes on the line are ending");
        }
    }
}
