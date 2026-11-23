using System;
using UnityEngine;

namespace Perfume
{
    public enum ParticleShape
    {
        /// <summary>Small round points: fizz, sparkles, embers.</summary>
        Dot,
        /// <summary>Soft petal shapes that tumble.</summary>
        Petal,
    }

    /// <summary>How one mood fills the room with particles. Keep rate × lifetime under 250.</summary>
    [Serializable]
    public class ParticlePreset
    {
        public ParticleShape shape = ParticleShape.Dot;
        public Color color = Color.white;
        [Tooltip("Metres per second along the direction.")] public float speed = 0.2f;
        [Tooltip("Particle size in metres.")] public float size = 0.02f;
        [Tooltip("Particles per second; 0 switches them off.")] public float rate = 20f;
        [Tooltip("Seconds each particle lives.")] public float lifetime = 6f;
        public Vector3 direction = Vector3.up;
        [Tooltip("Random spread added to the direction, in metres per second.")] public float spread = 0.05f;
        [Tooltip("Where they start: floor, mid-air or ceiling height.")] public float emitHeight = 1.4f;
        [Tooltip("Degrees per second of tumbling.")] public float spin = 0f;
    }

    /// <summary>One state of the room: the look, light, air, particles and sound of one scent layer.</summary>
    [Serializable]
    public class MoodLayer
    {
        public string label = "Neutral";

        [Header("Colour")]
        [Tooltip("Walls.")] public Color primaryColor = new Color(0.55f, 0.53f, 0.5f);
        [Tooltip("Floor and accents; also the colour the room pulses towards when you spray.")] public Color secondaryColor = new Color(0.42f, 0.4f, 0.38f);
        [Tooltip("Ambient light and the ceiling.")] public Color ambientColor = new Color(0.45f, 0.44f, 0.42f);

        [Header("Light")]
        public Color lightColor = new Color(1f, 0.96f, 0.9f);
        [Range(0f, 2f)] public float lightIntensity = 0.8f;

        [Header("Air")]
        public Color fogColor = new Color(0.5f, 0.49f, 0.47f);
        [Range(0f, 0.2f)] public float fogDensity = 0.02f;

        [Header("Surfaces")]
        [Tooltip("Glow of the walls, so the colour reads even in dim light. Keep it low (no flashing).")] public Color wallEmission = new Color(0.03f, 0.03f, 0.03f);
        [Range(0f, 1f)] public float surfaceSmoothness = 0.25f;

        [Header("Particles")]
        public ParticlePreset particles = new ParticlePreset { rate = 0f };

        [Header("Sound")]
        public AudioClip ambientClip;
        [Range(0f, 1f)] public float ambientVolume = 0.35f;
        [Tooltip("Optional second loop on top (chimes, crackle).")] public AudioClip sparkleClip;
        [Range(0f, 1f)] public float sparkleVolume = 0.2f;
    }

    [Serializable]
    public struct LayerTimes
    {
        [Tooltip("Seconds of holding before the heart notes.")] public float heartAfter;
        [Tooltip("Seconds of holding before the base notes.")] public float baseAfter;

        public static LayerTimes Default => new LayerTimes { heartAfter = 8f, baseAfter = 20f };
    }

    /// <summary>A fictional perfume: its notes, how long each layer lasts and the room mood of each layer.</summary>
    [CreateAssetMenu(menuName = "Perfume Tryout/Perfume Profile", fileName = "PerfumeProfile")]
    public class PerfumeProfile : ScriptableObject
    {
        public string displayName = "Perfume";
        [TextArea] public string tagline = "";

        [Header("Notes")]
        public string[] topNotes = Array.Empty<string>();
        public string[] heartNotes = Array.Empty<string>();
        public string[] baseNotes = Array.Empty<string>();
        public LayerTimes layerTimes = LayerTimes.Default;

        [Header("Mood per layer")]
        public MoodLayer top = new MoodLayer { label = "Top" };
        public MoodLayer heart = new MoodLayer { label = "Heart" };
        public MoodLayer @base = new MoodLayer { label = "Base" };

        public MoodLayer Layer(int index) => index switch { 0 => top, 1 => heart, _ => @base };

        public string[] Notes(int index) => index switch { 0 => topNotes, 1 => heartNotes, _ => baseNotes };

        public static string LayerName(int index) => index switch { 0 => "Top", 1 => "Heart", _ => "Base" };
    }
}
