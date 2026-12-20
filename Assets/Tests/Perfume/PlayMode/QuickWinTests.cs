using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Perfume.Tests
{
    /// <summary>Phase 4 F quick wins inside the Mojave world: the tone panel's place, the label's colour, puff and smell motes off the line to the bottle.</summary>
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
        public IEnumerator ContactShadow_ShowsOnlyWhileTheBottleStands()
        {
            var shadow = m_Bottle.GetComponent<ContactShadow>();
            yield return WaitFor(() => shadow.IsVisible, 2f, "a shadow on the riser");
            yield return HoldAndEnter();
            Assert.IsFalse(shadow.IsVisible, "no shadow while held");
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return WaitFor(() => m_Bottle.IsAway, 6f, "the bottle on the rock");
            yield return null;
            Assert.IsTrue(shadow.IsVisible, "a shadow on the rock");
        }

        [UnityTest]
        public IEnumerator Perfume_SloshesWhenTheBottleMoves_AndSettles()
        {
            var liquid = m_Bottle.GetComponent<LiquidWobble>();
            yield return Hold();
            yield return Wait(2.5f);
            Assert.Less(liquid.Slope.magnitude, 0.01f, "level while held still");
            var most = 0f;
            var start = m_HandA.transform.position;
            for (var t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                m_HandA.transform.position = start + Vector3.right * (0.2f * t / 0.3f);
                yield return null;
                most = Mathf.Max(most, liquid.Slope.magnitude);
            }

            Assert.Greater(most, 0.02f, "the surface leans when the bottle is moved");
            yield return Wait(3f);
            Assert.Less(liquid.Slope.magnitude, 0.01f, "and settles");
        }

        [UnityTest]
        public IEnumerator Label_KeepsItsColourInEveryTone()
        {
            yield return null;
            var label = m_Bottle.GetComponentsInChildren<Renderer>(true).First(r => r.name == "Label");
            Assert.AreEqual(1f, label.sharedMaterial.GetFloat("_NeutralLight"), "the label's light has no hue");
        }

        /// <summary>
        /// The air has no floating motes any more, but a spray's puff and the smell moment's rise of motes may drift
        /// between the eyes and the bottle on the rock: they may stay there for 4 s, then they end within 0.4 s.
        /// </summary>
        [UnityTest]
        public IEnumerator PuffAndSmellMotes_LeaveTheLineFromTheEyesToTheBottle_After4s([Values(false, true)] bool smellMoment)
        {
            yield return HoldAndEnter();
            var rig = m_Session.Worlds.Rig;
            var rock = rig.ReturnRock.position + Vector3.up * 1.0f;
            var eye = Camera.main.transform.position;
            var middle = Vector3.Lerp(eye, rock, 0.5f);
            if (smellMoment)
                rig.Swell(middle - Vector3.up * 0.6f); // they rise 0.15 m/s, so they reach the line after about 4 s
            else
                rig.Puff(middle, Vector3.zero);
            yield return Wait(3.5f);
            var system = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Where(p => p.transform.IsChildOf(rig.transform)).OrderByDescending(p => p.particleCount).First();
            Assert.AreEqual(40, system.particleCount, "the motes exist");
            // Just past 4 s: the ones on the line got 0.4 s left and are still there, fading.
            yield return Wait(0.65f);
            var particles = new ParticleSystem.Particle[system.main.maxParticles];
            var count = system.GetParticles(particles);
            var ab = rock - eye;
            var inLine = particles.Take(count).Where(p =>
            {
                var t = Mathf.Clamp01(Vector3.Dot(p.position - eye, ab) / ab.sqrMagnitude);
                return Vector3.Distance(eye + ab * t, p.position) < 0.25f;
            }).ToArray();
            Assert.Greater(inLine.Length, 0, "some motes are on the line");
            Assert.IsTrue(inLine.All(p => p.remainingLifetime <= 0.41f), "after 4 s the motes on the line are ending");
        }
    }
}
