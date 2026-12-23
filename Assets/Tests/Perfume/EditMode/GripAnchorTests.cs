using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// 2026-12-21: a hand holds a closed-hand object by a point kept on the palm, not by the pinch pose (which moves with
    /// the thumb). The palm-offset maths, and the builder's wiring in Core.
    /// </summary>
    public class GripAnchorTests
    {
        [Test]
        public void Offset_ThenFollow_GivesThePointBack()
        {
            var palm = new Pose(new Vector3(0.2f, 1.1f, 0.3f), Quaternion.Euler(10f, 70f, -20f));
            var anchor = new Pose(new Vector3(0.23f, 1.08f, 0.36f), Quaternion.Euler(-5f, 40f, 15f));
            var back = GripAnchor.Follow(palm, GripAnchor.Offset(palm, anchor));
            Assert.Less(Vector3.Distance(anchor.position, back.position), 1e-5f);
            Assert.Less(Quaternion.Angle(anchor.rotation, back.rotation), 0.01f);
        }

        [Test]
        public void Follow_MovesAndTurnsWithThePalm()
        {
            var palm = new Pose(Vector3.zero, Quaternion.identity);
            var offset = GripAnchor.Offset(palm, new Pose(new Vector3(0f, 0f, 0.05f), Quaternion.identity));
            var turned = new Pose(new Vector3(1f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            var p = GripAnchor.Follow(turned, offset).position;
            Assert.Less(Vector3.Distance(new Vector3(1.05f, 0f, 0f), p), 1e-5f, "5 cm in front of the palm, turned with it");
        }

        /// <summary>Phase 6.1: the nozzle goes 45 mm out from the index knuckle along the palm normal and 10 mm above it.</summary>
        [Test]
        public void Settle_BringsTheNozzleToItsPlace_AtMost40mm()
        {
            var settings = HandSettings.Or(null);
            var knuckle = new Vector3(0.1f, 1.2f, 0.4f);
            // The palm faces +X: its own down (XR Hands' palm direction) turned there.
            var palm = Quaternion.FromToRotation(Vector3.down, Vector3.right);
            var place = knuckle + new Vector3(0.045f, 0.01f, 0f);
            var near = place + new Vector3(0.01f, -0.02f, 0.015f);
            Assert.Less(Vector3.Distance(place, near + GripAnchor.Settle(near, Vector3.up, knuckle, palm, settings)), 1e-5f);

            var far = place + new Vector3(0f, -0.09f, 0f);
            var by = GripAnchor.Settle(far, Vector3.up, knuckle, palm, settings);
            Assert.AreEqual(0.04f, by.magnitude, 1e-5f, "never moved further than 40 mm");
            Assert.Less(Vector3.Angle(Vector3.up, by), 0.1f, "towards its place");
        }

        [Test]
        public void Core_EachHandHoldsByAGripAnchor_ThatCopiesThePinchPose()
        {
            var scene = EditorSceneManager.OpenScene(SessionManager.ScenePath, OpenSceneMode.Single);
            var modality = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<XRInputModalityManager>(true)).First(m => m != null);
            foreach (var hand in new[] { modality.leftHand, modality.rightHand })
            {
                var anchors = hand.GetComponentsInChildren<GripAnchor>(true);
                Assert.AreEqual(1, anchors.Length, $"{hand.name}: one grip anchor");
                var so = new SerializedObject(anchors[0]);
                var pinch = so.FindProperty("m_Pinch").objectReferenceValue as Transform;
                Assert.IsNotNull(pinch);
                Assert.AreEqual("Pinch Grab Pose", pinch.name);
                var interactor = hand.GetComponentInChildren<NearFarInteractor>(true);
                Assert.AreSame(interactor, so.FindProperty("m_Interactor").objectReferenceValue);
                Assert.AreSame(interactor.GetComponent<XRHandTrackingEvents>(), so.FindProperty("m_Tracking").objectReferenceValue);
                Assert.AreSame(anchors[0].transform, interactor.GetComponent<InteractionAttachController>().transformToFollow,
                    $"{hand.name}: holds by the grip anchor, not the pinch pose");
            }
        }
    }
}
