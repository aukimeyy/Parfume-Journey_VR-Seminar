using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Base notes step 3, in the Mojave world at sunset with the stand-in hand of <see cref="CedarGrabTests"/>: the first
    /// fist pick-up of the cedar warms the light, sky and fog over about 2 s, raises a few motes and sounds once; the hint
    /// glow shows only at sunset before it, and never after; the response holds through tone changes and under the
    /// smell moment's swell.
    /// </summary>
    public class CedarResponseTests : PerfumeRoomFixture
    {
        XRDirectInteractor m_Hand;
        HandGripInput m_Input;
        BaseIngredient m_Cedar;
        IngredientResponse m_Data;

        [UnitySetUp]
        public IEnumerator EnterAtSunset()
        {
            yield return HoldAndEnter();
            m_Session.ChooseLayer(2);
            m_Cedar = Ingredient("Cedar");
            m_Data = m_Session.Worlds.ActiveProfile.Response("Cedar");
            Assert.IsNotNull(m_Data, "the profile has the cedar's response");

            var go = new GameObject("Test Tracked Hand Interactor");
            go.SetActive(false);
            go.transform.position = new Vector3(0f, 3f, 3f);
            go.AddComponent<SphereCollider>().isTrigger = true;
            go.GetComponent<SphereCollider>().radius = 0.03f;
            m_Hand = go.AddComponent<XRDirectInteractor>();
            // Finds things as the real hands do, by a query (XRI allows it only without a Rigidbody): the ingredients' boxes touch nothing.
            m_Hand.improveAccuracyWithSphereCollider = true;
            m_Input = go.AddComponent<HandGripInput>();
            m_Input.Wire(m_Hand, null, null);
            m_Input.Pinch.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            m_Hand.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ObjectReference;
            m_Hand.selectInput.SetObjectReference(m_Input);
            go.SetActive(true);
            // The tone's own blend (dusk) settles first, so every change after this is the cedar's.
            yield return Wait(4f);
        }

        [UnityTearDown]
        public IEnumerator DropHand()
        {
            if (m_Hand != null)
                Object.Destroy(m_Hand.gameObject);
            yield return null;
        }

        WorldLayer Tone(int index) => m_Session.Worlds.ActiveProfile.World(index);

        Color Sun => m_Session.Worlds.Rig.Sun.color;

        Color SkyTint => ((Material)typeof(WorldRig).GetField("m_SkyMaterial", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .GetValue(m_Session.Worlds.Rig)).GetColor("_Tint");

        int Motes => m_Session.Worlds.Rig.GetComponentsInChildren<ParticleSystem>().First(p => p.name == "Ingredient Motes").particleCount;

        IEnumerator PickUp()
        {
            m_Hand.transform.position = m_Cedar.GetComponent<Collider>().bounds.center;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            m_Input.SetCurl(1f, 1f, 1f, 1f);
            yield return WaitFor(() => m_Cedar.IsHeld, 1f, "a fist picks up the cedar");
        }

        IEnumerator LetGo()
        {
            m_Input.SetCurl(0f, 0f, 0f, 0f);
            yield return WaitFor(() => !m_Cedar.IsHeld, 1f, "an open hand lets go");
            m_Hand.transform.position = new Vector3(0f, 3f, 3f);
        }

        static void AreClose(Color expected, Color actual, string what, float tolerance = 0.01f)
        {
            Assert.AreEqual(expected.r, actual.r, tolerance, $"{what} red");
            Assert.AreEqual(expected.g, actual.g, tolerance, $"{what} green");
            Assert.AreEqual(expected.b, actual.b, tolerance, $"{what} blue");
        }

        static Color Rgb(Color c) => new Color(c.r, c.g, c.b, 1f);

        [UnityTest]
        public IEnumerator FirstPickUp_TurnsLightAndFogOver2s_RaisesAFewMotes_SoundsOnce()
        {
            var sunset = Tone(2);
            AreClose(sunset.sunColor, Sun, "before: the sunset's sun");
            AreClose(Color.white, SkyTint, "before: the sky photo as it is");
            Assert.AreEqual(sunset.fogEnd, RenderSettings.fogEndDistance, 0.5f);
            Assert.AreEqual(0, m_Cedar.SoundsPlayed);

            yield return PickUp();
            yield return Wait(0.9f);
            // Golden: the blue of the sun goes down (by any colour the profile gives, it moves from the tone's towards the tinted).
            var partway = Sun.b;
            var target = sunset.sunColor.b * m_Data.sunTint.b;
            Assert.Greater(Mathf.Abs(sunset.sunColor.b - target), 0.01f, "the profile changes the sun's blue");
            Assert.Greater(Mathf.Abs(partway - sunset.sunColor.b), 0.003f, "the sun has begun to change");
            Assert.Greater(Mathf.Abs(partway - target), 0.003f, "but not all at once");

            yield return Wait(1.6f);
            AreClose(Rgb(sunset.sunColor * m_Data.sunTint), Sun, "after 2 s: the golden sun");
            AreClose(Rgb(sunset.ambientColor * m_Data.ambientTint), RenderSettings.ambientLight, "warmer shadows");
            AreClose(Rgb(sunset.fogColor * m_Data.fogTint), RenderSettings.fogColor, "warmer fog");
            AreClose(Rgb(m_Data.skyTint), SkyTint, "a warmer sky");
            Assert.AreEqual(sunset.fogEnd * m_Data.fogDistance, RenderSettings.fogEndDistance, 1f, "the dry haze: fog at the profile's distance");
            Assert.AreEqual(sunset.fogStart * m_Data.fogDistance, RenderSettings.fogStartDistance, 1f);

            Assert.AreEqual(1, m_Cedar.SoundsPlayed, "one sound");
            Assert.AreSame(m_Data.sound, m_Cedar.LastSound);
            var source = m_Cedar.GetComponent<AudioSource>();
            Assert.IsFalse(source.loop, "it does not loop");

            yield return Wait(6f);
            Assert.Greater(Motes, 5, "a few motes round the cedar");
            Assert.LessOrEqual(Motes, 30);

            // A second pick-up: no second sound, nothing reapplied.
            yield return LetGo();
            yield return WaitFor(() => m_Cedar.IsHome, 3f, "it floats home");
            var settled = Sun;
            yield return PickUp();
            yield return Wait(0.5f);
            Assert.AreEqual(1, m_Cedar.SoundsPlayed, "a second pick-up sounds nothing");
            AreClose(settled, Sun, "and changes nothing", 1e-4f);
            Assert.AreEqual(1, m_Session.Worlds.Rig.Responses.Count);
            yield return LetGo();
        }

        [UnityTest]
        public IEnumerator Glow_PulsesAtSunsetBeforeThePickUp_StopsAtIt_NeverReturns()
        {
            Assert.IsTrue(m_Cedar.IsGlowing, "it glows at sunset before anyone has picked it up");
            var peak = 0f;
            for (var t = 0f; t < m_Data.glowPeriod; t += Time.deltaTime)
            {
                peak = Mathf.Max(peak, m_Cedar.GlowNow.b);
                yield return null;
            }

            Assert.AreEqual(m_Data.glowColor.b, peak, 0.01f, "it reaches the profile's glow within a pulse");

            yield return PickUp();
            yield return null;
            Assert.IsFalse(m_Cedar.IsGlowing, "the first pick-up ends it");
            Assert.AreEqual(Color.black, Rgb(m_Cedar.GlowNow));
            yield return LetGo();

            m_Session.ChooseLayer(0);
            yield return Wait(0.5f);
            m_Session.ChooseLayer(2);
            yield return Wait(1.2f);
            Assert.IsFalse(m_Cedar.IsGlowing, "back at sunset after the pick-up: no glow");
            Assert.AreEqual(Color.black, Rgb(m_Cedar.GlowNow));
        }

        [UnityTest]
        public IEnumerator Glow_StopsWhenLeavingSunsetBeforeAPickUp_AndComesBackOnReturn()
        {
            Assert.IsTrue(m_Cedar.IsGlowing);
            m_Session.ChooseLayer(0);
            yield return null;
            Assert.IsFalse(m_Cedar.IsGlowing, "off at dawn");
            Assert.AreEqual(Color.black, Rgb(m_Cedar.GlowNow), "its emission is back to none");
            m_Session.ChooseLayer(1);
            yield return Wait(0.5f);
            Assert.IsFalse(m_Cedar.IsGlowing, "off at midday");
            m_Session.ChooseLayer(2);
            yield return null;
            Assert.IsTrue(m_Cedar.IsGlowing, "on again at sunset, still before any pick-up");
            Assert.IsEmpty(m_Session.PickedIngredients);
            Assert.AreEqual(0, m_Session.Worlds.Rig.Responses.Count, "and no response");
        }

        [UnityTest]
        public IEnumerator Response_HoldsOverEveryTone_AfterAToneChange()
        {
            yield return PickUp();
            yield return LetGo();
            yield return Wait(2.5f);

            foreach (var index in new[] { 0, 1, 2 })
            {
                m_Session.ChooseLayer(index);
                yield return Wait(4f);
                var tone = Tone(index);
                AreClose(Rgb(tone.sunColor * m_Data.sunTint), Sun, $"tone {index}: its sun, warmed");
                AreClose(Rgb(tone.fogColor * m_Data.fogTint), RenderSettings.fogColor, $"tone {index}: its fog, warmed");
                Assert.AreEqual(tone.fogEnd * m_Data.fogDistance, RenderSettings.fogEndDistance, 1f, $"tone {index}: the dry haze");
                AreClose(Rgb(m_Data.skyTint), SkyTint, $"tone {index}: its sky, warmed");
                Assert.IsFalse(m_Cedar.IsGlowing, $"tone {index}: no glow after the pick-up");
            }

            Assert.AreEqual(1, m_Cedar.SoundsPlayed, "tone changes sound nothing");
        }

        [UnityTest]
        public IEnumerator SmellMomentSwell_StillRuns_OnTopOfTheResponse()
        {
            yield return PickUp();
            yield return LetGo();
            yield return Wait(2.5f);
            var sunset = Tone(2);
            var held = m_Session.Worlds.Rig.Sun.intensity;
            Assert.AreEqual(sunset.sunIntensity * m_Data.sunIntensity, held, 1e-3f);
            var warmed = Sun;

            m_Session.Worlds.Rig.Swell(m_Cedar.transform.position);
            var top = 0f;
            for (var t = 0f; t < 4.5f; t += Time.deltaTime)
            {
                top = Mathf.Max(top, m_Session.Worlds.Rig.Sun.intensity);
                AreClose(warmed, Sun, "the warmed sun colour holds through the swell", 1e-3f);
                yield return null;
            }

            Assert.AreEqual(held * 1.2f, top, held * 0.02f, "the swell lifts the sun by a fifth at its height");
            Assert.AreEqual(held, m_Session.Worlds.Rig.Sun.intensity, 1e-3f, "then lets go back to the response's light");
            Assert.AreEqual(sunset.fogEnd * m_Data.fogDistance, RenderSettings.fogEndDistance, 1f, "the dry haze holds");
        }
    }
}
