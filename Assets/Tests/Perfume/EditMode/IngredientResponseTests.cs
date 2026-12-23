using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>
    /// Base notes step 3: the cedar's response data on the Mojave profile, and the rules that run it: it starts once
    /// per visit, blends in and holds, stacks with others, and the hint glow shows only in its tone before the first
    /// pick-up. Every world has the mote system for it, capped at 30.
    /// </summary>
    public class IngredientResponseTests
    {
        const string k_Profile = "Assets/Perfume/Profiles/MojaveGhost.asset";

        static IngredientResponse Cedar()
        {
            var profile = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(k_Profile);
            Assert.IsNotNull(profile, k_Profile);
            var cedar = profile.Response("Cedar");
            Assert.IsNotNull(cedar, "the Mojave profile has a response for the cedar");
            return cedar;
        }

        [Test]
        public void Mojave_HasTheCedarsResponse_DryWarmAir_FewMotes_OneSound_AWarmSlowGlow()
        {
            var c = Cedar();
            Assert.Less(c.sunTint.b, c.sunTint.r, "the sun turns golden: less blue than red");
            Assert.GreaterOrEqual(c.sunIntensity, 1f, "and no weaker");
            Assert.Less(c.ambientTint.b, c.ambientTint.r, "the shadows warm");
            Assert.Less(c.skyTint.b, c.skyTint.r, "the sky warms: most of the view");
            Assert.Less(c.skyTint.b, 0.85f, "enough to be seen (the first, cool values were too faint on the Quest)");
            Assert.Less(c.fogTint.b, c.fogTint.r, "the fog warms");
            Assert.That(c.fogDistance, Is.InRange(0.6f, 1f), "a dry heat haze: the fog comes a little closer");
            Assert.Less(c.particles.color.b, c.particles.color.r, "amber dust");
            Assert.That(c.blendSeconds, Is.InRange(1.5f, 2.5f), "about 2 s");

            Assert.Greater(c.particles.rate, 0f, "a few motes");
            Assert.LessOrEqual(c.particles.rate * c.particles.lifetime, 30f, "no more than 30 alive");

            Assert.IsNotNull(c.sound, "one sound");
            Assert.AreEqual("Cedar_Tone", c.sound.name);
            Assert.Less(c.sound.length, 2f, "short");
            Assert.That(c.soundVolume, Is.InRange(0.1f, 0.5f), "under the ambience, not over it");

            Assert.That(c.glowPeriod, Is.InRange(1.5f, 2.5f), "a slow pulse of about 2 s");
            Assert.That(c.glowColor.maxColorComponent, Is.InRange(0.2f, 0.4f), "seen from the standing spot (0.10 was too faint), still a hint");
            Assert.Less(c.glowColor.b, c.glowColor.r * 0.5f, "amber, far more saturated than the bottle's pale hover glow (0.25, 0.22, 0.18)");
        }

        [Test]
        public void AResponse_StartsOncePerVisit_ASecondPickUpStartsNothing()
        {
            var responses = new IngredientResponses();
            var cedar = Cedar();
            Assert.IsTrue(responses.Begin(cedar), "the first pick-up starts it");
            Assert.IsFalse(responses.Begin(cedar), "a second does not");
            Assert.AreEqual(1, responses.Count);
            Assert.IsFalse(responses.Begin(null));
        }

        [Test]
        public void AResponse_BlendsInOverItsTime_ThenHolds()
        {
            var responses = new IngredientResponses();
            var data = new IngredientResponse { name = "X", sunTint = new Color(0.5f, 1f, 1f), sunIntensity = 2f, fogDistance = 2f, blendSeconds = 2f };
            responses.Begin(data);

            Color Sun(out float intensity, out float fogEnd)
            {
                Color sun = Color.white, ambient = Color.white, fog = Color.white;
                intensity = 1f;
                var fogStart = 10f;
                fogEnd = 100f;
                responses.ApplyTo(ref sun, ref intensity, ref ambient, ref fog, ref fogStart, ref fogEnd);
                return sun;
            }

            Assert.AreEqual(1f, Sun(out var i0, out var f0).r, 1e-5f, "nothing before any time has passed");
            Assert.IsTrue(responses.Step(1f));
            var half = Sun(out var i1, out var f1);
            Assert.AreEqual(0.75f, half.r, 1e-4f, "halfway at 1 s");
            Assert.AreEqual(1.5f, i1, 1e-4f);
            Assert.AreEqual(150f, f1, 1e-3f);
            Assert.IsTrue(responses.Step(1f));
            Assert.AreEqual(0.5f, Sun(out var i2, out var f2).r, 1e-5f, "full at 2 s");
            Assert.AreEqual(1f, responses.Weight("X"));
            Assert.IsFalse(responses.Step(5f), "then it holds");
            Assert.AreEqual(0.5f, Sun(out _, out _).r, 1e-5f);
        }

        [Test]
        public void SkyTint_IsWhiteWithoutAResponse_AndBlendsIn()
        {
            var responses = new IngredientResponses();
            Assert.AreEqual(Color.white, responses.SkyTint());
            responses.Begin(new IngredientResponse { name = "A", skyTint = new Color(0.5f, 1f, 1f), blendSeconds = 2f });
            responses.Begin(new IngredientResponse { name = "B", skyTint = new Color(0.5f, 1f, 1f), blendSeconds = 2f });
            responses.Step(1f);
            Assert.AreEqual(0.75f * 0.75f, responses.SkyTint().r, 1e-4f, "halfway, and they stack");
            responses.Step(1f);
            Assert.AreEqual(0.25f, responses.SkyTint().r, 1e-5f);
        }

        [Test]
        public void Responses_Stack()
        {
            var responses = new IngredientResponses();
            responses.Begin(new IngredientResponse { name = "A", sunTint = new Color(0.5f, 1f, 1f), fogDistance = 2f, blendSeconds = 0.1f });
            responses.Begin(new IngredientResponse { name = "B", sunTint = new Color(0.5f, 1f, 1f), fogDistance = 1.5f, blendSeconds = 0.1f });
            responses.Step(1f);
            Color sun = Color.white, ambient = Color.white, fog = Color.white;
            float intensity = 1f, fogStart = 10f, fogEnd = 100f;
            responses.ApplyTo(ref sun, ref intensity, ref ambient, ref fog, ref fogStart, ref fogEnd);
            Assert.AreEqual(0.25f, sun.r, 1e-5f);
            Assert.AreEqual(300f, fogEnd, 1e-3f);
        }

        [Test]
        public void Motes_FollowTheRate_OnceBlendedIn()
        {
            var responses = new IngredientResponses();
            Assert.AreEqual(0, responses.MotesToEmit("Cedar", 1f), "none before the pick-up");
            responses.Begin(Cedar());
            responses.Step(10f);
            var total = 0;
            for (var i = 0; i < 100; i++)
                total += responses.MotesToEmit("Cedar", 0.1f);
            Assert.AreEqual(Mathf.RoundToInt(Cedar().particles.rate * 10f), total, 1);
        }

        [TestCase(true, 2, 2, false, true, TestName = "Glow_InBase_BeforeThePickUp_On")]
        [TestCase(true, 2, 2, true, false, TestName = "Glow_InBase_AfterThePickUp_Off")]
        [TestCase(true, 0, 2, false, false, TestName = "Glow_AtDawn_Off")]
        [TestCase(true, 1, 2, false, false, TestName = "Glow_AtMidday_Off")]
        [TestCase(false, 2, 2, false, false, TestName = "Glow_OutsideTheWorld_Off")]
        public void Glow_OnlyInItsToneBeforeTheFirstPickUp(bool inWorld, int layer, int ingredientLayer, bool picked, bool expected)
        {
            Assert.AreEqual(expected, IngredientResponses.GlowOn(inWorld, layer, ingredientLayer, picked));
        }

        [Test]
        public void Pulse_StartsDark_PeaksHalfway_TakesItsPeriod()
        {
            Assert.AreEqual(0f, IngredientResponses.Pulse(0f, 2f), 1e-5f);
            Assert.AreEqual(1f, IngredientResponses.Pulse(1f, 2f), 1e-5f);
            Assert.AreEqual(0f, IngredientResponses.Pulse(2f, 2f), 1e-5f);
        }

        [Test]
        public void HintPulse_NeverGoesDark_PeaksHalfway()
        {
            Assert.AreEqual(0.25f, IngredientResponses.HintPulse(0f, 2f), 1e-5f, "a quarter at its lowest");
            Assert.AreEqual(1f, IngredientResponses.HintPulse(1f, 2f), 1e-5f);
            Assert.AreEqual(0.25f, IngredientResponses.HintPulse(2f, 2f), 1e-5f);
        }

        [Test]
        public void OneToneResponse_FadesOutWhenItsToneIsLeft_AndComesBack()
        {
            var responses = new IngredientResponses();
            responses.Begin(new IngredientResponse { name = "Top", onlyInLayer = 0, blendSeconds = 2f, fadeOutSeconds = 1f });
            responses.Step(2f, 0);
            Assert.AreEqual(1f, responses.Weight("Top"));
            responses.Step(0.5f, 1);
            Assert.AreEqual(0.5f, responses.Weight("Top"), 1e-5f, "halfway out after half its fade-out");
            responses.Step(0.5f, 1);
            Assert.AreEqual(0f, responses.Weight("Top"));
            Assert.IsFalse(responses.Ended("Top"));
            responses.Step(2f, 0);
            Assert.AreEqual(1f, responses.Weight("Top"), "back in its tone");
        }

        [Test]
        public void OneToneResponse_ThatEndsWhenLeft_StaysOff()
        {
            var responses = new IngredientResponses();
            responses.Begin(new IngredientResponse { name = "Heart", onlyInLayer = 1, endsWhenToneLeft = true, blendSeconds = 2f, fadeOutSeconds = 1f });
            responses.Step(1f, 0);
            Assert.IsFalse(responses.Ended("Heart"), "not shown yet: nothing to end");
            responses.Step(2f, 1);
            Assert.AreEqual(1f, responses.Weight("Heart"));
            responses.Step(1f, 2);
            Assert.AreEqual(0f, responses.Weight("Heart"));
            Assert.IsTrue(responses.Ended("Heart"));
            responses.Step(5f, 1);
            Assert.AreEqual(0f, responses.Weight("Heart"), "back in its tone it stays off");
        }

        [TestCase(false, TestName = "Motes_ToneLeft_NoNewOnes_UntilItIsBack")]
        [TestCase(true, TestName = "Motes_EndedResponse_NoNewOnes_EvenBackInItsToneWhileItFades")]
        public void Motes_NoneStartWhileTheResponseFadesOut(bool endsWhenLeft)
        {
            var responses = new IngredientResponses();
            responses.Begin(new IngredientResponse
            {
                name = "Top", onlyInLayer = 0, endsWhenToneLeft = endsWhenLeft, blendSeconds = 2f, fadeOutSeconds = 1f,
                particles = new ParticlePreset { rate = 10f, lifetime = 3f },
            });
            responses.Step(2f, 0);
            Assert.AreEqual(10, responses.MotesToEmit("Top", 1f), "at its rate in its tone");

            responses.Step(0.1f, 1);
            Assert.Greater(responses.Weight("Top"), 0.8f, "still fading out");
            Assert.AreEqual(0, responses.MotesToEmit("Top", 1f), "but no new motes: they would outlive it");

            responses.Step(0.1f, 0);
            Assert.Greater(responses.Weight("Top"), 0.7f);
            Assert.AreEqual(endsWhenLeft, responses.MotesToEmit("Top", 1f) == 0, "back in its tone");
        }

        [Test]
        public void BloomPiece_OpensOverItsOwnWindow()
        {
            Assert.AreEqual(0f, IngredientBloom.PieceOpen(0.2f, 0.22f, 0.45f), "before its start");
            Assert.AreEqual(0.5f, IngredientBloom.PieceOpen(0.445f, 0.22f, 0.45f), 1e-4f, "halfway through its window");
            Assert.AreEqual(1f, IngredientBloom.PieceOpen(0.7f, 0.22f, 0.45f), "open after it");
        }

        [TestCase("Naseberry", 0, false, "NASEBERRY", "Top Note · Fruity")]
        [TestCase("Magnolia", 1, true, "MAGNOLIA", "Heart Note · Floral")]
        public void Mojave_IngredientOfOneTone_ItsToneCardMotesAndHint(string ingredient, int tone, bool endsWhenLeft, string title, string subtitle)
        {
            var r = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(k_Profile).Response(ingredient);
            Assert.IsNotNull(r, ingredient);
            Assert.AreEqual(tone, r.onlyInLayer);
            Assert.AreEqual(endsWhenLeft, r.endsWhenToneLeft);
            Assert.AreEqual(title, r.cardTitle);
            Assert.AreEqual(subtitle, r.cardSubtitle);
            Assert.IsTrue(r.HasCard);
            Assert.LessOrEqual(r.particles.rate * r.particles.lifetime, 30f, "no more than 30 alive");
            Assert.That(r.glowColor.maxColorComponent, Is.InRange(0.2f, 0.4f), "the hint reads from the standing spot");
        }

        /// <summary>Phase 6.5: the vivid version turned the grass neon and ended in a hard line at 7.8 m.</summary>
        [Test]
        public void Mojave_NaseberryGreen_IsASpringGreen_ThatReachesTheShrubs()
        {
            var r = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(k_Profile).Response("Naseberry");
            Assert.Less(r.reviveSaturation, 1f, "the plants' own yellow is held back, not made vivid");
            Color.RGBToHSV(r.reviveTint, out var hue, out var saturation, out _);
            Assert.That(hue * 360f, Is.InRange(75f, 110f), "a spring green");
            Assert.Less(saturation * r.reviveSaturation, 0.45f, "not neon: it was 0.56");
            Assert.GreaterOrEqual(r.reviveRadius, 15f, "the shrubs behind the grass too");
        }

        /// <summary>Phase 6.5: petals, glow and halo together burnt the magnolia white at midday.</summary>
        [TestCase("M_Mojave_Magnolia")]
        [TestCase("M_Mojave_MagnoliaBud")]
        public void Magnolia_PetalsHoldBack_AndTheHaloLiesBehindTheBud(string flower)
        {
            const string materials = "Assets/Perfume/Materials/";
            var petals = AssetDatabase.LoadAssetAtPath<Material>(materials + flower + ".mat");
            Assert.IsTrue(petals.HasProperty("_Brightest"), "the shader keeps the petals below a brightest value");
            Assert.LessOrEqual(Mathf.LinearToGammaSpace(petals.GetFloat("_Brightest")), 0.95f, "of white, on the screen");
            var halo = AssetDatabase.LoadAssetAtPath<Material>(materials + "M_HintHalo_G6.mat");
            Assert.Less(halo.GetFloat("_TowardsEye"), 0f, "in front of the bud it hides the folds");
        }

        /// <summary>Phase 6.2: the five that only glow and show their card; nothing else in the world changes.</summary>
        [TestCase("Ambrette", "AMBRETTE", "Top Note · Musky", "Ambrette opens Mojave Ghost with a soft, musky warmth, giving the fragrance a gentle, quiet beginning.")]
        [TestCase("Sandalwood", "SANDALWOOD", "Heart Note · Woody", "Sandalwood adds a smooth, creamy woodiness to Mojave Ghost, giving its floral heart a calm, warm body.")]
        [TestCase("Violet", "VIOLET", "Heart Note · Floral", "Violet brings a soft, powdery floral touch to Mojave Ghost, with a hint of fresh green.")]
        [TestCase("Vetiver", "VETIVER", "Base Note · Woody", "Vetiver gives Mojave Ghost a dry, earthy depth, grounding the fragrance like roots in desert soil.")]
        [TestCase("Musk", "MUSK", "Base Note · Musky", "Musk gives Mojave Ghost a soft, warm base that lingers quietly after the other notes.")]
        public void Mojave_IngredientWithOnlyACard(string ingredient, string title, string subtitle, string body)
        {
            var r = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(k_Profile).Response(ingredient);
            Assert.IsNotNull(r, ingredient);
            Assert.AreEqual(title, r.cardTitle);
            Assert.AreEqual(subtitle, r.cardSubtitle);
            Assert.AreEqual(body, r.cardBody);
            Assert.IsEmpty(r.followUpBody);
            foreach (var tint in new[] { r.sunTint, r.ambientTint, r.skyTint, r.fogTint })
                Assert.AreEqual(Color.white, tint, "no change of light");
            Assert.AreEqual(1f, r.sunIntensity);
            Assert.AreEqual(1f, r.fogDistance);
            Assert.AreEqual(0f, r.reviveAmount);
            Assert.AreEqual(0f, r.particles.rate, "no motes");
            Assert.IsNull(r.sound, "no sound");
            Assert.IsNull(r.loopSound);
            // The musk's reaches only its powder (mask) and lies on top of its own glow; the others must keep their own colour.
            Assert.That(r.glowColor.maxColorComponent, ingredient == "Musk" ? Is.GreaterThan(0.2f) : Is.InRange(0.15f, 0.2f), "a soft hint, brighter than the 0.10 that was too faint");
        }

        static readonly string[] s_Worlds =
        {
            "Assets/Scenes/Worlds/PerfumeWorld_Template.unity",
            "Assets/Scenes/Worlds/MojaveGhost_World.unity",
            "Assets/Scenes/Worlds/Perfume2_World.unity",
            "Assets/Scenes/Worlds/Perfume3_World.unity",
            "Assets/Scenes/Worlds/Perfume4_World.unity",
        };

        [Test]
        public void EveryWorld_HasTheIngredientMotes_AtMost30([ValueSource(nameof(s_Worlds))] string path)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var rig = scene.GetRootGameObjects().Select(g => g.GetComponent<WorldRig>()).First(r => r != null);
            var motes = new SerializedObject(rig).FindProperty("m_IngredientMotes").objectReferenceValue as ParticleSystem;
            Assert.IsNotNull(motes, "the rig has its ingredient motes");
            Assert.AreEqual(30, motes.main.maxParticles);
            Assert.AreEqual(0f, motes.emission.rateOverTime.constant, "nothing on its own: the rig emits after a pick-up");
            var lights = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true)).Count();
            Assert.AreEqual(1, lights, "still the one sun, no new light");
        }
    }
}
