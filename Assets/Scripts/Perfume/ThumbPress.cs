using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace Perfume
{
    /// <summary>
    /// Spraying with the thumb while the bottle is held in the closed hand (2026-12-21, third version). On the Quest the
    /// thumb of a hand closed round the bottle could not reach into the small press pad on top (first version), nor into a
    /// 3.5 cm cylinder round the top (second version): the bottle sits where the fingers first touched it, so the thumb
    /// ends up 5 to 6 cm away, standing up beside it. So the thumb only has to make the pressing movement: its tip within
    /// m_Reach (8 cm) of the top's middle and not below m_LowestFraction (half) of the top's height, both in the bottle's own
    /// space, pushing down along the bottle's axis <see cref="ThumbPushDetector.Travel"/> (6 mm) within
    /// <see cref="ThumbPushDetector.Window"/> (0.4 s). The bottle is held by the palm (<see cref="GripAnchor"/>), so its
    /// space does not move with the thumb.
    /// Still: only the hand holding the bottle, never while it pinches (the cap), never within 0.5 s of a grab or release,
    /// at most once per 0.6 s, cap off if the bottle wants that (all by <see cref="PerfumeBottle.Press"/>). The holding
    /// hand's index still cannot press the pad; the other hand's index still presses as before.
    /// </summary>
    public class ThumbPress : MonoBehaviour
    {
        [SerializeField, Tooltip("The hand's joint events (thumb tip).")] XRHandTrackingEvents m_Tracking;
        [SerializeField, Tooltip("The hand's grip input, for its pinch.")] HandGripInput m_Grip;
        [SerializeField, Tooltip("Metres from the middle of the top (cap, or nozzle with the cap off) the thumb tip may be.")] float m_Reach = 0.08f;
        [SerializeField, Range(0f, 1f), Tooltip("The thumb tip must be at least this part of the top's height above the bottle's base.")] float m_LowestFraction = 0.5f;

        readonly ThumbPushDetector m_Push = new ThumbPushDetector();
        TrackedHand m_Hand;
        Transform m_Space;
        Vector3 m_Tip;
        bool m_HasTip;

        /// <summary>True when the thumb tip was inside the zone of the held bottle at the last update.</summary>
        public bool InZone { get; private set; }

        /// <summary>Presses that sprayed.</summary>
        public int Sprays { get; private set; }

        /// <summary>Pushes that counted (sprayed or refused by the bottle, e.g. in its cooldown).</summary>
        public int Pushes { get; private set; }

        /// <summary>Metres from the thumb tip to the middle of the top at the last update (NaN without a held bottle).</summary>
        public float Distance { get; private set; } = float.NaN;

        /// <summary>The deepest push down (metres, along the bottle's axis) of the last two seconds.</summary>
        public float RecentDrop => Time.time - m_DropTime < 2f ? m_Drop : 0f;

        /// <summary>The bottle this hand holds now, or null.</summary>
        public PerfumeBottle Bottle { get; private set; }

        float m_Drop;
        float m_DropTime = float.NegativeInfinity;

        public TrackedHand Hand => m_Hand;

        /// <summary>The rule: the thumb may press only while its hand holds a bottle and does not pinch.</summary>
        public static bool MayPress(bool holdsBottle, bool pinching) => holdsBottle && !pinching;

        /// <summary>
        /// Is <paramref name="tipLocal"/> (the thumb tip in the bottle's space, base at y = 0) close enough to
        /// <paramref name="topLocal"/> (the top's middle in the same space) and high enough on the bottle?
        /// </summary>
        public static bool Inside(Vector3 tipLocal, Vector3 topLocal, float reach, float lowestFraction) =>
            Vector3.Distance(tipLocal, topLocal) <= reach && tipLocal.y >= topLocal.y * lowestFraction;

        /// <summary>Wiring for objects made in code (tests): the grip whose pinch blocks the thumb.</summary>
        public void Wire(HandGripInput grip) => m_Grip = grip;

        /// <summary>The thumb tip's world position. Joint data calls it; tests too.</summary>
        public void SetThumbTip(Vector3 world)
        {
            m_Tip = world;
            m_HasTip = true;
            transform.position = world;
        }

        void Awake()
        {
            m_Hand = GetComponentInParent<TrackedHand>(true);
            var origin = GetComponentInParent<XROrigin>(true);
            // Joint poses are in tracking space, which is the origin's camera offset.
            m_Space = origin != null ? (origin.CameraFloorOffsetObject != null ? origin.CameraFloorOffsetObject.transform : origin.transform) : null;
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
            m_Push.Reset();
            InZone = false;
        }

        void OnJointsUpdated(XRHandJointsUpdatedEventArgs args)
        {
            if (!args.hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var tip))
                return;
            SetThumbTip(m_Space != null ? tip.GetTransformedBy(new Pose(m_Space.position, m_Space.rotation)).position : tip.position);
        }

        void Update()
        {
            var bottle = PerfumeBottle.HeldIn(m_Hand);
            Bottle = bottle;
            var pinching = m_Grip != null && m_Grip.Pinch != null && m_Grip.Pinch.ReadIsPerformed();
            var press = bottle != null ? bottle.GetComponentInChildren<PressToSpray>() : null;
            if (!m_HasTip || press == null || !MayPress(true, pinching))
            {
                m_Push.Reset();
                InZone = false;
                Distance = float.NaN;
                return;
            }

            // In the bottle's space, in metres (the bottle may be scaled).
            var local = Vector3.Scale(bottle.transform.InverseTransformPoint(m_Tip), bottle.transform.lossyScale);
            var top = Vector3.Scale(press.TopLocal, bottle.transform.lossyScale);
            Distance = Vector3.Distance(local, top);
            InZone = Inside(local, top, m_Reach, m_LowestFraction);
            if (!InZone)
            {
                m_Push.Reset();
                return;
            }

            var pushed = m_Push.Update(Time.time, local.y);
            if (m_Push.Drop >= m_Drop || Time.time - m_DropTime >= 2f)
            {
                m_Drop = m_Push.Drop;
                m_DropTime = Time.time;
            }

            if (!pushed)
                return;
            Pushes++;
            if (press.PressBy(m_Hand, SprayMethod.Thumb))
                Sprays++;
        }
    }

    /// <summary>
    /// A push down: the height drops <see cref="Travel"/> below its highest point of the last <see cref="Window"/>
    /// seconds. After a push it must come up half the travel again before the next one counts.
    /// </summary>
    public sealed class ThumbPushDetector
    {
        public float Travel { get; set; } = 0.006f;
        public float Window { get; set; } = 0.4f;

        readonly Queue<(float time, float height)> m_Recent = new Queue<(float time, float height)>();
        bool m_Spent;
        float m_Low;

        /// <summary>How far below the recent highest point the last height was (metres).</summary>
        public float Drop { get; private set; }

        public void Reset()
        {
            m_Recent.Clear();
            m_Spent = false;
            Drop = 0f;
        }

        /// <summary>A new height at <paramref name="now"/>; true if this completes a push.</summary>
        public bool Update(float now, float height)
        {
            if (m_Spent)
            {
                m_Low = Mathf.Min(m_Low, height);
                if (height - m_Low < Travel * 0.5f)
                    return false;
                m_Spent = false;
                m_Recent.Clear();
            }

            m_Recent.Enqueue((now, height));
            while (m_Recent.Count > 0 && now - m_Recent.Peek().time > Window)
                m_Recent.Dequeue();
            var high = float.NegativeInfinity;
            foreach (var (_, h) in m_Recent)
                high = Mathf.Max(high, h);
            Drop = high - height;
            if (high - height < Travel)
                return false;

            m_Spent = true;
            m_Low = height;
            m_Recent.Clear();
            return true;
        }
    }
}
