using System.Collections.Generic;
using System.Linq;
using Perfume;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Perfume data. Byredo Mojave Ghost (EDP 100 ml) is reproduced as an academic study stimulus only.
/// The earlier fictional perfumes were removed on 2026-12-08 (see git history). Creating keeps Inspector
/// edits; "Reset" rewrites the defaults.
/// </summary>
public static partial class PerfumeSetup
{
    public const string ProfilesFolder = Root + "/Profiles";
    public const string ShelfPath = ProfilesFolder + "/PerfumeShelf.asset";
    public const string MojaveProfilePath = ProfilesFolder + "/MojaveGhost.asset";
    public const string WorldsFolder = "Assets/Scenes/Worlds";
    public const string MojaveWorldPath = WorldsFolder + "/MojaveGhost_World.unity";
    public const string TemplateWorldPath = WorldsFolder + "/PerfumeWorld_Template.unity";

    [MenuItem(k_Menu + "3 Create Perfume Profiles", priority = 30)]
    public static void CreateProfiles() => WriteProfiles(overwrite: false);

    [MenuItem(k_Menu + "3b Reset Perfume Profiles to Defaults", priority = 31)]
    public static void ResetProfiles() => WriteProfiles(overwrite: true);

    public static PerfumeShelf LoadShelf() => AssetDatabase.LoadAssetAtPath<PerfumeShelf>(ShelfPath);

    /// <summary>The perfumes on the table, in order.</summary>
    public static List<PerfumeProfile> LoadProfiles()
    {
        var shelf = LoadShelf();
        return shelf == null ? new List<PerfumeProfile>() : shelf.profiles.Where(p => p != null).ToList();
    }

    static void WriteProfiles(bool overwrite)
    {
        EnsureFolder(ProfilesFolder);
        var profile = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(MojaveProfilePath);
        if (profile == null || overwrite)
        {
            var fresh = MojaveGhost();
            profile = SaveAsset(fresh, MojaveProfilePath);
            Note("Profile Mojave Ghost", "set", MojaveProfilePath);
        }
        else
        {
            Note("Profile Mojave Ghost", "already set", MojaveProfilePath + " (kept your edits)");
        }

        var shelf = LoadShelf();
        if (shelf == null)
        {
            shelf = ScriptableObject.CreateInstance<PerfumeShelf>();
            shelf.profiles = new[] { profile };
            AssetDatabase.CreateAsset(shelf, ShelfPath);
            Note("Perfume shelf", "set", "Mojave Ghost");
        }
        else if (!shelf.profiles.Contains(profile))
        {
            shelf.profiles = shelf.profiles.Where(p => p != null).Append(profile).ToArray();
            EditorUtility.SetDirty(shelf);
            Note("Perfume shelf", "set", "added Mojave Ghost");
        }
        else
        {
            Note("Perfume shelf", "already set", string.Join(", ", shelf.profiles.Where(p => p != null).Select(p => p.displayName)));
        }

        AssetDatabase.SaveAssets();
        Summary("Profiles");
    }

    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{k_Audio}/{name}.wav");

    static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

    static Color C(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);

    static PerfumeProfile MojaveGhost()
    {
        var p = ScriptableObject.CreateInstance<PerfumeProfile>();
        p.name = "MojaveGhost";
        p.displayName = "Mojave Ghost";
        p.tagline = "The ghost flower, a rare bloom of the Mojave Desert.";
        p.topNotes = new[] { "Ambrette", "Jamaican Nesberry" };
        p.heartNotes = new[] { "Violet", "Magnolia", "Sandalwood" };
        p.baseNotes = new[] { "Chantilly Musk", "Crisp Amber", "Cedarwood" };
        p.worldScenePath = MojaveWorldPath;
        p.showBox = false;

        // Entrance moods are only used for perfumes without a world; keep them neutral here.
        var neutral = NeutralLayer();
        p.top = neutral;
        p.heart = neutral;
        p.@base = neutral;

        p.worldLayers = new[]
        {
            // Dawn: ghost flowers open, nesberries on a flat stone, ambrette pods; low pink musky haze.
            new WorldLayer
            {
                label = "Top", spawnGroup = "Top",
                skyTop = Hex("#F6D7C3"), skyHorizon = Hex("#F3B9A0"), skyGround = Hex("#C9A28C"), stars = 0f,
                sunColor = C(1f, 0.74f, 0.55f), sunIntensity = 0.75f, sunPitch = 8f, sunYaw = 55f,
                ambientColor = C(0.6f, 0.62f, 0.72f), fogColor = C(0.95f, 0.78f, 0.7f), fogStart = 12f, fogEnd = 150f,
                particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 0.84f, 0.88f, 0.28f), speed = 0.05f, size = 0.14f, rate = 9f, lifetime = 16f, direction = new Vector3(1f, 0.05f, 0.3f), spread = 0.03f, emitHeight = 0.35f },
                ambientClip = Clip("Mojave_Dawn"), ambientVolume = 0.42f, sparkleClip = Clip("Mojave_Birds"), sparkleVolume = 0.22f,
            },
            // Midday (soft): violets and a magnolia branch among the ghost flowers, a sandalwood log by the rock.
            new WorldLayer
            {
                label = "Heart", spawnGroup = "Heart",
                skyTop = Hex("#CFE0F0"), skyHorizon = C(0.93f, 0.93f, 0.91f), skyGround = C(0.86f, 0.8f, 0.72f), stars = 0f,
                sunColor = C(1f, 0.96f, 0.86f), sunIntensity = 1f, sunPitch = 55f, sunYaw = 15f,
                ambientColor = C(0.7f, 0.72f, 0.76f), fogColor = C(0.88f, 0.9f, 0.92f), fogStart = 30f, fogEnd = 220f,
                particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(0.96f, 0.93f, 1f, 0.7f), speed = 0.04f, size = 0.012f, rate = 26f, lifetime = 9f, direction = new Vector3(0.3f, 1f, 0.2f), spread = 0.03f, emitHeight = 1.3f },
                ambientClip = Clip("Mojave_Midday"), ambientVolume = 0.4f, sparkleClip = Clip("Mojave_Bees"), sparkleVolume = 0.16f,
            },
            // Sunset into dusk: a small cedar and cedar logs, warm glow, first stars; slow amber embers.
            new WorldLayer
            {
                label = "Base", spawnGroup = "Base",
                skyTop = Hex("#7A5A8C"), skyHorizon = Hex("#F2A35E"), skyGround = C(0.36f, 0.26f, 0.26f), stars = 0.75f,
                sunColor = C(1f, 0.55f, 0.25f), sunIntensity = 0.7f, sunPitch = 3f, sunYaw = -55f,
                ambientColor = C(0.46f, 0.38f, 0.46f), fogColor = C(0.78f, 0.52f, 0.42f), fogStart = 10f, fogEnd = 140f,
                particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 0.6f, 0.25f), speed = 0.1f, size = 0.016f, rate = 18f, lifetime = 11f, direction = new Vector3(0.1f, 1f, -0.1f), spread = 0.04f, emitHeight = 0.3f },
                ambientClip = Clip("Mojave_Dusk"), ambientVolume = 0.48f, sparkleClip = Clip("Mojave_Crickets"), sparkleVolume = 0.2f,
            },
        };

        p.ingredients = new[]
        {
            new IngredientDisplay { name = "Jamaican Nesberry", layer = "TOP", description = "ripe, honeyed, caramel fruit" },
            new IngredientDisplay { name = "Violet", layer = "HEART", description = "powdery, soft, green" },
            new IngredientDisplay { name = "Magnolia", layer = "HEART", description = "creamy, airy, lemony" },
            new IngredientDisplay { name = "Cedarwood", layer = "BASE", description = "dry, warm, pencil wood" },
        };

        p.specCard = new SpecCardData
        {
            brand = "BYREDO",
            name = "MOJAVE GHOST",
            subtitle = "Eau de Parfum · 100 ml",
            rows = new[]
            {
                new SpecRow { label = "Fragrance family", value = "Woody · floral · musky, unisex" },
                new SpecRow { label = "Launched", value = "2014 · <b>Perfumer:</b> Jérôme Epinette" },
                new SpecRow { label = "Inspiration", value = "The ghost flower, a rare bloom of the Mojave Desert" },
                new SpecRow { label = "Top notes", value = "Ambrette, Jamaican Nesberry" },
                new SpecRow { label = "Heart notes", value = "Violet, Magnolia, Sandalwood" },
                new SpecRow { label = "Base notes", value = "Chantilly Musk, Crisp Amber, Cedarwood" },
                new SpecRow { label = "Intensity", value = "Medium · <b>Sizes:</b> 50 ml, 100 ml" },
            },
            ingredients = "Alcohol, Parfum (Fragrance), Aqua (Water), Butyl Methoxydibenzoylmethane, Ethylhexyl Methoxycinnamate, Alpha-Isomethyl Ionone, Farnesol, Cinnamal, BHT.",
            footer = EnterFooter,
        };
        return p;
    }

    public const string EnterFooter = "Pick up the bottle and press Enter to step into its world.";

    /// <summary>The entrance at rest: warm off-white boutique, soft even light, a faint room tone, no motes.</summary>
    public static MoodLayer NeutralLayer() => new MoodLayer
    {
        label = "Neutral",
        primaryColor = Hex("#E9E4DC"), secondaryColor = Hex("#CFC8BD"), ambientColor = C(0.62f, 0.6f, 0.57f),
        lightColor = C(1f, 0.97f, 0.92f), lightIntensity = 0.7f,
        fogColor = C(0.86f, 0.84f, 0.8f), fogDensity = 0.004f,
        wallEmission = C(0.05f, 0.048f, 0.045f), surfaceSmoothness = 0.15f,
        particles = new ParticlePreset { rate = 0f },
        ambientClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{k_Audio}/RoomTone.wav"), ambientVolume = 0.18f,
    };
}
