using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Minimal spray fix (2026-12-21): the mist rises away from the visitor, the strip is judged from its own aim point,
    /// the thumb poke's rule, and the spray card's show and hide rules; plus what the builders made.
    /// </summary>
    public class SprayFixTests
    {
        static readonly string[] s_Bottles =
        {
            "Assets/Perfume/Prefabs/MojaveGhost_Bottle.prefab",
            "Assets/Perfume/Prefabs/Empty_Bottle.prefab",
        };

        static string[] Worlds() =>
            AssetDatabase.LoadAssetAtPath<WorldRegistry>("Assets/Perfume/WorldRegistry.asset").worlds.Select(w => w.scenePath)
                .Append("Assets/Scenes/Worlds/PerfumeWorld_Template.unity").Distinct().ToArray();

        // --- Mist and aim point (the visitor stands on the -Z side; the label faces them) ---

        [Test]
        public void Mist_LeavesTheHole_AwayFromTheVisitor_About10DegreesUp([ValueSource(nameof(s_Bottles))] string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var mist = prefab.GetComponentInChildren<ParticleSystem>(true).transform;
            var hole = prefab.GetComponentsInChildren<Transform>(true).First(t => t.name == "SprayHole");
            var label = prefab.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Label");
            if (label != null)
                Assert.Less(label.GetComponent<Renderer>().bounds.center.z, 0f, "the label faces the visitor (-Z)");
            Assert.Greater(hole.GetComponent<Renderer>().bounds.center.z, 0.005f, "the hole is on the far side of the nozzle");
            Assert.Greater(mist.forward.z, 0.95f, "the mist goes away from the visitor (+Z)");
            Assert.AreEqual(0f, mist.forward.x, 0.05f);
            Assert.AreEqual(10f, Mathf.Asin(mist.forward.y) * Mathf.Rad2Deg, 2f, "about 10 degrees above level");
            var fromHole = mist.position - hole.GetComponent<Renderer>().bounds.center;
            Assert.Less(fromHole.magnitude, 0.004f, "the mist starts at the hole");
            Assert.Greater(fromHole.z, 0f, "just outside it");
        }

        [Test]
        public void StripAim_12cmOutAwayFromTheVisitor_2cmLower([ValueSource(nameof(s_Bottles))] string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var bottle = prefab.GetComponent<PerfumeBottle>();
            Assert.IsNotNull(bottle.StripAim, "the bottle has its strip aim point");
            var mist = prefab.GetComponentInChildren<ParticleSystem>(true).transform;
            var hole = prefab.GetComponentsInChildren<Transform>(true).First(t => t.name == "SprayHole").GetComponent<Renderer>().bounds.center;
            var offset = bottle.StripAim.position - hole;
            Assert.AreEqual(0.12f, offset.z, 0.002f, "12 cm out, away from the visitor (+Z)");
            Assert.AreEqual(0f, offset.x, 0.002f);
            Assert.AreEqual(-0.02f, offset.y, 0.002f, "2 cm lower than the nozzle");
            var below = Mathf.Atan2(-offset.y, offset.z) * Mathf.Rad2Deg;
            Assert.AreEqual(9.5f, below, 0.5f, "about 9.5 degrees below level");
            Assert.Less(Vector3.Angle(mist.forward, bottle.StripAim.position - mist.position), 25f, "inside the 10-degree mist's 25-degree cone");
        }

        /// <summary>Phase 6.0: every bottle in the project sprays only with its cap off, teammates' own prefabs too.</summary>
        [Test]
        public void EveryBottle_SpraysOnlyWithItsCapOff()
        {
            var bottles = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Perfume/Prefabs" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .Select(p => p.GetComponent<PerfumeBottle>()).Where(b => b != null).ToArray();
            Assert.GreaterOrEqual(bottles.Length, 2);
            foreach (var bottle in bottles)
                Assert.IsTrue(bottle.SprayRequiresCapOff, $"{bottle.name}: a press on the cap would spray");
        }

        static readonly Vector3 s_Nozzle = new Vector3(0f, 1f, 0f);
        static readonly Vector3 s_Mist = new Vector3(0f, Mathf.Sin(10f * Mathf.Deg2Rad), Mathf.Cos(10f * Mathf.Deg2Rad));

        static (Vector3, Vector3) Strip(Vector3 middle) => (middle + Vector3.up * 0.06f, middle - Vector3.up * 0.06f);

        static bool Hits(Vector3 middle)
        {
            var (a, b) = Strip(middle);
            return SprayHit.Hits(s_Nozzle, s_Mist, a, b);
        }

        // Spray flow revised: the strip stays on its stone; it is hit from the nozzle along the 10-degree mist.

        [Test]
        public void Strip_15cmAwayAtNozzleHeight_IsHit() => Assert.IsTrue(Hits(s_Nozzle + new Vector3(0f, 0f, 0.15f)));

        [Test]
        public void Strip_BeyondTheRange_IsNotHit() => Assert.IsFalse(Hits(s_Nozzle + s_Mist * 0.3f), "30 cm out along the mist");

        [Test]
        public void Strip_TowardsTheVisitor_IsNotHit() => Assert.IsFalse(Hits(s_Nozzle + new Vector3(0f, 0f, -0.15f)));

        [Test]
        public void Strip_OutsideTheMistCone_IsNotHit()
        {
            Assert.IsFalse(Hits(s_Nozzle + Quaternion.AngleAxis(40f, Vector3.up) * new Vector3(0f, 0f, 0.15f)), "40 degrees to the side");
            Assert.IsTrue(Hits(s_Nozzle + Quaternion.AngleAxis(20f, Vector3.up) * new Vector3(0f, 0f, 0.15f)), "20 degrees to the side is still on");
        }

        // --- Thumb push (second version: near the top, pushing down; no poke) ---

        [Test]
        public void Thumb_MayPress_OnlyWhileHoldingTheBottle_NotPinching()
        {
            Assert.IsTrue(ThumbPress.MayPress(holdsBottle: true, pinching: false));
            Assert.IsFalse(ThumbPress.MayPress(false, false), "no bottle in this hand");
            Assert.IsFalse(ThumbPress.MayPress(true, true), "a pinch (the cap) is not a press");
        }

        static readonly Vector3 s_Top = new Vector3(0f, 0.076f, 0f);

        static bool Inside(Vector3 tip) => ThumbPress.Inside(tip, s_Top, 0.08f, 0.5f);

        [Test]
        public void Thumb_CountsWithin8cmOfTheTop_NotLowOnTheBottle()
        {
            Assert.IsTrue(Inside(s_Top + new Vector3(0f, 0.01f, 0f)), "just above the top");
            Assert.IsTrue(Inside(s_Top + new Vector3(0.03f, -0.015f, 0f)), "on the shoulder, beside the nozzle");
            Assert.IsTrue(Inside(s_Top + new Vector3(0.055f, 0.02f, 0.01f)), "standing up beside the bottle, as on the Quest");
            Assert.IsFalse(Inside(s_Top + new Vector3(0.1f, 0f, 0f)), "10 cm away");
            Assert.IsFalse(Inside(new Vector3(0.035f, 0.02f, 0f)), "low on the body (below half the height)");
            Assert.IsFalse(Inside(s_Top + new Vector3(0f, 0.09f, 0f)), "9 cm above");
        }

        static int Pushes(ThumbPushDetector d, params (float t, float h)[] samples) => samples.Count(s => d.Update(s.t, s.h));

        [Test]
        public void Push_6mmDownWithin04s_CountsOnce()
        {
            var d = new ThumbPushDetector();
            Assert.AreEqual(1, Pushes(d, (0f, 0.10f), (0.1f, 0.098f), (0.2f, 0.095f), (0.25f, 0.0935f), (0.3f, 0.092f), (0.4f, 0.09f)));
        }

        [Test]
        public void Push_TooSmallOrTooSlow_DoesNotCount()
        {
            Assert.AreEqual(0, Pushes(new ThumbPushDetector(), (0f, 0.10f), (0.1f, 0.098f), (0.2f, 0.096f)), "4 mm");
            var slow = Enumerable.Range(0, 21).Select(i => (i * 0.075f, 0.10f - i * 0.0005f)).ToArray();
            Assert.AreEqual(0, Pushes(new ThumbPushDetector(), slow), "1 cm over 1.5 s is the grip settling, not a press");
            Assert.AreEqual(0, Pushes(new ThumbPushDetector(), (0f, 0.09f), (0.1f, 0.095f), (0.2f, 0.10f)), "upwards");
        }

        [Test]
        public void Push_NeedsTheThumbToComeUpBeforeTheNext()
        {
            var d = new ThumbPushDetector();
            Assert.AreEqual(1, Pushes(d, (0f, 0.10f), (0.1f, 0.093f)));
            Assert.AreEqual(0, Pushes(d, (0.2f, 0.09f), (0.3f, 0.086f), (0.4f, 0.083f)), "still going down: the same press");
            Assert.AreEqual(1, Pushes(d, (0.5f, 0.087f), (0.6f, 0.08f)), "up 4 mm, then down again: a new press");
        }

        [Test]
        public void HoldingHandsIndex_StillBlocked_TheGuardIsUnchanged()
        {
            var guard = new SprayGuard();
            Assert.AreEqual(SprayRefusal.HoldingHand, guard.TryPress(10f, byHoldingHand: true, afterHandling: true), "the holding hand's index");
            Assert.AreEqual(SprayRefusal.None, guard.TryPress(10f, byHoldingHand: false, afterHandling: true), "the thumb (passed as not the holding hand) or the other hand");
            Assert.AreEqual(SprayRefusal.Cooldown, guard.TryPress(10.3f, false, true), "0.6 s cooldown");
            guard.Handled(20f);
            Assert.AreEqual(SprayRefusal.JustHandled, guard.TryPress(20.3f, false, true), "0.5 s after a grab or release");
            Assert.AreEqual(SprayRefusal.None, guard.TryPress(20.6f, false, true));
        }

        // --- Spray card rule (spray flow) ---

        [Test]
        public void Card1_Shows_CapOff_BottleHeld_StripNotDamp_InTheWorld()
        {
            Assert.IsTrue(SprayHintCard.ShouldShowAim(inWorld: true, capOff: true, bottleHeld: true, stripDamp: false));
            Assert.IsFalse(SprayHintCard.ShouldShowAim(false, true, true, false), "not in the world");
            Assert.IsFalse(SprayHintCard.ShouldShowAim(true, false, true, false), "cap on");
            Assert.IsFalse(SprayHintCard.ShouldShowAim(true, true, false, false), "bottle let go");
            Assert.IsFalse(SprayHintCard.ShouldShowAim(true, true, true, true), "the strip is damp");
        }

        [Test]
        public void Card1_NamesTheOtherHand_AfterTenSeconds()
        {
            Assert.IsFalse(SprayHintCard.ShouldNameOtherHand(0f));
            Assert.IsFalse(SprayHintCard.ShouldNameOtherHand(9.9f));
            Assert.IsTrue(SprayHintCard.ShouldNameOtherHand(10f));
            Assert.AreEqual("Aim at the strip and press the top with your index finger.\nYou can also press with your other hand.", SprayHintCard.AimWordsOtherHand);
        }

        [Test]
        public void Card2_Shows_StripDampAndNotHeld_UntilItsFirstPickUp()
        {
            Assert.IsTrue(SprayHintCard.ShouldShowPickUp(inWorld: true, stripDamp: true, stripHeld: false, pickedUpSinceDamp: false));
            Assert.IsFalse(SprayHintCard.ShouldShowPickUp(true, false, false, false), "not before the strip is damp");
            Assert.IsFalse(SprayHintCard.ShouldShowPickUp(true, true, true, false), "picked up");
            Assert.IsFalse(SprayHintCard.ShouldShowPickUp(true, true, false, true), "put back after the pick-up: not again");
            Assert.IsFalse(SprayHintCard.ShouldShowPickUp(false, true, false, false), "not in the world");
        }

        [Test]
        public void Card3_Shows_InTheLastToneOnly_FromThirtySecondsOn_WhileTheCapIsOn_UntilSprayed()
        {
            Assert.AreEqual(30f, SprayHintCard.RemoveCapAfter);
            Assert.AreEqual(2, SprayHintCard.LastTone);
            Assert.IsTrue(SprayHintCard.ShouldShowRemoveCap(inWorld: true, tone: 2, secondsInWorld: 30f, capOn: true, sprayed: false));
            Assert.IsFalse(SprayHintCard.ShouldShowRemoveCap(true, 0, 200f, true, false), "the first tone");
            Assert.IsFalse(SprayHintCard.ShouldShowRemoveCap(true, 1, 200f, true, false), "the second tone");
            Assert.IsFalse(SprayHintCard.ShouldShowRemoveCap(true, 2, 29.9f, true, false), "too early");
            Assert.IsFalse(SprayHintCard.ShouldShowRemoveCap(false, 2, 60f, true, false), "not in the world");
            Assert.IsFalse(SprayHintCard.ShouldShowRemoveCap(true, 2, 60f, false, false), "cap off");
            Assert.IsFalse(SprayHintCard.ShouldShowRemoveCap(true, 2, 60f, true, true), "the strip was sprayed");
        }

        [Test]
        public void Readout_Line_ShowsDistanceZonePushAndCounts()
        {
            Assert.AreEqual("R 5.2 cm in  push 3.1 mm  2/1", ThumbReadout.Line("R", 0.052f, true, 0.0031f, 2, 1));
            Assert.AreEqual("L -", ThumbReadout.Line("L", float.NaN, false, 0f, 0, 0), "no bottle in that hand");
        }

        [Test]
        public void Core_ThumbReadout_IsOff_ForParticipants()
        {
            var scene = EditorSceneManager.OpenScene(SessionManager.ScenePath, OpenSceneMode.Single);
            var readouts = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ThumbReadout>(true)).ToArray();
            Assert.AreEqual(1, readouts.Length);
            Assert.IsFalse(readouts[0].gameObject.activeSelf, "the tuning aid is off in the committed Core scene");
            Assert.AreEqual(2, new SerializedObject(readouts[0]).FindProperty("m_Thumbs").arraySize, "both hands");
        }

        [Test]
        public void Core_EachHand_HasAThumbPress_SwitchedOff_WithoutAPoke()
        {
            var scene = EditorSceneManager.OpenScene(SessionManager.ScenePath, OpenSceneMode.Single);
            var modality = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XRInputModalityManager>(true)).First(m => m != null);
            foreach (var hand in new[] { modality.leftHand, modality.rightHand })
            {
                var thumbs = hand.GetComponentsInChildren<ThumbPress>(true);
                Assert.AreEqual(1, thumbs.Length, $"{hand.name}: the thumb press is kept");
                Assert.IsFalse(thumbs[0].enabled, "spray flow: the thumb press is switched off, so the thumb never sprays");
                Assert.IsNull(thumbs[0].GetComponent<XRPokeInteractor>(), "and has no poke");
                var so = new SerializedObject(thumbs[0]);
                Assert.IsNotNull(so.FindProperty("m_Tracking").objectReferenceValue, "still wired, ready to switch on");
                Assert.IsNotNull(so.FindProperty("m_Grip").objectReferenceValue);
            }
        }

        [Test]
        public void EveryWorld_HasTheThreeSprayCards_HiddenAndNotInteractive([ValueSource(nameof(Worlds))] string path)
        {
            var words = new Dictionary<SprayHintCard.Kind, string>
            {
                { SprayHintCard.Kind.RemoveCap, PerfumeProfile.DefaultCapHint },
                { SprayHintCard.Kind.Aim, "Aim at the strip and press the top with your index finger." },
                { SprayHintCard.Kind.PickUp, "Want to smell it? Pick it up." },
            };
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var cards = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SprayHintCard>(true)).ToArray();
            CollectionAssert.AreEquivalent(words.Keys, cards.Select(c => c.CardKind), "one card of each kind");
            foreach (var card in cards)
            {
                Assert.IsNotNull(card.GetComponentInParent<WorldRig>(true), $"{card.name}: on the world rig");
                Assert.IsFalse(card.GetComponent<Canvas>().enabled, $"{card.name}: off until shown");
                Assert.AreEqual(0f, card.GetComponent<CanvasGroup>().alpha);
                Assert.IsFalse(card.GetComponentsInChildren<Component>(true).Any(c => c.GetType().Name.EndsWith("Raycaster")), $"{card.name}: nothing to touch");
                Assert.IsEmpty(card.GetComponentsInChildren<Collider>(true));
                var text = new SerializedObject(card).FindProperty("m_Text").objectReferenceValue;
                Assert.IsNotNull(text);
                Assert.AreEqual(words[card.CardKind], new SerializedObject(text).FindProperty("m_text").stringValue);
                CardLook.Check(card, 10f);
                foreach (var shown in card.CardKind == SprayHintCard.Kind.Aim ? new[] { SprayHintCard.AimWords, SprayHintCard.AimWordsOtherHand } : new[] { words[card.CardKind] })
                    CardLook.Fits(card, "Text", shown);
            }
        }
    }
}
