using UnityEngine;

namespace Perfume
{
    /// <summary>The short click of every button (Phase 6.3), heard from the button that was pressed. One in Core.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class ButtonClick : MonoBehaviour
    {
        AudioSource m_Audio;

        void Awake() => m_Audio = GetComponent<AudioSource>();

        void OnEnable() => FingerButton.Pressed += Play;

        void OnDisable() => FingerButton.Pressed -= Play;

        void Play(FingerButton button)
        {
            transform.position = button.transform.position;
            m_Audio.Play();
        }
    }
}
