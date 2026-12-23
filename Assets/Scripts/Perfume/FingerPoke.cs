using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Perfume
{
    /// <summary>
    /// The fingertip that presses buttons: the toolkit's Poke Interactor without its two ways of losing a touch, found at the
    /// Quest's 72 frames a second. It takes a touch only if the finger moves towards the button, and measures that over 20
    /// frames, so for 0.3 s after a jump (the hand was lost and found) or after a finger drew back, no touch counted; here
    /// the last frames decide (<see cref="FingertipSpeed"/>). And in the very plane of a button it sees no button and
    /// forgets the finger; here the tip is never exactly in it.
    /// </summary>
    public class FingerPoke : XRPokeInteractor
    {
        // The toolkit loses the button within about 0.01 mm of its face.
        const float k_Plane = 0.0001f;

        readonly FingertipSpeed m_Speed = new FingertipSpeed();
        // Made once: the model is filled every frame.
        Func<Vector3> m_TipBesideThePlane;

        protected override void Awake()
        {
            attachPointVelocityTracker = m_Speed;
            m_TipBesideThePlane = TipBesideThePlane;
            base.Awake();
        }

        protected override void OnEnable()
        {
            m_Speed.Forget();
            base.OnEnable();
        }

        public override void UpdateUIModel(ref TrackedDeviceModel model)
        {
            base.UpdateUIModel(ref model);
            // The model asks for the position again whenever it is needed, so it has to come from here. Not for a hand that
            // holds something: the toolkit has just switched its finger off, and this would switch it half on again, so
            // that a button the finger is in goes off when the hand lets go.
            if (model.interactionType == UIInteractionType.Poke && !HandHolds())
                model.positionProvider = m_TipBesideThePlane;
        }

        /// <summary>This hand's other interactor has something in its grip.</summary>
        bool HandHolds() => containingGroup != null && containingGroup.activeInteractor is IXRSelectInteractor other &&
            !ReferenceEquals(other, this) && other.hasSelection;

        Vector3 TipBesideThePlane()
        {
            var tip = GetAttachTransform(null).position;
            if (!TrackedDeviceGraphicRaycaster.TryGetPokeStateDataForInteractor(this, out var touch) || touch.target == null)
                return tip;
            var normal = -touch.target.forward;
            return Mathf.Abs(Vector3.Dot(tip - touch.target.position, normal)) < k_Plane ? tip + normal * (2f * k_Plane) : tip;
        }
    }

    /// <summary>The speed of a fingertip over its last few frames, in the space of the rig; a jump starts it afresh.</summary>
    public class FingertipSpeed : IAttachPointVelocityTracker
    {
        /// <summary>Faster than this (m/s) is no finger but a hand that was lost and found.</summary>
        public const float Jump = 5f;
        const int k_Frames = 4;

        readonly Vector3[] m_At = new Vector3[k_Frames];
        readonly float[] m_Time = new float[k_Frames];
        int m_Count;

        public void Forget() => m_Count = 0;

        public void UpdateAttachPointVelocityData(Transform tip) => Add(tip.position, Time.unscaledTime);

        public void UpdateAttachPointVelocityData(Transform tip, Transform rig) => Add(rig.InverseTransformPoint(tip.position), Time.unscaledTime);

        public void Add(Vector3 at, float time)
        {
            if (m_Count > 0)
            {
                var seconds = time - m_Time[m_Count - 1];
                if (seconds <= 0f)
                    return;
                if (Vector3.Distance(at, m_At[m_Count - 1]) > Jump * seconds)
                    m_Count = 0;
            }

            if (m_Count == k_Frames)
            {
                m_Count--;
                for (var i = 0; i < m_Count; i++)
                    (m_At[i], m_Time[i]) = (m_At[i + 1], m_Time[i + 1]);
            }

            (m_At[m_Count], m_Time[m_Count]) = (at, time);
            m_Count++;
        }

        public Vector3 GetAttachPointVelocity() =>
            m_Count < 2 ? Vector3.zero : (m_At[m_Count - 1] - m_At[0]) / (m_Time[m_Count - 1] - m_Time[0]);

        public Vector3 GetAttachPointAngularVelocity() => Vector3.zero;
    }
}
