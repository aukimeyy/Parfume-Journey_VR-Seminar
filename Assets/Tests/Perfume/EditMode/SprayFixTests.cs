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

        static readonly Vector3 s_Nozzle = new Vector3(0f, 1f, 0f);
        static readonly Vector3 s_Mist = new Vector3(0f, Mathf.Sin(10f * Mathf.Deg2Rad), Mathf.Cos(10f * Mathf.Deg2Rad));
        static readonly Vector3 s_Aim = new Vector3(0f, 0.98f, 0.12f);

        static (Vector3, Vector3) Strip(Vector3 middle) => (middle + Vector3.up * 0.05f, middle - Vector3.up * 0.05f);

        static bool Hits(Vector3 middle)
        {
            var (a, b) = Strip(middle);
            return SprayHit.HitsAround(s_Nozzle, s_Mist, s_Aim, a, b);
        }

        [Test]
        public void TheMist_PassesWithin25DegreesOfTheAimPoint()
        {
            Assert.AreEqual(19.5f, Vector3.Angle(s_Mist, s_Aim - s_Nozzle), 0.5f);
        }

        [Test]
        public void Strip_AtTheAimPoint_IsHit() => Assert.IsTrue(Hits(s_Aim));

        [Test]
        public void Strip_WhereTheMistGoes_ButFarFromTheAim_IsNotHit() =>
            Assert.IsFalse(Hits(s_Nozzle + s_Mist * 0.45f), "45 cm out along the mist, more than 0.2 m from the aim point");

        [Test]
        public void Strip_TowardsTheVisitor_IsNotHit() =>
            Assert.IsFalse(Hits(s_Nozzle + new Vector3(0f, -0.02f, -0.12f)), "the face side never counts");

        [Test]
        public void Strip_NearTheAim_ButOutsideTheMistCone_IsNotHit()
        {
            Assert.IsFalse(Hits(s_Nozzle + Quaternion.AngleAxis(40f, Vector3.up) * (s_Aim - s_Nozzle)), "40 degrees to the side");
            Assert.IsFalse(Hits(s_Nozzle + new Vector3(0f, -0.1f, 0.06f)), "low under the nozzle, close to the aim but far below the mist");
            Assert.IsTrue(Hits(s_Nozzle + Quaternion.AngleAxis(10f, Vector3.up) * (s_Aim - s_Nozzle)), "10 degrees to the side is still on");
        }

        [Test]
        public void Hit_FollowsTheMistDirection_NotTheLineToTheAim()
        {
            // The same strip and aim point, judged along a mist pointing straight down: no hit.
            var (a, b) = Strip(s_Aim);
            Assert.IsFalse(SprayHit.HitsAround(s_Nozzle, Vector3.down, s_Aim, a, b));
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
            Assert.IsFalse(guard.TryPress(10f, byHoldingHand: true, afterHandling: true), "the holding hand's index");
            Assert.IsTrue(guard.TryPress(10f, byHoldingHand: false, afterHandling: true), "the thumb (passed as not the holding hand) or the other hand");
            Assert.IsFalse(guard.TryPress(10.3f, false, true), "0.6 s cooldown");
            guard.Handled(20f);
            Assert.IsFalse(guard.TryPress(20.3f, false, true), "0.5 s after a grab or release");
            Assert.IsTrue(guard.TryPress(20.6f, false, true));
        }

        // --- Spray card rule ---

        [Test]
        public void Card_Shows_OnlyWithBottleAndStripInDifferentHands_InTheWorld()
        {
            Assert.IsTrue(SprayHintCard.ShouldShow(inWorld: true, bottleHeld: true, paperHeld: true, differentHands: true, sprayedSinceBothHeld: false));
            Assert.IsFalse(SprayHintCard.ShouldShow(false, true, true, true, false), "not in the world");
            Assert.IsFalse(SprayHintCard.ShouldShow(true, false, true, true, false), "bottle not held");
            Assert.IsFalse(SprayHintCard.ShouldShow(true, true, false, true, false), "strip not held");
            Assert.IsFalse(SprayHintCard.ShouldShow(true, true, true, false, false), "one hand holds both");
            Assert.IsFalse(SprayHintCard.ShouldShow(true, true, true, true, true), "already sprayed");
        }

        [Test]
        public void Card_DifferentHands_ByTrackedHand_ElseByInteractor()
        {
            var root = new GameObject("Hands");
            try
            {
                var a = new GameObject("A").AddComponent<XRDirectInteractor>();
                var b = new GameObject("B").AddComponent<XRDirectInteractor>();
                a.transform.SetParent(root.transform);
                b.transform.SetParent(root.transform);
                var left = new GameObject("L").AddComponent<TrackedHand>();
                var right = new GameObject("R").AddComponent<TrackedHand>();
                left.transform.SetParent(root.transform);
                right.transform.SetParent(root.transform);
                Assert.IsTrue(SprayHintCard.DifferentHands(a, left, b, right));
                Assert.IsFalse(SprayHintCard.DifferentHands(a, left, b, left), "two interactors of one hand");
                Assert.IsTrue(SprayHintCard.DifferentHands(a, null, b, null));
                Assert.IsFalse(SprayHintCard.DifferentHands(a, null, a, null));
                Assert.IsFalse(SprayHintCard.DifferentHands(null, null, b, null), "nothing holds the bottle");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // --- What the builders made ---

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
        public void Core_EachHand_HasAThumbPress_WithoutAPoke()
        {
            var scene = EditorSceneManager.OpenScene(SessionManager.ScenePath, OpenSceneMode.Single);
            var modality = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XRInputModalityManager>(true)).First(m => m != null);
            foreach (var hand in new[] { modality.leftHand, modality.rightHand })
            {
                var thumbs = hand.GetComponentsInChildren<ThumbPress>(true);
                Assert.AreEqual(1, thumbs.Length, $"{hand.name}: one thumb press");
                Assert.IsNull(thumbs[0].GetComponent<XRPokeInteractor>(), "no poke since the second version");
                var so = new SerializedObject(thumbs[0]);
                Assert.IsNotNull(so.FindProperty("m_Tracking").objectReferenceValue, "joint data");
                Assert.IsNotNull(so.FindProperty("m_Grip").objectReferenceValue, "pinch");
            }
        }

        [Test]
        public void EveryWorld_HasOneSprayCard_HiddenAndNotInteractive([ValueSource(nameof(Worlds))] string path)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var cards = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SprayHintCard>(true)).ToArray();
            Assert.AreEqual(1, cards.Length, "one spray card");
            var card = cards[0];
            Assert.IsNotNull(card.GetComponentInParent<WorldRig>(true), "on the world rig");
            Assert.IsFalse(card.GetComponent<Canvas>().enabled, "off until shown");
            Assert.AreEqual(0f, card.GetComponent<CanvasGroup>().alpha);
            Assert.IsFalse(card.GetComponentsInChildren<Component>(true).Any(c => c.GetType().Name.EndsWith("Raycaster")), "nothing to touch");
            Assert.IsEmpty(card.GetComponentsInChildren<Collider>(true));
            var text = new SerializedObject(card).FindProperty("m_Text").objectReferenceValue;
            Assert.IsNotNull(text);
            Assert.AreEqual("Press the top with your thumb to spray on the strip.", new SerializedObject(text).FindProperty("m_text").stringValue);
        }
    }
}
