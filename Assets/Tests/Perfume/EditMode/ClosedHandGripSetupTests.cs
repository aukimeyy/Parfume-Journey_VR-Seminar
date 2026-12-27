using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Interaction.Toolkit.AffordanceSystem.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Base notes step 1c: the builders wired the closed-hand grab. Every bottle prefab needs a closed hand, the cap
    /// and the test paper keep the pinch, and in Core each tracked hand's Near-Far interactor selects through a
    /// <see cref="HandGripInput"/> that wraps the old pinch reader and listens to its own hand's joints.
    /// Controllers keep their grip button.
    /// </summary>
    public class ClosedHandGripSetupTests
    {
        static readonly string[] s_Bottles =
        {
            "Assets/Perfume/Prefabs/MojaveGhost_Bottle.prefab",
            "Assets/Perfume/Prefabs/Empty_Bottle.prefab",
        };

        [Test]
        public void Bottles_NeedAClosedHand_TheCapDoesNot([ValueSource(nameof(s_Bottles))] string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path);
            Assert.IsNotNull(prefab.GetComponent<ClosedHandGrip>(), "the bottle has no ClosedHandGrip");
            Assert.IsNotNull(prefab.GetComponent<XRGrabInteractable>());
            foreach (var cap in prefab.GetComponentsInChildren<PerfumeCap>(true))
                Assert.IsNull(cap.GetComponent<ClosedHandGrip>(), "the cap must stay with the pinch");
        }

        static readonly string[] s_Worlds =
        {
            "Assets/Scenes/Worlds/PerfumeWorld_Template.unity",
            "Assets/Scenes/Worlds/MojaveGhost_World.unity",
        };

        [Test]
        public void TestPaper_KeepsThePinch([ValueSource(nameof(s_Worlds))] string path)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var papers = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TestPaper>(true)).ToArray();
            Assert.IsNotEmpty(papers, $"no test paper in {path}");
            foreach (var paper in papers)
                Assert.IsNull(paper.GetComponentInParent<ClosedHandGrip>(true), "the test paper must stay with the pinch");
        }

        const string k_Mojave = "Assets/Scenes/Worlds/MojaveGhost_World.unity";

        /// <summary>Base notes step 2: the cedar is its own object in the Mojave world, taken by a closed hand, in Spawn Base only.</summary>
        [Test]
        public void Cedar_InTheMojaveWorld_TakesAClosedHand_InTheBaseGroupOnly()
        {
            var scene = EditorSceneManager.OpenScene(k_Mojave, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var cedars = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Where(t => t.name == "Cedar").ToArray();
            Assert.AreEqual(1, cedars.Length, "one Cedar object in the Mojave world");
            var cedar = cedars[0];
            Assert.IsNotNull(cedar.GetComponent<ClosedHandGrip>(), "the cedar has no ClosedHandGrip");
            var grab = cedar.GetComponent<XRGrabInteractable>();
            Assert.IsNotNull(grab, "the cedar has no XRGrabInteractable");
            Assert.IsNotEmpty(grab.colliders, "nothing to grab");
            Assert.AreEqual(1 << 0, grab.interactionLayers.value, "Default interaction layer only, as the hands");
            foreach (var socket in roots.SelectMany(r => r.GetComponentsInChildren<XRSocketInteractor>(true)))
                Assert.AreEqual(0, socket.interactionLayers.value & grab.interactionLayers.value, $"socket '{socket.name}' could take the cedar");
            var ingredient = cedar.GetComponent<BaseIngredient>();
            Assert.IsNotNull(ingredient);
            Assert.AreEqual("Cedar", ingredient.IngredientName);
            Assert.AreEqual(2, ingredient.Layer, "taken in the base tone");

            var rig = roots.Select(r => r.GetComponentInChildren<WorldRig>(true)).First(r => r != null);
            Assert.AreSame(rig.SpawnGroup(2), cedar.parent, "the cedar sits in Spawn Base");
            Assert.IsFalse(cedar.IsChildOf(rig.SpawnGroup(0)) || cedar.IsChildOf(rig.SpawnGroup(1)), "not in Spawn Top or Heart");
        }

        /// <summary>It looks and sits as it did inside the sunset still life: its layout place, the still life's own material.</summary>
        [Test]
        public void Cedar_SitsWhereTheLayoutPutsIt_WithItsOwnCopyOfTheSunsetStillLifeMaterial()
        {
            var scene = EditorSceneManager.OpenScene(k_Mojave, OpenSceneMode.Single);
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var cedar = all.Single(t => t.name == "Cedar");
            var still = cedar.parent.Cast<Transform>().Single(t => t.name == "Still Life");
            // Its own copy since base notes step 3 (its hint glow), drawn the same: shader, textures, tone group, culling.
            var shared = still.GetComponent<MeshRenderer>().sharedMaterial;
            var own = cedar.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreEqual("M_Mojave_StillLife_2", shared.name);
            Assert.AreEqual("M_Mojave_Cedar", own.name);
            Assert.AreNotSame(shared, own);
            Assert.AreSame(shared.shader, own.shader);
            foreach (var texture in new[] { "_BaseMap", "_BumpMap" })
                Assert.AreSame(shared.GetTexture(texture), own.GetTexture(texture), texture);
            foreach (var number in new[] { "_Group", "_Cull", "_UseNormalMap" })
                Assert.AreEqual(shared.GetFloat(number), own.GetFloat(number), number);
            Assert.AreEqual(Color.black, (Color)own.GetColor("_EmissionColor"), "no glow of its own: the hint glow is set while the visit runs");
            Assert.IsFalse(own.IsKeywordEnabled("_EMISSIONMASK"), "no musk mask: the glow lights the whole branch");

            var layout = System.IO.File.ReadAllText("Assets/Perfume/Models/MojaveStillLife/stilllife_layout.json");
            var place = JsonUtility.FromJson<Layout>(layout).tones.sunset.Single(i => i.model == "StillLife_CedarBranch.fbx");
            Assert.Less(Vector3.Distance(new Vector3(place.position[0], place.position[1], place.position[2]), cedar.localPosition), 1e-5f, "at the layout's place");
            Assert.Less(Quaternion.Angle(new Quaternion(place.quaternion[0], place.quaternion[1], place.quaternion[2], place.quaternion[3]), cedar.localRotation), 0.01f);
            Assert.AreEqual(Vector3.one * place.scale, cedar.localScale);

            // The cedar's mesh no longer sits in the sunset still life, and the other tones' still lifes keep everything.
            var stillMesh = still.GetComponent<MeshFilter>().sharedMesh;
            var cedarMesh = cedar.GetComponent<MeshFilter>().sharedMesh;
            Assert.Greater(cedarMesh.vertexCount, 0);
            Assert.IsFalse(stillMesh.bounds.Contains(cedar.TransformPoint(cedarMesh.bounds.min)) && stillMesh.vertices.Contains(cedar.localToWorldMatrix.MultiplyPoint3x4(cedarMesh.vertices[0])),
                "the cedar is still also part of the sunset still life");
        }

        [System.Serializable] class Item { public string model; public float[] position; public float[] quaternion; public float scale = 1f; }
        [System.Serializable] class Tones { public Item[] sunset; }
        [System.Serializable] class Layout { public Tones tones; }

        [Test]
        public void Core_HandsSelectThroughHandGripInput_ControllersDoNot()
        {
            var scene = EditorSceneManager.OpenScene(SessionManager.ScenePath, OpenSceneMode.Single);
            var modality = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XRInputModalityManager>(true)).First(m => m != null);
            foreach (var (hand, side) in new[] { (modality.leftHand, Handedness.Left), (modality.rightHand, Handedness.Right) })
            {
                var interactors = hand.GetComponentsInChildren<NearFarInteractor>(true);
                Assert.IsNotEmpty(interactors, $"no Near-Far interactor on the {side} hand");
                foreach (var interactor in interactors)
                {
                    Assert.AreEqual(NearFarInteractor.NearCasterSortingStrategy.ClosestPointOnCollider, interactor.nearCasterSortingStrategy, $"{side} hand: takes the item whose surface is nearest");
                    Assert.IsInstanceOf<HandReach>(interactor.nearInteractionCaster, $"{side} hand: sees every grab box within reach, not only 10");
                    Assert.AreEqual(0.1f, ((HandReach)interactor.nearInteractionCaster).castRadius, 1e-4f, $"{side} hand: the reach of the sample");
                    Assert.IsNotNull(((HandReach)interactor.nearInteractionCaster).castOrigin, $"{side} hand: reaches from nowhere");
                    var input = interactor.GetComponent<HandGripInput>();
                    Assert.IsNotNull(input, $"{side} hand: no HandGripInput");
                    Assert.AreEqual(XRInputButtonReader.InputSourceMode.ObjectReference, interactor.selectInput.inputSourceMode);
                    Assert.AreSame(input, interactor.selectInput.GetObjectReference() as HandGripInput, $"{side} hand: select does not read the HandGripInput");

                    Assert.IsFalse(interactor.enableFarCasting, $"{side} hand: takes only what it reaches, nothing by a ray from afar");
                    var pinch = input.Pinch.GetObjectReference();
                    Assert.IsNotNull(pinch, $"{side} hand: HandGripInput wraps no pinch");
                    Assert.IsNotInstanceOf<HandGripInput>(pinch, $"{side} hand: HandGripInput wraps itself");
                    Assert.AreEqual("ReleaseThresholdButtonReader", pinch.GetType().Name, $"{side} hand: not the sample's pinch reader");

                    var limits = new SerializedObject((Object)pinch);
                    Assert.AreEqual(0.85f, limits.FindProperty("m_PressThreshold").floatValue, 1e-4f, $"{side} hand: no perfect pinch is asked for");
                    Assert.AreEqual(0.7f, limits.FindProperty("m_ReleaseThreshold").floatValue, 1e-4f, $"{side} hand: a pinch that wavers keeps hold");

                    var tracking = interactor.GetComponent<XRHandTrackingEvents>();
                    Assert.IsNotNull(tracking, $"{side} hand: no joint data for the fist");
                    Assert.AreEqual(side, tracking.handedness, $"{side} hand listens to the wrong hand");
                    Assert.AreSame(tracking, new SerializedObject(input).FindProperty("m_Tracking").objectReferenceValue);
                }
            }

            foreach (var interactor in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<NearFarInteractor>(true)))
            {
                if (interactor.transform.IsChildOf(modality.leftHand.transform) || interactor.transform.IsChildOf(modality.rightHand.transform))
                    continue;
                Assert.IsTrue(interactor.enableFarCasting, "the team's controllers keep their ray");
                Assert.IsNull(interactor.GetComponent<HandGripInput>(), $"controller interactor '{interactor.transform.parent.name}' got a HandGripInput");
            }
        }

        /// <summary>The sample's tint parts want a second hand material and colours ours has not: on, they fail on every frame.</summary>
        [Test]
        public void Core_HandTintParts_AreOff_TheHandsAreNot()
        {
            var scene = EditorSceneManager.OpenScene(SessionManager.ScenePath, OpenSceneMode.Single);
            var modality = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XRInputModalityManager>(true)).First(m => m != null);
            foreach (var hand in new[] { modality.leftHand, modality.rightHand })
            {
#pragma warning disable CS0618 // The sample hands still use XRI's deprecated affordance system.
                foreach (var tint in hand.GetComponentsInChildren<MaterialPropertyBlockHelper>(true))
#pragma warning restore CS0618
                    Assert.IsFalse(tint.gameObject.activeSelf, $"'{tint.name}' of '{hand.name}' is on");
                foreach (var skin in hand.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    Assert.IsTrue(skin.enabled && skin.gameObject.activeSelf, $"'{skin.name}' of '{hand.name}' is off");
            }
        }
    }
}
