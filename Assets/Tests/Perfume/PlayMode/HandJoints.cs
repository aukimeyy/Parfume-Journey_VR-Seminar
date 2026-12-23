using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.SubsystemsImplementation.Extensions;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.ProviderImplementation;

namespace Perfume.Tests
{
    /// <summary>
    /// Joint data as a headset gives it (XR Hands), for tests: a hand with its palm and a straight index finger, in the
    /// space of the rig's camera offset. The rig does not listen to it; the test hands it on.
    /// </summary>
    public sealed class HandJoints : IDisposable
    {
        const string k_Id = "Perfume-Test-Hands";

        sealed class Provider : XRHandSubsystemProvider
        {
            public Pose Palm;
            public Vector3 Tip;
            public bool Seen;

            public override void Start() { }
            public override void Stop() { }
            public override void Destroy() { }

            public override void GetHandLayout(NativeArray<bool> jointsInLayout)
            {
                for (var i = 0; i < jointsInLayout.Length; i++)
                    jointsInLayout[i] = true;
            }

            public override XRHandSubsystem.UpdateSuccessFlags TryUpdateHands(XRHandSubsystem.UpdateType updateType, ref Pose leftHandRootPose,
                NativeArray<XRHandJoint> leftHandJoints, ref Pose rightHandRootPose, NativeArray<XRHandJoint> rightHandJoints)
            {
                leftHandRootPose = rightHandRootPose = Palm;
                for (var i = 0; i < rightHandJoints.Length; i++)
                {
                    var id = XRHandJointIDUtility.FromIndex(i);
                    // The index finger is a straight line that ends in the tip.
                    var back = id >= XRHandJointID.IndexMetacarpal && id <= XRHandJointID.IndexTip ? id - XRHandJointID.IndexTip : 0;
                    var pose = back != 0 || id == XRHandJointID.IndexTip ? new Pose(Tip + Vector3.forward * (0.025f * back), Quaternion.identity) : Palm;
                    var state = XRHandJointTrackingState.Pose;
                    if (Seen || id != XRHandJointID.IndexTip)
                        state |= XRHandJointTrackingState.HighFidelityPose;
                    leftHandJoints[i] = XRHandProviderUtility.CreateJoint(Handedness.Left, state, id, pose);
                    rightHandJoints[i] = XRHandProviderUtility.CreateJoint(Handedness.Right, state, id, pose);
                }

                return XRHandSubsystem.UpdateSuccessFlags.All;
            }
        }

        static XRHandSubsystemDescriptor s_Descriptor;

        readonly Transform m_Space;
        readonly XRHandSubsystem m_Subsystem;

        public HandJoints(Transform space)
        {
            m_Space = space;
            if (s_Descriptor == null)
            {
                XRHandSubsystemDescriptor.Register(new XRHandSubsystemDescriptor.Cinfo { id = k_Id, providerType = typeof(Provider) });
                var descriptors = new System.Collections.Generic.List<XRHandSubsystemDescriptor>();
                SubsystemManager.GetSubsystemDescriptors(descriptors);
                s_Descriptor = descriptors.Find(d => d.id == k_Id);
            }

            m_Subsystem = s_Descriptor.Create();
            m_Subsystem.Start();
        }

        /// <summary>A hand with this palm and index tip (world); <paramref name="seen"/>: the headset really sees the tip.</summary>
        public XRHand Hand(Pose palm, Vector3 tip, bool seen)
        {
            var provider = (Provider)m_Subsystem.GetProvider();
            provider.Palm = new Pose(m_Space.InverseTransformPoint(palm.position), Quaternion.Inverse(m_Space.rotation) * palm.rotation);
            provider.Tip = m_Space.InverseTransformPoint(tip);
            provider.Seen = seen;
            m_Subsystem.TryUpdateHands(XRHandSubsystem.UpdateType.Dynamic);
            return m_Subsystem.rightHand;
        }

        public void Dispose() => m_Subsystem.Destroy();
    }
}
