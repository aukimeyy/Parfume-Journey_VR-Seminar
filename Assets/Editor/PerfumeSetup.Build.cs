using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Perfume;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings;

/// <summary>Phase 6: device build, silent-bug scan and the performance budget estimate.</summary>
public static partial class PerfumeSetup
{
    public const string ApkPath = "Builds/PerfumeTryout.apk";

    // ------------------------------------------------------------------ Build

    [MenuItem(k_Menu + "8 Build Quest APK (development)", priority = 80)]
    public static void BuildQuest()
    {
        OpenCoreAndShowroom();
        if (!Scan())
        {
            Fail("Build aborted: fix the SCAN FAIL lines first.");
            return;
        }

        var profile = LoadQuestProfile();
        if (profile == null)
        {
            Fail($"Build aborted: the build profile {ProfilePath} is missing, so the perfume worlds would not be in the APK. Run '1a Create Meta Quest Build Profile' first.");
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
        EditorUserBuildSettings.buildAppBundle = false;
        BuildReport report;
        PerfumeBuildIdentity.ForPerfumeBuild = true;
        PerfumeBuildIdentity.Applied = false;
        try
        {
            report = BuildWith(profile);
        }
        finally
        {
            PerfumeBuildIdentity.ForPerfumeBuild = false;
        }

        var summary = report.summary;
        var size = File.Exists(ApkPath) ? new FileInfo(ApkPath).Length / (1024f * 1024f) : 0f;
        Debug.Log($"[Perfume] BUILD {summary.result}: {ApkPath} ({size:0.0} MB), {summary.totalErrors} error(s), {summary.totalWarnings} warning(s), {summary.totalTime}.");
        if (summary.result != BuildResult.Succeeded)
            Fail("Build failed; see the errors above.");
        else if (!PerfumeBuildIdentity.Applied)
            Fail("The APK was built without the Perfume Tryout app id, so it would replace another app on the headset. Do not install it.");
    }

    static BuildReport BuildWith(BuildProfile profile)
    {
        if (BuildProfile.GetActiveBuildProfile() != profile)
            BuildProfile.SetActiveBuildProfile(profile);
        return BuildPipeline.BuildPlayer(new BuildPlayerWithProfileOptions
        {
            buildProfile = profile,
            locationPathName = ApkPath,
            options = BuildOptions.Development | BuildOptions.ConnectWithProfiler,
        });
    }

    static void Fail(string message)
    {
        Debug.LogError("[Perfume] " + message);
        if (Application.isBatchMode)
            EditorApplication.Exit(1);
    }

    // ------------------------------------------------------------------ Session 7 project settings (slide 8)

    /// <summary>
    /// The settings on the Session 7 checklist that the Quest setup does not already make: one quality
    /// level, 10 m medium shadows, 16 real audio voices and a trimmed layer collision matrix.
    /// URP, Player and XR items are set by Tools > Quest Setup > 1 Project Settings.
    /// </summary>
    [MenuItem(k_Menu + "9 Apply Session 7 Project Settings", priority = 90)]
    public static void ApplySession7Settings()
    {
        var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        var levels = quality.FindProperty("m_QualitySettings");
        var removed = new List<string>();
        for (var i = levels.arraySize - 1; i >= 0 && levels.arraySize > 1; i--)
        {
            var levelName = levels.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue;
            if (levelName == "Mobile")
                continue;
            removed.Add(levelName);
            levels.DeleteArrayElementAtIndex(i);
        }

        var level = levels.GetArrayElementAtIndex(0);
        level.FindPropertyRelative("shadowDistance").floatValue = 10f;
        level.FindPropertyRelative("shadowResolution").intValue = (int)UnityEngine.ShadowResolution.Medium;
        level.FindPropertyRelative("pixelLightCount").intValue = 2;
        level.FindPropertyRelative("excludedTargetPlatforms").ClearArray();
        quality.FindProperty("m_CurrentQuality").intValue = 0;
        var perPlatform = quality.FindProperty("m_PerPlatformDefaultQuality");
        for (var i = 0; i < perPlatform.arraySize; i++)
            perPlatform.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 0;
        quality.ApplyModifiedPropertiesWithoutUndo();
        Note("Quality", "set", $"one level ({levels.GetArrayElementAtIndex(0).FindPropertyRelative("name").stringValue}{(removed.Count > 0 ? ", removed " + string.Join(", ", removed) : "")}), shadows 10 m, medium, 2 pixel lights");

        foreach (var asset in AndroidUrpAssets())
        {
            var urp = new SerializedObject(asset);
            urp.FindProperty("m_ShadowDistance").floatValue = 10f;
            urp.FindProperty("m_MainLightShadowmapResolution").intValue = 1024;
            urp.ApplyModifiedPropertiesWithoutUndo();
            Note($"URP {asset.name}", "set", "shadow distance 10 m, main light shadow map 1024 (medium)");
        }

        var audio = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);
        audio.FindProperty("m_RealVoiceCount").intValue = 16;
        audio.ApplyModifiedPropertiesWithoutUndo();
        Note("Audio", "set", $"16 real voices, DSP buffer {audio.FindProperty("m_DSPBufferSize").intValue} (best performance)");

        // Only Default (0) and Ignore Raycast (2) hold physical objects; nothing else needs to collide.
        bool Physical(int layer) => layer == 0 || layer == 2;
        for (var a = 0; a < 32; a++)
        {
            for (var b = a; b < 32; b++)
                Physics.IgnoreLayerCollision(a, b, !(Physical(a) && Physical(b)));
        }

        Note("Physics", "set", $"collision matrix: only Default and Ignore Raycast collide; fixed timestep {Time.fixedDeltaTime} s");
        AssetDatabase.SaveAssets();
        Summary("Session 7 settings");
    }

    // ------------------------------------------------------------------ Silent-bug scan


    /// <summary>
    /// Re-imports every shader in Assets/Perfume/Shaders and logs the errors and warnings Unity found, one line each,
    /// ending with "[Perfume] SHADERS: n with errors". For checking shaders written outside Unity (Phase 4 agents).
    /// </summary>
    [MenuItem(k_Menu + "7b Check Perfume Shaders", priority = 71)]
    public static void CheckShaders()
    {
        var withErrors = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Shader", new[] { Root + "/Shaders" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader == null)
                continue;
            var messages = ShaderUtil.GetShaderMessages(shader);
            if (ShaderUtil.ShaderHasError(shader))
                withErrors++;
            foreach (var m in messages)
                Debug.Log($"[Perfume] SHADER {m.severity} {path}:{m.line} {m.message} {m.messageDetails} ({m.platform})");
            if (messages.Length == 0)
                Debug.Log($"[Perfume] SHADER OK {path}");
        }

        Debug.Log($"[Perfume] SHADERS: {withErrors} with errors");
    }

    [MenuItem(k_Menu + "7 Scan for Silent Bugs", priority = 70)]
    public static void ScanMenu()
    {
        OpenCoreAndShowroom();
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
            Report(nearFar.Length > 0 && nearFar.All(i => (i.interactionLayers.value & grab.interactionLayers.value) != 0), $"'{grab.name}' interaction layer is reachable by every Near-Far interactor");
            var cap = grab.GetComponent<PerfumeCap>();
            if (cap != null)
            {
                // Seated (the state a scene holds): kinematic, no gravity and no interpolation, so it rides exactly on
                // the bottle. Detached (only at runtime, checked by the PlayMode cap tests): PerfumeCap makes the same
                // body dynamic with gravity, so it must be light, use continuous collision and land on solid ground.
                Report(cap.IsOn && cap.transform.parent != null, $"'{grab.name}' (cap) starts seated on its bottle");
                Report(body != null && body.isKinematic && !body.useGravity && body.interpolation == RigidbodyInterpolation.None,
                    $"'{grab.name}' (cap) seated: kinematic, no gravity, no interpolation");
                Report(body != null && body.mass <= 0.2f && body.collisionDetectionMode != CollisionDetectionMode.Discrete,
                    $"'{grab.name}' (cap) detached: light ({(body != null ? body.mass : 0f):0.###} kg) with continuous collision ({(body != null ? body.collisionDetectionMode.ToString() : "-")}), so it cannot drop through a table");
                Report(!grab.retainTransformParent && !grab.throwOnDetach, $"'{grab.name}' (cap) keeps no parent on release and does not throw");
                var capRules = new SerializedObject(cap);
                float Field(string name) => capRules.FindProperty(name)?.floatValue ?? float.NaN;
                Report(Field("m_SnapDistance") > 0f && Field("m_SnapAngle") > 0f && Field("m_SnapAngle") < 90f && Field("m_FallBelow") > 0f && Field("m_MaxDistance") > Field("m_SnapDistance"),
                    $"'{grab.name}' (cap) has sensible reattach and safety values (snap {Field("m_SnapDistance")} m / {Field("m_SnapAngle")} deg, fall {Field("m_FallBelow")} m, far {Field("m_MaxDistance")} m)");
                var capLayer = grab.gameObject.layer;
                var landing = All<Collider>().Where(c => !c.isTrigger && c.enabled && c.GetComponentInParent<PerfumeBottle>() == null).Select(c => c.gameObject.layer).Distinct().ToArray();
                Report(landing.Length > 0 && landing.All(l => !Physics.GetIgnoreLayerCollision(capLayer, l)),
                    $"'{grab.name}' (cap) collides with every solid layer in the scene ({string.Join(", ", landing.Select(LayerMask.LayerToName))}), so it lands on the table and floor");
                Report(All<XRSocketInteractor>().All(s => (s.interactionLayers.value & grab.interactionLayers.value) == 0), $"'{grab.name}' (cap) is on no socket's interaction layer, so lifting the bottle never leaves the cap behind");
                continue;
            }

            if (grab.TryGetComponent<BaseIngredient>(out var onTable))
            {
                Report(onTable.InBoutique && body.isKinematic && !body.useGravity && !grab.throwOnDetach && grab.GetComponent<ClosedHandGrip>() != null,
                    $"'{grab.name}' (table ingredient) is kinematic, taken by a closed hand, not thrown");
                Report(colliders.All(c => c.excludeLayers == ~0), $"'{grab.name}' (table ingredient) pushes nothing");
                continue;
            }

            Report(body != null && body.useGravity && !grab.throwOnDetach, $"'{grab.name}' uses gravity and does not throw");
            Report(All<XRSocketInteractor>().Any(s => s.startingSelectedInteractable == grab && (s.interactionLayers.value & grab.interactionLayers.value) != 0), $"'{grab.name}' starts in a socket that accepts it");
            Report(!grab.colliders.Any(c => c != null && c.GetComponent<PerfumeCap>() != null), $"'{grab.name}' grabs by the body only (cap collider excluded)");
        }

        foreach (var bottle in All<PerfumeBottle>())
        {
            Report(bottle.Profile != null && bottle.HomeSocket != null, $"'{bottle.name}' has a profile and a home socket");
            Report(bottle.Profile != null && LoadRegistry().worlds.Count(w => w.scenePath == bottle.Profile.worldScenePath) == 1, $"'{bottle.name}' ({bottle.Profile?.displayName}) has its world in the registry, once");
            Report(bottle.GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh != null ? f.sharedMesh.triangles.Length / 3 : 0) <= 8000, $"'{bottle.name}' has at most 8,000 triangles");
            Report(bottle.SprayRequiresCapOff, $"'{bottle.name}' sprays only with its cap off (menu 4c)");
        }

        ScanStudyScenes(Report);
        foreach (var r in All<Renderer>().Where(r => r.GetComponentInParent<PerfumeBottle>() == null && r.GetComponentInParent<XROrigin>() == null && !(r is ParticleSystemRenderer)))
        {
            var perfumeShader = r.sharedMaterials.All(m => m != null && m.shader.name.StartsWith("Perfume/"));
            Report(perfumeShader, $"'{r.name}' uses Perfume shaders, so it dissolves with the entrance");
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
        var mists = All<PerfumeBottle>().Select(b => b.GetComponentsInChildren<ParticleSystem>(true)).ToList();
        var worst = systems.Except(mists.SelectMany(m => m)).Sum(s => s.main.maxParticles) + (mists.Count > 0 ? mists.Max(m => m.Sum(s => s.main.maxParticles)) : 0);
        Report(worst <= 800, $"particles on screen, worst case: {worst} (limit 800; mood systems + one mist)");
        foreach (var bottle in All<PerfumeBottle>())
        {
            var mist = bottle.GetComponentsInChildren<ParticleSystem>(true);
            var most = mist.Sum(m => m.main.maxParticles);
            Report(mist.Length > 0 && mist[0].GetComponent<SprayMist>() != null && most <= 300 && mist.All(m => m.main.maxParticles <= 150 && m.main.startLifetime.constantMax <= 1.5f),
                $"'{bottle.name}' mist: {mist.Length} systems, max {most} particles (limit 300, 150 each)");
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
            // Copies made inside Awake (once per object) are fine; anywhere else they may run every frame.
            var awake = Regex.Match(text, @"void Awake\(\)\s*\{.*?\n        \}", RegexOptions.Singleline);
            var inAwake = awake.Success ? Regex.Matches(awake.Value, @"new Material\(").Count : 0;
            var ok = instanceAccess == 0 && (news == inAwake || Path.GetFileName(file) == "MoodMaterials.cs");
            Report(ok, $"{Path.GetFileName(file)} creates no material instances per frame{(news > 0 ? " (copies its materials once, in Awake)" : "")}");
        }

        var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        Report(xr != null && xr.InitManagerOnStart, "Initialize XR on Startup is on");
        var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
        Report(openxr != null && openxr.renderMode == OpenXRSettings.RenderMode.SinglePassInstanced, "Render Mode is Multi-view");
        Report(openxr != null && openxr.GetFeature<XrPerformanceSettingsFeature>() is { enabled: true }, "OpenXR may ask for the headset's higher speed (menu 6l)");

        var profileScenes = profileScenesList();
        Report(profileScenes.SequenceEqual(BuildScenes()), $"the build has Core first, then the showroom, then the registry's worlds ticked 'In Build' ({string.Join(", ", profileScenes)}); if not, run '6c Update Build Scene List'");

        // Session 7 checklist (slide 8): Tools > Perfume Tryout > 9 applies these.
        Report(QualitySettings.names.Length == 1, $"one quality level ({string.Join(", ", QualitySettings.names)})");
        Report(QualitySettings.shadowDistance <= 10f && QualitySettings.shadowResolution == UnityEngine.ShadowResolution.Medium, $"quality: shadow distance {QualitySettings.shadowDistance} m (limit 10), resolution {QualitySettings.shadowResolution}");
        Report(AndroidUrpAssets().All(a => a.shadowDistance <= 10f), "URP shadow distance at most 10 m");
        var voices = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]).FindProperty("m_RealVoiceCount").intValue;
        Report(voices <= 16, $"audio: {voices} real voices (limit 16)");
        Report(Physics.GetIgnoreLayerCollision(0, 5) && !Physics.GetIgnoreLayerCollision(0, 0), "layer collision matrix trimmed (UI and unused layers collide with nothing)");
        Report(Mathf.Approximately(Time.fixedDeltaTime, 0.02f), $"fixed timestep {Time.fixedDeltaTime} s");

        ScanWorlds(Report);
        Debug.Log(failures == 0 ? "[Perfume] SCAN RESULT: all checks passed." : $"[Perfume] SCAN RESULT: {failures} failure(s).");
        return failures == 0;
    }

    /// <summary>Core holds the one rig and no lighting; the showroom holds neither rig nor systems; every code leads to its own world scene.</summary>
    static void ScanStudyScenes(System.Action<bool, string> report)
    {
        var core = SceneManager.GetSceneByPath(SessionManager.ScenePath).GetRootGameObjects();
        var room = SceneManager.GetSceneByPath(ScenePath).GetRootGameObjects();
        report(In<XROrigin>(core) == 1 && In<SessionManager>(core) == 1 && In<PerfumeWorldManager>(core) == 1 && In<SessionLogger>(core) == 1, "Core: one rig, one session manager, one world manager, one session log");
        report(In<Light>(core.Where(r => !r.CompareTag("EditorOnly"))) == 0, "Core: no lights");
        report(In<Showroom>(room) == 1, "showroom: one Showroom component");
        report(BelongsInCore(room).Length == 0, $"showroom: nothing that belongs in Core ({string.Join(", ", BelongsInCore(room))})");

        var worlds = LoadRegistry().worlds;
        report(worlds.Select(w => w.code).Distinct().Count() == worlds.Length && worlds.All(w => w.code > 0), $"registry: every world has its own code ({string.Join(", ", worlds.Select(w => w.code))})");
        foreach (var world in worlds)
        {
            report(File.Exists(world.scenePath), $"registry: world {world.code} ({world.fragranceName}) has a scene at {world.scenePath}");
            report(LoadProfiles().Count(p => p.worldScenePath == world.scenePath) == 1, $"registry: one bottle on the table leads to world {world.code}");
        }
    }

    static int In<T>(IEnumerable<GameObject> roots) where T : Component => roots.Sum(r => r.GetComponentsInChildren<T>(true).Length);

    /// <summary>Names the parts in a scene that only Core may have.</summary>
    static string[] BelongsInCore(GameObject[] roots) => new[]
    {
        (In<XROrigin>(roots), "XR rig"), (In<Camera>(roots), "camera"), (In<AudioListener>(roots), "audio listener"),
        (In<UnityEngine.EventSystems.EventSystem>(roots), "EventSystem"), (In<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>(roots), "XR Interaction Manager"),
    }.Where(p => p.Item1 > 0).Select(p => p.Item2).ToArray();

    static string[] profileScenesList() => LoadQuestProfile()?.scenes.Where(s => s.enabled).Select(s => s.path).ToArray() ?? new string[0];

    /// <summary>Opens each perfume's world additively, checks it, estimates its cost, and closes it again.</summary>
    static void ScanWorlds(System.Action<bool, string> report)
    {
        foreach (var path in LoadProfiles().Where(p => p.HasWorld).Select(p => p.worldScenePath).Distinct())
        {
            if (!System.IO.File.Exists(path))
            {
                report(false, $"world scene exists: {path}");
                continue;
            }

            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            var roots = scene.GetRootGameObjects();
            var rig = roots.Select(r => r.GetComponentInChildren<WorldRig>(true)).FirstOrDefault(r => r != null);
            var name = System.IO.Path.GetFileNameWithoutExtension(path);
            report(rig != null, $"{name}: has a WorldRig");
            var lights = roots.SelectMany(r => r.GetComponentsInChildren<Light>(true)).ToList();
            report(lights.Count == 1 && lights[0].type == LightType.Directional && lights[0].shadows == LightShadows.None, $"{name}: one directional sun without shadows ({lights.Count} lights)");
            report(BelongsInCore(roots).Length == 0, $"{name}: nothing that belongs in Core ({string.Join(", ", BelongsInCore(roots))})");
            var before = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            report(RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear, $"{name}: linear fog is on in the scene's lighting settings, so the build keeps it (if not, run '5c Apply World Lighting Settings')");
            SceneManager.SetActiveScene(before);
            report(roots.SelectMany(r => r.GetComponentsInChildren<TeleportationArea>(true)).Any(), $"{name}: has a teleport floor");
            var renderers = roots.SelectMany(r => r.GetComponentsInChildren<Renderer>(true)).Where(r => !(r is ParticleSystemRenderer)).ToList();
            report(renderers.All(r => r.sharedMaterials.All(m => m != null && m.shader.name.StartsWith("Perfume/") && m.GetFloat("_Group") >= 1f)), $"{name}: every renderer dissolves with the world");
            if (rig != null)
            {
                for (var g = 0; g < 3; g++)
                {
                    var group = rig.SpawnGroup(g);
                    var rs = group != null ? group.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
                    var want = GroupTop + g;
                    // A world fresh from the template has empty groups; that is allowed but worth a note.
                    if (rs.Length == 0)
                        Debug.LogWarning($"[Perfume] {name}: spawn group {g} is empty (fill it in the world scene).");
                    report(rs.All(r => r.sharedMaterials.All(m => Mathf.Approximately(m.GetFloat("_Group"), want) || Mathf.Approximately(m.GetFloat("_Group"), GroupOnlyTop + g))), $"{name}: spawn group {g} content uses its own reveal group (stays, or shows only during its tone)");
                }
            }

            // Ingredients to pick up (base notes step 2: the cedar): a closed hand, layers no socket takes, home in its tone's group.
            var worldSockets = roots.SelectMany(r => r.GetComponentsInChildren<XRSocketInteractor>(true)).ToList();
            foreach (var ingredient in roots.SelectMany(r => r.GetComponentsInChildren<BaseIngredient>(true)))
            {
                var grab = ingredient.GetComponent<XRGrabInteractable>();
                var body = ingredient.GetComponent<Rigidbody>();
                var tag = $"{name}: '{ingredient.name}'";
                report(ingredient.GetComponent<ClosedHandGrip>() != null, $"{tag} is picked up by a closed hand (ClosedHandGrip), not a pinch");
                report(grab != null && grab.interactionLayers.value == 1 << k_DefaultLayer && worldSockets.All(s => (s.interactionLayers.value & grab.interactionLayers.value) == 0),
                    $"{tag} is on the Default interaction layer only, which the hands reach and no socket takes (sockets take the bottle layer)");
                report(grab != null && grab.colliders.Count > 0 && grab.colliders.All(c => c != null && !c.isTrigger && c.excludeLayers == ~0), $"{tag} has solid boxes to grab, which push nothing");
                report(body != null && body.isKinematic && grab != null && grab.movementType != XRBaseInteractable.MovementType.VelocityTracking && !grab.throwOnDetach,
                    $"{tag} is kinematic, follows the hand directly and is not thrown (it floats back)");
                report(rig != null && ingredient.transform.parent == rig.SpawnGroup(ingredient.Layer), $"{tag} sits in the spawn group of its tone ({ingredient.Layer})");
                // Its card (cedar card, 2026-12-21): one, in the same group, hidden until held, not something to touch.
                var cards = roots.SelectMany(r => r.GetComponentsInChildren<IngredientCard>(true)).Where(c => c.Ingredient == ingredient && c.Kind == IngredientCard.CardKind.WhileHeld).ToList();
                report(cards.Count == 1 && cards[0].transform.parent == ingredient.transform.parent && !cards[0].GetComponent<Canvas>().enabled
                       && cards[0].GetComponent<UnityEngine.EventSystems.BaseRaycaster>() == null && cards[0].GetComponentInChildren<Collider>(true) == null,
                    $"{tag} has one card in its group, hidden until held, with nothing to touch (no raycaster, no collider)");
            }

            // Follow-up cards (the naseberry's look-around card, 2026-12-21): hidden at start, nothing to touch, watching the
            // objects of one ingredient, in that ingredient's group.
            foreach (var card in roots.SelectMany(r => r.GetComponentsInChildren<IngredientCard>(true)).Where(c => c.Kind == IngredientCard.CardKind.FollowUp))
            {
                var watch = new SerializedObject(card).FindProperty("m_Watch");
                var parts = Enumerable.Range(0, watch.arraySize).Select(i => watch.GetArrayElementAtIndex(i).objectReferenceValue as BaseIngredient).ToList();
                report(card.Ingredient != null && parts.Count > 0 && parts.All(p => p != null && p.IngredientName == card.Ingredient.IngredientName)
                       && card.transform.parent == card.Ingredient.transform.parent && !card.GetComponent<Canvas>().enabled
                       && card.GetComponent<UnityEngine.EventSystems.BaseRaycaster>() == null && card.GetComponentInChildren<Collider>(true) == null,
                    $"{name}: follow-up card '{card.name}' watches its ingredient's objects, sits in their group, hidden at start, nothing to touch");
            }

            var ps = roots.SelectMany(r => r.GetComponentsInChildren<ParticleSystem>(true)).ToList();
            report(ps.Sum(p => p.main.maxParticles) <= 800, $"{name}: particles at most 800 ({ps.Sum(p => p.main.maxParticles)})");
            long tris = 0;
            var draws = 0;
            // A bloom's pieces stand in for its open flower while it opens (never shown together, the same triangles):
            // counted once, as the open flower.
            var bloomPieces = new HashSet<Renderer>(roots.SelectMany(r => r.GetComponentsInChildren<IngredientBloom>(true))
                .Where(b => b.PieceRoot != null).SelectMany(b => b.PieceRoot.GetComponentsInChildren<Renderer>(true)));
            foreach (var r in renderers)
            {
                if (bloomPieces.Contains(r))
                    continue;
                var lod = r.GetComponentInParent<LODGroup>();
                if (lod != null && !r.name.EndsWith("_LOD0"))
                    continue;
                var mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null)
                    continue;
                tris += mesh.triangles.Length / 3;
                draws += r.sharedMaterials.Length;
            }

            // Static batching merges same-material static renderers into one draw where it can.
            var staticGroups = renderers.Where(r => GameObjectUtility.AreStaticEditorFlagsSet(r.gameObject, StaticEditorFlags.BatchingStatic)).SelectMany(r => r.sharedMaterials).Distinct().Count();
            var dynamicDraws = renderers.Where(r => !GameObjectUtility.AreStaticEditorFlagsSet(r.gameObject, StaticEditorFlags.BatchingStatic)).Sum(r => r.sharedMaterials.Length);
            var estimate = staticGroups + dynamicDraws + ps.Count;
            var memory = roots.SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true)).Select(f => f.sharedMesh).Where(m => m != null).Distinct().Sum(m => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m));
            report(estimate <= 150, $"{name}: about {estimate} draw calls after static batching (limit 150; {draws} before)");
            // Ughurlu, 22 Dec 2026: 500k for the Mojave in Phase 5; the other worlds keep the team's 150k.
            var limit = name == Path.GetFileNameWithoutExtension(MojaveWorldPath) ? 500000 : 150000;
            report(tris <= limit, $"{name}: {tris:N0} triangles in the scene, nearest LOD (limit {limit / 1000}k)");
            Debug.Log($"[Perfume] BUDGET {name}: ~{estimate} draws, {tris:N0} triangles, {ps.Sum(p => p.main.maxParticles)} max particles, meshes ~{memory / (1024f * 1024f):0.0} MB in the editor (limit 250 MB for the scene)");
            foreach (var texture in renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().SelectMany(TexturesOf).Distinct())
                report(QuestReady(texture, out var why), $"{name}: texture '{texture.name}' {why}");
            UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
        }
    }

    static IEnumerable<Texture> TexturesOf(Material material) =>
        material.GetTexturePropertyNameIDs().Select(material.GetTexture).Where(t => t != null && AssetDatabase.Contains(t));

    /// <summary>Session 7, GPU suspects: at most 2K on Android (sky strips 4K, approved 22 Dec 2026), compressed, with mipmaps (cubemaps and generated textures pass).</summary>
    static bool QuestReady(Texture texture, out string why)
    {
        if (!(AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) is TextureImporter importer))
        {
            why = "is generated in the project (fine)";
            return true;
        }

        var android = importer.GetPlatformTextureSettings("Android");
        var maxSize = android.overridden ? android.maxTextureSize : importer.maxTextureSize;
        var compressed = android.overridden ? android.format != TextureImporterFormat.RGBA32 && android.format != TextureImporterFormat.RGB24 : importer.textureCompression != TextureImporterCompression.Uncompressed;
        var mips = importer.mipmapEnabled || importer.textureType == TextureImporterType.Sprite;
        var limit = importer.assetPath.StartsWith($"{k_Textures}/Sky/") || importer.assetPath.StartsWith($"{k_Textures}/Mojave/T_Ring_") ? 4096 : 2048;
        why = $"is at most {limit} on Quest ({maxSize}), compressed ({compressed}) and has mipmaps ({mips})";
        return maxSize <= limit && compressed && mips;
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

    /// <summary>Set by the Build Quest APK menu: switching the active profile in the same call is not seen here yet.</summary>
    internal static bool ForPerfumeBuild;

    /// <summary>True once a build got the perfume identity; the build menu checks it.</summary>
    internal static bool Applied;

    public int callbackOrder => -100;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android)
            return;
        if (!ForPerfumeBuild && BuildProfile.GetActiveBuildProfile() != PerfumeSetup.LoadQuestProfile())
            return;

        if (!File.Exists(k_BackupPath))
            File.WriteAllLines(k_BackupPath, new[] { PlayerSettings.productName, PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) });
        PlayerSettings.productName = k_ProductName;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, k_ApplicationId);
        Debug.Log($"[Perfume] Build identity: {k_ProductName}, {k_ApplicationId} (restored after the build).");
        Applied = true;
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
