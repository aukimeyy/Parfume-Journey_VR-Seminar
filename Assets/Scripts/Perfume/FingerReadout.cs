using System.Globalization;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace Perfume
{
    /// <summary>
    /// A tuning aid, never for participants (Phase 6.3): on one hand it draws the point that presses buttons (sand-coloured)
    /// and the tip of the index finger as the headset tracks it (blue), and writes how far apart they are. On the Quest the
    /// first comes from the headset's own poke pose, so only there can one see whether both are the same point. Switched
    /// with the one-hand readout (menu 6i).
    /// </summary>
    public class FingerReadout : MonoBehaviour
    {
        [SerializeField] XRHandTrackingEvents m_Tracking;
        [SerializeField, Tooltip("What presses the buttons: the hand's Poke Interactor.")] Transform m_Poke;
        [SerializeField] Transform m_PokeDot;
        [SerializeField] Transform m_TipDot;
        [SerializeField] TMP_Text m_Text;

        // New words cost memory and time: not in every frame of a frame-rate test.
        const float k_WriteEvery = 0.2f;

        Transform m_Space;
        float m_WriteAt;

        /// <summary>Metres between the two points; NaN while the tip is not tracked.</summary>
        public float Apart { get; private set; } = float.NaN;
        public string Text => m_Text.text;

        void Awake()
        {
            var origin = GetComponentInParent<XROrigin>(true);
            // Joint poses are in tracking space, which is the origin's camera offset.
            m_Space = origin.CameraFloorOffsetObject != null ? origin.CameraFloorOffsetObject.transform : origin.transform;
        }

        void OnEnable()
        {
            m_Tracking.jointsUpdated.AddListener(OnJointsUpdated);
            Show(false);
        }

        void OnDisable() => m_Tracking.jointsUpdated.RemoveListener(OnJointsUpdated);

        void OnJointsUpdated(XRHandJointsUpdatedEventArgs args) => UseHand(args.hand);

        /// <summary>New joints of this hand from the headset, in tracking space.</summary>
        public void UseHand(XRHand hand)
        {
            var seen = hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var tip);
            Show(seen);
            if (!seen)
            {
                Apart = float.NaN;
                return;
            }

            m_TipDot.position = m_Space.TransformPoint(tip.position);
            m_PokeDot.position = m_Poke.position;
            Apart = Vector3.Distance(m_TipDot.position, m_PokeDot.position);
            if (Time.unscaledTime >= m_WriteAt)
            {
                m_WriteAt = Time.unscaledTime + k_WriteEvery;
                m_Text.text = string.Format(CultureInfo.InvariantCulture, "{0:0.0} mm apart", Apart * 1000f);
            }

            var head = Camera.main;
            if (head == null)
                return;
            var at = m_TipDot.position + Vector3.up * 0.03f;
            m_Text.transform.SetPositionAndRotation(at, Quaternion.LookRotation(at - head.transform.position, Vector3.up));
        }

        void Show(bool shown)
        {
            if (m_TipDot.gameObject.activeSelf == shown)
                return;
            m_PokeDot.gameObject.SetActive(shown);
            m_TipDot.gameObject.SetActive(shown);
            m_Text.gameObject.SetActive(shown);
        }
    }
}
