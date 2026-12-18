using System.Collections.Generic;
using System.IO;
using System.Linq;
using Perfume;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// The Core scene, which stays loaded through the whole visit: the rig with hands, the UI input, the visit's
/// systems (session, loader, dissolve, log, panels) and the rock's socket. Also the world registry, the
/// build's scene list and the lighting settings every world scene needs.
/// </summary>
public static partial class PerfumeSetup
{
    public const string RegistryPath = Root + "/WorldRegistry.asset";
    const string k_ShadersPath = Root + "/Shaders/WorldShaders.shadervariants";

    [MenuItem(k_Menu + "6a Build Core (rig, panels, session)", priority = 58)]
    public static void BuildCore()
    {
        var scene = OpenScene(SessionManager.ScenePath);
        var registry = EnsureRegistry();
        RemoveRoots(scene, k_SystemsRoot);
        var origin = EnsureRig(scene);
        origin.Camera.farClipPlane = 1000f;
        EnsureSceneSystems(scene);

        var systems = new GameObject(k_SystemsRoot);
        systems.AddComponent<QuestFoveation>();
        var loader = systems.AddComponent<WorldLoader>();
        var worlds = systems.AddComponent<PerfumeWorldManager>();
        // The transition glow (Phase 4): a warm white, the same as the camera's background, so even the first fade-in
        // from the empty start space is seamless.
        Set(worlds, "m_HazeColor", k_GlowColor);
        var session = systems.AddComponent<PerfumeSession>();
        var log = systems.AddComponent<SessionLogger>();
        var gaze = systems.AddComponent<GazeSampler>();
        var manager = systems.AddComponent<SessionManager>();
        Set(worlds, "m_Loader", loader);
        Set(session, "m_Worlds", worlds);
        Set(session, "m_WorldReturn", BuildWorldReturn(systems.transform));
        Set(log, "m_Session", session);
        Set(gaze, "m_Log", log);
        Set(gaze, "m_Session", session);
        Set(manager, "m_Registry", registry);
        Set(manager, "m_Worlds", worlds);
        Set(manager, "m_Session", session);
        Set(manager, "m_Log", log);
        Set(manager, "m_Shaders", BuildShaderCollection());
        BuildMenu(systems.transform, session);
        BuildParticipantPanel(systems.transform, manager, registry);
        Set(manager, "m_EndPanel", BuildEndPanel(systems.transform, manager));

        // Core brings no lighting of its own: no lights, sky or fog, only a plain grey so the hands are visible
        // at the start panel. The showroom and the worlds bring theirs.
        RenderSettings.skybox = null;
        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.6f, 0.6f, 0.6f);

        SaveScene(scene);
        UpdateSceneList();
        Summary("Core");
    }

    /// <summary>What the visitor sees when the time is up, 28 x 16 cm; the post-survey replaces it later.</summary>
    static EndPanel BuildEndPanel(Transform parent, SessionManager manager)
    {
        var root = new GameObject("End Panel");
        root.transform.SetParent(parent, false);
        var panel = root.AddComponent<EndPanel>();
        var ink = Hex("#1F1C19");
        var canvas = WorldCanvas("End Of Visit", root.transform, new Vector2(280f, 160f), new Vector3(0f, 1.4f, 0.7f), Quaternion.identity, true);
        var group = canvas.gameObject.AddComponent<CanvasGroup>();
        Panel(canvas, Hex("#FAF8F4"));
        Text(canvas, "Title", "THANK YOU", 18f, FontStyles.Normal, new Vector2(0.05f, 0.7f), new Vector2(0.95f, 0.9f), ink, TextAlignmentOptions.Center).characterSpacing = 8f;
        Text(canvas, "Message", "Your visit has ended. Please tell the researcher.", 10f, FontStyles.Normal, new Vector2(0.05f, 0.45f), new Vector2(0.95f, 0.68f), Hex("#6E665C"), TextAlignmentOptions.Center);
        var (finish, _, label) = UIButton(canvas, "Finish Button", "FINISH (RESEARCHER)", new Vector2(0.25f, 0.1f), new Vector2(0.75f, 0.33f), Hex("#E9E5DE"), ink, 8f);
        label.characterSpacing = 4f;
        Set(panel, "m_Manager", manager);
        Set(panel, "m_Panel", group);
        Set(panel, "m_Finish", finish);
        return panel;
    }

    // ------------------------------------------------------------------ Registry and scene list

    public static WorldRegistry LoadRegistry() => AssetDatabase.LoadAssetAtPath<WorldRegistry>(RegistryPath);

    /// <summary>Creates the registry with the study's four codes; an existing one is never changed.</summary>
    static WorldRegistry EnsureRegistry()
    {
        var registry = LoadRegistry();
        if (registry != null)
            return registry;
        registry = ScriptableObject.CreateInstance<WorldRegistry>();
        registry.worlds = new[]
        {
            new WorldEntry { code = 1, fragranceName = "Alto Astral", scenePath = $"{WorldsFolder}/Perfume2_World.unity" },
            new WorldEntry { code = 2, fragranceName = "Mojave Ghost", scenePath = MojaveWorldPath, inBuild = true },
            new WorldEntry { code = 3, fragranceName = "Blanche", scenePath = $"{WorldsFolder}/Perfume3_World.unity" },
            new WorldEntry { code = 4, fragranceName = "Rose of No Man's Land", scenePath = $"{WorldsFolder}/Perfume4_World.unity" },
        };
        AssetDatabase.CreateAsset(registry, RegistryPath);
        Note("World registry", "set", RegistryPath);
        return registry;
    }

    /// <summary>Puts Core, the showroom and every world ticked "In Build" in the registry into the APK, in that order.</summary>
    [MenuItem(k_Menu + "6c Update Build Scene List (from the registry)", priority = 62)]
    public static void UpdateSceneList()
    {
        var profile = LoadQuestProfile();
        if (profile == null)
        {
            Debug.LogError($"[Perfume] The build profile {ProfilePath} is missing. Run '1a Create Meta Quest Build Profile' first.");
            return;
        }

        SetProfileScenes(profile, BuildScenes());
        AssetDatabase.SaveAssets();
    }

    static string[] BuildScenes() => new[] { SessionManager.ScenePath, ScenePath }.Concat(LoadRegistry().worlds.Where(w => w.inBuild).Select(w => w.scenePath)).ToArray();

    // ------------------------------------------------------------------ Lighting settings of a world scene

    /// <summary>
    /// Gives every world scene its own sky, fog and ambient settings without touching anything else in it. The
    /// fog has to be on in the saved scene: Unity leaves fog modes out of the build that no scene uses.
    /// </summary>
    [MenuItem(k_Menu + "5c Apply World Lighting Settings (all worlds)", priority = 56)]
    public static void ApplyWorldLighting()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        var worlds = LoadProfiles().Where(p => p.HasWorld).Select(p => (p.worldScenePath, AssetDatabase.GetAssetPath(p))).Append((TemplateWorldPath, MojaveProfilePath)).ToList();
        foreach (var (path, profilePath) in worlds)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            SetWorldLighting(AssetDatabase.LoadAssetAtPath<PerfumeProfile>(profilePath).World(0), scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<WorldRig>(true)).First(r => r != null));
            SaveScene(scene);
            Note($"World lighting {scene.name}", "set", "no skybox (the sky is a mesh), linear fog and flat ambient from the top tone");
        }

        Summary("World lighting");
    }

    static void SetWorldLighting(WorldLayer first, WorldRig rig)
    {
        RenderSettings.skybox = null;
        RenderSettings.sun = rig.Sun;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = first.fogColor;
        RenderSettings.fogStartDistance = first.fogStart;
        RenderSettings.fogEndDistance = first.fogEnd;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = first.ambientColor;
    }

    // ------------------------------------------------------------------ Shader warm-up

    /// <summary>The variants of the Perfume shaders a world can need: with each fog mode of the dissolve, and for both eyes at once.</summary>
    static ShaderVariantCollection BuildShaderCollection()
    {
        var collection = AssetDatabase.LoadAssetAtPath<ShaderVariantCollection>(k_ShadersPath);
        if (collection == null)
        {
            collection = new ShaderVariantCollection();
            AssetDatabase.CreateAsset(collection, k_ShadersPath);
        }

        collection.Clear();
        foreach (var name in new[] { "Perfume/Dissolve Lit", "Perfume/Petal", "Perfume/Sky", "Perfume/Blob Shadow", "Perfume/Glass", "Perfume/Desert", "Perfume/Sky Photo" })
        {
            var shader = Shader.Find(name);
            foreach (var fog in new[] { null, "FOG_EXP", "FOG_LINEAR" })
            foreach (var lights in new[] { null, "_ADDITIONAL_LIGHTS" })
            foreach (var instancing in new[] { null, "INSTANCING_ON" })
            foreach (var eyes in new[] { null, "STEREO_MULTIVIEW_ON" })
            {
                var keywords = new[] { fog, lights, instancing, eyes }.Where(k => k != null).ToArray();
                try
                {
                    collection.Add(new ShaderVariantCollection.ShaderVariant(shader, PassType.ScriptableRenderPipeline, keywords));
                }
                catch (System.ArgumentException)
                {
                    // This shader has no such variant (the sky has no fog, for example).
                }
            }
        }

        EditorUtility.SetDirty(collection);
        Note("Shader warm-up", "set", $"{collection.variantCount} variants of {collection.shaderCount} shaders in {k_ShadersPath}");
        return collection;
    }
}
