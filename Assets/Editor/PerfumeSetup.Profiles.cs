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

    [MenuItem(k_Menu + "3c Reset Mojave Ghost Tones (sky, sun, air)", priority = 32)]
    public static void ResetMojaveTones()
    {
        var profile = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(MojaveProfilePath);
        profile.worldLayers = MojaveTones();
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Note("Mojave Ghost tones", "set", "dawn, midday, sunset");
        Summary("Mojave Ghost tones");
    }

    /// <summary>Puts the default notes, ingredient names and spec card back on the Mojave Ghost profile, keeping its models and tones.</summary>
    [MenuItem(k_Menu + "3d Update Mojave Ghost Notes", priority = 33)]
    public static void UpdateMojaveNotes()
    {
        var profile = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(MojaveProfilePath);
        var fresh = MojaveGhost();
        profile.topNotes = fresh.topNotes;
        profile.heartNotes = fresh.heartNotes;
        profile.baseNotes = fresh.baseNotes;
        for (var i = 0; i < fresh.ingredients.Length && i < profile.ingredients.Length; i++)
            fresh.ingredients[i].prefab = profile.ingredients[i].prefab;
        profile.ingredients = fresh.ingredients;
        profile.specCard = fresh.specCard;
        Object.DestroyImmediate(fresh);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Note("Mojave Ghost notes", "set", "top, heart, base, ingredients, spec card");
        Summary("Mojave Ghost notes");
    }

    /// <summary>
    /// Dawn, midday and sunset. Sun heights and the fog (the colour of each photographed sky at the horizon) match
    /// the skies made by Tools/Blender/build_mojave_sky.py. The visitor looks north: the sun rises on their right, stands behind them at
    /// midday and sets on their left, so the mountains ahead catch the light. The baked shadows use these
    /// directions: after changing a sun, run "5a Build Mojave Ghost World".
    /// </summary>
    static WorldLayer[] MojaveTones() => new[]
    {
        new WorldLayer
        {
            label = "Top", spawnGroup = "Top",
            skyTop = Hex("#5C7CA6"), skyHorizon = Hex("#D9B7B4"), skyGround = Hex("#8F8480"), stars = 0f,
            sunColor = C(1f, 0.62f, 0.5f), sunIntensity = 1.05f, sunPitch = 6f, sunYaw = 122f,
            ambientColor = C(0.42f, 0.49f, 0.63f), fogColor = C(0.74f, 0.65f, 0.68f).gamma, fogStart = 15f, fogEnd = 2600f,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 0.86f, 0.76f, 0.22f), speed = 0.05f, size = 0.056f, rate = 5.5f, lifetime = 16f, direction = new Vector3(1f, 0.05f, 0.3f), spread = 0.03f, emitHeight = 0.35f },
            ambientClip = Clip("Mojave_Dawn"), ambientVolume = 0.42f, sparkleClip = Clip("Mojave_Birds"), sparkleVolume = 0.22f,
        },
        new WorldLayer
        {
            label = "Heart", spawnGroup = "Heart",
            skyTop = Hex("#2F62B4"), skyHorizon = Hex("#B4D0E6"), skyGround = Hex("#B3A693"), stars = 0f,
            sunColor = C(1f, 0.96f, 0.88f), sunIntensity = 1.2f, sunPitch = 47f, sunYaw = 200f,
            ambientColor = C(0.5f, 0.56f, 0.66f), fogColor = C(0.73f, 0.81f, 0.84f).gamma, fogStart = 60f, fogEnd = 3800f,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 0.93f, 0.8f, 0.45f), speed = 0.04f, size = 0.006f, rate = 15f, lifetime = 9f, direction = new Vector3(0.3f, 1f, 0.2f), spread = 0.03f, emitHeight = 1.3f },
            ambientClip = Clip("Mojave_Midday"), ambientVolume = 0.4f, sparkleClip = Clip("Mojave_Bees"), sparkleVolume = 0.16f,
        },
        new WorldLayer
        {
            label = "Base", spawnGroup = "Base",
            skyTop = Hex("#4D6096"), skyHorizon = Hex("#F2A968"), skyGround = Hex("#6E5750"), stars = 0f,
            sunColor = C(1f, 0.64f, 0.36f), sunIntensity = 1.35f, sunPitch = 13f, sunYaw = -70f,
            ambientColor = C(0.42f, 0.42f, 0.52f), fogColor = C(0.84f, 0.72f, 0.53f).gamma, fogStart = 25f, fogEnd = 2600f,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 0.66f, 0.34f, 0.6f), speed = 0.1f, size = 0.0065f, rate = 11f, lifetime = 11f, direction = new Vector3(0.1f, 1f, -0.1f), spread = 0.04f, emitHeight = 0.3f },
            ambientClip = Clip("Mojave_Dusk"), ambientVolume = 0.48f, sparkleClip = Clip("Mojave_Crickets"), sparkleVolume = 0.2f,
        },
    };

    static PerfumeProfile MojaveGhost()
    {
        var p = ScriptableObject.CreateInstance<PerfumeProfile>();
        p.name = "MojaveGhost";
        p.displayName = "Mojave Ghost";
        p.tagline = "The ghost flower, a rare bloom of the Mojave Desert.";
        // The notes as the study gives them (Phase 2 brief), also on the panels and the spec card.
        p.topNotes = new[] { "Ambrette", "Naseberry" };
        p.heartNotes = new[] { "Magnolia", "Sandalwood", "Violet" };
        p.baseNotes = new[] { "Cedarwood", "Musk", "Vetiver" };
        p.worldScenePath = MojaveWorldPath;
        p.showBox = false;

        // Entrance moods are only used for perfumes without a world; keep them neutral here.
        var neutral = NeutralLayer();
        p.top = neutral;
        p.heart = neutral;
        p.@base = neutral;

        p.worldLayers = MojaveTones();

        p.ingredients = new[]
        {
            new IngredientDisplay { name = "Naseberry", layer = "TOP", description = "ripe, honeyed, caramel fruit" },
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
                new SpecRow { label = "Top notes", value = "Ambrette, Naseberry" },
                new SpecRow { label = "Heart notes", value = "Magnolia, Sandalwood, Violet" },
                new SpecRow { label = "Base notes", value = "Cedarwood, Musk, Vetiver" },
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
