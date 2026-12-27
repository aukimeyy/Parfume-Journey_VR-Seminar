using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Perfume
{
    /// <summary>
    /// A button for the tip of an index finger (Phase 6.3), the same on every panel: a touch counts when the tip arrives,
    /// and for 0.25 s after it no button counts another one (a bounce, or the next page appearing under it). The same button
    /// counts the same finger again once it was 12 mm away, or 5 mm for a tenth of a second (people who tap quickly come back
    /// only a little), so a resting finger that trembles presses once. The press stays visible for a moment, because a touch is over in one frame. <see cref="ButtonClick"/> makes its sound.
    /// </summary>
    public class FingerButton : Button
    {
        /// <summary>Seconds after a press in which no button takes another.</summary>
        public const float BlockSeconds = 0.25f;

        /// <summary>So far (m) the fingertip must have gone from a button before it can press it again.</summary>
        public const float LeaveDistance = 0.012f;

        /// <summary>...or so far, if it stays there for <see cref="OutSeconds"/>: a quick tap, not a tremble.</summary>
        public const float OutDistance = 0.005f;
        public const float OutSeconds = 0.1f;

        const float k_ShowSeconds = 0.18f;
        static float s_LastPress = float.NegativeInfinity;

        /// <summary>Any button was pressed (the ones that can be pressed now, not a locked one).</summary>
        public static event Action<FingerButton> Pressed;

        Coroutine m_Show;
        Coroutine m_Leave;
        XRPokeInteractor m_Finger;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            s_LastPress = float.NegativeInfinity;
            Pressed = null;
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (!IsActive() || !IsInteractable() || Time.unscaledTime - s_LastPress < BlockSeconds)
                return;
            var finger = eventData is TrackedDeviceEventData tracked ? tracked.interactor as XRPokeInteractor : null;
            if (finger != null && finger == m_Finger)
                return;
            s_LastPress = Time.unscaledTime;
            Pressed?.Invoke(this);
            base.OnPointerClick(eventData);
            // The press may have closed this page.
            if (!isActiveAndEnabled)
                return;
            if (m_Show != null)
                StopCoroutine(m_Show);
            m_Show = StartCoroutine(ShowPress());
            if (m_Leave != null)
                StopCoroutine(m_Leave);
            m_Finger = finger;
            m_Leave = finger != null ? StartCoroutine(UntilTheFingerLeaves()) : null;
        }

        IEnumerator UntilTheFingerLeaves()
        {
            for (var outside = 0f; m_Finger != null && m_Finger.isActiveAndEnabled && outside < OutSeconds;)
            {
                var away = Away(m_Finger.GetAttachTransform(null).position);
                if (away >= LeaveDistance)
                    break;
                outside = away >= OutDistance ? outside + Time.unscaledDeltaTime : 0f;
                yield return null;
            }

            m_Finger = null;
            m_Leave = null;
        }

        /// <summary>From the button's face to a point in front of it or beside it (m); behind the face is not away.</summary>
        float Away(Vector3 point)
        {
            var rect = (RectTransform)transform;
            var local = rect.InverseTransformPoint(point);
            var nearest = new Vector3(Mathf.Clamp(local.x, rect.rect.xMin, rect.rect.xMax), Mathf.Clamp(local.y, rect.rect.yMin, rect.rect.yMax), Mathf.Max(0f, local.z));
            return Vector3.Distance(point, rect.TransformPoint(nearest));
        }

        protected override void OnDisable()
        {
            m_Show = null;
            m_Leave = null;
            m_Finger = null;
            base.OnDisable();
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (m_Show == null || state == SelectionState.Disabled)
                base.DoStateTransition(state, instant);
        }

        IEnumerator ShowPress()
        {
            base.DoStateTransition(SelectionState.Pressed, true);
            yield return new WaitForSecondsRealtime(k_ShowSeconds);
            m_Show = null;
            DoStateTransition(currentSelectionState, false);
        }
    }
}
