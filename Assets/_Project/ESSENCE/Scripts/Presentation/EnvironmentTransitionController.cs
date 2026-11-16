using System;
using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Essence
{
    /// <summary>
    /// Moves the visitor between places without any visible motion: fade to dark, teleport through the
    /// rig's own Teleportation Provider, fade back in. The tracked head pose is never animated.
    /// </summary>
    public class EnvironmentTransitionController : MonoBehaviour
    {
        [SerializeField] ScreenFader m_Fader;
        [SerializeField] TeleportationProvider m_TeleportationProvider;
        [SerializeField] XROrigin m_Origin;
        [SerializeField] EssenceAudio m_Audio;
        [SerializeField] float m_FadeSeconds = 0.45f;

        public bool IsRunning { get; private set; }

        /// <summary>
        /// Runs a transition to <paramref name="destination"/>. <paramref name="whileDark"/> is called
        /// when the view is fully dark (swap the environment there); <paramref name="done"/> after fade-in.
        /// </summary>
        public bool Run(Transform destination, Action whileDark, Action done = null)
        {
            if (IsRunning || !isActiveAndEnabled)
                return false;

            StartCoroutine(Transition(destination, whileDark, done));
            return true;
        }

        IEnumerator Transition(Transform destination, Action whileDark, Action done)
        {
            IsRunning = true;
            if (m_Audio != null)
                m_Audio.Play(m_Audio.transition, 0.7f);
            if (m_Fader != null)
                yield return m_Fader.Fade(1f, m_FadeSeconds);

            try
            {
                whileDark?.Invoke();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            if (destination != null)
                Teleport(destination);

            // Give the locomotion system and the newly enabled objects two frames before showing them.
            yield return null;
            yield return null;

            if (m_Fader != null)
                yield return m_Fader.Fade(0f, m_FadeSeconds);
            IsRunning = false;
            done?.Invoke();
        }

        void Teleport(Transform destination)
        {
            var request = new TeleportRequest
            {
                destinationPosition = destination.position,
                destinationRotation = destination.rotation,
                matchOrientation = MatchOrientation.TargetUpAndForward,
                requestTime = Time.time,
            };

            if (m_TeleportationProvider != null && m_TeleportationProvider.isActiveAndEnabled && m_TeleportationProvider.QueueTeleportRequest(request))
                return;

            // Fallback when the provider is missing: place the rig so the head ends up above the destination.
            if (m_Origin == null || m_Origin.Camera == null)
                return;

            var head = m_Origin.Camera.transform.position;
            var rig = m_Origin.transform;
            rig.position += destination.position - new Vector3(head.x, rig.position.y, head.z);
        }
    }
}
