using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.Gestures;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume
{
    /// <summary>
    /// The select input of one tracked hand's interactor. Pointed at an object that needs a closed hand
    /// (<see cref="ClosedHandGrip"/>: the bottle, the base-note ingredients), the hand "presses" when it closes
    /// into a fist and lets go when it opens. Pointed at anything else (the test paper), it passes on the pinch input it was
    /// built with. The cap takes either (Phase 6.7): a pinch, or a hand that closes round it. While the hand points at a closed-hand object a pinch does
    /// nothing, so a pinch never uses up the press that the fist needs (XRI starts a grab only on the frame the input
    /// goes down). Around a bottle or an ingredient only the middle, ring and little fingers keep hold (Phase 6.1, 6.7), so the
    /// index can press the nozzle, or point without dropping the thing. Controllers and sockets don't have one.
    /// </summary>
    [DefaultExecutionOrder(XRInteractionUpdateOrder.k_InteractionManager - 10)]
    public class HandGripInput : MonoBehaviour, IXRInputButtonReader
    {
        [SerializeField, Tooltip("The interactor this input belongs to (on this GameObject).")]
        XRBaseInteractor m_Interactor;
        [SerializeField, Tooltip("The hand's joint data; one of the hand's tracking events components.")]
        XRHandTrackingEvents m_Tracking;
        [SerializeField, Tooltip("The hand's pinch, as the interactor read it before (the sample's release-threshold reader).")]
        XRInputButtonReader m_Pinch = new XRInputButtonReader("Pinch");

        [SerializeField, Tooltip("How far the fingers must bend (Assets/Perfume/HandSettings.asset).")]
        HandSettings m_Settings;

        readonly FistDetector m_Fist = new FistDetector();
        readonly List<IXRInteractable> m_Targets = new List<IXRInteractable>();
        bool m_IsPerformed, m_WasPerformedThisFrame, m_WasCompletedThisFrame;
        bool m_CapInFist;

        /// <summary>The hand is closed (a fist or a firm grab).</summary>
        public bool IsClosed => m_Fist.IsClosed;
        /// <summary>The hand points at, or holds, something that needs a closed hand.</summary>
        public bool WantsClosedHand { get; private set; }
        public XRInputButtonReader Pinch => m_Pinch;

        /// <summary>The <see cref="HandGripInput"/> of an interactor, if it is a tracked hand's.</summary>
        public static HandGripInput Of(object interactor) =>
            interactor is Component c && c.TryGetComponent<HandGripInput>(out var input) ? input : null;

        /// <summary>For the scene builder: which interactor, hand and pinch this input wraps.</summary>
        public void Wire(XRBaseInteractor interactor, XRHandTrackingEvents tracking, IXRInputButtonReader pinch)
        {
            m_Interactor = interactor;
            m_Tracking = tracking;
            m_Pinch.inputSourceMode = XRInputButtonReader.InputSourceMode.ObjectReference;
            m_Pinch.SetObjectReference(pinch);
        }

        void Awake()
        {
            if (m_Interactor == null)
                m_Interactor = GetComponent<XRBaseInteractor>();
            ApplyThresholds();
        }

        void ApplyThresholds()
        {
            var s = HandSettings.Or(m_Settings);
            m_Fist.CloseCurl = s.closeCurl;
            m_Fist.OpenCurl = Mathf.Min(s.openCurl, s.closeCurl);
            m_Fist.FingersNeeded = s.fingersNeeded;
            m_Fist.IndexCloseCurl = s.indexCloseCurl;
            m_Fist.IndexOpenCurl = Mathf.Min(s.indexOpenCurl, s.indexCloseCurl);
            m_Fist.IndexFreeOpenCurl = Mathf.Min(s.bottleOpenCurl, s.closeCurl);
        }

        void OnEnable()
        {
            m_Pinch.EnableDirectActionIfModeUsed();
            if (m_Tracking != null)
            {
                m_Tracking.jointsUpdated.AddListener(OnJointsUpdated);
                m_Tracking.trackingChanged.AddListener(OnTrackingChanged);
            }
        }

        void OnDisable()
        {
            m_Pinch.DisableDirectActionIfModeUsed();
            if (m_Tracking != null)
            {
                m_Tracking.jointsUpdated.RemoveListener(OnJointsUpdated);
                m_Tracking.trackingChanged.RemoveListener(OnTrackingChanged);
            }

            m_Fist.Reset();
            m_IsPerformed = m_WasPerformedThisFrame = m_WasCompletedThisFrame = false;
        }

        void OnJointsUpdated(XRHandJointsUpdatedEventArgs args)
        {
            var hasIndex = Curl(args.hand, XRHandFingerID.Index, out var index);
            // Round a held thing the index does not count, so the other three let go even while it cannot be read.
            if ((hasIndex || HoldsInClosedHand()) &&
                Curl(args.hand, XRHandFingerID.Middle, out var middle) &&
                Curl(args.hand, XRHandFingerID.Ring, out var ring) &&
                Curl(args.hand, XRHandFingerID.Little, out var little))
                SetCurl(index, middle, ring, little);
        }

        static bool Curl(XRHand hand, XRHandFingerID finger, out float curl) =>
            hand.CalculateFingerShape(finger, XRFingerShapeTypes.FullCurl).TryGetFullCurl(out curl);

        void OnTrackingChanged(bool tracked)
        {
            if (!tracked)
                m_Fist.Reset();
        }

        /// <summary>New curl (0 straight – 1 bent) of the index, middle, ring and little fingers. Joint data calls it; tests too.</summary>
        public void SetCurl(float index, float middle, float ring, float little)
        {
            m_Fist.IndexFree = HoldsInClosedHand();
            m_Fist.Update(index, middle, ring, little);
        }

        /// <summary>A bottle or an ingredient is held by the other fingers; the index is free to press the nozzle or to point.</summary>
        bool HoldsInClosedHand() => m_Interactor != null && m_Interactor.hasSelection && ClosedHandGrip.IsOn(m_Interactor.interactablesSelected[0]);

        void Update()
        {
            var target = Target();
            WantsClosedHand = ClosedHandGrip.IsOn(target);
            var performed = WantsClosedHand ? m_Fist.IsClosed : m_Pinch.ReadIsPerformed();
            if (target is Component thing && thing != null && thing.TryGetComponent<PerfumeCap>(out _))
                performed = HoldsCap(performed);
            m_WasPerformedThisFrame = performed && !m_IsPerformed;
            m_WasCompletedThisFrame = !performed && m_IsPerformed;
            m_IsPerformed = performed;
        }

        /// <summary>
        /// The cap by a pinch or by a closed hand. Taken by a closed hand it stays until that opens; taken by a pinch until the
        /// pinch opens, unless the whole hand has closed round it: other fingers that are just bent must not keep it.
        /// </summary>
        bool HoldsCap(bool pinched)
        {
            if (!m_Interactor.hasSelection)
                m_CapInFist = !pinched && m_Fist.IsClosed;
            return pinched || (m_CapInFist ? m_Fist.IsClosed : m_Fist.IsTight);
        }

        /// <summary>
        /// What the hand holds decides while it holds something; otherwise its first valid target (the one a press
        /// would pick up), from the interactor's last update.
        /// </summary>
        IXRInteractable Target()
        {
            if (m_Interactor == null)
                return null;
            if (m_Interactor.hasSelection)
                return m_Interactor.interactablesSelected[0];
            m_Interactor.GetValidTargets(m_Targets);
            return m_Targets.Count > 0 ? m_Targets[0] : null;
        }

        public bool ReadIsPerformed() => m_IsPerformed;
        public bool ReadWasPerformedThisFrame() => m_WasPerformedThisFrame;
        public bool ReadWasCompletedThisFrame() => m_WasCompletedThisFrame;
        public float ReadValue() => m_IsPerformed ? 1f : 0f;

        public bool TryReadValue(out float value)
        {
            value = ReadValue();
            return m_IsPerformed;
        }
    }
}
