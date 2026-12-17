using System.Collections.Generic;
using System.IO;
using System.Linq;
using Perfume;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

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

    /// <summary>Gives a new world the next free code, not yet ticked for the build. Worlds already listed stay as they are.</summary>
    static void AddToRegistry(string fragranceName, string worldPath)
    {
        var registry = EnsureRegistry();
        if (registry.worlds.Any(w => w.scenePath == worldPath))
            return;
        registry.worlds = registry.worlds.Append(new WorldEntry { code = registry.worlds.Max(w => w.code) + 1, fragranceName = fragranceName, scenePath = worldPath }).ToArray();
        EditorUtility.SetDirty(registry);
        AssetDatabase.SaveAssets();
    }

    /// <summary>Creates a perfume (profile, world scene, shelf and registry entry) and rebuilds the entrance. Returns null if the name is taken.</summary>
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
        AddToRegistry(displayName, worldPath);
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

    /// <summary>
    /// For a teammate's world scene: gives every renderer under the World Rig a Perfume material, so it
    /// dissolves in with the world and, under Spawn Top / Heart / Base, appears with that tone. Colour,
    /// texture, smoothness and glow come from the original; the new materials go next to the scene.
    /// </summary>
    [MenuItem(k_Menu + "Prepare World Materials (open world scene)", priority = 6)]
    public static void PrepareWorldMaterials()
    {
        var scene = SceneManager.GetActiveScene();
        var rig = scene.GetRootGameObjects().Select(g => g.GetComponentInChildren<WorldRig>(true)).FirstOrDefault(r => r != null);
        if (rig == null)
        {
            Debug.LogError("[Perfume] Open your world scene first (Assets/Scenes/Worlds/<Name>_World.unity): this scene has no World Rig.");
            return;
        }

        var folder = $"{Path.GetDirectoryName(scene.path).Replace('\\', '/')}/{scene.name}_Materials";
        var made = new Dictionary<(Material, int), Material>();
        var changed = 0;
        foreach (var renderer in rig.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is ParticleSystemRenderer)
                continue;
            var group = GroupOf(rig, renderer.transform);
            var materials = renderer.sharedMaterials;
            var dirty = false;
            for (var i = 0; i < materials.Length; i++)
            {
                var source = materials[i];
                if (source == null || (source.shader.name.StartsWith("Perfume/") && (!source.HasProperty("_Group") || Mathf.Approximately(source.GetFloat("_Group"), group))))
                    continue;
                if (!made.TryGetValue((source, group), out var converted))
                {
                    converted = ToPerfumeMaterial(source, group, folder);
                    made[(source, group)] = converted;
                }

                materials[i] = converted;
                dirty = true;
            }

            if (dirty)
            {
                renderer.sharedMaterials = materials;
                changed++;
            }

            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        var outside = scene.GetRootGameObjects().Where(g => g != rig.gameObject).Sum(g => g.GetComponentsInChildren<Renderer>(true).Length);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Perfume] {scene.name}: {changed} object(s) now use Perfume materials ({made.Count} new in {folder}).");
        if (outside > 0)
            Debug.LogWarning($"[Perfume] {outside} object(s) are outside 'World Rig'. Drag them under it (into Spawn Top, Spawn Heart or Spawn Base to tie them to a tone), then run this again.");
    }

    /// <summary>Spawn Top / Heart / Base give their tone's group; anything else under the rig is always there.</summary>
    static int GroupOf(WorldRig rig, Transform t)
    {
        for (var layer = 0; layer < 3; layer++)
        {
            var group = rig.SpawnGroup(layer);
            if (group != null && t.IsChildOf(group))
                return GroupTop + layer;
        }

        return GroupWorld;
    }

    static Material ToPerfumeMaterial(Material source, int group, string folder)
    {
        var suffix = group == GroupWorld ? "" : $"_{PerfumeProfile.LayerName(group - GroupTop)}";
        Material material;
        if (source.shader.name.StartsWith("Perfume/"))
        {
            material = new Material(source);
        }
        else
        {
            material = new Material(Shader.Find("Perfume/Dissolve Lit"));
            var colour = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
            var map = source.HasProperty("_BaseMap") ? "_BaseMap" : source.HasProperty("_MainTex") ? "_MainTex" : null;
            material.SetColor(s_BaseColor, new Color(colour.r, colour.g, colour.b, 1f));
            if (map != null && source.GetTexture(map) != null)
            {
                material.SetTexture(s_BaseMap, source.GetTexture(map));
                material.SetTextureScale(s_BaseMap, source.GetTextureScale(map));
                material.SetTextureOffset(s_BaseMap, source.GetTextureOffset(map));
            }

            material.SetFloat("_Smoothness", source.HasProperty("_Smoothness") ? source.GetFloat("_Smoothness") : source.HasProperty("_Glossiness") ? source.GetFloat("_Glossiness") : 0.3f);
            material.SetColor("_EmissionColor", source.IsKeywordEnabled("_EMISSION") && source.HasProperty("_EmissionColor") ? source.GetColor("_EmissionColor") : Color.black);
            material.SetFloat("_Cull", source.HasProperty("_Cull") ? source.GetFloat("_Cull") : 2f);
            if (source.HasProperty("_AlphaClip") && source.GetFloat("_AlphaClip") > 0.5f && source.HasProperty("_Cutoff"))
                material.SetFloat("_Cutoff", source.GetFloat("_Cutoff"));
            if (source.renderQueue > 2500)
                Debug.LogWarning($"[Perfume] '{source.name}' was see-through; its Perfume copy is solid. For glass or petals, give it a Perfume/Petal material instead.");
            material.enableInstancing = true;
        }

        material.SetFloat("_Group", group);
        return SaveAsset(material, $"{folder}/{source.name}{suffix}.mat");
    }
}
