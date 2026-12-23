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
    /// A bottle also settles in the hand (Phase 6.1): within a moment of the pick-up it moves, without turning, so that its
    /// nozzle is always about as far from the index knuckle, wherever the fingers first touched it.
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
        [SerializeField, Tooltip("Where the bottle settles in the hand (Assets/Perfume/HandSettings.asset).")]
        HandSettings m_Settings;

        Transform m_Space;
        Pose m_Palm;
        bool m_HasPalm;
        Pose m_Offset;
        bool m_OnPalm;
        Vector3 m_Knuckle;
        bool m_HasKnuckle;
        Vector3 m_Unsettled, m_Settled;
        float m_Settling = 1f;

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

        /// <summary>
        /// How far a bottle moves to settle: its nozzle top from <paramref name="nozzle"/> towards the point out along the
        /// palm normal from the index knuckle and a little up along the bottle, by at most <see cref="HandSettings.settleMax"/>.
        /// </summary>
        public static Vector3 Settle(Vector3 nozzle, Vector3 bottleUp, Vector3 knuckle, Quaternion palm, HandSettings settings)
        {
            // XR Hands: the palm faces down its own Y axis.
            var place = knuckle + palm * Vector3.down * settings.nozzleOut + bottleUp * settings.nozzleAbove;
            return Vector3.ClampMagnitude(place - nozzle, settings.settleMax);
        }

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

        /// <summary>The index knuckle's world position. Joint data calls it; tests too.</summary>
        public void SetKnuckle(Vector3 world)
        {
            m_Knuckle = world;
            m_HasKnuckle = true;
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
            m_HasKnuckle = args.hand.GetJoint(XRHandJointID.IndexProximal).TryGetPose(out var knuckle);
            if (m_HasKnuckle)
                SetKnuckle(m_Space != null ? m_Space.TransformPoint(knuckle.position) : knuckle.position);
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
            m_Settling = 1f;
            if (m_HasKnuckle && args.interactableObject is Component held && held.TryGetComponent<PerfumeBottle>(out var bottle))
                StartSettling(args, bottle);
        }

        void StartSettling(SelectEnterEventArgs args, PerfumeBottle bottle)
        {
            // Where the nozzle ends up when the bottle hangs on this point: XRI brings its attach point here.
            var grabbedAt = args.interactableObject.GetAttachTransform(args.interactorObject).position;
            var heldAt = args.interactorObject.GetAttachTransform(args.interactableObject).position;
            var nozzle = bottle.NozzleTop + heldAt - grabbedAt;
            var by = Settle(nozzle, bottle.transform.up, m_Knuckle, m_Palm.rotation, HandSettings.Or(m_Settings));
            m_Unsettled = m_Offset.position;
            m_Settled = m_Unsettled + Quaternion.Inverse(m_Palm.rotation) * by;
            m_Settling = 0f;
        }

        void OnSelectExited(SelectExitEventArgs args)
        {
            if (m_Interactor != null && m_Interactor.hasSelection)
                return;
            m_OnPalm = false;
            Follow();
        }

        void Update()
        {
            if (m_OnPalm && m_Settling < 1f)
            {
                m_Settling = Mathf.Min(1f, m_Settling + Time.deltaTime / Mathf.Max(0.01f, HandSettings.Or(m_Settings).settleSeconds));
                m_Offset.position = Vector3.Lerp(m_Unsettled, m_Settled, Mathf.SmoothStep(0f, 1f, m_Settling));
            }

            Follow();
        }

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
