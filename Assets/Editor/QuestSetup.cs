using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.XR.CoreUtils.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;
using Sample = UnityEditor.PackageManager.UI.Sample;

/// <summary>
/// Idempotent Meta Quest 3 setup (OpenXR + XR Interaction Toolkit 3, no Meta XR SDK).
/// Every step can be rerun from the Tools/Quest Setup menu or headless with
/// -batchmode -quit -buildTarget Android -executeMethod QuestSetup.&lt;Method&gt;.
/// </summary>
public static partial class QuestSetup
{
    const string k_Menu = "Tools/Quest Setup/";
    const BuildTargetGroup k_Group = BuildTargetGroup.Android;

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
}
