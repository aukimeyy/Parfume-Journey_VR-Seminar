using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.Gestures;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume
{
    /// <summary>
    /// Spraying with the thumb while the bottle is held in the closed hand (2026-12-21). A poke point follows the hand's
    /// thumb tip (XR Hands ThumbTip); its poke interactor is on only while this hand holds a bottle, the thumb is straight
    /// and the hand is not pinching. The press itself goes through the bottle's press target as an index press does:
    /// a downward push of about 6 mm (its poke filter), not within 0.5 s of a grab or release, at most one puff per 0.6 s
    /// (<see cref="SprayGuard"/>). The holding hand's index still cannot press: only this thumb poke is let through.
    /// </summary>
    public class ThumbPress : MonoBehaviour
    {
        [SerializeField, Tooltip("The hand's joint events (thumb tip pose and curl).")] XRHandTrackingEvents m_Tracking;
        [SerializeField, Tooltip("The hand's grip input, for its pinch.")] HandGripInput m_Grip;
        [SerializeField, Tooltip("The thumb's poke interactor; its attach point is this object.")] XRPokeInteractor m_Poke;
        [SerializeField, Range(0f, 1f), Tooltip("The thumb counts as straight at this full curl or less (0 straight, 1 bent).")]
        float m_ExtendedCurl = 0.45f;

        TrackedHand m_Hand;
        Transform m_Space;
        float m_ThumbCurl = 1f;
        bool m_HasCurl;

        /// <summary>The thumb is straight enough to press.</summary>
        public bool ThumbExtended => m_HasCurl && m_ThumbCurl <= m_ExtendedCurl;

        /// <summary>The thumb's poke is on now.</summary>
        public bool PokeOn => m_Poke != null && m_Poke.enabled;

        public TrackedHand Hand => m_Hand;

        /// <summary>The rule: the thumb may press only while its hand holds a bottle, the thumb is straight and the hand does not pinch.</summary>
        public static bool ShouldPoke(bool holdsBottle, bool thumbExtended, bool pinching) => holdsBottle && thumbExtended && !pinching;

        void Awake()
        {
            m_Hand = GetComponentInParent<TrackedHand>(true);
            var origin = GetComponentInParent<XROrigin>(true);
            // Joint poses are in tracking space, which is the origin's camera offset.
            m_Space = origin != null ? (origin.CameraFloorOffsetObject != null ? origin.CameraFloorOffsetObject.transform : origin.transform) : null;
            if (m_Poke != null)
                m_Poke.enabled = false;
        }

        void OnEnable()
        {
            if (m_Tracking != null)
                m_Tracking.jointsUpdated.AddListener(OnJointsUpdated);
        }

        void OnDisable()
        {
            if (m_Tracking != null)
                m_Tracking.jointsUpdated.RemoveListener(OnJointsUpdated);
            if (m_Poke != null)
                m_Poke.enabled = false;
        }

        void OnJointsUpdated(XRHandJointsUpdatedEventArgs args)
        {
            if (args.hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var tip))
            {
                var pose = m_Space != null ? tip.GetTransformedBy(new Pose(m_Space.position, m_Space.rotation)) : tip;
                transform.SetPositionAndRotation(pose.position, pose.rotation);
            }

            if (args.hand.CalculateFingerShape(XRHandFingerID.Thumb, XRFingerShapeTypes.FullCurl).TryGetFullCurl(out var curl))
                SetThumbCurl(curl);
        }

        /// <summary>Wiring for objects made in code (tests): the poke, and the grip whose pinch blocks the thumb.</summary>
        public void Wire(XRPokeInteractor poke, HandGripInput grip)
        {
            m_Poke = poke;
            m_Grip = grip;
            if (m_Poke != null)
                m_Poke.enabled = false;
        }

        /// <summary>New thumb curl (0 straight – 1 bent). Joint data calls it; tests too.</summary>
        public void SetThumbCurl(float curl)
        {
            m_ThumbCurl = curl;
            m_HasCurl = true;
        }

        void Update()
        {
            var pinching = m_Grip != null && m_Grip.Pinch != null && m_Grip.Pinch.ReadIsPerformed();
            var on = ShouldPoke(PerfumeBottle.AnyHeldBy(m_Hand), ThumbExtended, pinching);
            if (m_Poke != null && m_Poke.enabled != on)
                m_Poke.enabled = on;
        }
    }
}
