using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume
{
    /// <summary>
    /// The point a tracked hand holds things by (2026-12-21). The hand rig's sample holds them by its pinch pose, the
    /// middle of the thumb and index tips, so a bottle held in the closed hand moved with the thumb and the thumb could
    /// never press its top. This point copies the pinch pose (so pinching, reaching and picking up are as before) until
    /// the hand's interactor picks up a <see cref="ClosedHandGrip"/> object; from then until it lets go it keeps where it
    /// was relative to the palm (XR Hands Palm joint), so the thumb and fingers no longer move what the hand holds.
    /// The hand's attach controller follows this point instead of the pinch pose (builder menu 6d).
    /// If the palm is not tracked, the point stays where the palm was last seen.
    /// </summary>
    [DefaultExecutionOrder(-200)] // after the tracked pose drivers (-30000), before the interaction manager (-105)
    public class GripAnchor : MonoBehaviour
    {
        [SerializeField, Tooltip("The hand's pinch pose (the sample's 'Pinch Grab Pose'), followed while not holding with a closed hand.")]
        Transform m_Pinch;
        [SerializeField, Tooltip("The hand's interactor whose closed-hand holds this point keeps on the palm.")]
        XRBaseInteractor m_Interactor;
        [SerializeField, Tooltip("The hand's joint events (palm pose).")]
        XRHandTrackingEvents m_Tracking;

        Transform m_Space;
        Pose m_Palm;
        bool m_HasPalm;
        Pose m_Offset;
        bool m_OnPalm;

        /// <summary>True while a closed-hand hold keeps this point on the palm.</summary>
        public bool OnPalm => m_OnPalm;

        /// <summary>Where <paramref name="anchor"/> is, seen from <paramref name="palm"/>.</summary>
        public static Pose Offset(Pose palm, Pose anchor)
        {
            var inverse = Quaternion.Inverse(palm.rotation);
            return new Pose(inverse * (anchor.position - palm.position), inverse * anchor.rotation);
        }

        /// <summary>The point at <paramref name="offset"/> from <paramref name="palm"/>.</summary>
        public static Pose Follow(Pose palm, Pose offset) =>
            new Pose(palm.position + palm.rotation * offset.position, palm.rotation * offset.rotation);

        /// <summary>Wiring for objects made in code (tests).</summary>
        public void Wire(Transform pinch, XRBaseInteractor interactor)
        {
            OnDisable();
            m_Pinch = pinch;
            m_Interactor = interactor;
            if (isActiveAndEnabled)
                OnEnable();
        }

        /// <summary>The palm's world pose. Joint data calls it; tests too.</summary>
        public void SetPalm(Pose world)
        {
            m_Palm = world;
            m_HasPalm = true;
            if (m_OnPalm)
                Apply();
        }

        void Awake()
        {
            var origin = GetComponentInParent<XROrigin>(true);
            // Joint poses are in tracking space, which is the origin's camera offset.
            m_Space = origin != null ? (origin.CameraFloorOffsetObject != null ? origin.CameraFloorOffsetObject.transform : origin.transform) : null;
        }

        void OnEnable()
        {
            if (m_Interactor != null)
            {
                m_Interactor.selectEntered.AddListener(OnSelectEntered);
                m_Interactor.selectExited.AddListener(OnSelectExited);
            }

            if (m_Tracking != null)
                m_Tracking.jointsUpdated.AddListener(OnJointsUpdated);
        }

        void OnDisable()
        {
            if (m_Interactor != null)
            {
                m_Interactor.selectEntered.RemoveListener(OnSelectEntered);
                m_Interactor.selectExited.RemoveListener(OnSelectExited);
            }

            if (m_Tracking != null)
                m_Tracking.jointsUpdated.RemoveListener(OnJointsUpdated);
            m_OnPalm = false;
        }

        void OnJointsUpdated(XRHandJointsUpdatedEventArgs args)
        {
            if (!args.hand.GetJoint(XRHandJointID.Palm).TryGetPose(out var palm))
                return;
            SetPalm(m_Space != null ? palm.GetTransformedBy(new Pose(m_Space.position, m_Space.rotation)) : palm);
        }

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (!ClosedHandGrip.IsOn(args.interactableObject) || !m_HasPalm)
                return;
            // Taken from where the point is now (the pinch pose), so the held object does not jump.
            m_Offset = Offset(m_Palm, new Pose(transform.position, transform.rotation));
            m_OnPalm = true;
        }

        void OnSelectExited(SelectExitEventArgs args)
        {
            if (m_Interactor != null && m_Interactor.hasSelection)
                return;
            m_OnPalm = false;
            Follow();
        }

        void Update() => Follow();

        void Follow()
        {
            if (m_OnPalm)
                Apply();
            else if (m_Pinch != null)
                transform.SetPositionAndRotation(m_Pinch.position, m_Pinch.rotation);
        }

        void Apply()
        {
            var pose = Follow(m_Palm, m_Offset);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
        }
    }
}
