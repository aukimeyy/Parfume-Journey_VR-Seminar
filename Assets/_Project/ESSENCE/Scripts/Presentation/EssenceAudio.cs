using UnityEngine;

namespace Essence
{
    /// <summary>One place for the short feedback sounds, so every button and event sounds consistent.</summary>
    public class EssenceAudio : MonoBehaviour
    {
        [SerializeField] AudioSource m_Source;

        public AudioClip click;
        public AudioClip noteSelect;
        public AudioClip noteClear;
        public AudioClip invalid;
        public AudioClip bottleGrab;
        public AudioClip perfumeCreated;
        public AudioClip portalReady;
        public AudioClip transition;
        public AudioClip complete;

        /// <summary>Plays a non-spatial feedback sound. Missing clips are ignored.</summary>
        public void Play(AudioClip clip, float volume = 1f)
        {
            if (clip != null && m_Source != null)
                m_Source.PlayOneShot(clip, volume);
        }

        /// <summary>Plays a sound at a place in the room (e.g. at a vial).</summary>
        public void PlayAt(AudioClip clip, Vector3 position, float volume = 1f)
        {
            if (clip != null)
                AudioSource.PlayClipAtPoint(clip, position, volume);
        }

        /// <summary>Wired to every UI button.</summary>
        public void PlayClick() => Play(click, 0.8f);
    }
}
