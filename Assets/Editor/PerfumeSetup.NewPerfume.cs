using System.Linq;
using Perfume;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Perfume Tryout > New Perfume…: adds one more perfume to the table. It copies the empty
/// world template into its own scene, writes a profile with plain starter tones (morning, day, evening)
/// and an empty spec card, puts it on the shelf and rebuilds the entrance, which lays the slots out on
/// a longer table. The bottle starts as the empty Mojave-shaped bottle until a prefab is assigned.
/// </summary>
public class PerfumeNewPerfumeWindow : EditorWindow
{
    string m_Name = "New Perfume";
    string m_Brand = "BRAND";
    GameObject m_Bottle;

    [MenuItem(PerfumeSetup.MenuRoot + "New Perfume…", priority = 5)]
    static void Open()
    {
        var window = GetWindow<PerfumeNewPerfumeWindow>(true, "New Perfume", true);
        window.minSize = new Vector2(380f, 170f);
    }

    void OnGUI()
    {
        EditorGUILayout.HelpBox("Creates a profile, a world scene (copied from the template) and a table slot. Fill the world scene's Spawn Top, Spawn Heart and Spawn Base groups afterwards. Docs/AddYourPerfume.md walks through it.", MessageType.Info);
        m_Name = EditorGUILayout.TextField("Perfume name", m_Name);
        m_Brand = EditorGUILayout.TextField("Brand", m_Brand);
        m_Bottle = (GameObject)EditorGUILayout.ObjectField("Bottle prefab (optional)", m_Bottle, typeof(GameObject), false);
        GUI.enabled = !string.IsNullOrWhiteSpace(m_Name);
        if (GUILayout.Button("Create and add to the table"))
        {
            var profile = PerfumeSetup.CreatePerfume(m_Name, m_Brand, m_Bottle);
            if (profile != null)
            {
                Selection.activeObject = profile;
                Close();
            }
        }

        GUI.enabled = true;
    }
}

public static partial class PerfumeSetup
{
    public const string MenuRoot = k_Menu;

    /// <summary>Bottles on the table in the group baseline: Mojave Ghost plus one empty slot per teammate.</summary>
    public const int TableSlots = 4;

    /// <summary>Tops the shelf up to <see cref="TableSlots"/> with empty perfumes ("Perfume 2", ...), each with its own starter world.</summary>
    [MenuItem(k_Menu + "5b Fill the Table with Empty Slots", priority = 55)]
    public static void FillEmptySlots() => FillEmptySlots(rebuildEntrance: true);

    static void FillEmptySlots(bool rebuildEntrance)
    {
        var added = 0;
        for (var n = 2; LoadProfiles().Count < TableSlots && n < 100; n++)
        {
            var name = $"Perfume {n}";
            var existing = AssetDatabase.LoadAssetAtPath<PerfumeProfile>($"{ProfilesFolder}/{IdFor(name)}.asset");
            if (existing != null)
            {
                if (!LoadProfiles().Contains(existing))
                    AddToShelf(existing);
                continue;
            }

            if (CreatePerfume(name, "YOUR NAME", null, rebuildEntrance: false) != null)
                added++;
        }

        Note("Empty slots", added > 0 ? "set" : "already set", $"{LoadProfiles().Count} bottle(s) on the table: {string.Join(", ", LoadProfiles().Select(p => p.displayName))}");
        if (rebuildEntrance && added > 0)
            BuildEntrance();
    }

    static string IdFor(string displayName) => new string(displayName.Where(char.IsLetterOrDigit).ToArray());

    static void AddToShelf(PerfumeProfile profile)
    {
        var shelf = LoadShelf();
        shelf.profiles = shelf.profiles.Where(x => x != null).Append(profile).ToArray();
        EditorUtility.SetDirty(shelf);
        AssetDatabase.SaveAssets();
    }

    /// <summary>Creates a perfume (profile, world scene, shelf entry) and rebuilds the entrance. Returns null if the name is taken.</summary>
    public static PerfumeProfile CreatePerfume(string displayName, string brand, GameObject bottlePrefab = null, bool rebuildEntrance = true)
    {
        var id = IdFor(displayName);
        var profilePath = $"{ProfilesFolder}/{id}.asset";
        var worldPath = $"{WorldsFolder}/{id}_World.unity";
        if (id.Length == 0 || AssetDatabase.LoadAssetAtPath<PerfumeProfile>(profilePath) != null)
        {
            Debug.LogError($"[Perfume] A perfume called '{displayName}' already exists (or the name has no letters).");
            return null;
        }

        var emptyBottle = AssetDatabase.LoadAssetAtPath<GameObject>(EmptyBottlePrefab);
        if (!System.IO.File.Exists(TemplateWorldPath) || (bottlePrefab == null && emptyBottle == null))
        {
            Debug.LogError("[Perfume] Run 'Build All' once first (a new perfume starts from the template world and the empty bottle).");
            return null;
        }

        EnsureFolder(WorldsFolder);
        if (!System.IO.File.Exists(worldPath) && !AssetDatabase.CopyAsset(TemplateWorldPath, worldPath))
        {
            Debug.LogError($"[Perfume] Could not copy the world template to {worldPath}.");
            return null;
        }

        var p = ScriptableObject.CreateInstance<PerfumeProfile>();
        p.name = id;
        p.displayName = displayName;
        p.tagline = "";
        p.topNotes = new string[0];
        p.heartNotes = new string[0];
        p.baseNotes = new string[0];
        p.worldScenePath = worldPath;
        p.top = p.heart = p.@base = NeutralLayer();
        p.worldLayers = StarterWorldLayers();
        p.bottlePrefab = bottlePrefab != null ? bottlePrefab : emptyBottle;
        p.ingredients = new IngredientDisplay[0];
        p.specCard = new SpecCardData
        {
            brand = brand.ToUpperInvariant(),
            name = displayName.ToUpperInvariant(),
            subtitle = "Empty slot · add your perfume here",
            rows = new[]
            {
                new SpecRow { label = "Fragrance family", value = "–" },
                new SpecRow { label = "Top notes", value = "–" },
                new SpecRow { label = "Heart notes", value = "–" },
                new SpecRow { label = "Base notes", value = "–" },
            },
            ingredients = "",
            footer = EnterFooter,
        };
        AssetDatabase.CreateAsset(p, profilePath);
        AddToShelf(p);
        Note("New perfume", "set", $"{displayName}: {profilePath}, {worldPath}");
        if (rebuildEntrance)
            BuildEntrance();
        return p;
    }

    /// <summary>Plain tones for a new world, different enough to see the switch: soft morning, clear day, warm evening. No sound, no particles.</summary>
    static WorldLayer[] StarterWorldLayers() => new[]
    {
        new WorldLayer
        {
            label = "Top", spawnGroup = "Top",
            skyTop = Hex("#DCE8F2"), skyHorizon = Hex("#F4EEE6"), skyGround = Hex("#D9CDBB"),
            sunColor = C(1f, 0.9f, 0.78f), sunIntensity = 0.85f, sunPitch = 15f, sunYaw = 40f,
            ambientColor = C(0.66f, 0.68f, 0.72f), fogColor = C(0.92f, 0.9f, 0.88f), fogStart = 25f, fogEnd = 200f,
            particles = new ParticlePreset { rate = 0f },
        },
        new WorldLayer
        {
            label = "Heart", spawnGroup = "Heart",
            skyTop = Hex("#B9D3EC"), skyHorizon = Hex("#EEF0F0"), skyGround = Hex("#D8CCB6"),
            sunColor = C(1f, 0.97f, 0.9f), sunIntensity = 1f, sunPitch = 55f, sunYaw = 10f,
            ambientColor = C(0.72f, 0.74f, 0.78f), fogColor = C(0.88f, 0.9f, 0.93f), fogStart = 35f, fogEnd = 230f,
            particles = new ParticlePreset { rate = 0f },
        },
        new WorldLayer
        {
            label = "Base", spawnGroup = "Base",
            skyTop = Hex("#6E5A7E"), skyHorizon = Hex("#E8A870"), skyGround = Hex("#5A4640"), stars = 0.6f,
            sunColor = C(1f, 0.6f, 0.3f), sunIntensity = 0.7f, sunPitch = 6f, sunYaw = -50f,
            ambientColor = C(0.46f, 0.4f, 0.46f), fogColor = C(0.76f, 0.56f, 0.46f), fogStart = 15f, fogEnd = 160f,
            particles = new ParticlePreset { rate = 0f },
        },
    };
}
