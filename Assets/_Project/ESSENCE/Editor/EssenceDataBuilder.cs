using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Essence.EditorTools
{
    /// <summary>
    /// Creates the editable ESSENCE data assets: fragrance worlds, the nine notes, naming rules and the
    /// catalog. Rerunning overwrites the generated values in place and keeps every reference intact.
    /// </summary>
    public static class EssenceDataBuilder
    {
        const string k_TmpResources = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        [MenuItem("Tools/ESSENCE/Create Demo Data", priority = 1)]
        public static void CreateDemoData()
        {
            ImportTextMeshProEssentials();
            ConfigureAudioImport();

            var worlds = CreateWorlds();
            CreateSpace("atelier", "Perfume Atelier", string.Empty, string.Empty,
                MaterialKit.Sky("Sky_Atelier", new Color(0.1f, 0.09f, 0.08f), new Color(0.06f, 0.05f, 0.05f), 0.2f, 0.25f, 0f),
                new Color(1f, 0.93f, 0.82f), 0.8f, new Vector3(62f, -28f, 0f),
                new Color(0.52f, 0.48f, 0.44f), new Color(0.44f, 0.4f, 0.36f), new Color(0.26f, 0.23f, 0.21f),
                new Color(0.1f, 0.09f, 0.08f), 0f, "amb_atelier", 0.35f, true);
            CreateSpace("neutral_studio", "Neutral Studio", string.Empty, string.Empty,
                MaterialKit.Sky("Sky_NeutralStudio", new Color(0.5f, 0.5f, 0.5f), new Color(0.72f, 0.72f, 0.72f), 0.3f, 1.0f, 0f),
                Color.white, 0.9f, new Vector3(55f, -25f, 0f),
                new Color(0.64f, 0.64f, 0.64f), new Color(0.58f, 0.58f, 0.58f), new Color(0.42f, 0.42f, 0.42f),
                new Color(0.72f, 0.72f, 0.72f), 0.01f, null, 0f, true);

            var notes = CreateNotes(worlds);
            var naming = CreateNamingRules();

            var catalog = ScriptableObject.CreateInstance<PerfumeCatalog>();
            catalog.notes = notes;
            catalog.environments = new List<EnvironmentProfile>
            {
                worlds["citrus_grove"], worlds["botanical_garden"], worlds["cedar_forest"], worlds["amber_twilight"], worlds["coastal_haze"],
            };
            catalog.naming = naming;
            catalog.topWeight = 1f;
            catalog.heartWeight = 1.25f;
            catalog.baseWeight = 1f;
            EssencePaths.SaveAsset(catalog, $"{EssencePaths.Data}/PerfumeCatalog.asset");

            AssetDatabase.SaveAssets();
            Debug.Log($"[ESSENCE] Demo data ready: {notes.Count} notes, {catalog.environments.Count} fragrance worlds, naming rules.");
        }

        const string k_TmpPackage = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        // TextMeshPro needs its default font and settings in the project before any TMP text is created.
        // Package import finishes on a later editor tick, so in the Editor rerun this menu item once after it.
        static void ImportTextMeshProEssentials()
        {
            if (File.Exists(k_TmpResources))
                return;

            AssetDatabase.ImportPackage(k_TmpPackage, false);
            Debug.Log("[ESSENCE] Importing TextMeshPro Essential Resources.");
        }

        /// <summary>Batch-mode entry point (run WITHOUT -quit): imports the TMP essentials, then exits.</summary>
        public static void ImportTextMeshProBatch()
        {
            if (File.Exists(k_TmpResources))
            {
                Debug.Log("[ESSENCE] TextMeshPro Essential Resources already present.");
                EditorApplication.Exit(0);
                return;
            }

            AssetDatabase.importPackageCompleted += _ =>
            {
                AssetDatabase.Refresh();
                Debug.Log($"[ESSENCE] TextMeshPro Essential Resources imported: {File.Exists(k_TmpResources)}.");
                EditorApplication.Exit(0);
            };
            AssetDatabase.importPackageFailed += (_, error) =>
            {
                Debug.LogError("[ESSENCE] TextMeshPro import failed: " + error);
                EditorApplication.Exit(1);
            };
            AssetDatabase.ImportPackage(k_TmpPackage, false);
        }

        static void ConfigureAudioImport()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { EssencePaths.Audio }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                var ambience = Path.GetFileName(path).StartsWith("amb_");
                var settings = importer.defaultSampleSettings;
                var wanted = ambience ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                if (importer.forceToMono && settings.loadType == wanted && settings.compressionFormat == AudioCompressionFormat.Vorbis)
                    continue;

                importer.forceToMono = true;
                settings.loadType = wanted;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = ambience ? 0.45f : 0.7f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        static Dictionary<string, EnvironmentProfile> CreateWorlds()
        {
            var worlds = new Dictionary<string, EnvironmentProfile>();

            worlds["citrus_grove"] = CreateSpace("citrus_grove", "Sunlit Citrus Grove", "Fresh · Energetic · Uplifting",
                "Golden sunlight falls through a quiet grove.",
                MaterialKit.Sky("Sky_CitrusGrove", new Color(0.5f, 0.5f, 0.5f), new Color(0.93f, 0.88f, 0.74f), 0.9f, 1.15f, 0.035f),
                new Color(1f, 0.95f, 0.82f), 1.25f, new Vector3(48f, -35f, 0f),
                new Color(0.62f, 0.72f, 0.86f), new Color(0.78f, 0.72f, 0.58f), new Color(0.45f, 0.38f, 0.28f),
                new Color(0.93f, 0.88f, 0.74f), 0.008f, "amb_citrus_grove", 0.5f, false);

            worlds["botanical_garden"] = CreateSpace("botanical_garden", "Botanical Dream Garden", "Elegant · Soft · Expressive",
                "Petals drift through a garden in soft morning light.",
                MaterialKit.Sky("Sky_BotanicalGarden", new Color(0.56f, 0.5f, 0.54f), new Color(0.9f, 0.83f, 0.88f), 1.15f, 1.1f, 0.03f),
                new Color(1f, 0.9f, 0.88f), 1.0f, new Vector3(38f, 25f, 0f),
                new Color(0.78f, 0.7f, 0.82f), new Color(0.82f, 0.72f, 0.76f), new Color(0.42f, 0.4f, 0.36f),
                new Color(0.9f, 0.83f, 0.88f), 0.014f, "amb_botanical_garden", 0.45f, false);

            worlds["cedar_forest"] = CreateSpace("cedar_forest", "Misty Cedar Forest", "Woody · Peaceful · Sophisticated",
                "Mist settles between tall cedars as warm light breaks through.",
                MaterialKit.Sky("Sky_CedarForest", new Color(0.48f, 0.52f, 0.5f), new Color(0.62f, 0.7f, 0.66f), 1.5f, 0.8f, 0.03f),
                new Color(1f, 0.86f, 0.66f), 0.95f, new Vector3(32f, -60f, 0f),
                new Color(0.4f, 0.5f, 0.46f), new Color(0.36f, 0.42f, 0.36f), new Color(0.16f, 0.17f, 0.13f),
                new Color(0.62f, 0.7f, 0.66f), 0.035f, "amb_cedar_forest", 0.5f, false);

            worlds["amber_twilight"] = CreateSpace("amber_twilight", "Golden Amber Twilight", "Warm · Intimate · Luxurious",
                "The last light of day turns stone and air to gold.",
                MaterialKit.Sky("Sky_AmberTwilight", new Color(0.52f, 0.48f, 0.46f), new Color(0.86f, 0.55f, 0.32f), 2.2f, 0.95f, 0.05f),
                new Color(1f, 0.62f, 0.3f), 1.1f, new Vector3(9f, -20f, 0f),
                new Color(0.55f, 0.4f, 0.42f), new Color(0.75f, 0.48f, 0.28f), new Color(0.2f, 0.13f, 0.1f),
                new Color(0.86f, 0.55f, 0.32f), 0.016f, "amb_amber_twilight", 0.5f, false);

            worlds["coastal_haze"] = CreateSpace("coastal_haze", "Coastal Haze", "Clean · Airy · Open",
                "Sea air moves over pale stone and slow water.",
                MaterialKit.Sky("Sky_CoastalHaze", new Color(0.46f, 0.52f, 0.56f), new Color(0.78f, 0.88f, 0.9f), 0.85f, 1.15f, 0.03f),
                new Color(0.9f, 0.97f, 1f), 1.05f, new Vector3(55f, 40f, 0f),
                new Color(0.6f, 0.76f, 0.82f), new Color(0.62f, 0.74f, 0.76f), new Color(0.32f, 0.4f, 0.42f),
                new Color(0.78f, 0.88f, 0.9f), 0.02f, "amb_coastal_haze", 0.5f, false);

            return worlds;
        }

        static EnvironmentProfile CreateSpace(string id, string displayName, string mood, string storyOpening, Material sky,
            Color sunColor, float sunIntensity, Vector3 sunEuler, Color ambientSky, Color ambientEquator, Color ambientGround,
            Color fogColor, float fogDensity, string ambienceClip, float ambienceVolume, bool neutral)
        {
            var profile = ScriptableObject.CreateInstance<EnvironmentProfile>();
            profile.id = id;
            profile.displayName = displayName;
            profile.mood = mood;
            profile.storyOpening = storyOpening;
            profile.isNeutral = neutral;
            profile.skybox = sky;
            profile.sunColor = sunColor;
            profile.sunIntensity = sunIntensity;
            profile.sunEuler = sunEuler;
            profile.ambientSky = ambientSky;
            profile.ambientEquator = ambientEquator;
            profile.ambientGround = ambientGround;
            profile.fog = fogDensity > 0f;
            profile.fogColor = fogColor;
            profile.fogDensity = fogDensity;
            profile.ambience = ambienceClip != null ? AssetDatabase.LoadAssetAtPath<AudioClip>($"{EssencePaths.Audio}/{ambienceClip}.wav") : null;
            profile.ambienceVolume = ambienceVolume;
            return EssencePaths.SaveAsset(profile, $"{EssencePaths.Data}/Environments/{id}.asset");
        }

        static List<PerfumeNoteDefinition> CreateNotes(Dictionary<string, EnvironmentProfile> worlds)
        {
            var cue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{EssencePaths.Audio}/sfx_note_select.wav");
            var notes = new List<PerfumeNoteDefinition>();

            PerfumeNoteDefinition Note(string id, string displayName, NoteLayer layer, ScentFamily family, string description, string impression,
                string storyClause, Color primary, Color accent, Color lightTint, float lightStrength, string tag, params (string world, float weight)[] influences)
            {
                var note = ScriptableObject.CreateInstance<PerfumeNoteDefinition>();
                note.id = id;
                note.displayName = displayName;
                note.layer = layer;
                note.family = family;
                note.description = description;
                note.impression = impression;
                note.storyClause = storyClause;
                note.primaryColor = primary;
                note.accentColor = accent;
                note.lightTint = lightTint;
                note.lightTintStrength = lightStrength;
                note.accentTag = tag;
                note.selectCue = cue;
                foreach (var (world, weight) in influences)
                    note.environmentInfluences.Add(new EnvironmentInfluence { profile = worlds[world], weight = weight });
                note = EssencePaths.SaveAsset(note, $"{EssencePaths.Data}/Notes/{id}.asset");
                notes.Add(note);
                return note;
            }

            Note("bergamot", "Bergamot", NoteLayer.Top, ScentFamily.Citrus, "citrus, fresh, bright", "Bright",
                "bright bergamot opens the journey",
                new Color(0.98f, 0.82f, 0.3f), new Color(0.75f, 0.85f, 0.35f), new Color(1f, 0.9f, 0.6f), 0.2f, "Citrus",
                ("citrus_grove", 3f), ("botanical_garden", 0.5f));
            Note("marine_accord", "Marine Accord", NoteLayer.Top, ScentFamily.Aquatic, "aquatic, airy, clean", "Airy",
                "a clean sea breeze opens the journey",
                new Color(0.35f, 0.72f, 0.8f), new Color(0.7f, 0.9f, 0.92f), new Color(0.7f, 0.9f, 1f), 0.3f, "Marine",
                ("coastal_haze", 4f));
            Note("pink_pepper", "Pink Pepper", NoteLayer.Top, ScentFamily.Spice, "sparkling, spicy, lively", "Lively",
                "a spark of pink pepper opens the journey",
                new Color(0.92f, 0.45f, 0.5f), new Color(1f, 0.7f, 0.6f), new Color(1f, 0.8f, 0.7f), 0.15f, "Spice",
                ("amber_twilight", 1.5f), ("citrus_grove", 0.5f));

            Note("jasmine", "Jasmine", NoteLayer.Heart, ScentFamily.Floral, "floral, rich, elegant", "Floral",
                "delicate jasmine shapes its heart",
                new Color(0.97f, 0.95f, 0.86f), new Color(0.9f, 0.88f, 0.6f), new Color(1f, 0.98f, 0.92f), 0.1f, "Jasmine",
                ("botanical_garden", 2f), ("citrus_grove", 0.5f));
            Note("lavender", "Lavender", NoteLayer.Heart, ScentFamily.Aromatic, "aromatic, calming, herbal", "Calm",
                "calm lavender shapes its heart",
                new Color(0.66f, 0.55f, 0.86f), new Color(0.55f, 0.62f, 0.5f), new Color(0.88f, 0.84f, 1f), 0.15f, "Lavender",
                ("botanical_garden", 1.5f), ("cedar_forest", 0.5f));
            Note("rose", "Rose", NoteLayer.Heart, ScentFamily.Floral, "floral, romantic, soft", "Romantic",
                "soft rose shapes its heart",
                new Color(0.9f, 0.5f, 0.6f), new Color(0.98f, 0.8f, 0.82f), new Color(1f, 0.88f, 0.9f), 0.12f, "Rose",
                ("botanical_garden", 2f), ("amber_twilight", 0.5f));

            Note("cedarwood", "Cedarwood", NoteLayer.Base, ScentFamily.Woody, "dry, woody, grounded", "Woody",
                "warm cedarwood gives it a grounded finish",
                new Color(0.55f, 0.36f, 0.22f), new Color(0.35f, 0.45f, 0.3f), new Color(1f, 0.9f, 0.78f), 0.1f, "Cedar",
                ("cedar_forest", 3f));
            Note("amber_accord", "Amber Accord", NoteLayer.Base, ScentFamily.Amber, "warm, enveloping, resinous", "Warm",
                "glowing amber gives it an enveloping finish",
                new Color(0.9f, 0.55f, 0.15f), new Color(1f, 0.75f, 0.4f), new Color(1f, 0.74f, 0.45f), 0.35f, "Amber",
                ("amber_twilight", 3f));
            Note("vanilla", "Vanilla", NoteLayer.Base, ScentFamily.Gourmand, "soft, sweet, comforting", "Soft",
                "gentle vanilla gives it a comforting finish",
                new Color(0.96f, 0.9f, 0.74f), new Color(0.85f, 0.72f, 0.55f), new Color(1f, 0.95f, 0.82f), 0.25f, "Vanilla",
                ("amber_twilight", 1.5f), ("botanical_garden", 1f));

            return notes;
        }

        static PerfumeNamingRules CreateNamingRules()
        {
            var rules = ScriptableObject.CreateInstance<PerfumeNamingRules>();

            void First(string top, string heart, string word) =>
                rules.firstWords.Add(new PerfumeNamingRules.FirstWord { topNoteId = top, heartNoteId = heart, word = word });
            void Second(string baseNote, string word) =>
                rules.secondWords.Add(new PerfumeNamingRules.SecondWord { baseNoteId = baseNote, word = word });

            First("bergamot", "jasmine", "Golden");
            First("bergamot", "lavender", "Sunlit");
            First("bergamot", "rose", "Blushing");
            First("marine_accord", "jasmine", "Pearl");
            First("marine_accord", "lavender", "Coastal");
            First("marine_accord", "rose", "Tidal");
            First("pink_pepper", "jasmine", "Radiant");
            First("pink_pepper", "lavender", "Wild");
            First("pink_pepper", "rose", "Velvet");

            Second("cedarwood", "Grove");
            Second("amber_accord", "Ember");
            Second("vanilla", "Hush");

            rules.overrides.Add(new PerfumeNamingRules.NameOverride
            {
                topNoteId = "marine_accord", heartNoteId = "lavender", baseNoteId = "cedarwood", name = "Coastal Reverie",
            });
            rules.fallbackName = "Signature Blend";
            return EssencePaths.SaveAsset(rules, $"{EssencePaths.Data}/NamingRules.asset");
        }
    }
}
