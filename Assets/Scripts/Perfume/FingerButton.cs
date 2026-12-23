using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Perfume
{
    /// <summary>
    /// A button for the tip of an index finger (Phase 6.3), the same on every panel: a touch counts when the tip arrives,
    /// and for 0.25 s after it no button counts another one (a trembling finger, or the next page appearing under it). The
    /// press stays visible for a moment, because a touch is over in one frame. <see cref="ButtonClick"/> makes its sound.
    /// </summary>
    public class FingerButton : Button
    {
        /// <summary>Seconds after a press in which no button takes another.</summary>
        public const float BlockSeconds = 0.25f;

        const float k_ShowSeconds = 0.18f;
        static float s_LastPress = float.NegativeInfinity;

        /// <summary>Any button was pressed (the ones that can be pressed now, not a locked one).</summary>
        public static event Action<FingerButton> Pressed;

        Coroutine m_Show;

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
            s_LastPress = Time.unscaledTime;
            Pressed?.Invoke(this);
            base.OnPointerClick(eventData);
            // The press may have closed this page.
            if (!isActiveAndEnabled)
                return;
            if (m_Show != null)
                StopCoroutine(m_Show);
            m_Show = StartCoroutine(ShowPress());
        }

        protected override void OnDisable()
        {
            m_Show = null;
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
