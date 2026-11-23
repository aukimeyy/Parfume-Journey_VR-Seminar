using System.Collections.Generic;
using Perfume;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Phase 3: three fictional perfumes. Mappings follow crossmodal-correspondence findings: citrus reads
/// yellow/green, bright and angular; floral pink/lilac, soft and round; woody/amber/vanilla brown/amber,
/// dark and warm; musk low and soft. Each layer differs like a scent pyramid: the top is the brightest
/// and fastest, the base the deepest and slowest.
/// </summary>
public static partial class PerfumeSetup
{
    public const string ProfilesFolder = Root + "/Profiles";
    static readonly string[] k_ProfileIds = { "AureliaCitrine", "VeloursRose", "NoirAmbre" };

    /// <summary>Creates missing profiles only, so Inspector edits are kept.</summary>
    [MenuItem(k_Menu + "3 Create Perfume Profiles", priority = 30)]
    public static void CreateProfiles() => WriteProfiles(overwrite: false);

    [MenuItem(k_Menu + "3b Reset Perfume Profiles to Defaults", priority = 31)]
    public static void ResetProfiles() => WriteProfiles(overwrite: true);

    public static List<PerfumeProfile> LoadProfiles()
    {
        var list = new List<PerfumeProfile>();
        foreach (var id in k_ProfileIds)
        {
            var profile = AssetDatabase.LoadAssetAtPath<PerfumeProfile>($"{ProfilesFolder}/{id}.asset");
            if (profile != null)
                list.Add(profile);
        }

        return list;
    }

    static void WriteProfiles(bool overwrite)
    {
        EnsureFolder(ProfilesFolder);
        var defaults = new[] { AureliaCitrine(), VeloursRose(), NoirAmbre() };
        for (var i = 0; i < defaults.Length; i++)
        {
            var path = $"{ProfilesFolder}/{k_ProfileIds[i]}.asset";
            if (!overwrite && AssetDatabase.LoadAssetAtPath<PerfumeProfile>(path) != null)
            {
                Note($"Profile {defaults[i].displayName}", "already set", path + " (kept your edits)");
                Object.DestroyImmediate(defaults[i]);
                continue;
            }

            SaveAsset(defaults[i], path);
            Note($"Profile {defaults[i].displayName}", "set", path);
        }

        AssetDatabase.SaveAssets();
        Summary("Profiles");
    }

    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{k_Audio}/{name}.wav");

    static Color C(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);

    static PerfumeProfile Profile(string name, string tagline, string[] top, string[] heart, string[] bottom, MoodLayer t, MoodLayer h, MoodLayer b)
    {
        var profile = ScriptableObject.CreateInstance<PerfumeProfile>();
        profile.name = name.Replace(" ", "");
        profile.displayName = name;
        profile.tagline = tagline;
        profile.topNotes = top;
        profile.heartNotes = heart;
        profile.baseNotes = bottom;
        profile.layerTimes = LayerTimes.Default;
        profile.top = t;
        profile.heart = h;
        profile.@base = b;
        return profile;
    }

    // Fresh: bright daylight, yellow-green and white, glossy, small fast upward fizz, airy high pad.
    static PerfumeProfile AureliaCitrine() => Profile("Aurelia Citrine", "Sunlight through a glass of sparkling citrus.",
        new[] { "bergamot", "lemon" }, new[] { "neroli", "green tea" }, new[] { "white musk" },
        new MoodLayer
        {
            label = "Top", primaryColor = C(0.92f, 0.9f, 0.56f), secondaryColor = C(0.76f, 0.88f, 0.52f), ambientColor = C(0.6f, 0.62f, 0.48f),
            lightColor = C(1f, 1f, 0.9f), lightIntensity = 0.85f, fogColor = C(0.93f, 0.96f, 0.85f), fogDensity = 0.012f,
            wallEmission = C(0.06f, 0.065f, 0.03f), surfaceSmoothness = 0.75f,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 1f, 0.78f), speed = 0.6f, size = 0.012f, rate = 40f, lifetime = 4f, direction = Vector3.up, spread = 0.08f, emitHeight = 0.3f },
            ambientClip = Clip("Citrine_Top"), ambientVolume = 0.4f, sparkleClip = Clip("Citrine_Chimes"), sparkleVolume = 0.25f,
        },
        new MoodLayer
        {
            label = "Heart", primaryColor = C(0.76f, 0.9f, 0.62f), secondaryColor = C(0.55f, 0.72f, 0.45f), ambientColor = C(0.5f, 0.62f, 0.47f),
            lightColor = C(0.93f, 1f, 0.88f), lightIntensity = 0.8f, fogColor = C(0.8f, 0.92f, 0.78f), fogDensity = 0.016f,
            wallEmission = C(0.04f, 0.07f, 0.03f), surfaceSmoothness = 0.65f,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(0.82f, 1f, 0.72f), speed = 0.35f, size = 0.015f, rate = 30f, lifetime = 5f, direction = Vector3.up, spread = 0.06f, emitHeight = 0.5f },
            ambientClip = Clip("Citrine_Heart"), ambientVolume = 0.4f, sparkleClip = Clip("Citrine_Chimes"), sparkleVolume = 0.12f,
        },
        new MoodLayer
        {
            label = "Base", primaryColor = C(0.92f, 0.92f, 0.9f), secondaryColor = C(0.8f, 0.8f, 0.78f), ambientColor = C(0.62f, 0.62f, 0.6f),
            lightColor = C(1f, 0.98f, 0.95f), lightIntensity = 0.75f, fogColor = C(0.9f, 0.9f, 0.9f), fogDensity = 0.026f,
            wallEmission = C(0.04f, 0.04f, 0.04f), surfaceSmoothness = 0.5f,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 1f, 1f, 0.7f), speed = 0.08f, size = 0.03f, rate = 15f, lifetime = 10f, direction = new Vector3(0.3f, 1f, 0.2f), spread = 0.03f, emitHeight = 1.4f },
            ambientClip = Clip("Citrine_Base"), ambientVolume = 0.35f,
        });

    // Floral: soft pink to lilac, diffuse warm light, matte velvet walls, slow falling petals, mid pad.
    static PerfumeProfile VeloursRose() => Profile("Velours Rose", "A velvet hush of roses at dusk.",
        new[] { "pink pepper", "pear" }, new[] { "rose", "peony" }, new[] { "soft vanilla" },
        new MoodLayer
        {
            label = "Top", primaryColor = C(0.98f, 0.73f, 0.72f), secondaryColor = C(0.85f, 0.6f, 0.62f), ambientColor = C(0.7f, 0.56f, 0.58f),
            lightColor = C(1f, 0.9f, 0.88f), lightIntensity = 0.8f, fogColor = C(0.95f, 0.8f, 0.82f), fogDensity = 0.018f,
            wallEmission = C(0.11f, 0.06f, 0.06f), surfaceSmoothness = 0.2f,
            particles = new ParticlePreset { shape = ParticleShape.Petal, color = C(1f, 0.76f, 0.8f), speed = 0.25f, size = 0.04f, rate = 14f, lifetime = 10f, direction = Vector3.down, spread = 0.06f, emitHeight = 3f, spin = 60f },
            ambientClip = Clip("Rose_Top"), ambientVolume = 0.4f,
        },
        new MoodLayer
        {
            label = "Heart", primaryColor = C(0.92f, 0.56f, 0.7f), secondaryColor = C(0.7f, 0.42f, 0.58f), ambientColor = C(0.62f, 0.45f, 0.56f),
            lightColor = C(1f, 0.85f, 0.9f), lightIntensity = 0.75f, fogColor = C(0.88f, 0.7f, 0.82f), fogDensity = 0.022f,
            wallEmission = C(0.11f, 0.05f, 0.08f), surfaceSmoothness = 0.1f,
            particles = new ParticlePreset { shape = ParticleShape.Petal, color = C(0.96f, 0.56f, 0.72f), speed = 0.18f, size = 0.06f, rate = 12f, lifetime = 14f, direction = Vector3.down, spread = 0.05f, emitHeight = 3f, spin = 45f },
            ambientClip = Clip("Rose_Heart"), ambientVolume = 0.42f,
        },
        new MoodLayer
        {
            label = "Base", primaryColor = C(0.76f, 0.63f, 0.86f), secondaryColor = C(0.6f, 0.5f, 0.7f), ambientColor = C(0.56f, 0.5f, 0.64f),
            lightColor = C(1f, 0.92f, 0.85f), lightIntensity = 0.7f, fogColor = C(0.82f, 0.75f, 0.88f), fogDensity = 0.025f,
            wallEmission = C(0.08f, 0.06f, 0.1f), surfaceSmoothness = 0.12f,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 0.9f, 0.76f, 0.8f), speed = 0.05f, size = 0.035f, rate = 12f, lifetime = 12f, direction = new Vector3(0.2f, 1f, -0.1f), spread = 0.03f, emitHeight = 1.5f },
            ambientClip = Clip("Rose_Base"), ambientVolume = 0.42f,
        });

    // Woody-amber: dim warm amber and deep brown, low-key light, dark glossy wood, slow embers, low drone.
    static PerfumeProfile NoirAmbre() => Profile("Noir Ambre", "Embers, cedar smoke and warm resin after midnight.",
        new[] { "cardamom" }, new[] { "cedar", "incense" }, new[] { "amber", "tonka", "oud" },
        new MoodLayer
        {
            label = "Top", primaryColor = C(0.6f, 0.4f, 0.22f), secondaryColor = C(0.35f, 0.22f, 0.12f), ambientColor = C(0.45f, 0.32f, 0.2f),
            lightColor = C(1f, 0.75f, 0.5f), lightIntensity = 0.7f, fogColor = C(0.4f, 0.28f, 0.17f), fogDensity = 0.03f,
            wallEmission = C(0.07f, 0.035f, 0.012f), surfaceSmoothness = 0.6f,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 0.7f, 0.35f), speed = 0.12f, size = 0.012f, rate = 25f, lifetime = 7f, direction = new Vector3(0.15f, 1f, 0.1f), spread = 0.05f, emitHeight = 0.8f },
            ambientClip = Clip("Ambre_Top"), ambientVolume = 0.42f,
        },
        new MoodLayer
        {
            label = "Heart", primaryColor = C(0.4f, 0.26f, 0.15f), secondaryColor = C(0.22f, 0.14f, 0.08f), ambientColor = C(0.32f, 0.22f, 0.15f),
            lightColor = C(0.95f, 0.65f, 0.4f), lightIntensity = 0.5f, fogColor = C(0.28f, 0.2f, 0.14f), fogDensity = 0.045f,
            wallEmission = C(0.05f, 0.025f, 0.01f), surfaceSmoothness = 0.7f,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(0.95f, 0.6f, 0.32f), speed = 0.1f, size = 0.015f, rate = 18f, lifetime = 10f, direction = new Vector3(-0.1f, 1f, 0.15f), spread = 0.06f, emitHeight = 0.6f },
            ambientClip = Clip("Ambre_Heart"), ambientVolume = 0.45f, sparkleClip = Clip("Ambre_Crackle"), sparkleVolume = 0.08f,
        },
        new MoodLayer
        {
            label = "Base", primaryColor = C(0.32f, 0.17f, 0.06f), secondaryColor = C(0.16f, 0.08f, 0.03f), ambientColor = C(0.28f, 0.16f, 0.07f),
            lightColor = C(1f, 0.55f, 0.2f), lightIntensity = 0.45f, fogColor = C(0.25f, 0.13f, 0.05f), fogDensity = 0.05f,
            wallEmission = C(0.07f, 0.03f, 0.005f), surfaceSmoothness = 0.8f,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 0.5f, 0.15f), speed = 0.07f, size = 0.018f, rate = 15f, lifetime = 12f, direction = new Vector3(0.1f, 1f, -0.1f), spread = 0.04f, emitHeight = 0.4f },
            ambientClip = Clip("Ambre_Base"), ambientVolume = 0.5f, sparkleClip = Clip("Ambre_Crackle"), sparkleVolume = 0.18f,
        });
}
