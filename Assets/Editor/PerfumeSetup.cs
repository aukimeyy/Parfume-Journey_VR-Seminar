using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.XR.Management;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;
using Object = UnityEngine.Object;
using Sample = UnityEditor.PackageManager.UI.Sample;

/// <summary>
/// Perfume mood room tryout: Quest 3 setup and scene generation. Every step can run again; it only
/// changes what differs and logs each setting as "set", "already set" or "not available".
/// Run headless, Editor closed:
///   Unity -batchmode -quit -accept-apiupdate -projectPath . -activeBuildProfile "Assets/Settings/Build Profiles/Perfume Tryout Quest.asset"
///         -executeMethod PerfumeSetup.QuestSetup -logFile -
/// </summary>
public static partial class PerfumeSetup
{
    const string k_Menu = "Tools/Perfume Tryout/";
    public const string ProfileFolder = "Assets/Settings/Build Profiles";
    public const string ProfilePath = ProfileFolder + "/Perfume Tryout Quest.asset";
    public const string ScenePath = "Assets/Scenes/PerfumeRoom.unity";
    const BuildTargetGroup k_Group = BuildTargetGroup.Android;

    // ------------------------------------------------------------------ Reporting

    static readonly List<string> s_Report = new List<string>();

    static void Note(string setting, string status, string value)
    {
        var line = $"{setting}: {status} ({value})";
        s_Report.Add(line);
        Debug.Log("[Perfume] " + line);
    }

    static void Apply<T>(string setting, T current, T wanted, Action<T> set)
    {
        if (EqualityComparer<T>.Default.Equals(current, wanted))
        {
            Note(setting, "already set", wanted.ToString());
            return;
        }

        set(wanted);
        Note(setting, "set", $"{current} -> {wanted}");
    }

    static void ApplySerialized(Object target, string label, string property, int wanted, Func<int, string> name = null)
    {
        var serialized = new SerializedObject(target);
        var prop = serialized.FindProperty(property);
        if (prop == null)
        {
            Note(label, "not available in this version", $"no serialized field '{property}' on {target.GetType().Name}");
            return;
        }

        var current = prop.propertyType == SerializedPropertyType.Boolean ? (prop.boolValue ? 1 : 0) : prop.intValue;
        name ??= v => v.ToString();
        Apply(label, name(current), name(wanted), _ =>
        {
            if (prop.propertyType == SerializedPropertyType.Boolean)
                prop.boolValue = wanted != 0;
            else
                prop.intValue = wanted;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        });
    }

    static string OnOff(int v) => v != 0 ? "on" : "off";

    static void Summary(string phase)
    {
        Debug.Log($"[Perfume] ===== {phase}: {s_Report.Count(l => l.Contains(": set"))} changed, " +
                  $"{s_Report.Count(l => l.Contains(": already set"))} already set, {s_Report.Count(l => l.Contains("not available"))} not available =====");
        s_Report.Clear();
    }

    // ------------------------------------------------------------------ Phase 1 entry points

    /// <summary>Run first, on its own: creating and activating the profile switches the platform.</summary>
    [MenuItem(k_Menu + "1a Create Meta Quest Build Profile", priority = 1)]
    public static void CreateQuestProfile()
    {
        EnsureQuestProfile(activate: true);
        AssetDatabase.SaveAssets();
        Summary("Build profile");
    }

    /// <summary>
    /// Deactivates the perfume profile so Build And Run uses the shared scene list again (course
    /// showroom first). Run 1a to switch back to the perfume room.
    /// </summary>
    [MenuItem(k_Menu + "Use Course Build (deactivate perfume profile)", priority = 3)]
    public static void UseCourseBuild()
    {
        var before = BuildProfile.GetActiveBuildProfile();
        if (before != null)
            BuildProfile.SetActiveBuildProfile(null);
        var first = EditorBuildSettings.scenes.FirstOrDefault(s => s.enabled)?.path ?? "(none)";
        Note("Active build profile", before == null ? "already set" : "set", $"{before?.name ?? "none"} -> {BuildProfile.GetActiveBuildProfile()?.name ?? "none (classic Android)"}; first build scene {first}");
        Summary("Course build");
    }

    [MenuItem(k_Menu + "1b Quest Settings (XR, OpenXR, Player, URP)", priority = 2)]
    public static void QuestSetup()
    {
        EnsureQuestProfile(activate: false);
        ConfigureXRManagement();
        ConfigureOpenXR();
        ConfigureMetaQuestFeature();
        ConfigurePlayer();
        ConfigureUrp();
        ConfigureQuality();
        ImportSamples();
        AssetDatabase.SaveAssets();
        Summary("Quest settings");
    }

    // ------------------------------------------------------------------ Build profile (Unity 6.1+)

    // BuildProfile.CreateInstance(GUID, string) and the platform list are internal in 6000.3; the
    // Pipeline package reaches them the same way. Without them the project stays on plain Android.
    const BindingFlags k_Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

    static Type FindType(string fullName) =>
        AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(fullName)).FirstOrDefault(t => t != null);

    public static BuildProfile LoadQuestProfile() => AssetDatabase.LoadAssetAtPath<BuildProfile>(ProfilePath);

    /// <summary>A profile Unity can activate has platform settings; one without them is rejected.</summary>
    static bool IsUsable(BuildProfile profile) => typeof(BuildProfile).GetProperty("platformBuildProfile", k_Any)?.GetValue(profile) != null;

    static BuildProfile EnsureQuestProfile(bool activate)
    {
        var profile = LoadQuestProfile();
        if (profile != null && !IsUsable(profile))
        {
            AssetDatabase.DeleteAsset(ProfilePath);
            Note("Build profile", "set", "removed a profile without platform settings (Unity cannot activate it)");
            profile = null;
        }

        if (profile == null)
        {
            var util = FindType("UnityEditor.Build.Profile.BuildProfileModuleUtil");
            var find = util?.GetMethod("FindAllViewablePlatforms", k_Any, null, Type.EmptyTypes, null);
            var ids = find?.Invoke(null, null) as IEnumerable;
            var idType = find?.ReturnType.IsGenericType == true ? find.ReturnType.GetGenericArguments()[0] : null;
            var displayName = idType == null ? null : util.GetMethod("GetClassicPlatformDisplayName", k_Any, null, new[] { idType }, null);
            var extension = idType == null ? null : util.GetMethod("GetBuildProfileExtension", k_Any, null, new[] { idType }, null);
            var platformId = util?.GetMethod("GetPlatformId", k_Any, null, new[] { typeof(BuildTarget), typeof(StandaloneBuildSubtarget) }, null);
            var create = idType == null ? null : typeof(BuildProfile).GetMethod("CreateInstance", k_Any, null, new[] { idType, typeof(string) }, null);
            if (ids == null || displayName == null || extension == null || platformId == null || create == null)
            {
                Note("Build profile", "not available in this version", "internal Build Profile API not found; staying on the Android build target");
                SwitchToAndroidFallback();
                return null;
            }

            object questId = null;
            foreach (var candidate in ids)
            {
                if (displayName.Invoke(null, new[] { candidate }) as string == "Meta Quest")
                    questId = candidate;
            }

            // The Meta Quest platform registers no build-profile extension in batch mode, so a profile made
            // from it has no platform settings and Unity refuses to activate it. Android works the same way
            // for this project (OpenXR, IL2CPP, ARM64 and the rest are global settings).
            var useQuest = questId != null && extension.Invoke(null, new[] { questId }) != null;
            if (!useQuest)
                Note("Build profile (Meta Quest platform)", "not available in this version",
                    questId == null ? "no Meta Quest platform listed" : "no build-profile extension for Meta Quest in batch mode; using a custom Android profile instead");

            var id = useQuest ? questId : platformId.Invoke(null, new object[] { BuildTarget.Android, StandaloneBuildSubtarget.Default });
            EnsureFolder(ProfileFolder);
            create.Invoke(null, new[] { id, ProfilePath });
            AssetDatabase.Refresh();
            profile = LoadQuestProfile();
            if (profile == null || !IsUsable(profile))
            {
                Note("Build profile", "not available in this version", "the created profile has no platform settings; staying on the Android build target");
                SwitchToAndroidFallback();
                return null;
            }

            Note("Build profile", "set", $"created {ProfilePath} from the {(useQuest ? "Meta Quest" : "Android")} platform");
            if (LoadRegistry() != null)
                SetProfileScenes(profile, BuildScenes());
        }
        else
        {
            Note("Build profile", "already set", ProfilePath);
        }

        if (activate)
        {
            Apply("Active build profile", BuildProfile.GetActiveBuildProfile() == profile ? profile.name : "(other)", profile.name,
                _ => BuildProfile.SetActiveBuildProfile(profile));
            Note("Active build profile check", BuildProfile.GetActiveBuildProfile() == profile ? "already set" : "FAILED", BuildProfile.GetActiveBuildProfile()?.name ?? "null");
        }

        return profile;
    }

    static void SwitchToAndroidFallback()
    {
        Apply("Active build target", EditorUserBuildSettings.activeBuildTarget, BuildTarget.Android,
            _ => EditorUserBuildSettings.SwitchActiveBuildTarget(k_Group, BuildTarget.Android));
    }

    /// <summary>The profile builds the perfume scenes only; the global list keeps the course showroom first.</summary>
    static void SetProfileScenes(BuildProfile profile, params string[] scenes)
    {
        var overrideProperty = typeof(BuildProfile).GetProperty("overrideGlobalScenes", k_Any);
        if (overrideProperty == null)
        {
            Note("Profile scene list", "not available in this version", "BuildProfile.overrideGlobalScenes not found");
            return;
        }

        var wanted = string.Join(", ", scenes);
        var current = (bool)overrideProperty.GetValue(profile) ? string.Join(", ", profile.scenes.Where(s => s.enabled).Select(s => s.path)) : "(global list)";
        Apply("Profile scene list", current, wanted, _ =>
        {
            overrideProperty.SetValue(profile, true);
            profile.scenes = scenes.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
            EditorUtility.SetDirty(profile);
        });
    }

    // ------------------------------------------------------------------ XR Plug-in Management

    static void ConfigureXRManagement()
    {
        var settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(k_Group);
        if (settings == null || settings.Manager == null)
        {
            Note("XR Plug-in Management (Android)", "not available in this version", "no XR General Settings for Android; run Tools/Quest Setup/1 Project Settings");
            return;
        }

        var loaders = settings.Manager.activeLoaders.Where(l => l != null).Select(l => l.GetType().Name).ToList();
        Note("XR provider (Android)", loaders.Count == 1 && loaders[0] == "OpenXRLoader" ? "already set" : "CHECK", string.Join(", ", loaders));
        Apply("Initialize XR on Startup", settings.InitManagerOnStart, true, v => { settings.InitManagerOnStart = v; EditorUtility.SetDirty(settings); });
    }

    // ------------------------------------------------------------------ OpenXR (Android tab)

    static OpenXRSettings AndroidOpenXR()
    {
        FeatureHelpers.RefreshFeatures(k_Group);
        return OpenXRSettings.GetSettingsForBuildTargetGroup(k_Group);
    }

    static void ConfigureOpenXR()
    {
        var settings = AndroidOpenXR();
        if (settings == null)
        {
            Note("OpenXR (Android)", "not available in this version", "no OpenXR settings for Android");
            return;
        }

        foreach (var type in new[]
                 {
                     typeof(OculusTouchControllerProfile), typeof(MetaQuestTouchPlusControllerProfile), typeof(HandInteractionProfile),
                     typeof(MetaQuestFeature), typeof(FoveatedRenderingFeature), typeof(XrPerformanceSettingsFeature),
                 })
        {
            var feature = settings.GetFeature(type);
            if (feature == null)
            {
                Note($"OpenXR feature {type.Name}", "not available in this version", "feature not found for Android");
                continue;
            }

            Apply($"OpenXR feature {type.Name}", feature.enabled, true, v => { feature.enabled = v; EditorUtility.SetDirty(feature); });
        }

        // OpenXRSettings.RenderMode: MultiPass = 0, SinglePassInstanced = 1 (shown as Multi-view on Android).
        ApplySerialized(settings, "Render Mode", "m_renderMode", 1, v => v == 1 ? "Multi-view (SinglePassInstanced)" : "Multi Pass");
        ApplySerialized(settings, "Latency Optimization", "m_latencyOptimization", 1, v => v == 1 ? "Prioritize Input Polling" : "Prioritize Rendering");
        ApplySerialized(settings, "Depth Submission Mode", "m_depthSubmissionMode", 0, v => ((OpenXRSettings.DepthSubmissionMode)v).ToString());
        ApplySerialized(settings, "Color Submission Mode", "m_autoColorSubmissionMode", 1, v => v != 0 ? "Auto" : "manual list");
        EditorUtility.SetDirty(settings);

        var editorSettings = AssetDatabase.LoadAllAssetsAtPath("Assets/XR/Settings/OpenXR Editor Settings.asset").FirstOrDefault(a => a != null && a.GetType().Name == "OpenXREditorSettings");
        if (editorSettings == null)
        {
            Note("Vulkan options", "not available in this version", "OpenXR Editor Settings asset not found");
        }
        else
        {
            ApplySerialized(editorSettings, "Vulkan Additional Graphics Queue", "m_vulkanAdditionalGraphicsQueue", 0, OnOff);
            ApplySerialized(editorSettings, "Vulkan Offscreen Rendering Only", "m_vulkanOffscreenSwapchainNoMainDisplay", 1, OnOff);
        }
    }

    // ------------------------------------------------------------------ Meta Quest Support (cogwheel)

    static readonly string[] k_TargetDevices = { "eureka", "quest3s" };

    static void ConfigureMetaQuestFeature()
    {
        var feature = AndroidOpenXR()?.GetFeature<MetaQuestFeature>();
        if (feature == null)
        {
            Note("Meta Quest Support", "not available in this version", "MetaQuestFeature not found");
            return;
        }

        // The build hook copies these into the OpenXR settings (MetaQuestFeature.ApplySettingsOverride).
        ApplySerialized(feature, "Symmetric Projection", "m_symmetricProjection", 1, OnOff);
        ApplySerialized(feature, "Optimize Buffer Discards", "m_optimizeBufferDiscards", 1, OnOff);
        ApplySerialized(feature, "Multiview Render Regions", "m_multiviewRenderRegionsOptimizationMode",
            (int)OpenXRSettings.MultiviewRenderRegionsOptimizationMode.AllPasses, v => ((OpenXRSettings.MultiviewRenderRegionsOptimizationMode)v).ToString());
        ApplySerialized(feature, "Foveated Rendering API", "m_foveatedRenderingApi",
            (int)OpenXRSettings.BackendFovationApi.SRPFoveation, v => ((OpenXRSettings.BackendFovationApi)v).ToString());
        ApplySerialized(feature, "Late Latching", "lateLatchingMode", 1, OnOff);
        ApplySerialized(feature, "Late Latching Debug", "lateLatchingDebug", 0, OnOff);
        ApplySerialized(feature, "Force Remove Internet Permission", "forceRemoveInternetPermission", 0, OnOff);

        var serialized = new SerializedObject(feature);
        var devices = serialized.FindProperty("targetDevices");
        if (devices == null || !devices.isArray)
        {
            Note("Target Devices", "not available in this version", "no targetDevices list");
        }
        else
        {
            var before = new List<string>();
            var after = new List<string>();
            for (var i = 0; i < devices.arraySize; i++)
            {
                var device = devices.GetArrayElementAtIndex(i);
                var manifest = device.FindPropertyRelative("manifestName").stringValue;
                var visible = device.FindPropertyRelative("visibleName").stringValue;
                var enabled = device.FindPropertyRelative("enabled");
                if (enabled.boolValue)
                    before.Add(visible);
                enabled.boolValue = k_TargetDevices.Contains(manifest);
                if (enabled.boolValue)
                    after.Add(visible);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            Note("Target Devices", before.SequenceEqual(after) ? "already set" : "set", string.Join(" + ", after));
        }

        var orientation = PlayerSettings.defaultInterfaceOrientation;
        Note("Default interface orientation", "already set", $"{orientation} (Meta Quest Support validation passes with it)");
        EditorUtility.SetDirty(feature);
    }

    // ------------------------------------------------------------------ Player > Android

    static void ConfigurePlayer()
    {
        Apply("Minimum API Level", PlayerSettings.Android.minSdkVersion, AndroidSdkVersions.AndroidApiLevel32, v => PlayerSettings.Android.minSdkVersion = v);
        Apply("Scripting Backend", PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), ScriptingImplementation.IL2CPP,
            v => PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, v));
        Apply("Target Architectures", PlayerSettings.Android.targetArchitectures, AndroidArchitecture.ARM64, v => PlayerSettings.Android.targetArchitectures = v);
        Apply("Texture Compression", string.Join("/", PlayerSettings.Android.textureCompressionFormats), "ASTC",
            _ => PlayerSettings.Android.textureCompressionFormats = new[] { TextureCompressionFormat.ASTC });
        Apply("Graphics APIs", (PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android) ? "auto: " : "") + string.Join("/", PlayerSettings.GetGraphicsAPIs(BuildTarget.Android)), "Vulkan",
            _ =>
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            });
        Apply("Color Space", PlayerSettings.colorSpace, ColorSpace.Linear, v => PlayerSettings.colorSpace = v);

        var player = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
        var fallback = player.FindProperty("unsupportedMSAAFallback");
        if (fallback == null || fallback.propertyType != SerializedPropertyType.Enum)
        {
            Note("MSAA Fallback", "not available in this version", "unsupportedMSAAFallback not found as an enum");
        }
        else
        {
            var upgrade = Array.FindIndex(fallback.enumNames, n => n.Equals("Upgrade", StringComparison.OrdinalIgnoreCase));
            Apply("MSAA Fallback", fallback.enumNames[fallback.enumValueIndex], fallback.enumNames[upgrade], _ =>
            {
                fallback.enumValueIndex = upgrade;
                player.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        // 0 = Input Manager (old), 1 = Input System Package (new), 2 = Both.
        var input = player.FindProperty("activeInputHandler");
        Apply("Active Input Handling", input.intValue == 1 ? "Input System Package (New)" : input.intValue == 2 ? "Both" : "Input Manager (Old)", "Input System Package (New)", _ =>
        {
            input.intValue = 1;
            player.ApplyModifiedPropertiesWithoutUndo();
        });
    }

    // ------------------------------------------------------------------ URP

    static IEnumerable<UniversalRenderPipelineAsset> AndroidUrpAssets()
    {
        var seen = new HashSet<UniversalRenderPipelineAsset>();
        foreach (var level in QualitySettings.GetActiveQualityLevelsForPlatform("Android"))
        {
            var asset = QualitySettings.GetRenderPipelineAssetAt(level) as UniversalRenderPipelineAsset ?? GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (asset != null && seen.Add(asset))
                yield return asset;
        }
    }

    static void ConfigureUrp()
    {
        var any = false;
        foreach (var asset in AndroidUrpAssets())
        {
            any = true;
            var p = $"URP '{asset.name}' ";
            void Dirty() => EditorUtility.SetDirty(asset);
            Apply(p + "HDR", asset.supportsHDR, false, v => { asset.supportsHDR = v; Dirty(); });
            Apply(p + "MSAA", asset.msaaSampleCount, 4, v => { asset.msaaSampleCount = v; Dirty(); });
            Apply(p + "Render Scale", asset.renderScale, 1f, v => { asset.renderScale = v; Dirty(); });
            Apply(p + "Depth Texture", asset.supportsCameraDepthTexture, false, v => { asset.supportsCameraDepthTexture = v; Dirty(); });
            Apply(p + "Opaque Texture", asset.supportsCameraOpaqueTexture, false, v => { asset.supportsCameraOpaqueTexture = v; Dirty(); });
            Apply(p + "SRP Batcher", asset.useSRPBatcher, true, v => { asset.useSRPBatcher = v; Dirty(); });
            Note(p + "Main light shadows", "already set", $"{(asset.supportsMainLightShadows ? "on" : "off")}, {asset.shadowCascadeCount} cascade, {asset.mainLightShadowmapResolution} px; the perfume room's light casts none");
            Apply(p + "Additional lights per object", asset.maxAdditionalLightsCount, Math.Min(asset.maxAdditionalLightsCount, 2), v => { asset.maxAdditionalLightsCount = v; Dirty(); });
            ApplySerialized(asset, p + "Additional light shadows", "m_AdditionalLightShadowsSupported", 0, OnOff);

            var serialized = new SerializedObject(asset);
            var renderers = serialized.FindProperty("m_RendererDataList");
            for (var i = 0; renderers != null && i < renderers.arraySize; i++)
            {
                if (renderers.GetArrayElementAtIndex(i).objectReferenceValue is UniversalRendererData data)
                    ConfigureRenderer(data);
            }
        }

        if (!any)
            Debug.LogError("[Perfume] No URP asset is active for Android.");
    }

    static void ConfigureRenderer(UniversalRendererData data)
    {
        var p = $"Renderer '{data.name}' ";
        void Dirty() => EditorUtility.SetDirty(data);
        Apply(p + "Rendering Path", data.renderingMode, RenderingMode.Forward, v => { data.renderingMode = v; Dirty(); });
        Apply(p + "Depth Priming", data.depthPrimingMode, DepthPrimingMode.Disabled, v => { data.depthPrimingMode = v; Dirty(); });
        Apply(p + "Intermediate Texture", data.intermediateTextureMode, IntermediateTextureMode.Auto, v => { data.intermediateTextureMode = v; Dirty(); });
        // URP 17: the renderer's Post-processing checkbox is "postProcessData is assigned".
        Apply(p + "Post-processing", data.postProcessData != null ? "on" : "off", "off", _ => { data.postProcessData = null; Dirty(); });
        var ssao = data.rendererFeatures.Where(f => f != null && f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion")).ToList();
        Apply(p + "SSAO feature", ssao.Count == 0 ? "none" : "present", "none", _ =>
        {
            foreach (var feature in ssao)
                feature.SetActive(false);
            Dirty();
        });
    }

    // ------------------------------------------------------------------ Quality

    static void ConfigureQuality()
    {
        var levels = QualitySettings.GetActiveQualityLevelsForPlatform("Android");
        Note("Quality levels for Android", levels.Length == 1 ? "already set" : "CHECK", string.Join(", ", levels.Select(l => QualitySettings.names[l])));

        var quality = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("QualitySettings"));
        var list = quality.FindProperty("m_QualitySettings");
        foreach (var level in levels)
        {
            var entry = list.GetArrayElementAtIndex(level);
            var name = QualitySettings.names[level];
            var vsync = entry.FindPropertyRelative("vSyncCount");
            var aniso = entry.FindPropertyRelative("anisotropicTextures");
            Apply($"Quality '{name}' VSync", vsync.intValue == 0 ? "off" : "on", "off", _ => vsync.intValue = 0);
            // AnisotropicFiltering: 0 Disable, 1 Enable (per texture), 2 ForceEnable.
            Apply($"Quality '{name}' anisotropic", aniso.intValue == 2 ? "forced on" : "not forced", "not forced", _ => aniso.intValue = 1);
        }

        quality.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ Samples

    static readonly (string package, string sample)[] k_Samples =
    {
        ("com.unity.xr.interaction.toolkit", "Starter Assets"),
        ("com.unity.xr.interaction.toolkit", "XR Interaction Simulator"),
        ("com.unity.xr.hands", "HandVisualizer"),
    };

    static void ImportSamples()
    {
        foreach (var (package, name) in k_Samples)
        {
            var sample = Sample.FindByPackage(package, string.Empty).FirstOrDefault(s => s.displayName == name);
            if (string.IsNullOrEmpty(sample.displayName))
            {
                Note($"Sample {name}", "not available in this version", $"not found in {package}");
                continue;
            }

            if (sample.isImported)
            {
                Note($"Sample {name}", "already set", sample.importPath.Replace(Application.dataPath, "Assets"));
                continue;
            }

            var ok = sample.Import(Sample.ImportOptions.HideImportWindow | Sample.ImportOptions.OverridePreviousImports);
            Note($"Sample {name}", ok ? "set" : "FAILED", "imported");
        }

        AssetDatabase.Refresh();
    }

    // ------------------------------------------------------------------ Helpers

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        var parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
