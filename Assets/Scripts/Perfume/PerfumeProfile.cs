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

    /// <summary>One tone (top, heart or base) of a perfume's world: sky, sun, air, particles, sound and what appears.</summary>
    [Serializable]
    public class WorldLayer
    {
        public string label = "Top";

        [Header("Sky")]
        public Color skyTop = new Color(0.81f, 0.88f, 0.94f);
        public Color skyHorizon = new Color(0.93f, 0.92f, 0.9f);
        public Color skyGround = new Color(0.8f, 0.74f, 0.66f);
        [Range(0f, 1f)] public float stars;

        [Header("Sun")]
        public Color sunColor = Color.white;
        [Range(0f, 2f)] public float sunIntensity = 1f;
        [Tooltip("Degrees above the horizon.")] public float sunPitch = 45f;
        [Tooltip("Degrees around; 0 = in front of the start point.")] public float sunYaw;

        [Header("Air")]
        public Color ambientColor = new Color(0.6f, 0.62f, 0.66f);
        public Color fogColor = new Color(0.85f, 0.85f, 0.85f);
        [Tooltip("Linear fog: metres where it starts and where it is full.")] public float fogStart = 20f;
        public float fogEnd = 200f;

        [Header("Particles and sound")]
        public ParticlePreset particles = new ParticlePreset { rate = 0f };
        public AudioClip ambientClip;
        [Range(0f, 1f)] public float ambientVolume = 0.4f;
        public AudioClip sparkleClip;
        [Range(0f, 1f)] public float sparkleVolume = 0.2f;
        [Tooltip("Single sounds from around the visitor now and then (a raven, a bee), each kind with its own gaps.")] public DistantCalls[] calls = Array.Empty<DistantCalls>();

        [Tooltip("Spawn group in the world scene revealed when this layer starts (Top, Heart or Base).")]
        public string spawnGroup = "Top";
    }

    [Serializable]
    public class SpecRow
    {
        public string label;
        [TextArea] public string value;
    }

    /// <summary>Everything on the store-style spec card; the card is generated from this data.</summary>
    [Serializable]
    public class SpecCardData
    {
        public string brand = "";
        public string name = "";
        public string subtitle = "";
        public SpecRow[] rows = Array.Empty<SpecRow>();
        [TextArea(2, 6)] public string ingredients = "";
        public string footer = "";
    }

    /// <summary>
    /// What the world does when the visitor first picks up an ingredient from the still life (base notes step 3: the
    /// cedar). It is laid over every tone from then on, for the rest of the visit: colours multiply the tone's colours,
    /// numbers multiply its numbers, and the responses of several ingredients stack. Before the first pick-up the
    /// ingredient glows softly while its tone shows, as a hint that it can be taken.
    /// </summary>
    [Serializable]
    public class IngredientResponse
    {
        [Tooltip("The ingredient's name, as on its BaseIngredient (e.g. Cedar).")] public string name = "";

        [Header("Light")]
        [Tooltip("Multiplies the sun's colour; below 1 in red and above 1 in blue cools it.")] public Color sunTint = Color.white;
        [Tooltip("Multiplies the sun's intensity.")] public float sunIntensity = 1f;
        [Tooltip("Multiplies the ambient light, which is all that lights the shadows: darker means more contrast.")] public Color ambientTint = Color.white;

        [Header("Sky and fog")]
        [Tooltip("Multiplies the sky photo's colour: most of what the visitor sees.")] public Color skyTint = Color.white;
        [Tooltip("Multiplies the fog colour.")] public Color fogTint = Color.white;
        [Tooltip("Multiplies where the fog starts and where it is full: above 1 is clearer air.")] public float fogDistance = 1f;
        [Tooltip("Seconds to blend in after the first pick-up.")] public float blendSeconds = 2f;

        [Header("Tone (naseberry, 2026-12-21)")]
        [Tooltip("-1: once started it holds over every tone (the cedar). 0, 1 or 2: it shows only while that tone shows (0 top/dawn, 1 heart, 2 base), and comes back without its sound when the visitor returns to it.")]
        public int onlyInLayer = -1;
        [Tooltip("Seconds to fade out when its tone is left (only with onlyInLayer 0 to 2).")] public float fadeOutSeconds = 1f;

        [Header("Plants coming back to life (naseberry, 2026-12-21)")]
        [Tooltip("Metres from the standing spot: plants whose foot is within it take the tint, less and less from 40 % of it outwards. 0 for none.")] public float reviveRadius;
        [Tooltip("The colour the plants within reach turn towards (multiplies their colour).")] public Color reviveTint = Color.white;
        [Tooltip("How far they turn towards it, 0..1, at full blend.")] [Range(0f, 1f)] public float reviveAmount;
        [Tooltip("Saturation of the plants within reach at full blend, before the tint (1 = unchanged).")] public float reviveSaturation = 1f;

        [Header("Particles and sound")]
        [Tooltip("A few motes around the ingredient (at most 30 alive; emitHeight is above the ingredient). Rate 0 for none.")]
        public ParticlePreset particles = new ParticlePreset { rate = 0f };
        [Tooltip("Played once, at the first pick-up.")] public AudioClip sound;
        [Range(0f, 1f)] public float soundVolume = 0.35f;
        [Tooltip("A loop that plays from the ingredient while the response shows, its volume following the blend (the magnolia's pad).")]
        public AudioClip loopSound;
        [Range(0f, 1f)] public float loopVolume = 0.12f;
        [Tooltip("With onlyInLayer: once its tone is left the response is over for the visit (the magnolia), instead of returning.")]
        public bool endsWhenToneLeft;

        [Header("Card (shown beside the ingredient while a hand holds it, every pick-up)")]
        [Tooltip("The card's first line, e.g. CEDARWOOD. Empty: no card.")] public string cardTitle = "";
        [Tooltip("The card's second line, e.g. Base Note · Woody.")] public string cardSubtitle = "";
        [Tooltip("What the ingredient brings to this perfume, a sentence or two.")] [TextArea(2, 5)] public string cardBody = "";

        [Header("Follow-up card (once per visit, a while after the response starts; body only)")]
        [Tooltip("Text of a card that appears once a while after the response starts (the naseberry: look around). Empty: none.")]
        [TextArea(2, 5)] public string followUpBody = "";
        [Tooltip("Seconds after the response starts before it may appear.")] public float followUpDelay = 2.5f;
        [Tooltip("Seconds it stays before it hides itself.")] public float followUpSeconds = 7f;
        [Tooltip("Seconds after the response starts by which it appears even if a hand still holds the ingredient.")] public float followUpLatest = 10f;

        /// <summary>True when there is a card to show.</summary>
        public bool HasCard => !string.IsNullOrWhiteSpace(cardTitle) || !string.IsNullOrWhiteSpace(cardBody);

        [Header("Hint glow (before the first pick-up, while its tone shows)")]
        [ColorUsage(false, true)] public Color glowColor = new Color(0.1f, 0.065f, 0.025f);
        [Tooltip("Seconds per pulse.")] public float glowPeriod = 2f;
        [Tooltip("A soft halo round the glowing object, breathing with the glow (needs the object's Hint Halo, made by the builder); black: none.")]
        [ColorUsage(false, true)] public Color haloColor = Color.black;
    }

    /// <summary>A real-size ingredient on a coaster in front of the bottle, with its engraved label.</summary>
    [Serializable]
    public class IngredientDisplay
    {
        public GameObject prefab;
        public string name = "";
        [Tooltip("TOP, HEART or BASE.")] public string layer = "TOP";
        [Tooltip("Three or four words.")] public string description = "";
        [Tooltip("Its name in the session file when it is picked up, the same as in the world (e.g. Cedar for Cedarwood). Empty: the name above.")] public string logName = "";

        public string LogName => string.IsNullOrEmpty(logName) ? name : logName;
    }

    /// <summary>One perfume on the table: its notes, its world (or room mood) per tone, its bottle and its spec card.</summary>
    [CreateAssetMenu(menuName = "Perfume Tryout/Perfume Profile", fileName = "PerfumeProfile")]
    public class PerfumeProfile : ScriptableObject
    {
        public string displayName = "Perfume";
        [TextArea] public string tagline = "";

        [Header("Notes")]
        public string[] topNotes = Array.Empty<string>();
        public string[] heartNotes = Array.Empty<string>();
        public string[] baseNotes = Array.Empty<string>();

        [Header("Room mood per layer (fallback)")]
        [Tooltip("Used only when this perfume has no world scene, and for the colour pulse when spraying in the boutique.")]
        public MoodLayer top = new MoodLayer { label = "Top" };
        public MoodLayer heart = new MoodLayer { label = "Heart" };
        public MoodLayer @base = new MoodLayer { label = "Base" };

        [Header("World (leave the scene empty for a colour-only mood)")]
        [Tooltip("Scene path of this perfume's world, loaded additively when the visitor presses Enter.")]
        public string worldScenePath = "";
        public WorldLayer[] worldLayers = { new WorldLayer { label = "Top" }, new WorldLayer { label = "Heart", spawnGroup = "Heart" }, new WorldLayer { label = "Base", spawnGroup = "Base" } };

        [Header("Footsteps in the world")]
        [Tooltip("One entry per kind of ground, in the order of the world's ground map; the first is used where there is no map. Empty: silent steps.")]
        public StepSurface[] stepSurfaces = Array.Empty<StepSurface>();

        [Header("Display")]
        public GameObject bottlePrefab;
        public IngredientDisplay[] ingredients = Array.Empty<IngredientDisplay>();
        public SpecCardData specCard = new SpecCardData();

        [Header("Ingredients to pick up in the world")]
        [Tooltip("What the world does when the visitor first picks up each ingredient (base notes step 3).")]
        public IngredientResponse[] ingredientResponses = Array.Empty<IngredientResponse>();
        [Tooltip("Show the white box behind the bottle on the table.")] public bool showBox;

        [Header("Spray hints in the world")]
        [Tooltip("The card while the bottle is held in the world with its cap on (2026-12-21); it hides when the cap is off or the bottle is let go. Empty: the world's built-in words.")]
        [TextArea(1, 3)] public string capHintText = DefaultCapHint;

        /// <summary>The cap card's words unless a profile says otherwise: the spray flow keeps the bottle in the hand.</summary>
        public const string DefaultCapHint = "Remove the cap.";

        public bool HasWorld => !string.IsNullOrEmpty(worldScenePath);

        public WorldLayer World(int index) => worldLayers != null && worldLayers.Length > 0 ? worldLayers[Mathf.Clamp(index, 0, worldLayers.Length - 1)] : null;

        /// <summary>The response for the ingredient named <paramref name="ingredient"/>, or null.</summary>
        public IngredientResponse Response(string ingredient)
        {
            if (ingredientResponses == null)
                return null;
            foreach (var r in ingredientResponses)
            {
                if (r != null && r.name == ingredient)
                    return r;
            }

            return null;
        }

        public MoodLayer Layer(int index) => index switch { 0 => top, 1 => heart, _ => @base };

        public string[] Notes(int index) => index switch { 0 => topNotes, 1 => heartNotes, _ => baseNotes };

        public static string LayerName(int index) => index switch { 0 => "Top", 1 => "Heart", _ => "Base" };
    }
}
