using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.Gestures;

namespace Perfume
{
    /// <summary>
    /// Spraying with one hand (Phase 6.1): the bottle is held by the middle, ring and little fingers and the thumb, and the
    /// index finger of the same hand lies on the nozzle and presses. There is no collider for it, only a box in the bottle's
    /// space above the glass (<see cref="HandSettings"/>): once the tracked index tip has rested in it for a moment with the
    /// cap off, high enough not to be bent round the bottle, a press is the tip going down along the bottle or the finger bending, both measured against the palm
    /// (<see cref="IndexPressDetector"/>), so moving, tilting or shaking the whole hand does nothing. The nozzle follows
    /// the finger down. If the tip is not really tracked, nothing counts and it starts again: never a spray from a guess.
    /// The bottle still decides (pause after picking up and between puffs, cap off).
    /// </summary>
    public class OneHandPress : MonoBehaviour
    {
        /// <summary>What the press waits for now.</summary>
        public enum Wait { Bottle, CapOff, TrackedIndex, IndexInBox, IndexOnTop, IndexAtRest, Press, FingerBack }

        /// <summary>Seconds a finger pose stays good when no new one comes (a few frames).</summary>
        const float k_Fresh = 0.1f;

        [SerializeField, Tooltip("The hand's joint events (index tip, palm).")] XRHandTrackingEvents m_Tracking;
        [SerializeField, Tooltip("Box, distances and times (Assets/Perfume/HandSettings.asset).")] HandSettings m_Settings;

        IndexPressDetector m_Press;
        TrackedHand m_Hand;
        Transform m_Space;
        Pose m_Palm;
        Vector3 m_Tip, m_Axis = Vector3.up;
        float m_Curl;
        float m_SeenAt = float.NegativeInfinity;

        public TrackedHand Hand => m_Hand;

        /// <summary>The bottle this hand holds now, or null.</summary>
        public PerfumeBottle Bottle { get; private set; }

        public Wait WaitsFor { get; private set; }

        /// <summary>The index tip in the bottle's space (metres from the middle of its base).</summary>
        public Vector3 TipInBottle { get; private set; }

        /// <summary>The headset really sees the index tip now.</summary>
        public bool IsTipSeen => Time.time - m_SeenAt <= k_Fresh;

        public float Travel => m_Press != null ? m_Press.Travel : 0f;
        public float CurlChange => m_Press != null ? m_Press.CurlChange : 0f;

        /// <summary>Presses that counted, and those of them that sprayed.</summary>
        public int Presses { get; private set; }
        public int Sprays { get; private set; }

        /// <summary>Why the last press did not spray (None if it did).</summary>
        public SprayRefusal LastRefusal { get; private set; }

        HandSettings Values => HandSettings.Or(m_Settings);

        /// <summary>Is <paramref name="tip"/> (metres, in the bottle's space, base at y = 0) in the box above the glass?</summary>
        public static bool InBox(Vector3 tip, HandSettings settings) =>
            Mathf.Abs(tip.x) <= settings.boxWidth * 0.5f && Mathf.Abs(tip.z) <= settings.boxWidth * 0.5f &&
            tip.y >= settings.boxBottom && tip.y <= settings.boxTop;

        /// <summary>High enough to lie on the nozzle: at its top, or a little lower but over it. A finger bent round the glass is neither.</summary>
        public static bool OnTop(Vector3 tip, HandSettings settings) => tip.y >= settings.restBottom ||
            tip.y >= settings.restBottomNear && tip.x * tip.x + tip.z * tip.z <= settings.nearNozzle * settings.nearNozzle;

        /// <summary>The index tip and palm in the world and the index curl, all really tracked. Joint data calls it; tests too.</summary>
        public void SetFinger(Vector3 tip, Pose palm, float curl)
        {
            m_Tip = tip;
            m_Palm = palm;
            m_Curl = curl;
            m_SeenAt = Time.time;
        }

        /// <summary>The index tip is hidden or only guessed.</summary>
        public void LoseFinger() => m_SeenAt = float.NegativeInfinity;

        void Awake()
        {
            m_Press = new IndexPressDetector(m_Settings);
            m_Hand = GetComponentInParent<TrackedHand>(true);
            var origin = GetComponentInParent<XROrigin>(true);
            // Joint poses are in tracking space, which is the origin's camera offset.
            m_Space = origin != null ? (origin.CameraFloorOffsetObject != null ? origin.CameraFloorOffsetObject.transform : origin.transform) : null;
        }

        void OnEnable()
        {
            if (m_Tracking == null)
                return;
            m_Tracking.jointsUpdated.AddListener(OnJointsUpdated);
            m_Tracking.trackingChanged.AddListener(OnTrackingChanged);
        }

        void OnDisable()
        {
            if (m_Tracking != null)
            {
                m_Tracking.jointsUpdated.RemoveListener(OnJointsUpdated);
                m_Tracking.trackingChanged.RemoveListener(OnTrackingChanged);
            }

            LetGo();
            LoseFinger();
        }

        void OnTrackingChanged(bool tracked)
        {
            if (!tracked)
                LoseFinger();
        }

        void OnJointsUpdated(XRHandJointsUpdatedEventArgs args) => UseHand(args.hand);

        /// <summary>New joints of this hand from the headset, in tracking space.</summary>
        public void UseHand(XRHand hand)
        {
            var tipJoint = hand.GetJoint(XRHandJointID.IndexTip);
            // HighFidelityPose: the headset sees the joint; without it the pose is inferred.
            var seen = !Values.onlyTrackedTip || (tipJoint.trackingState & XRHandJointTrackingState.HighFidelityPose) != 0;
            if (!seen || !tipJoint.TryGetPose(out var tip) || !hand.GetJoint(XRHandJointID.Palm).TryGetPose(out var palm) ||
                !hand.CalculateFingerShape(XRHandFingerID.Index, XRFingerShapeTypes.FullCurl).TryGetFullCurl(out var curl))
            {
                LoseFinger();
                return;
            }

            if (m_Space != null)
            {
                var space = new Pose(m_Space.position, m_Space.rotation);
                tip = tip.GetTransformedBy(space);
                palm = palm.GetTransformedBy(space);
            }

            SetFinger(tip.position, palm, curl);
        }

        void Update()
        {
            var bottle = PerfumeBottle.HeldIn(m_Hand);
            if (bottle != Bottle)
                LetGo();
            Bottle = bottle;
            if (bottle == null)
            {
                WaitsFor = Wait.Bottle;
                return;
            }

            var settings = Values;
            var tracked = IsTipSeen;
            // In the bottle's space, in metres (the bottle may be scaled).
            TipInBottle = Vector3.Scale(bottle.transform.InverseTransformPoint(m_Tip), bottle.transform.lossyScale);
            var capOff = bottle.Cap == null || !bottle.Cap.IsOn;
            // A finger that is ready may leave the box at the bottom: it goes down to press.
            var checkedAt = TipInBottle;
            if (m_Press.IsReady && checkedAt.y >= settings.boxBottom - settings.pressTravel)
                checkedAt.y = Mathf.Max(checkedAt.y, settings.boxBottom);
            var inBox = tracked && InBox(checkedAt, settings);

            // The bottle trails a quick hand a little; its axis as the palm sees it is kept from the moment the finger rests,
            // so tilting or shaking the hand does not look like a finger that moves.
            if (!m_Press.IsReady && tracked)
                m_Axis = Quaternion.Inverse(m_Palm.rotation) * bottle.transform.up;
            var height = Vector3.Dot(m_Palm.rotation * m_Axis, m_Tip - m_Palm.position);

            var onTop = m_Press.IsReady || OnTop(TipInBottle, settings);
            var pressed = m_Press.Update(Time.time, capOff && inBox && onTop, height, m_Curl, TipInBottle.y <= settings.pressTop);
            WaitsFor = !capOff ? Wait.CapOff : !tracked ? Wait.TrackedIndex : !inBox ? Wait.IndexInBox
                : !onTop ? Wait.IndexOnTop : !m_Press.IsReady ? Wait.IndexAtRest : m_Press.IsDown ? Wait.FingerBack : Wait.Press;

            var target = bottle.PressTarget;
            if (target == null)
                return;
            target.FollowFinger(m_Press.Progress * settings.nozzleTravel);
            if (!pressed)
                return;
            Presses++;
            if (target.PressBy(m_Hand, SprayMethod.OneHand))
                Sprays++;
            LastRefusal = bottle.LastRefusal;
        }

        /// <summary>The bottle left the hand: the nozzle comes up and the next hold starts afresh.</summary>
        void LetGo()
        {
            m_Press?.Reset();
            if (Bottle != null && Bottle.PressTarget != null)
                Bottle.PressTarget.FollowFinger(0f);
            Bottle = null;
        }
    }
}
