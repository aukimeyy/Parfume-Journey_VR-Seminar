using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Hands;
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
                    var input = interactor.GetComponent<HandGripInput>();
                    Assert.IsNotNull(input, $"{side} hand: no HandGripInput");
                    Assert.AreEqual(XRInputButtonReader.InputSourceMode.ObjectReference, interactor.selectInput.inputSourceMode);
                    Assert.AreSame(input, interactor.selectInput.GetObjectReference() as HandGripInput, $"{side} hand: select does not read the HandGripInput");

                    var pinch = input.Pinch.GetObjectReference();
                    Assert.IsNotNull(pinch, $"{side} hand: HandGripInput wraps no pinch");
                    Assert.IsNotInstanceOf<HandGripInput>(pinch, $"{side} hand: HandGripInput wraps itself");
                    Assert.AreEqual("ReleaseThresholdButtonReader", pinch.GetType().Name, $"{side} hand: not the sample's pinch reader");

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
                Assert.IsNull(interactor.GetComponent<HandGripInput>(), $"controller interactor '{interactor.transform.parent.name}' got a HandGripInput");
            }
        }
    }
}
