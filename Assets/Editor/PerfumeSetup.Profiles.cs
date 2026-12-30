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

    // Phase 5.6, the same in every world: wind quiet, steps just audible over it, an ingredient's sound clearly on top.
    // The files are matched in loudness (beds -26 LUFS, steps -30 LUFS short-term), so these volumes are all there is to set.
    const float k_WindVolume = 0.4f, k_StepVolume = 0.35f;

    /// <summary>Numbered recordings of the Mojave: 1 or 01 up to <paramref name="count"/>.</summary>
    static AudioClip[] Clips(string name, int count, string digits = "0") =>
        Enumerable.Range(1, count).Select(i => Clip($"Mojave/{name}_{i.ToString(digits)}")).Where(c => c != null).ToArray();

    /// <summary>Kinds of ground in the Mojave, in the order of its ground map (GroundKinds).</summary>
    static StepSurface[] MojaveSteps() => new[]
    {
        new StepSurface { name = "Sand", clips = Clips("Step_Sand", 10, "00"), volume = k_StepVolume },
        new StepSurface { name = "Gravel", clips = Clips("Step_Gravel", 12, "00"), volume = k_StepVolume },
    };

    // True: the computer-made sounds from before Phase 5.6 and silent steps. Then run menu 3c.
    static readonly bool s_OldMojaveSounds = false;

    static void SetMojaveSounds(PerfumeProfile profile)
    {
        var tones = MojaveTones();
        profile.stepSurfaces = s_OldMojaveSounds ? new StepSurface[0] : MojaveSteps();
        if (s_OldMojaveSounds)
        {
            var old = new[] { ("Mojave_Dawn", 0.42f, "Mojave_Birds", 0.22f), ("Mojave_Midday", 0.4f, "Mojave_Bees", 0.16f), ("Mojave_Dusk", 0.48f, "Mojave_Crickets", 0.2f) };
            for (var i = 0; i < tones.Length; i++)
            {
                (tones[i].ambientClip, tones[i].ambientVolume, tones[i].sparkleClip, tones[i].sparkleVolume) = (Clip(old[i].Item1), old[i].Item2, Clip(old[i].Item3), old[i].Item4);
                tones[i].calls = new DistantCalls[0];
            }
        }

        profile.worldLayers = tones;
    }

    /// <summary>Long beds stay compressed in memory; short sounds are ready to play at once.</summary>
    static void ImportMojaveSounds() => ImportWorldSounds("Mojave");

    static void ImportWorldSounds(string folder)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { $"{k_Audio}/{folder}" }))
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            var bed = importer.assetPath.Contains("_Bed_");
            var settings = importer.defaultSampleSettings;
            settings.loadType = bed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = bed ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = 0.6f;
            settings.preloadAudioData = true;
            if (settings.Equals(importer.defaultSampleSettings) && importer.loadInBackground == bed)
                continue;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = bed;
            importer.SaveAndReimport();
        }
    }

    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{k_Audio}/{name}.wav");

    static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

    static Color C(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);

    [MenuItem(k_Menu + "3c Reset Mojave Ghost Tones (sky, sun, air)", priority = 32)]
    public static void ResetMojaveTones()
    {
        var profile = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(MojaveProfilePath);
        ImportMojaveSounds();
        SetMojaveSounds(profile);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Note("Mojave Ghost tones", "set", "dawn, midday, sunset");
        Summary("Mojave Ghost tones");
    }

    /// <summary>Writes only the ingredient responses (base notes step 3) to the Mojave Ghost profile; everything else stays.</summary>
    [MenuItem(k_Menu + "3e Update Mojave Ghost Ingredient Responses (cedar, naseberry)", priority = 34)]
    public static void UpdateMojaveResponses()
    {
        var profile = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(MojaveProfilePath);
        profile.ingredientResponses = MojaveResponses();
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Note("Mojave Ghost ingredient responses", "set", string.Join(", ", profile.ingredientResponses.Select(r => r.name)));
        Summary("Mojave Ghost ingredient responses");
    }

    /// <summary>
    /// In Mojave Ghost the cedar adds a dry, warm note (the team's reading, 2026-12-21): the desert gets warmer and drier.
    /// The sun turns golden and a little stronger, the shadows warm, the sky photo and the fog turn amber, and the fog comes
    /// a little closer like a dry heat haze; a few fine amber dust motes hang round the branch, and one soft wooden note
    /// sounds. Before the first pick-up it pulses a soft amber every 2 s at sunset, unlike the bottle's steady pale hover
    /// glow. The naseberry (2026-12-21, top tone only) brings brightness and vitality once BOTH its halves have been picked
    /// up: while dawn shows, the plants within 7.8 m of the standing spot turn a vivid, slightly warm green (the dry grass
    /// green-gold), the sun turns a stronger, warmer gold, the shadows get brighter, the sky photo
    /// brightens and warms a touch, the fog stays; soft gold motes rise among those plants and one distinct sound plays.
    /// Leaving dawn ends it in 1 s; back at dawn it returns without the sound. Each half pulses a warm gold every 2 s at
    /// dawn until it is picked up. Ambrette, sandalwood, violet, vetiver and musk (Phase 6.2) only have a hint glow and a card.
    /// </summary>
    static IngredientResponse[] MojaveResponses() => new[]
    {
        new IngredientResponse
        {
            name = "Cedar",
            // As strong as the cool version the Quest test asked for (2026-12-20: too faint), turned warm and dry.
            sunTint = C(1f, 0.9f, 0.72f), sunIntensity = 1.1f,
            ambientTint = C(1.05f, 0.9f, 0.72f),
            skyTint = C(1.08f, 0.94f, 0.76f),
            fogTint = C(1.08f, 0.94f, 0.76f), fogDistance = 0.8f, blendSeconds = 2f,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 0.8f, 0.5f, 0.5f), speed = 0.015f, size = 0.007f, rate = 3f, lifetime = 8f, direction = new Vector3(0.2f, 1f, 0.1f), spread = 0.012f, emitHeight = 0.12f },
            sound = Clip("Cedar_Tone"), soundVolume = 0.35f,
            // The card beside the branch while it is held (final wording, 2026-12-21).
            cardTitle = "CEDARWOOD",
            cardSubtitle = "Base Note · Woody",
            cardBody = "Cedarwood adds dry, warm woody depth to Mojave Ghost, balancing its delicate floral notes and creating a lasting impression of the desert's quiet warmth.",
            // The hint, 3x the first value (0.1, 0.065, 0.025), 2026-12-21, so it reads from the standing spot.
            glowColor = C(0.3f, 0.195f, 0.075f), glowPeriod = 2f,
        },
        new IngredientResponse
        {
            name = "Naseberry",
            // Clearly noticeable once both halves are picked up (2026-12-21): a stronger, warmer gold sun and brighter shadows.
            sunTint = C(1f, 0.93f, 0.76f), sunIntensity = 1.3f,
            // Brighter without a hue of its own: only more blue turned the ground violet (2026-12-22).
            ambientTint = C(1.06f, 1.08f, 1.04f),
            skyTint = C(1.06f, 1.03f, 0.97f),
            fogTint = C(1f, 1f, 1f), fogDistance = 1f, blendSeconds = 2f,
            onlyInLayer = 0, fadeOutSeconds = 1f,
            // A natural spring green (Phase 6.5): the plants lose half of their own yellow or grey first, so grass and shrubs
            // turn alike. Full up to 8 m, then less and less, gone at 20 m; the vivid version ended in a line at 7.8 m.
            reviveRadius = 20f, reviveTint = C(1f, 1.32f, 0.54f), reviveAmount = 1f, reviveSaturation = 0.6f,
            // Rise among those plants (6 to 8 m away), so far larger than the cedar's (3.5 cm hardly showed in the stills):
            // about 24 alive (shared cap 30).
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 0.88f, 0.5f, 0.9f), speed = 0.12f, size = 0.07f, rate = 6f, lifetime = 4f, direction = new Vector3(0f, 1f, 0f), spread = 0.03f, emitHeight = 0f },
            // Distinct from the cedar's low wooden note: three rising bell notes and a shimmer, 1.4 s; above the ambience, not over it.
            sound = Clip("Naseberry_Bloom"), soundVolume = 0.45f,
            cardTitle = "NASEBERRY",
            cardSubtitle = "Top Note · Fruity",
            cardBody = "Naseberry brings a fresh, gently sweet fruity note to Mojave Ghost, adding brightness and a delicate sense of vitality to the fragrance's opening.",
            // The hint: warm as the flesh, and weaker than the first gold (0.36, 0.255, 0.06), which turned the fruit into a lemon (2026-12-24).
            glowColor = C(0.24f, 0.145f, 0.07f), glowPeriod = 2f,
            // Once per visit, 2.5 s after the response starts (later while a half is still held, at the latest 10 s), 7 s long.
            followUpBody = "Look around. The whole desert has grown brighter and more cheerful, just as naseberry lifts the fragrance with its fresh, sweet vitality.",
            followUpDelay = 2.5f, followUpSeconds = 7f, followUpLatest = 10f,
        },
        // The magnolia (2026-12-21, heart tone): a closed bud breathing a pale milky white every 4 s until it is picked up.
        new IngredientResponse
        {
            name = "Magnolia",
            onlyInLayer = 1,
            // The bud's hint: pale milky white, breathing every 4 s. Weaker than the first ones (0.34), which burnt the folds away (Phase 6.5).
            glowColor = C(0.3f, 0.29f, 0.25f), glowPeriod = 4f,
            // ... and a soft milky halo behind the bud, breathing with it: that is what reads from the standing spot.
            haloColor = C(0.78f, 0.78f, 0.69f),
            // Once the flower is open, at midday only, and not again once midday is left: the light a little brighter and
            // clearer (warm, not softer), a faint white mist drifting out from the flower, a soft pad fading in over 3 s.
            sunTint = C(1f, 0.97f, 0.9f), sunIntensity = 1.08f,
            ambientTint = C(1.03f, 1.03f, 1.06f),
            fogTint = C(1f, 1f, 1f), fogDistance = 1f, blendSeconds = 3f,
            fadeOutSeconds = 1f, endsWhenToneLeft = true,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 1f, 1f, 0.22f), speed = 0.03f, size = 0.05f, rate = 5f, lifetime = 5f, direction = new Vector3(0f, 1f, 0f), spread = 0.05f, emitHeight = 0.12f },
            loopSound = Clip("Magnolia_Pad"), loopVolume = 0.12f,
            // Shown while the open flower is held at midday (not while it still opens).
            cardTitle = "MAGNOLIA",
            cardSubtitle = "Heart Note · Floral",
            cardBody = "Magnolia brings a delicate, luminous floral character to Mojave Ghost, evoking the quiet beauty of flowers blooming against the harsh desert landscape.",
        },
        // Soft: on these dark or finely coloured things a glow as strong as the cedar's hides their own colour.
        CardOnly("Ambrette", C(0.16f, 0.11f, 0.05f), "Top Note · Musky",
            "Ambrette opens Mojave Ghost with a soft, musky warmth, giving the fragrance a gentle, quiet beginning."),
        CardOnly("Sandalwood", C(0.18f, 0.13f, 0.07f), "Heart Note · Woody",
            "Sandalwood adds a smooth, creamy woodiness to Mojave Ghost, giving its floral heart a calm, warm body."),
        CardOnly("Violet", C(0.12f, 0.08f, 0.17f), "Heart Note · Floral",
            "Violet brings a soft, powdery floral touch to Mojave Ghost, with a hint of fresh green."),
        CardOnly("Vetiver", C(0.17f, 0.11f, 0.05f), "Base Note · Woody",
            "Vetiver gives Mojave Ghost a dry, earthy depth, grounding the fragrance like roots in desert soil."),
        // On top of the musk's own warm glow, which breathes with it.
        CardOnly("Musk", C(0.9f, 0.49f, 0.22f), "Base Note · Musky",
            "Musk gives Mojave Ghost a soft, warm base that lingers quietly after the other notes."),
    };

    /// <summary>An ingredient that glows until it is picked up and shows its card while it is held; the world stays as it is.</summary>
    static IngredientResponse CardOnly(string name, Color glow, string subtitle, string body) =>
        new IngredientResponse { name = name, glowColor = glow, cardTitle = name.ToUpperInvariant(), cardSubtitle = subtitle, cardBody = body };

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
    /// No tone has floating motes in the air (rate 0, since 2026-12-20): the preset still gives the spray's puff and
    /// the smell moment's rise of motes their colour, size, life and drift.
    /// </summary>
    static WorldLayer[] MojaveTones() => new[]
    {
        new WorldLayer
        {
            label = "Top", spawnGroup = "Top",
            skyTop = Hex("#5C7CA6"), skyHorizon = Hex("#D9B7B4"), skyGround = Hex("#8F8480"), stars = 0f,
            // Phase 4 look target (Docs/art/LookTarget.md): cool blue shadows, pink-grey morning haze. In every tone the
            // fog starts beyond the plain (round 2 review), so the ranges keep their light and shade.
            // Round 1 review: dawn and sunset looked alike. Dawn = peach-gold sun, clearly blue shadows.
            // Phase 5.1: the sun at the height of the Klippad photo's; more sky light, so the ground reads, still blue.
            sunColor = C(1f, 0.81f, 0.57f), sunIntensity = 2f, sunPitch = 10f, sunYaw = 122f,
            ambientColor = C(0.67f, 0.77f, 0.97f), fogColor = Hex("#C6BECB"), fogStart = 60f, fogEnd = 2400f,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 0.86f, 0.76f, 0.22f), speed = 0.05f, size = 0.056f, rate = 0f, lifetime = 16f, direction = new Vector3(1f, 0.05f, 0.3f), spread = 0.03f, emitHeight = 0.35f },
            ambientClip = Clip("Mojave/Mojave_Bed_Dawn"), ambientVolume = k_WindVolume,
        },
        new WorldLayer
        {
            label = "Heart", spawnGroup = "Heart",
            skyTop = Hex("#2F62B4"), skyHorizon = Hex("#B4D0E6"), skyGround = Hex("#B3A693"), stars = 0f,
            // The sun behind-right instead of straight behind, so the ranges and plants get modelling (the sky turns with it).
            // Round 1 review: midday washed out. A stronger sun against a dimmer sky light gives more contrast.
            // Phase 5.1: the sun at the height of the Kloofendal photo's.
            sunColor = C(1f, 0.96f, 0.88f), sunIntensity = 1.9f, sunPitch = 42.9f, sunYaw = 242f,
            ambientColor = C(0.52f, 0.58f, 0.68f), fogColor = Hex("#B9CBDF"), fogStart = 400f, fogEnd = 5000f,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 0.93f, 0.8f, 0.45f), speed = 0.04f, size = 0.006f, rate = 0f, lifetime = 9f, direction = new Vector3(0.3f, 1f, 0.2f), spread = 0.03f, emitHeight = 1.3f },
            ambientClip = Clip("Mojave/Mojave_Bed_Midday"), ambientVolume = k_WindVolume,
            calls = new[]
            {
                new DistantCalls { clips = Clips("Mojave_Raven", 3), volume = 0.4f, gap = new Vector2(20f, 40f), distance = new Vector2(16f, 30f), height = new Vector2(5f, 12f) },
                new DistantCalls { clips = Clips("Mojave_Bee", 1), volume = 0.08f, gap = new Vector2(18f, 40f), distance = new Vector2(7f, 12f), height = new Vector2(0.4f, 1f) },
            },
        },
        new WorldLayer
        {
            label = "Base", spawnGroup = "Base",
            skyTop = Hex("#4D6096"), skyHorizon = Hex("#F2A968"), skyGround = Hex("#6E5750"), stars = 0f,
            // A lower, more amber sun and purple shadows, so sunset is clearly not dawn.
            // Reviews 1 and 2: sunset = amber light with blue-violet shadows; more red in the shade turned it magenta.
            // Phase 5.1: more of both, for the amber Kloppenheim sky.
            sunColor = C(1f, 0.74f, 0.36f), sunIntensity = 3.2f, sunPitch = 8.5f, sunYaw = -70f,
            ambientColor = C(0.72f, 0.6f, 0.58f), fogColor = Hex("#A8604F"), fogStart = 200f, fogEnd = 2800f,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 0.66f, 0.34f, 0.6f), speed = 0.1f, size = 0.0065f, rate = 0f, lifetime = 11f, direction = new Vector3(0.1f, 1f, -0.1f), spread = 0.04f, emitHeight = 0.3f },
            ambientClip = Clip("Mojave/Mojave_Bed_Sunset"), ambientVolume = k_WindVolume,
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

        ImportMojaveSounds();
        SetMojaveSounds(p);
        p.ingredientResponses = MojaveResponses();

        p.ingredients = new[]
        {
            new IngredientDisplay { name = "Naseberry", layer = "TOP", description = "ripe, honeyed, caramel fruit" },
            new IngredientDisplay { name = "Violet", layer = "HEART", description = "powdery, soft, green" },
            new IngredientDisplay { name = "Magnolia", layer = "HEART", description = "creamy, airy, lemony" },
            new IngredientDisplay { name = "Cedarwood", layer = "BASE", description = "dry, warm, pencil wood", logName = "Cedar" },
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
