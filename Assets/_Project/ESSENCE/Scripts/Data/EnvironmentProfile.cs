using UnityEngine;

namespace Essence
{
    /// <summary>
    /// Look and sound of one presentation space (a fragrance world, the atelier, or the neutral studio).
    /// These are artistic interpretations of a fragrance's character, not a simulation of its smell.
    /// </summary>
    [CreateAssetMenu(menuName = "ESSENCE/Environment Profile", fileName = "Environment")]
    public class EnvironmentProfile : ScriptableObject
    {
        [Tooltip("Stable identifier written to the study logs.")]
        public string id;
        public string displayName;
        [Tooltip("Three words shown under the world name, e.g. 'Fresh · Energetic · Uplifting'.")]
        public string mood;
        [TextArea, Tooltip("First sentence of the fragrance story when this world is the perfume's world.")]
        public string storyOpening;
        [Tooltip("True for spaces that are never chosen as a perfume's world (atelier, neutral studio).")]
        public bool isNeutral;

        [Header("Sky and light")]
        public Material skybox;
        public Color sunColor = Color.white;
        public float sunIntensity = 1f;
        public Vector3 sunEuler = new Vector3(50f, -30f, 0f);
        public Color ambientSky = Color.gray;
        public Color ambientEquator = Color.gray;
        public Color ambientGround = Color.gray;

        [Header("Atmosphere")]
        public bool fog = true;
        public Color fogColor = Color.gray;
        [Tooltip("Exponential-squared fog density. 0.01 is light haze, 0.04 is thick mist.")]
        public float fogDensity = 0.01f;

        [Header("Sound")]
        public AudioClip ambience;
        [Range(0f, 1f)] public float ambienceVolume = 0.5f;
    }
}
