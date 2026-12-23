using System.IO;
using System.Linq;
using Perfume;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Presets;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Feedback;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

/// <summary>The rig, the scene systems and the build order. The boutique itself is in PerfumeSetup.Entrance.cs.</summary>
public static partial class PerfumeSetup
{
    public const string Root = "Assets/Perfume";
    const string k_Meshes = Root + "/Meshes";
    const string k_Materials = Root + "/Materials";
    const string k_Textures = Root + "/Textures";
    const string k_Audio = "Assets/Audio/Perfume";
    const string k_SamplesRoot = "Assets/Samples/XR Interaction Toolkit/3.3.2/";
    const string k_RigPrefab = k_SamplesRoot + "Hands Interaction Demo/Prefabs/XR Origin Hands (XR Rig).prefab";
    const string k_SimulatorPrefab = k_SamplesRoot + "XR Interaction Simulator/XR Interaction Simulator.prefab";
    const string k_UIModulePreset = k_SamplesRoot + "Starter Assets/Presets/XRI Default XR UI Input Module.preset";
    public const string SimulatorName = "XR Interaction Simulator (REMOVE BEFORE BUILD)";

    const string k_RoomRoot = "Perfume Room";
    const string k_TableRoot = "Perfume Table";
    const string k_BottlesRoot = "Perfume Bottles";
    const string k_SystemsRoot = "Perfume Systems";
    const string k_ShowroomRoot = "Showroom";

    // XRI interaction layers in this project: 0 Default, 31 Teleport (Starter Assets).
    const int k_DefaultLayer = 0;
    // Interaction layer 2 ("Bottle"): bottles are on it and sockets accept only it, so a socket never takes a cap.
    const int k_BottleLayer = 2;
    const int k_TeleportLayer = 31;
    // The warm-white glow the view fades through between the showroom and a world (Perfume/Common.hlsl).
    static readonly Color k_GlowColor = new Color(0.86f, 0.81f, 0.72f);

    const float k_RoomRadius = 3f;
    const float k_CeilingHeight = 3.2f;

    // ------------------------------------------------------------------ Entry points

    /// <summary>Everything, in order: data, prefabs, worlds, empty slots, Core, then the entrance that references them.</summary>
    [MenuItem(k_Menu + "Build All (3-6)", priority = 10)]
    public static void BuildAll()
    {
        CreateProfiles();
        BuildPrefabs();
        BuildWorlds();
        FillEmptySlots(rebuildEntrance: false);
        BuildCore();
        BuildEntrance();
    }

    // ------------------------------------------------------------------ Scene

    static Scene OpenScene(string path)
    {
        var active = SceneManager.GetActiveScene();
        if (active.path == path && SceneManager.sceneCount == 1)
            return active;

        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            throw new System.OperationCanceledException("Scene switch cancelled.");

        if (File.Exists(path))
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        EnsureFolder(Path.GetDirectoryName(path));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, path);
        Note("Scene", "set", $"created {path}");
        return scene;
    }

    /// <summary>Core with the showroom next to it, as at the start of a visit.</summary>
    static void OpenCoreAndShowroom()
    {
        OpenScene(SessionManager.ScenePath);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
    }

    static void SaveScene(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void RemoveRoots(Scene scene, params string[] names)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (names.Contains(root.name))
                Object.DestroyImmediate(root);
        }
    }

    static GameObject FindRoot(string name) =>
        SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == name);

    static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

    // ------------------------------------------------------------------ Rig and scene systems

    static XROrigin EnsureRig(Scene scene)
    {
        var origin = All<XROrigin>().FirstOrDefault();
        if (origin == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_RigPrefab);
            if (prefab == null)
                throw new System.InvalidOperationException($"Rig prefab missing: {k_RigPrefab} (run Tools/ESSENCE/Enable Hand Tracking or import the XRI Hands Interaction Demo sample).");
            origin = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponent<XROrigin>();
            Note("XR rig", "set", $"{prefab.name} (Starter Assets rig with hands)");
        }
        else
        {
            Note("XR rig", "already set", origin.name);
        }

        origin.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var serialized = new SerializedObject(origin);
        serialized.FindProperty("m_RequestedTrackingOriginMode").intValue = (int)XROrigin.TrackingOriginMode.Floor;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        origin.gameObject.tag = "Player";

        var camera = origin.Camera;
        if (camera != null)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            // The transition glow: if anything ever shows the background mid-dissolve it reads as the glow, not a hole.
            camera.backgroundColor = k_GlowColor;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.requiresDepthTexture = false;
            data.requiresColorTexture = false;
            EditorUtility.SetDirty(data);
        }

        ConfigureLocomotion(origin);
        ConfigureHaptics(origin);
        ConfigureHands(origin);
        ConfigureHandTints(origin);
        ConfigureHandGrip(origin);
        ConfigureThumbPress(origin);
        ConfigureOneHandPress(origin);
        EditorUtility.SetDirty(origin);
        return origin;
    }

    /// <summary>Teleport and snap turn only: the user stands or teleports (comfort rule).</summary>
    static void ConfigureLocomotion(XROrigin origin)
    {
        foreach (var provider in origin.GetComponentsInChildren<LocomotionProvider>(true))
        {
            var keep = provider is TeleportationProvider || provider is SnapTurnProvider || provider is UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity.GravityProvider;
            if (provider.enabled != keep)
            {
                provider.enabled = keep;
                EditorUtility.SetDirty(provider);
            }
        }

        foreach (var snap in origin.GetComponentsInChildren<SnapTurnProvider>(true))
            snap.turnAmount = 45f;

        foreach (var manager in origin.GetComponentsInChildren<MonoBehaviour>(true).Where(m => m != null && m.GetType().Name == "ControllerInputActionManager"))
        {
            var serialized = new SerializedObject(manager);
            foreach (var field in new[] { "m_SmoothMotionEnabled", "m_SmoothTurnEnabled" })
            {
                var property = serialized.FindProperty(field);
                if (property != null)
                    property.boolValue = false;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        var kept = origin.GetComponentsInChildren<LocomotionProvider>(true).Where(p => p.enabled).Select(p => p.GetType().Name).Distinct();
        Note("Locomotion", "set", "enabled: " + string.Join(", ", kept) + "; snap turn 45 degrees");
    }

    /// <summary>
    /// Both tracked hands: our own calm, slightly translucent material (the sample's files stay untouched) and a
    /// <see cref="TrackedHand"/> on the hand's root, which fades the hand while it holds something and reports
    /// lost tracking to the held object.
    /// </summary>
    static void ConfigureHands(XROrigin origin)
    {
        var material = new Material(Shader.Find("Perfume/Hand"));
        material.renderQueue = 3020;
        material = SaveAsset(material, $"{k_Materials}/M_Hand.mat");
        var modality = origin.GetComponentInChildren<XRInputModalityManager>(true);
        foreach (var hand in modality == null ? new GameObject[0] : new[] { modality.leftHand, modality.rightHand })
        {
            if (hand == null)
                continue;
            var tracking = hand.GetComponentInChildren<UnityEngine.XR.Hands.XRHandTrackingEvents>(true);
            var skins = hand.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var skin in skins)
            {
                skin.sharedMaterials = new[] { material };
                skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                EditorUtility.SetDirty(skin);
            }

            var tracked = hand.GetComponent<TrackedHand>() ?? hand.AddComponent<TrackedHand>();
            Set(tracked, "m_Tracking", tracking);
            Set(tracked, "m_Renderers", skins.Cast<Object>());
            var interactors = hand.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.IXRInteractor>(true).Length;
            Note($"Hand '{hand.name}'", "set", $"{skins.Length} skinned mesh(es) with M_Hand, tracking events {(tracking != null ? "found" : "MISSING")}, {interactors} interactor(s) below it");
        }
    }

    /// <summary>Controllers only; tracked hands have no haptics.</summary>
    static void ConfigureHaptics(XROrigin origin)
    {
        var modality = origin.GetComponentInChildren<XRInputModalityManager>(true);
        var handObjects = modality == null ? new GameObject[0] : new[] { modality.leftHand, modality.rightHand }.Where(h => h != null).ToArray();
        var count = 0;
        foreach (var interactor in origin.GetComponentsInChildren<NearFarInteractor>(true))
        {
            interactor.interactionLayers = interactor.interactionLayers.value | (1 << k_DefaultLayer);
            EditorUtility.SetDirty(interactor);
            if (handObjects.Any(h => interactor.transform.IsChildOf(h.transform)))
                continue;

            var haptics = interactor.GetComponent<SimpleHapticFeedback>() ?? interactor.gameObject.AddComponent<SimpleHapticFeedback>();
            if (haptics.hapticImpulsePlayer == null)
                haptics.hapticImpulsePlayer = interactor.GetComponentInParent<HapticImpulsePlayer>(true);
            haptics.playHoverEntered = true;
            haptics.hoverEnteredData.amplitude = 0.2f;
            haptics.hoverEnteredData.duration = 0.05f;
            haptics.playSelectEntered = true;
            haptics.selectEnteredData.amplitude = 0.5f;
            haptics.selectEnteredData.duration = 0.1f;
            EditorUtility.SetDirty(haptics);
            count++;
        }

        Note("Controller haptics", "set", $"{count} Near-Far interactors: hover 0.2 / 0.05 s, select 0.5 / 0.1 s");
    }

    static void EnsureSceneSystems(Scene scene)
    {
        var managers = All<XRInteractionManager>();
        if (managers.Length == 0)
            new GameObject("XR Interaction Manager", typeof(XRInteractionManager));
        foreach (var extra in managers.Skip(1))
            Object.DestroyImmediate(extra.gameObject);

        var eventSystems = All<EventSystem>();
        var eventSystem = eventSystems.FirstOrDefault() ?? new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        foreach (var extra in eventSystems.Skip(1))
            Object.DestroyImmediate(extra.gameObject);
        foreach (var module in eventSystem.GetComponents<BaseInputModule>().Where(m => !(m is XRUIInputModule)))
            Object.DestroyImmediate(module);
        if (eventSystem.GetComponent<XRUIInputModule>() == null)
        {
            var module = eventSystem.gameObject.AddComponent<XRUIInputModule>();
            var preset = AssetDatabase.LoadAssetAtPath<Preset>(k_UIModulePreset);
            if (preset != null && preset.CanBeAppliedTo(module))
                preset.ApplyTo(module);
        }

        if (All<MonoBehaviour>().All(m => m == null || m.gameObject.name != SimulatorName))
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_SimulatorPrefab);
            if (prefab != null)
            {
                var simulator = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                simulator.name = SimulatorName;
                simulator.tag = "EditorOnly";
            }
            else
            {
                Note("XR Interaction Simulator", "not available in this version", $"prefab missing at {k_SimulatorPrefab}");
            }
        }

        Note("Scene systems", "set", "one XR Interaction Manager, one EventSystem with XR UI Input Module, simulator tagged EditorOnly");
    }
}
