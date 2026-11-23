using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Essence.EditorTools;
using Unity.XR.CoreUtils;
using Unity.XR.CoreUtils.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEditor.Presets;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Feedback;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;
using Object = UnityEngine.Object;
using Sample = UnityEditor.PackageManager.UI.Sample;

/// <summary>
/// Idempotent Meta Quest 3 setup (OpenXR + XR Interaction Toolkit 3, no Meta XR SDK).
/// Every step can be rerun from the Tools/Quest Setup menu or headless with
/// -batchmode -quit -buildTarget Android -executeMethod QuestSetup.&lt;Method&gt;.
/// </summary>
public static class QuestSetup
{
    // ------------------------------------------------------------------ PROJECT DETAILS
    // Edit these to point the setup at another showroom, then rerun the menu items.
    internal const string k_ScenePath = "Assets/Scenes/Showroom.unity";
    static readonly Vector2 k_CustomerStartXZ = new Vector2(0f, -3f);
    internal const string k_FloorName = "Floor";
    internal static readonly string[] k_ProductNames = { "Product_1", "Product_2", "Product_3" };
    const string k_SocketProductName = "Product_1";
    internal const string k_TableName = "Table";
    internal const string k_CanvasName = "InfoPanelCanvas";
    internal const string k_ButtonName = "InfoButton";
    const string k_ClickClipPath = "Assets/Audio/Placeholder_Click.wav";   // "" for none
    const string k_PickupClipPath = "Assets/Audio/Placeholder_Pickup.wav"; // "" for none
    // ----------------------------------------------------------------------------------

    const string k_Menu = "Tools/Quest Setup/";
    const BuildTargetGroup k_Group = BuildTargetGroup.Android;
    const string k_ApkPath = "Builds/Showroom.apk";
    const string k_SamplesRoot = "Assets/Samples/XR Interaction Toolkit/3.3.2/";
    const string k_RigPrefabPath = k_SamplesRoot + "Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    const string k_UIModulePresetPath = k_SamplesRoot + "Starter Assets/Presets/XRI Default XR UI Input Module.preset";
    const string k_SimulatorPrefabPath = k_SamplesRoot + "XR Device Simulator/XR Device Simulator.prefab";
    const string k_SimulatorName = "XR Device Simulator (REMOVE BEFORE BUILD)";
    const string k_SocketName = "ProductSocket";

    // XRI interaction layer indices. Starter Assets reserves 31 for teleportation.
    const int k_DefaultLayer = 0;
    const int k_SocketLayer = 1;
    const int k_TeleportLayer = 31;

    static void Log(string message) => Debug.Log("[QuestSetup] " + message);
    static void Warn(string message) => Debug.LogWarning("[QuestSetup] WARNING " + message);
    static void Manual(string message) => Debug.LogWarning("[QuestSetup] MANUAL " + message);

    // ---------------------------------------------------------------- Phase 2 + 3

    [MenuItem(k_Menu + "1 Project Settings", priority = 1)]
    public static void ProjectSettings()
    {
        SwitchToAndroid();
        ApplyPlayerSettings();
        ApplyUrpSettings();
        ConfigureXRLoader();
        ConfigureOpenXRFeatures();
        RunProjectValidation();
        AssetDatabase.SaveAssets();
        Log("Project Settings done.");
    }

    static void SwitchToAndroid()
    {
        if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
        {
            Log("Active build target already Android.");
            return;
        }

        var switched = EditorUserBuildSettings.SwitchActiveBuildTarget(k_Group, BuildTarget.Android);
        Log(switched ? "Switched active build target to Android." : "FAILED to switch build target to Android.");
    }

    static void ApplyPlayerSettings()
    {
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.textureCompressionFormats = new[] { TextureCompressionFormat.ASTC };
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });

        // No public API for these two; they are plain serialized fields of PlayerSettings.
        var playerSettings = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));

        var inputHandler = playerSettings.FindProperty("activeInputHandler");
        if (inputHandler != null)
        {
            // 0 = legacy Input Manager, 1 = Input System Package, 2 = Both.
            if (inputHandler.intValue == 0)
            {
                inputHandler.intValue = 2;
                Log("Active Input Handling was legacy only; set to Both.");
            }
            else
            {
                Log($"Active Input Handling kept at {(inputHandler.intValue == 1 ? "Input System Package (New)" : "Both")}.");
            }
        }

        var msaaFallback = playerSettings.FindProperty("unsupportedMSAAFallback");
        if (msaaFallback == null)
        {
            Manual("Player > Android > MSAA Fallback: property not found, set it to Upgrade by hand.");
        }
        else if (msaaFallback.propertyType == SerializedPropertyType.Enum)
        {
            var index = Array.FindIndex(msaaFallback.enumNames, n => n.Equals("Upgrade", StringComparison.OrdinalIgnoreCase));
            if (index >= 0)
            {
                msaaFallback.enumValueIndex = index;
                Log($"MSAA Fallback = Upgrade (options: {string.Join(", ", msaaFallback.enumNames)}).");
            }
            else
            {
                Manual($"MSAA Fallback: no 'Upgrade' option among [{string.Join(", ", msaaFallback.enumNames)}].");
            }
        }
        else
        {
            Manual($"MSAA Fallback is stored as raw {msaaFallback.propertyType} = {msaaFallback.intValue}; confirm it shows Upgrade in Player > Android > Other Settings.");
        }

        playerSettings.ApplyModifiedPropertiesWithoutUndo();

        Log($"Player: minSdk={PlayerSettings.Android.minSdkVersion}, backend={PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)}, " +
            $"arch={PlayerSettings.Android.targetArchitectures}, textures={string.Join("/", PlayerSettings.Android.textureCompressionFormats)}, " +
            $"graphics={string.Join("/", PlayerSettings.GetGraphicsAPIs(BuildTarget.Android))}, id={PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)}");
    }

    static void ApplyUrpSettings()
    {
        var levels = QualitySettings.GetActiveQualityLevelsForPlatform("Android");
        var touched = new HashSet<UniversalRenderPipelineAsset>();
        foreach (var level in levels)
        {
            var asset = QualitySettings.GetRenderPipelineAssetAt(level) as UniversalRenderPipelineAsset;
            if (asset == null)
                asset = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (asset == null || !touched.Add(asset))
                continue;

            asset.renderScale = 1.0f;
            asset.msaaSampleCount = 4;
            EditorUtility.SetDirty(asset);
            Log($"URP asset '{asset.name}' (quality '{QualitySettings.names[level]}'): renderScale={asset.renderScale}, MSAA={asset.msaaSampleCount}x.");
        }

        if (touched.Count == 0)
            Debug.LogError("[QuestSetup] No URP asset is active for Android. This project must use URP; stopping here is required.");
    }

    static void ConfigureXRLoader()
    {
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget) || perTarget == null)
        {
            var guid = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget").FirstOrDefault();
            if (guid != null)
                perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AssetDatabase.GUIDToAssetPath(guid));

            if (perTarget == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/XR"))
                    AssetDatabase.CreateFolder("Assets", "XR");
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                Log("Created Assets/XR/XRGeneralSettingsPerBuildTarget.asset.");
            }

            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
        }

        if (!perTarget.HasManagerSettingsForBuildTarget(k_Group))
            perTarget.CreateDefaultManagerSettingsForBuildTarget(k_Group);

        var manager = perTarget.ManagerSettingsForBuildTarget(k_Group);
        var openXRLoaderName = typeof(OpenXRLoader).FullName;

        foreach (var loader in manager.activeLoaders.Where(l => l != null && !(l is OpenXRLoader)).ToList())
        {
            XRPackageMetadataStore.RemoveLoader(manager, loader.GetType().FullName, k_Group);
            Log($"Removed XR loader {loader.GetType().FullName} from Android.");
        }

        if (!XRPackageMetadataStore.AssignLoader(manager, openXRLoaderName, k_Group))
            Debug.LogError("[QuestSetup] XRPackageMetadataStore.AssignLoader failed for OpenXRLoader.");

        perTarget.SettingsForBuildTarget(k_Group).InitManagerOnStart = true;
        EditorUtility.SetDirty(perTarget);
        EditorUtility.SetDirty(manager);

        Log("Android XR loaders: " + string.Join(", ", manager.activeLoaders.Select(l => l == null ? "null" : l.GetType().Name)));
    }

    static void ConfigureOpenXRFeatures()
    {
        FeatureHelpers.RefreshFeatures(k_Group);

        var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(k_Group);
        if (settings == null)
        {
            Debug.LogError("[QuestSetup] No OpenXR settings for Android after RefreshFeatures.");
            return;
        }

        var wanted = new[]
        {
            MetaQuestTouchPlusControllerProfile.featureId,
            HandInteractionProfile.featureId,
            MetaQuestFeature.featureId,
        };

        foreach (var id in wanted)
        {
            var feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(k_Group, id);
            if (feature == null)
            {
                Debug.LogError($"[QuestSetup] OpenXR feature '{id}' not found for Android.");
                continue;
            }

            feature.enabled = true;
            EditorUtility.SetDirty(feature);
        }

        EditorUtility.SetDirty(settings);
        Log("Android OpenXR features enabled: " + string.Join(", ", settings.GetFeatures().Where(f => f != null && f.enabled).Select(f => f.name)));
    }

    // ---------------------------------------------------------------- Validation

    [MenuItem(k_Menu + "1b Run Project Validation", priority = 2)]
    public static void RunProjectValidation()
    {
        // Some fixes only add a scripting define, which takes effect after the next recompile.
        // Each fix is applied once per run so those do not loop; rerun this step to confirm they cleared.
        const int maxPasses = 6;
        var applied = new HashSet<string>();
        for (var pass = 1; pass <= maxPasses; pass++)
        {
            var fixableOpenXR = OpenXRIssues().Where(i => i.fixIt != null && i.fixItAutomatic && applied.Add(i.message)).ToList();
            var fixableCore = CoreUtilsIssues().Where(i => i.FixIt != null && i.FixItAutomatic && applied.Add(i.Message)).ToList();
            if (fixableOpenXR.Count == 0 && fixableCore.Count == 0)
                break;

            foreach (var issue in fixableOpenXR)
            {
                Log($"Validation fix (OpenXR, pass {pass}): {issue.message}");
                issue.fixIt();
            }

            foreach (var issue in fixableCore)
            {
                Log($"Validation fix ({issue.Category}, pass {pass}): {issue.Message}");
                issue.FixIt();
            }

            // Not every fix marks the settings object it edits as dirty.
            var openXRSettings = OpenXRSettings.GetSettingsForBuildTargetGroup(k_Group);
            if (openXRSettings != null)
                EditorUtility.SetDirty(openXRSettings);
            AssetDatabase.SaveAssets();
        }

        var remainingOpenXR = OpenXRIssues().Where(i => !applied.Contains(i.message) || !i.fixItAutomatic).ToList();
        var remainingCore = CoreUtilsIssues().Where(i => !applied.Contains(i.Message) || !i.FixItAutomatic).ToList();
        foreach (var issue in remainingOpenXR)
            Debug.LogWarning($"[QuestSetup] VALIDATION REMAINING ({(issue.error ? "error" : "warning")}, OpenXR): {issue.message}");
        foreach (var issue in remainingCore)
            Debug.LogWarning($"[QuestSetup] VALIDATION REMAINING ({(issue.Error ? "error" : "warning")}, {issue.Category}): {issue.Message}");

        var errors = remainingOpenXR.Count(i => i.error) + remainingCore.Count(i => i.Error);
        Log($"Project Validation: {errors} error(s), {remainingOpenXR.Count + remainingCore.Count - errors} warning(s) remaining for Android.");
    }

    /// <summary>
    /// Batch-mode entry point (run WITHOUT -quit). Sample packages register their validation rules on
    /// EditorApplication.delayCall, which has not fired yet when -executeMethod runs, so wait a few
    /// editor updates before validating, then exit.
    /// </summary>
    public static void RunProjectValidationBatch()
    {
        var frames = 0;
        EditorApplication.update += Tick;

        void Tick()
        {
            if (++frames < 20)
                return;

            EditorApplication.update -= Tick;
            try
            {
                RunProjectValidation();
            }
            finally
            {
                EditorApplication.Exit(0);
            }
        }
    }

    static List<OpenXRFeature.ValidationRule> OpenXRIssues()
    {
        var issues = new List<OpenXRFeature.ValidationRule>();
        OpenXRProjectValidation.GetCurrentValidationIssues(issues, k_Group);
        return issues;
    }

    // XR Core Utils keeps the rule list (XRI, XR Hands and OpenXR rules shown in
    // Project Settings > XR Plug-in Management > Project Validation) behind an internal method.
    static List<BuildValidationRule> CoreUtilsIssues()
    {
        var failures = new HashSet<BuildValidationRule>();
        var method = typeof(BuildValidator).GetMethod("GetCurrentValidationIssues", BindingFlags.Static | BindingFlags.NonPublic);
        if (method == null)
        {
            Manual("XR Core Utils validation API changed; open Project Validation and press Fix All by hand.");
            return new List<BuildValidationRule>();
        }

        method.Invoke(null, new object[] { failures, k_Group });
        return failures.ToList();
    }

    // ---------------------------------------------------------------- Samples

    static readonly (string package, string sample)[] k_Samples =
    {
        ("com.unity.xr.interaction.toolkit", "Starter Assets"),
        ("com.unity.xr.interaction.toolkit", "XR Device Simulator"),
    };

    [MenuItem(k_Menu + "1c Import XRI Samples", priority = 3)]
    public static void ImportSamples()
    {
        foreach (var (package, sampleName) in k_Samples)
        {
            var sample = Sample.FindByPackage(package, string.Empty).FirstOrDefault(s => s.displayName == sampleName);
            if (string.IsNullOrEmpty(sample.displayName))
            {
                Debug.LogError($"[QuestSetup] Sample '{sampleName}' not found in {package}.");
                continue;
            }

            if (sample.isImported)
            {
                Log($"Sample '{sampleName}' already imported at {sample.importPath}.");
                continue;
            }

            var ok = sample.Import(Sample.ImportOptions.HideImportWindow | Sample.ImportOptions.OverridePreviousImports);
            Log($"Sample '{sampleName}' import {(ok ? "ok" : "FAILED")} -> {sample.importPath}.");
        }

        AssetDatabase.Refresh();
    }

    // ---------------------------------------------------------------- Scene helpers

    static Scene OpenShowroom()
    {
        var active = SceneManager.GetActiveScene();
        if (active.path == k_ScenePath)
            return active;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(k_ScenePath) == null)
            throw new InvalidOperationException($"Showroom scene not found at {k_ScenePath}. Edit PROJECT DETAILS in QuestSetup.cs.");

        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            throw new OperationCanceledException("Scene switch cancelled.");

        return EditorSceneManager.OpenScene(k_ScenePath, OpenSceneMode.Single);
    }

    static void SaveShowroom(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    static GameObject Find(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                    return child.gameObject;
            }
        }

        return null;
    }

    static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

    static T GetOrAdd<T>(GameObject go) where T : Component => go.TryGetComponent<T>(out var component) ? component : go.AddComponent<T>();

    // Prefab instances only keep a direct property change if it is recorded as an override.
    static void Dirty(Object target)
    {
        EditorUtility.SetDirty(target);
        if (PrefabUtility.IsPartOfPrefabInstance(target))
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }

    static void SetSerialized(Object target, string property, Action<SerializedProperty> set)
    {
        var serialized = new SerializedObject(target);
        var found = serialized.FindProperty(property);
        if (found == null)
        {
            Warn($"{target.GetType().Name}.{property} not found on '{target.name}'.");
            return;
        }

        set(found);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static Bounds WorldBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return new Bounds(go.transform.position, Vector3.zero);

        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1))
            bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    static void RemoveComponentOrObject(Component component)
    {
        var go = component.gameObject;
        var onlyThis = go.GetComponents<Component>().Length == 2 && go.transform.childCount == 0;
        if (onlyThis)
            Object.DestroyImmediate(go);
        else
            Object.DestroyImmediate(component);
    }

    static void AddVoidListener(UnityEventBase unityEvent, Object target, string method, UnityAction call)
    {
        for (var i = 0; i < unityEvent.GetPersistentEventCount(); i++)
        {
            if (unityEvent.GetPersistentTarget(i) == target && unityEvent.GetPersistentMethodName(i) == method)
                return;
        }

        UnityEventTools.AddVoidPersistentListener(unityEvent, call);
    }

    static AudioClip LoadClip(string path) => string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(path);

    // ---------------------------------------------------------------- Phase 4: rig

    [MenuItem(k_Menu + "2 Scene Rig", priority = 20)]
    public static void SceneRig()
    {
        var scene = OpenShowroom();

        foreach (var camera in All<Camera>())
        {
            if (camera.GetComponentInParent<XROrigin>(true) != null)
                continue;
            if (!camera.CompareTag("MainCamera") && camera.name != "Main Camera")
                continue;

            Log($"Deleted scene camera '{camera.name}' (the XR rig brings its own).");
            Object.DestroyImmediate(camera.gameObject);
        }

        var origin = All<XROrigin>().FirstOrDefault();
        if (origin == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_RigPrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[QuestSetup] Rig prefab missing at {k_RigPrefabPath}. Run '1c Import XRI Samples' first.");
                return;
            }

            origin = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponent<XROrigin>();
            Log("Instantiated XR Origin (XR Rig) from Starter Assets.");
        }

        // Session 3 deck, slides 10-11: the rig carries Left and Right Hand (XR Hands) next to the controllers.
        origin = EssenceHands.EnsureHandRig(origin);

        origin.transform.SetPositionAndRotation(new Vector3(k_CustomerStartXZ.x, 0f, k_CustomerStartXZ.y), Quaternion.identity);
        Dirty(origin.transform);
        SetSerialized(origin, "m_RequestedTrackingOriginMode", p => p.intValue = (int)XROrigin.TrackingOriginMode.Floor);
        EnsureTag("Player");
        origin.gameObject.tag = "Player";
        Dirty(origin.gameObject);
        Log($"XR Origin at {origin.transform.position}, Tracking Origin Mode = Floor, tag = Player.");

        var managers = All<XRInteractionManager>();
        if (managers.Length == 0)
        {
            new GameObject("XR Interaction Manager", typeof(XRInteractionManager));
            Log("Created XR Interaction Manager.");
        }

        foreach (var extra in managers.Skip(1))
        {
            Log($"Removed duplicate XR Interaction Manager on '{extra.name}'.");
            RemoveComponentOrObject(extra);
        }

        var eventSystems = All<EventSystem>();
        var eventSystem = eventSystems.FirstOrDefault();
        if (eventSystem == null)
            eventSystem = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();

        foreach (var extra in eventSystems.Skip(1))
        {
            Log($"Removed duplicate EventSystem '{extra.name}'.");
            Object.DestroyImmediate(extra.gameObject);
        }

        foreach (var module in eventSystem.GetComponents<BaseInputModule>())
        {
            if (module is XRUIInputModule)
                continue;

            Log($"Removed {module.GetType().Name} from EventSystem.");
            Object.DestroyImmediate(module);
        }

        if (eventSystem.GetComponent<XRUIInputModule>() == null)
        {
            var module = eventSystem.gameObject.AddComponent<XRUIInputModule>();
            var preset = AssetDatabase.LoadAssetAtPath<Preset>(k_UIModulePresetPath);
            var applied = preset != null && preset.CanBeAppliedTo(module) && preset.ApplyTo(module);
            Log($"Added XR UI Input Module to EventSystem (XRI default input actions preset {(applied ? "applied" : "NOT applied")}).");
        }

        var simulator = All<XRDeviceSimulator>().FirstOrDefault();
        if (simulator == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_SimulatorPrefabPath);
            if (prefab != null)
                simulator = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponent<XRDeviceSimulator>();
            else
                Warn($"Simulator prefab missing at {k_SimulatorPrefabPath}.");
        }

        if (simulator != null)
        {
            // EditorOnly objects are stripped from player builds but still work in Play mode.
            simulator.gameObject.name = k_SimulatorName;
            simulator.gameObject.tag = "EditorOnly";
            Dirty(simulator.gameObject);
            Log($"'{k_SimulatorName}' present, tagged EditorOnly.");
        }

        var buildScenes = EditorBuildSettings.scenes.Where(s => s.path != k_ScenePath).ToList();
        buildScenes.Insert(0, new EditorBuildSettingsScene(k_ScenePath, true));
        EditorBuildSettings.scenes = buildScenes.ToArray();
        Log("Build scene list: " + string.Join(", ", buildScenes.Select(s => $"{s.path}{(s.enabled ? "" : " (disabled)")}")));

        SaveShowroom(scene);
        Log("Scene Rig done.");
    }

    static void EnsureTag(string tag)
    {
        if (UnityEditorInternal.InternalEditorUtility.tags.Contains(tag))
            return;

        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = tagManager.FindProperty("tags");
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedPropertiesWithoutUndo();
        Log($"Created tag '{tag}'.");
    }

    // ---------------------------------------------------------------- Phase 5: interactions

    [MenuItem(k_Menu + "3 Interactions", priority = 21)]
    public static void Interactions()
    {
        var scene = OpenShowroom();

        EnsureInteractionLayer(k_SocketLayer, "Socket");
        EnsureInteractionLayer(k_TeleportLayer, "Teleport");

        var origin = All<XROrigin>().FirstOrDefault();
        if (origin == null)
        {
            Debug.LogError("[QuestSetup] No XR Origin in the scene. Run '2 Scene Rig' first.");
            return;
        }

        SetupRig(origin);

        foreach (var productName in k_ProductNames)
        {
            var product = Find(scene, productName);
            if (product == null)
                Warn($"Product '{productName}' not found in the scene.");
            else
                SetupProduct(product, productName == k_SocketProductName);
        }

        SetupTeleport(scene, origin);
        SetupInfoPanel(scene, origin);
        SetupSocket(scene);

        SaveShowroom(scene);
        Log("Interactions done.");
    }

    // XRI's InteractionLayerSettings is internal; this is the same call the Starter Assets
    // "Teleport layer" validation fix makes.
    static void EnsureInteractionLayer(int index, string layerName)
    {
        const BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var type = typeof(XRInteractionManager).Assembly.GetType("UnityEngine.XR.Interaction.Toolkit.InteractionLayerSettings");
        var settings = type?.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null) as ScriptableObject;
        var getName = type?.GetMethod("GetLayerNameAt", instanceFlags);
        var setName = type?.GetMethod("SetLayerNameAt", instanceFlags);
        if (settings == null || getName == null || setName == null)
        {
            Manual($"Could not reach XRI Interaction Layer settings; name Interaction Layer {index} '{layerName}' in Project Settings > XR Plug-in Management > XR Interaction Toolkit.");
            return;
        }

        var current = (string)getName.Invoke(settings, new object[] { index });
        if (current == layerName)
            return;

        if (!string.IsNullOrEmpty(current))
        {
            Manual($"Interaction Layer {index} is already named '{current}' (wanted '{layerName}'); left unchanged.");
            return;
        }

        setName.Invoke(settings, new object[] { index, layerName });
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        Log($"Interaction Layer {index} named '{layerName}'.");
    }

    static void SetupRig(XROrigin origin)
    {
        var handInteractors = new HashSet<NearFarInteractor>(EssenceHands.HandNearFarInteractors(origin));
        foreach (var interactor in origin.GetComponentsInChildren<NearFarInteractor>(true))
        {
            interactor.interactionLayers = interactor.interactionLayers.value | (1 << k_DefaultLayer);
            Dirty(interactor);

            // Tracked hands have no haptics; their feedback is the hover colour and the sounds.
            if (handInteractors.Contains(interactor))
                continue;

            var haptics = GetOrAdd<SimpleHapticFeedback>(interactor.gameObject);
            if (haptics.hapticImpulsePlayer == null)
                haptics.hapticImpulsePlayer = interactor.GetComponentInParent<HapticImpulsePlayer>(true);
            haptics.playHoverEntered = true;
            haptics.hoverEnteredData.amplitude = 0.3f;
            haptics.hoverEnteredData.duration = 0.05f;
            haptics.playSelectEntered = true;
            haptics.selectEnteredData.amplitude = 0.6f;
            haptics.selectEnteredData.duration = 0.1f;
            Dirty(haptics);
            Log($"Haptics on '{interactor.transform.parent.name}/{interactor.name}': hover 0.3 / 0.05 s, select 0.6 / 0.1 s.");
        }

        var snapTurn = origin.GetComponentInChildren<SnapTurnProvider>(true);
        if (snapTurn == null)
        {
            Debug.LogError("[QuestSetup] Rig has no Snap Turn Provider.");
        }
        else
        {
            snapTurn.turnAmount = 45f;
            Dirty(snapTurn);
            Log("Snap Turn Provider present, turn amount 45 degrees.");
        }

        if (origin.GetComponentInChildren<TeleportationProvider>(true) == null)
            Debug.LogError("[QuestSetup] Rig has no Teleportation Provider.");
        else
            Log("Teleportation Provider present.");

        // The gaze interactor is also a ray interactor, but it must not be able to teleport.
        foreach (var ray in origin.GetComponentsInChildren<XRRayInteractor>(true).Where(r => !(r is XRGazeInteractor)))
        {
            if ((ray.interactionLayers.value & (1 << k_TeleportLayer)) != 0)
                continue;

            ray.interactionLayers = ray.interactionLayers.value | (1 << k_TeleportLayer);
            Dirty(ray);
            Log($"Added Teleport layer to ray interactor '{ray.name}'.");
        }

        // No continuous move: disable the move providers and make both thumbsticks teleport / snap turn.
        foreach (var move in origin.GetComponentsInChildren<ContinuousMoveProvider>(true))
        {
            move.enabled = false;
            Dirty(move);
            Log($"Disabled {move.GetType().Name} on '{move.name}'.");
        }

        foreach (var manager in origin.GetComponentsInChildren<ControllerInputActionManager>(true))
        {
            SetSerialized(manager, "m_SmoothMotionEnabled", p => p.boolValue = false);
            SetSerialized(manager, "m_SmoothTurnEnabled", p => p.boolValue = false);
        }
    }

    static readonly string[] k_FragileHints = { "glass", "bottle", "vase", "cup", "mug", "ceramic", "porcelain", "perfume", "jar", "lamp", "screen", "phone", "watch", "egg" };

    static void SetupProduct(GameObject product, bool isSocketProduct)
    {
        var colliders = product.GetComponentsInChildren<Collider>(true);
        if (colliders.Length == 0)
        {
            var box = product.AddComponent<BoxCollider>();
            if (product.GetComponent<MeshFilter>() == null)
            {
                var bounds = WorldBounds(product);
                box.center = product.transform.InverseTransformPoint(bounds.center);
                var size = product.transform.InverseTransformVector(bounds.size);
                box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            }

            colliders = new Collider[] { box };
            Log($"'{product.name}': added a Box Collider fitted to its renderers.");
        }

        foreach (var mesh in colliders.OfType<MeshCollider>().Where(m => !m.convex))
        {
            mesh.convex = true;
            Dirty(mesh);
            Log($"'{product.name}': Mesh Collider on '{mesh.name}' set to convex.");
        }

        if (colliders.All(c => c.isTrigger))
        {
            foreach (var collider in colliders)
            {
                collider.isTrigger = false;
                Dirty(collider);
            }

            Log($"'{product.name}': all colliders were triggers; set to non-trigger.");
        }

        var body = GetOrAdd<Rigidbody>(product);
        body.useGravity = true;
        body.isKinematic = false;
        Dirty(body);

        var grab = GetOrAdd<XRGrabInteractable>(product);
        grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        grab.throwOnDetach = true;
        grab.smoothPosition = true;
        grab.interactionLayers = (1 << k_DefaultLayer) | (isSocketProduct ? 1 << k_SocketLayer : 0);

        var attach = product.transform.Find("Attach");
        if (attach == null)
        {
            attach = new GameObject("Attach").transform;
            attach.SetParent(product.transform, false);
            attach.localPosition = product.transform.InverseTransformPoint(WorldBounds(product).center);
        }

        grab.attachTransform = attach;

        var feedback = GetOrAdd<HoverFeedback>(product);
        AddVoidListener(grab.hoverEntered, feedback, nameof(HoverFeedback.Highlight), feedback.Highlight);
        AddVoidListener(grab.hoverExited, feedback, nameof(HoverFeedback.ResetColor), feedback.ResetColor);

        var audio = product.GetComponent<AudioSource>();
        var pickupClip = LoadClip(k_PickupClipPath);
        if (audio == null && pickupClip != null)
        {
            audio = product.AddComponent<AudioSource>();
            audio.clip = pickupClip;
        }

        if (audio != null)
        {
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            Dirty(audio);
            AddVoidListener(grab.selectEntered, audio, nameof(AudioSource.Play), audio.Play);
        }
        else
        {
            Warn($"'{product.name}' has no AudioSource and no pick-up clip is configured; select plays no sound.");
        }

        Dirty(grab);

        if (k_FragileHints.Any(hint => product.name.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0))
            Warn($"FRAGILE? '{product.name}' looks like a fragile item; consider turning Throw On Detach off for it.");

        var prefabRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(product);
        if (prefabRoot == product)
        {
            PrefabUtility.ApplyPrefabInstance(product, InteractionMode.AutomatedAction);
            Log($"'{product.name}': changes applied to prefab {PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(product)}.");
        }

        Log($"'{product.name}': grabbable (Velocity Tracking, Throw On Detach, Smooth Position), hover colour, pick-up sound {(audio != null ? "wired" : "missing")}{(isSocketProduct ? ", socket product" : "")}.");
    }

    static void SetupTeleport(Scene scene, XROrigin origin)
    {
        var floor = Find(scene, k_FloorName);
        if (floor == null)
        {
            Warn($"Floor '{k_FloorName}' not found in the scene.");
            return;
        }

        if (floor.GetComponentsInChildren<Collider>(true).All(c => c.isTrigger))
        {
            if (floor.GetComponent<MeshFilter>() != null)
                floor.AddComponent<MeshCollider>();
            else
                floor.AddComponent<BoxCollider>();
            Log($"'{floor.name}': added a collider.");
        }

        var area = GetOrAdd<TeleportationArea>(floor);
        area.interactionLayers = 1 << k_TeleportLayer;
        area.teleportationProvider = origin.GetComponentInChildren<TeleportationProvider>(true);
        Dirty(area);
        Log($"'{floor.name}': Teleportation Area on interaction layer Teleport.");
    }

    static void SetupInfoPanel(Scene scene, XROrigin origin)
    {
        var canvasObject = Find(scene, k_CanvasName);
        var canvas = canvasObject != null ? canvasObject.GetComponent<Canvas>() : null;
        if (canvas == null)
        {
            Warn($"Canvas '{k_CanvasName}' not found in the scene.");
            return;
        }

        foreach (var raycaster in canvasObject.GetComponents<GraphicRaycaster>())
            Object.DestroyImmediate(raycaster);
        GetOrAdd<TrackedDeviceGraphicRaycaster>(canvasObject);

        if (canvas.renderMode != RenderMode.WorldSpace)
            Warn($"Canvas '{canvas.name}' is {canvas.renderMode}; it must be World Space to be usable in VR.");
        else if (canvas.worldCamera == null)
            canvas.worldCamera = origin.Camera;
        Dirty(canvas);
        Log($"'{canvas.name}': Graphic Raycaster replaced by Tracked Device Graphic Raycaster.");

        var buttonObject = Find(scene, k_ButtonName);
        var button = buttonObject != null ? buttonObject.GetComponent<Button>() : null;
        if (button == null)
        {
            Warn($"Button '{k_ButtonName}' not found in the scene.");
            return;
        }

        var audio = buttonObject.GetComponent<AudioSource>();
        var clickClip = LoadClip(k_ClickClipPath);
        if (audio == null && clickClip != null)
        {
            audio = buttonObject.AddComponent<AudioSource>();
            audio.clip = clickClip;
        }

        if (audio != null)
        {
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            Dirty(audio);
            AddVoidListener(button.onClick, audio, nameof(AudioSource.Play), audio.Play);
            Dirty(button);
            Log($"'{button.name}': On Click plays '{(audio.clip != null ? audio.clip.name : "no clip")}'.");
        }
        else
        {
            Manual($"'{button.name}' has no click sound: set k_ClickClipPath in QuestSetup.cs and rerun.");
        }

        if (origin.GetComponentInChildren<XRPokeInteractor>(true) == null)
            return;

        // The affordance pushes a child visual in; a button without one is left alone.
        Transform visual = null;
        foreach (Transform child in buttonObject.transform)
        {
            if (child.GetComponent<Image>() != null)
            {
                visual = child;
                break;
            }
        }

        if (visual == null)
        {
            Log($"'{button.name}': no child Image to push in, optional XR Poke Follow Affordance skipped.");
            return;
        }

        var affordance = GetOrAdd<XRPokeFollowAffordance>(buttonObject);
        affordance.pokeFollowTransform = visual;
        affordance.clampToMaxDistance = true;
        affordance.maxDistance = 20f;
        Dirty(affordance);
        Log($"'{button.name}': XR Poke Follow Affordance follows '{visual.name}'.");
    }

    static void SetupSocket(Scene scene)
    {
        var table = Find(scene, k_TableName);
        if (table == null)
        {
            Warn($"Table '{k_TableName}' not found in the scene.");
            return;
        }

        var socketProduct = Find(scene, k_SocketProductName);
        var halfHeight = socketProduct != null ? WorldBounds(socketProduct).extents.y : 0.1f;

        var socketObject = Find(scene, k_SocketName);
        if (socketObject == null)
        {
            // Root object rather than a child of the table, so a scaled table does not skew the trigger.
            var top = WorldBounds(table);
            socketObject = new GameObject(k_SocketName);
            socketObject.transform.position = new Vector3(top.center.x + top.extents.x * 0.6f, top.max.y + halfHeight + 0.02f, top.center.z);
        }

        var trigger = GetOrAdd<SphereCollider>(socketObject);
        trigger.isTrigger = true;
        trigger.radius = Mathf.Max(0.1f, halfHeight * 1.5f);

        var socket = GetOrAdd<XRSocketInteractor>(socketObject);
        socket.interactionLayers = 1 << k_SocketLayer;
        Dirty(socket);
        Log($"'{k_SocketName}' at {socketObject.transform.position}: trigger radius {trigger.radius:F2} m, accepts interaction layer Socket ('{k_SocketProductName}').");
    }

    // ---------------------------------------------------------------- Phase 6: verification

    [MenuItem(k_Menu + "4 Verify Scene", priority = 40)]
    public static void VerifyScene()
    {
        OpenShowroom();
        Scan();
    }

    static bool Scan()
    {
        var allPassed = true;

        void Report(bool pass, string what)
        {
            if (pass)
            {
                Log("SCAN OK: " + what);
                return;
            }

            allPassed = false;
            Debug.LogError("[QuestSetup] SCAN FAIL: " + what);
        }

        bool Overlaps(XRBaseInteractor interactor, XRBaseInteractable interactable) =>
            (interactor.interactionLayers.value & interactable.interactionLayers.value) != 0;

        var origins = All<XROrigin>();
        Report(origins.Length == 1, $"exactly one XR Origin (found {origins.Length})");
        var origin = origins.FirstOrDefault();
        if (origin != null)
        {
            Report(origin.RequestedTrackingOriginMode == XROrigin.TrackingOriginMode.Floor, "XR Origin Tracking Origin Mode is Floor");
            Report(Mathf.Approximately(origin.transform.position.y, 0f), $"XR Origin at floor level (y = {origin.transform.position.y})");
            Report(origin.CompareTag("Player"), "XR Origin tagged Player");
        }

        var strayCameras = All<Camera>().Where(c => c.GetComponentInParent<XROrigin>(true) == null).ToList();
        Report(strayCameras.Count == 0, $"no stray camera outside the rig ({string.Join(", ", strayCameras.Select(c => c.name))})");

        Report(All<XRInteractionManager>().Length == 1, $"exactly one XR Interaction Manager (found {All<XRInteractionManager>().Length})");

        var eventSystems = All<EventSystem>();
        Report(eventSystems.Length == 1, $"exactly one EventSystem (found {eventSystems.Length})");
        foreach (var eventSystem in eventSystems)
        {
            var modules = eventSystem.GetComponents<BaseInputModule>();
            Report(modules.Length == 1 && modules[0] is XRUIInputModule, $"EventSystem uses only XR UI Input Module ({string.Join(", ", modules.Select(m => m.GetType().Name))})");
        }

        var interactors = All<XRBaseInteractor>();
        var hands = interactors.OfType<NearFarInteractor>().ToList();
        var grabbables = All<XRGrabInteractable>();
        Report(grabbables.Length >= k_ProductNames.Length, $"{grabbables.Length} grabbable(s) for {k_ProductNames.Length} configured product(s)");
        foreach (var grab in grabbables)
        {
            var colliders = grab.GetComponentsInChildren<Collider>(true);
            Report(colliders.Any(c => !c.isTrigger), $"'{grab.name}' has a non-trigger collider");
            Report(colliders.OfType<MeshCollider>().All(m => m.convex), $"'{grab.name}' has no non-convex Mesh Collider");

            var body = grab.GetComponent<Rigidbody>();
            Report(body != null && !(body.isKinematic && grab.movementType == XRBaseInteractable.MovementType.VelocityTracking), $"'{grab.name}' is not Is Kinematic + Velocity Tracking");
            Report(hands.Count > 0 && hands.All(h => Overlaps(h, grab)), $"'{grab.name}' is on a layer both Near-Far interactors can grab");
            Report(grab.GetComponent<HoverFeedback>() != null && grab.hoverEntered.GetPersistentEventCount() > 0 && grab.hoverExited.GetPersistentEventCount() > 0, $"'{grab.name}' hover colour is wired");
            Report(grab.GetComponent<AudioSource>() != null && grab.selectEntered.GetPersistentEventCount() > 0, $"'{grab.name}' pick-up sound is wired");

            foreach (var renderer in grab.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var material in renderer.sharedMaterials.Where(m => m != null))
                {
                    foreach (var id in material.GetTexturePropertyNameIDs())
                    {
                        var texture = material.GetTexture(id);
                        if (texture != null)
                            Report(Mathf.Max(texture.width, texture.height) <= 2048, $"'{grab.name}' texture '{texture.name}' is {texture.width}x{texture.height} (max 2048)");
                    }
                }
            }
        }

        var trackedHands = new HashSet<NearFarInteractor>(EssenceHands.HandNearFarInteractors(origins.FirstOrDefault()));
        Report(trackedHands.Count == 2, $"rig has Left and Right Hand Near-Far interactors (found {trackedHands.Count})");
        Report(EssenceHands.AllFeaturesEnabled(), "OpenXR Hand Tracking, Meta Hand Tracking Aim and Hand Interaction Profile are enabled for Android");
        foreach (var hand in hands)
        {
            if (trackedHands.Contains(hand))
                continue;

            var haptics = hand.GetComponent<SimpleHapticFeedback>();
            Report(haptics != null && haptics.playHoverEntered && haptics.playSelectEntered, $"'{hand.transform.parent.name}/{hand.name}' has hover and select haptics");
            Report(hand.enableUIInteraction, $"'{hand.transform.parent.name}/{hand.name}' ray can press UI");
        }

        var rays = interactors.OfType<XRRayInteractor>().Where(r => !(r is XRGazeInteractor)).ToList();
        var areas = All<TeleportationArea>();
        Report(areas.Length > 0, $"scene has a Teleportation Area (found {areas.Length})");
        foreach (var area in areas)
        {
            Report(area.GetComponentsInChildren<Collider>(true).Any(c => !c.isTrigger), $"Teleportation Area '{area.name}' has a collider");
            Report(rays.Count > 0 && rays.All(r => Overlaps(r, area)), $"Teleportation Area '{area.name}' is on a layer the teleport rays hit");
            Report(!hands.Any(h => Overlaps(h, area)), $"Teleportation Area '{area.name}' is not grabbable by the Near-Far interactors");
        }

        if (origin != null)
        {
            var snapTurn = origin.GetComponentInChildren<SnapTurnProvider>(true);
            Report(snapTurn != null && snapTurn.isActiveAndEnabled && Mathf.Approximately(snapTurn.turnAmount, 45f), "Snap Turn Provider active at 45 degrees");
            Report(origin.GetComponentInChildren<TeleportationProvider>(true) != null, "Teleportation Provider present");
            Report(!origin.GetComponentsInChildren<ContinuousMoveProvider>(true).Any(m => m.isActiveAndEnabled), "no continuous move provider is enabled");
        }

        foreach (var socket in All<XRSocketInteractor>())
        {
            var triggers = socket.GetComponents<Collider>();
            Report(triggers.Length > 0 && triggers.All(c => c.isTrigger), $"socket '{socket.name}' has a trigger collider");
            var accepted = grabbables.Where(g => Overlaps(socket, g)).Select(g => g.name).ToList();
            Report(accepted.Contains(k_SocketProductName), $"socket '{socket.name}' accepts '{k_SocketProductName}' (accepts: {string.Join(", ", accepted)})");
        }

        Report(All<XRSocketInteractor>().Length > 0, "scene has a socket");

        // Every interactable needs at least one active interactor whose layer mask overlaps its own.
        foreach (var interactable in All<XRBaseInteractable>())
        {
            var reachedBy = interactors.Where(i => i.gameObject.activeInHierarchy && Overlaps(i, interactable)).Select(i => i.name).Distinct().ToList();
            Report(reachedBy.Count > 0, $"interactable '{interactable.name}' is reachable ({string.Join(", ", reachedBy)})");
        }

        foreach (var canvas in All<Canvas>().Where(c => c.isRootCanvas))
        {
            Report(canvas.GetComponent<TrackedDeviceGraphicRaycaster>() != null && canvas.GetComponent<GraphicRaycaster>() == null, $"canvas '{canvas.name}' uses Tracked Device Graphic Raycaster");
            Report(canvas.renderMode == RenderMode.WorldSpace, $"canvas '{canvas.name}' is World Space");
        }

        foreach (var button in All<Button>())
            Report(button.onClick.GetPersistentEventCount() > 0, $"button '{button.name}' On Click is wired");

        foreach (var simulator in All<XRDeviceSimulator>())
            Report(simulator.CompareTag("EditorOnly"), $"'{simulator.name}' is tagged EditorOnly, so it is stripped from device builds");

        var firstScene = EditorBuildSettings.scenes.FirstOrDefault(s => s.enabled);
        Report(firstScene != null && firstScene.path == k_ScenePath, $"first enabled build scene is {k_ScenePath}");

        Log(allPassed ? "SCAN RESULT: all checks passed." : "SCAN RESULT: failures found, see SCAN FAIL lines.");
        return allPassed;
    }

    [MenuItem(k_Menu + "5 Build APK (no install)", priority = 41)]
    public static void BuildApk()
    {
        OpenShowroom();
        if (!Scan())
        {
            Debug.LogError("[QuestSetup] Build aborted: fix the SCAN FAIL items first.");
            if (Application.isBatchMode)
                EditorApplication.Exit(1);
            return;
        }

        EditorUserBuildSettings.buildAppBundle = false;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = k_ApkPath,
            targetGroup = k_Group,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        });

        var summary = report.summary;
        Log($"BUILD {summary.result}: {summary.outputPath}, {summary.totalSize / 1048576f:F1} MB, {summary.totalErrors} error(s), {summary.totalWarnings} warning(s), {summary.totalTime}.");
        if (Application.isBatchMode && summary.result != BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}

/// <summary>
/// Safety net for device builds: removes any XR Device Simulator from the scene copy being built,
/// even if its EditorOnly tag was lost. The saved scene is not modified.
/// </summary>
class QuestSetupBuildGuard : IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (!BuildPipeline.isBuildingPlayer)
            return;

        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var simulator in root.GetComponentsInChildren<XRDeviceSimulator>(true))
            {
                Debug.Log($"[QuestSetup] Removed '{simulator.name}' from the build copy of {scene.path}.");
                Object.DestroyImmediate(simulator.gameObject);
            }
        }
    }
}
