using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Perfume;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.OpenXR;

/// <summary>Phase 6: device build, silent-bug scan and the performance budget estimate.</summary>
public static partial class PerfumeSetup
{
    public const string ApkPath = "Builds/PerfumeTryout.apk";

    // ------------------------------------------------------------------ Build

    [MenuItem(k_Menu + "6 Build Quest APK (development)", priority = 60)]
    public static void BuildQuest()
    {
        var profile = LoadQuestProfile();
        OpenOrCreateScene();
        if (!Scan())
        {
            Fail("Build aborted: fix the SCAN FAIL lines first.");
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
        EditorUserBuildSettings.buildAppBundle = false;
        BuildReport report;
        if (profile != null)
        {
            if (BuildProfile.GetActiveBuildProfile() != profile)
                BuildProfile.SetActiveBuildProfile(profile);
            report = BuildPipeline.BuildPlayer(new BuildPlayerWithProfileOptions
            {
                buildProfile = profile,
                locationPathName = ApkPath,
                options = BuildOptions.Development,
            });
        }
        else
        {
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development,
            });
        }

        var summary = report.summary;
        var size = File.Exists(ApkPath) ? new FileInfo(ApkPath).Length / (1024f * 1024f) : 0f;
        Debug.Log($"[Perfume] BUILD {summary.result}: {ApkPath} ({size:0.0} MB), {summary.totalErrors} error(s), {summary.totalWarnings} warning(s), {summary.totalTime}.");
        if (summary.result != BuildResult.Succeeded)
            Fail("Build failed; see the errors above.");
    }

    static void Fail(string message)
    {
        Debug.LogError("[Perfume] " + message);
        if (Application.isBatchMode)
            EditorApplication.Exit(1);
    }

    // ------------------------------------------------------------------ Silent-bug scan

    [MenuItem(k_Menu + "7 Scan for Silent Bugs", priority = 61)]
    public static void ScanMenu()
    {
        OpenOrCreateScene();
        Scan();
        EstimateBudget();
    }

    static bool Scan()
    {
        var failures = 0;
        void Report(bool ok, string what)
        {
            if (ok)
                Debug.Log("[Perfume] SCAN OK: " + what);
            else
            {
                failures++;
                Debug.LogError("[Perfume] SCAN FAIL: " + what);
            }
        }

        var nearFar = All<NearFarInteractor>();
        foreach (var grab in All<XRGrabInteractable>())
        {
            var colliders = grab.GetComponentsInChildren<Collider>(true);
            Report(colliders.Length > 0 && colliders.All(c => !c.isTrigger), $"'{grab.name}' has only non-trigger colliders");
            Report(colliders.OfType<MeshCollider>().All(m => m.convex), $"'{grab.name}' mesh colliders are convex");
            var body = grab.GetComponent<Rigidbody>();
            Report(body != null && !(body.isKinematic && grab.movementType == XRBaseInteractable.MovementType.VelocityTracking), $"'{grab.name}' is not Is Kinematic + Velocity Tracking");
            Report(body != null && body.useGravity && !grab.throwOnDetach, $"'{grab.name}' uses gravity and does not throw");
            Report(nearFar.Length > 0 && nearFar.All(i => (i.interactionLayers.value & grab.interactionLayers.value) != 0), $"'{grab.name}' interaction layer is reachable by every Near-Far interactor");
            Report(All<XRSocketInteractor>().Any(s => s.startingSelectedInteractable == grab && (s.interactionLayers.value & grab.interactionLayers.value) != 0), $"'{grab.name}' starts in a socket that accepts it");
        }

        foreach (var area in All<TeleportationArea>())
        {
            var rays = All<XRRayInteractor>().Where(r => !(r is XRGazeInteractor));
            Report(rays.Any(r => (r.interactionLayers.value & area.interactionLayers.value) != 0), $"teleport area '{area.name}' is on a layer a teleport ray hits");
        }

        Report(All<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>().Length == 1, $"exactly one XR Interaction Manager (found {All<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>().Length})");
        Report(All<UnityEngine.EventSystems.EventSystem>().Length == 1, "exactly one EventSystem");

        var simulators = All<XRInteractionSimulator>().Select(s => s.gameObject).Concat(All<XRDeviceSimulator>().Select(s => s.gameObject)).Distinct().ToList();
        Report(simulators.All(s => s.CompareTag("EditorOnly")), $"simulator(s) tagged EditorOnly, so the build strips them ({simulators.Count} in scene)");
        var simulatorSettings = AssetDatabase.LoadMainAssetAtPath("Assets/XRI/Settings/Resources/XRDeviceSimulatorSettings.asset");
        var autoSimulator = simulatorSettings == null ? null : new SerializedObject(simulatorSettings).FindProperty("m_AutomaticallyInstantiateSimulatorPrefab");
        Report(autoSimulator != null && !autoSimulator.boolValue, "'Use XR Interaction Simulator in scenes' is off");

        foreach (var canvas in All<Canvas>().Where(c => c.renderMode == RenderMode.WorldSpace))
            Report(canvas.GetComponent<TrackedDeviceGraphicRaycaster>() != null && canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null,
                $"canvas '{canvas.name}' uses Tracked Device Graphic Raycaster");

        var systems = All<ParticleSystem>();
        foreach (var system in systems)
            Report(system.main.maxParticles <= 300, $"particles '{system.name}': max {system.main.maxParticles} (limit 300)");
        // Only the bottle in hand sprays, so the worst case is both mood systems plus one mist burst.
        var mists = All<PerfumeBottle>().Select(b => b.GetComponentInChildren<ParticleSystem>(true)).Where(m => m != null).ToList();
        var worst = systems.Except(mists).Sum(s => s.main.maxParticles) + (mists.Count > 0 ? mists.Max(m => m.main.maxParticles) : 0);
        Report(worst <= 800, $"particles on screen, worst case: {worst} (limit 800; mood systems + one mist)");
        foreach (var bottle in All<PerfumeBottle>())
        {
            var mist = bottle.GetComponentInChildren<ParticleSystem>(true);
            Report(mist != null && mist.main.maxParticles <= 150 && mist.main.startLifetime.constantMax <= 1.5f, $"'{bottle.name}' mist: max {mist?.main.maxParticles} particles, {mist?.main.startLifetime.constantMax:0.0} s");
        }

        foreach (var profile in LoadProfiles())
        {
            for (var layer = 0; layer < 3; layer++)
            {
                var p = profile.Layer(layer).particles;
                Report(p.rate * p.lifetime <= 250f, $"{profile.displayName} {PerfumeProfile.LayerName(layer)}: {p.rate * p.lifetime:0} particles alive (limit 250 per system)");
            }
        }

        foreach (var renderer in systems.Select(s => s.GetComponent<ParticleSystemRenderer>()))
        {
            var material = renderer.sharedMaterial;
            Report(material != null && !material.IsKeywordEnabled("_SOFTPARTICLES_ON") && material.shader.name.Contains("Unlit"), $"'{renderer.name}' uses an unlit particle material without soft particles");
        }

        var lights = All<Light>().Where(l => l.isActiveAndEnabled && l.lightmapBakeType != LightmapBakeType.Baked).ToList();
        Report(lights.Count <= 2, $"realtime lights: {lights.Count} (limit 2)");
        Report(lights.All(l => l.shadows == LightShadows.None), "no realtime shadows");

        foreach (var asset in AndroidUrpAssets())
        {
            Report(!asset.supportsHDR, $"URP '{asset.name}' HDR off");
            Report(!asset.supportsCameraDepthTexture && !asset.supportsCameraOpaqueTexture, $"URP '{asset.name}' depth and opaque textures off");
        }

        foreach (var renderer in AndroidUrpAssets().SelectMany(a => RendererData(a)))
        {
            Report(renderer.postProcessData == null, $"renderer '{renderer.name}' post-processing off");
            Report(!renderer.rendererFeatures.Any(f => f != null && f.isActive && f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion")), $"renderer '{renderer.name}' has no SSAO");
        }

        foreach (var camera in All<Camera>())
        {
            var data = camera.GetUniversalAdditionalCameraData();
            Report(!data.renderPostProcessing, $"camera '{camera.name}' post-processing off");
            Report(data.requiresDepthOption != CameraOverrideOption.On && data.requiresColorOption != CameraOverrideOption.On, $"camera '{camera.name}' does not force depth/opaque textures");
        }

        // Material instances per frame: no runtime script may touch Renderer.material(s) or create materials outside Awake.
        foreach (var file in Directory.GetFiles("Assets/Scripts/Perfume", "*.cs"))
        {
            var text = File.ReadAllText(file);
            // Renderer.material / .materials silently clone materials; sharedMaterial does not.
            var instanceAccess = Regex.Matches(text, @"\.materials?\b").Count;
            var news = Regex.Matches(text, @"new Material\(").Count;
            var ok = instanceAccess == 0 && (news == 0 || Path.GetFileName(file) == "MoodMaterials.cs");
            Report(ok, $"{Path.GetFileName(file)} creates no material instances per frame{(news > 0 ? " (copies its materials once, in Awake)" : "")}");
        }

        var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        Report(xr != null && xr.InitManagerOnStart, "Initialize XR on Startup is on");
        var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
        Report(openxr != null && openxr.renderMode == OpenXRSettings.RenderMode.SinglePassInstanced, "Render Mode is Multi-view");

        var profileScenes = LoadQuestProfile()?.scenes.Where(s => s.enabled).Select(s => s.path).ToArray() ?? new string[0];
        Report(profileScenes.FirstOrDefault() == ScenePath, $"build profile builds {ScenePath} first ({string.Join(", ", profileScenes)})");

        Debug.Log(failures == 0 ? "[Perfume] SCAN RESULT: all checks passed." : $"[Perfume] SCAN RESULT: {failures} failure(s).");
        return failures == 0;
    }

    static IEnumerable<UniversalRendererData> RendererData(UniversalRenderPipelineAsset asset)
    {
        var list = new SerializedObject(asset).FindProperty("m_RendererDataList");
        for (var i = 0; list != null && i < list.arraySize; i++)
        {
            if (list.GetArrayElementAtIndex(i).objectReferenceValue is UniversalRendererData data)
                yield return data;
        }
    }

    // ------------------------------------------------------------------ Budget estimate

    /// <summary>
    /// Headless Unity has no Frame Debugger or Statistics window, so this counts what can be drawn:
    /// every enabled mesh renderer x material (the whole round room is in view from the centre), the
    /// particle systems and the panel. Rig visuals are counted from their renderers too.
    /// </summary>
    static void EstimateBudget()
    {
        var meshRenderers = All<MeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToList();
        var skinned = All<SkinnedMeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToList();
        long triangles = 0;
        var draws = 0;
        foreach (var renderer in meshRenderers)
        {
            var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null)
                continue;
            for (var s = 0; s < mesh.subMeshCount; s++)
                triangles += mesh.GetIndexCount(s) / 3;
            draws += Mathf.Max(1, renderer.sharedMaterials.Length);
        }

        foreach (var renderer in skinned)
        {
            if (renderer.sharedMesh == null)
                continue;
            for (var s = 0; s < renderer.sharedMesh.subMeshCount; s++)
                triangles += renderer.sharedMesh.GetIndexCount(s) / 3;
            draws += Mathf.Max(1, renderer.sharedMaterials.Length);
        }

        var particleSystems = All<ParticleSystem>().Length;
        var particleTris = All<ParticleSystem>().Sum(p => p.main.maxParticles) * 2;
        var ui = All<UnityEngine.UI.Graphic>().Count(g => g.isActiveAndEnabled);
        draws += particleSystems + ui;
        triangles += particleTris;

        // Single-pass multiview renders both eyes in one pass, so the count is per frame, not per eye.
        Debug.Log($"[Perfume] BUDGET estimate (scene, everything in view): ~{draws} draw calls (limit 400), ~{triangles:N0} triangles incl. {particleTris:N0} for full particle systems (limit ~150k), " +
                  $"{meshRenderers.Count} mesh + {skinned.Count} skinned renderers, {particleSystems} particle systems, {ui} UI graphics. " +
                  "Controller and hand models load at runtime and are not in this count.");
    }
}

/// <summary>
/// While the perfume build profile is active, builds get their own identity so the tryout does not
/// replace the course apps on the headset; the shared settings are restored right after the build.
/// </summary>
class PerfumeBuildIdentity : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    const string k_ProductName = "Perfume Tryout";
    const string k_ApplicationId = "com.tum.mgthn0183.perfumetryout";
    const string k_BackupPath = "Library/PerfumeIdentityBackup.txt";

    public int callbackOrder => -100;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android || BuildProfile.GetActiveBuildProfile() != PerfumeSetup.LoadQuestProfile())
            return;

        if (!File.Exists(k_BackupPath))
            File.WriteAllLines(k_BackupPath, new[] { PlayerSettings.productName, PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) });
        PlayerSettings.productName = k_ProductName;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, k_ApplicationId);
        Debug.Log($"[Perfume] Build identity: {k_ProductName}, {k_ApplicationId} (restored after the build).");
    }

    public void OnPostprocessBuild(BuildReport report) => Restore();

    [InitializeOnLoadMethod]
    static void RestoreAfterInterruptedBuild()
    {
        if (!BuildPipeline.isBuildingPlayer)
            Restore();
    }

    static void Restore()
    {
        if (!File.Exists(k_BackupPath))
            return;

        var lines = File.ReadAllLines(k_BackupPath);
        if (lines.Length >= 2)
        {
            PlayerSettings.productName = lines[0];
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, lines[1]);
        }

        File.Delete(k_BackupPath);
    }
}
