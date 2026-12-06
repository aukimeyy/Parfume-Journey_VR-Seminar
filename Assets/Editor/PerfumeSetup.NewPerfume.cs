using System.Linq;
using Perfume;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Perfume Tryout > New Perfume…: adds one more perfume to the table. It copies the empty
/// world template into its own scene, writes a profile whose world layers and spec card start from
/// Mojave Ghost's (so every field is filled and easy to edit), puts it on the shelf and rebuilds the
/// entrance, which lays the slots out on a longer table. The bottle starts as the Mojave Ghost model
/// until a perfume-specific prefab is assigned on the profile.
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
        EditorGUILayout.HelpBox("Creates a profile, a world scene (copied from the template) and a table slot. Fill the world scene's Top, Heart and Base groups afterwards.", MessageType.Info);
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

    /// <summary>Creates a perfume (profile, world scene, shelf entry) and rebuilds the entrance. Returns null if the name is taken.</summary>
    public static PerfumeProfile CreatePerfume(string displayName, string brand, GameObject bottlePrefab = null, bool rebuildEntrance = true)
    {
        var id = new string(displayName.Where(char.IsLetterOrDigit).ToArray());
        var profilePath = $"{ProfilesFolder}/{id}.asset";
        var worldPath = $"{WorldsFolder}/{id}_World.unity";
        if (id.Length == 0 || AssetDatabase.LoadAssetAtPath<PerfumeProfile>(profilePath) != null)
        {
            Debug.LogError($"[Perfume] A perfume called '{displayName}' already exists (or the name has no letters).");
            return null;
        }

        var mojave = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(MojaveProfilePath);
        if (mojave == null || !System.IO.File.Exists(TemplateWorldPath))
        {
            Debug.LogError("[Perfume] Run 'Build All' once first (the new perfume starts from the template world and Mojave Ghost's settings).");
            return null;
        }

        EnsureFolder(WorldsFolder);
        if (!AssetDatabase.CopyAsset(TemplateWorldPath, worldPath))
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
        p.layerTimes = LayerTimes.Default;
        p.worldScenePath = worldPath;
        p.top = p.heart = p.@base = NeutralLayer();
        // Deep copies, so editing the new perfume never changes Mojave Ghost.
        p.worldLayers = mojave.worldLayers.Select(l => JsonUtility.FromJson<WorldLayer>(JsonUtility.ToJson(l))).ToArray();
        p.bottlePrefab = bottlePrefab != null ? bottlePrefab : mojave.bottlePrefab;
        p.ingredients = new IngredientDisplay[0];
        p.specCard = new SpecCardData
        {
            brand = brand.ToUpperInvariant(),
            name = displayName.ToUpperInvariant(),
            subtitle = "Eau de Parfum · 100 ml",
            rows = new[]
            {
                new SpecRow { label = "Fragrance family", value = "" },
                new SpecRow { label = "Top notes", value = "" },
                new SpecRow { label = "Heart notes", value = "" },
                new SpecRow { label = "Base notes", value = "" },
            },
            ingredients = "",
            footer = "Hold the bottle to step into its world.",
        };
        AssetDatabase.CreateAsset(p, profilePath);

        var shelf = LoadShelf();
        shelf.profiles = shelf.profiles.Where(x => x != null).Append(p).ToArray();
        EditorUtility.SetDirty(shelf);
        AssetDatabase.SaveAssets();
        Note("New perfume", "set", $"{displayName}: {profilePath}, {worldPath}");
        if (rebuildEntrance)
            BuildEntrance();
        return p;
    }
}
