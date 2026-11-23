using System.Collections.Generic;
using System.IO;
using System.Linq;
using Perfume;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Presets;
using UnityEditor.Rendering.Universal;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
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

/// <summary>Phase 2: the room, rig, counter and bottles, in its neutral state.</summary>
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
    const string k_CounterRoot = "Perfume Counter";
    const string k_SystemsRoot = "Perfume Systems";
    const string k_PanelRoot = "Perfume Info Panel";

    // XRI interaction layers in this project: 0 Default, 31 Teleport (Starter Assets).
    const int k_DefaultLayer = 0;
    const int k_TeleportLayer = 31;

    const float k_RoomRadius = 3f;
    const float k_CeilingHeight = 3.2f;
    const float k_CounterTop = 0.92f;
    static readonly Vector3 k_CounterCentre = new Vector3(0f, 0f, 0.85f);
    static readonly float[] k_PedestalX = { -0.32f, 0f, 0.32f };

    // ------------------------------------------------------------------ Entry points

    [MenuItem(k_Menu + "2 Build Room (rig, counter, bottles)", priority = 20)]
    public static void BuildRoom()
    {
        var scene = OpenOrCreateScene();
        RemoveRoots(scene, k_RoomRoot, k_CounterRoot);

        var origin = EnsureRig(scene);
        EnsureSceneSystems(scene);
        var room = BuildShell();
        BuildCounter(origin);
        ApplyNeutralStatic(room);

        SaveScene(scene);
        var profile = LoadQuestProfile();
        if (profile != null)
            SetProfileScenes(profile, ScenePath);
        AssetDatabase.SaveAssets();
        Summary("Room");
    }

    /// <summary>Everything, in order. Later steps rebuild what earlier ones depend on.</summary>
    [MenuItem(k_Menu + "Build All (2-5)", priority = 10)]
    public static void BuildAll()
    {
        BuildRoom();
        CreateProfiles();
        WireMood();
        BuildInfoPanel();
    }

    // ------------------------------------------------------------------ Scene

    static Scene OpenOrCreateScene()
    {
        var active = SceneManager.GetActiveScene();
        if (active.path == ScenePath)
            return active;

        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            throw new System.OperationCanceledException("Scene switch cancelled.");

        if (File.Exists(ScenePath))
            return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        EnsureFolder(Path.GetDirectoryName(ScenePath));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Note("Scene", "set", $"created {ScenePath}");
        return scene;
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
            camera.backgroundColor = Color.black;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.requiresDepthTexture = false;
            data.requiresColorTexture = false;
            EditorUtility.SetDirty(data);
        }

        ConfigureLocomotion(origin);
        ConfigureHaptics(origin);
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

    // ------------------------------------------------------------------ Room shell

    /// <summary>A round room, 6 m across, 3.2 m high, with a soft cove instead of a ceiling corner.</summary>
    static GameObject BuildShell()
    {
        var root = new GameObject(k_RoomRoot);
        var wallMat = LitMaterial("M_Wall", new Color(0.55f, 0.52f, 0.48f), 0f, 0.25f, emission: true);
        var floorMat = LitMaterial("M_Floor", new Color(0.36f, 0.34f, 0.32f), 0f, 0.4f);
        var ceilingMat = LitMaterial("M_Ceiling", new Color(0.48f, 0.46f, 0.43f), 0f, 0.1f, emission: true);

        var wallMesh = SaveMesh(Lathe("Room_Wall", new[]
        {
            new Vector2(k_RoomRadius, 0f), new Vector2(k_RoomRadius, 2.55f), new Vector2(2.97f, 2.8f),
            new Vector2(2.88f, 2.98f), new Vector2(2.75f, 3.1f), new Vector2(2.6f, k_CeilingHeight),
        }, 64, faceted: false, outward: false));
        var floorMesh = SaveMesh(Lathe("Room_Floor", new[] { new Vector2(0f, 0f), new Vector2(k_RoomRadius, 0f) }, 64, false, outward: true, facesUp: true));
        var ceilingMesh = SaveMesh(Lathe("Room_Ceiling", new[] { new Vector2(0f, k_CeilingHeight), new Vector2(2.6f, k_CeilingHeight) }, 64, false, outward: true, facesUp: false));

        var wall = Part("Wall", root.transform, wallMesh, wallMat, Vector3.zero);
        var floor = Part("Floor", root.transform, floorMesh, floorMat, Vector3.zero);
        var ceiling = Part("Ceiling", root.transform, ceilingMesh, ceilingMat, Vector3.zero);

        floor.AddComponent<MeshCollider>().sharedMesh = floorMesh;
        wall.AddComponent<MeshCollider>().sharedMesh = wallMesh;
        var area = floor.AddComponent<TeleportationArea>();
        area.interactionLayers = 1 << k_TeleportLayer;

        var moodMaterials = root.AddComponent<MoodMaterials>();
        Set(moodMaterials, "m_Walls", new Object[] { wall.GetComponent<Renderer>() });
        Set(moodMaterials, "m_Floors", new Object[] { floor.GetComponent<Renderer>() });
        Set(moodMaterials, "m_Ceilings", new Object[] { ceiling.GetComponent<Renderer>() });

        // Two realtime lights, no shadows: the mood light and a soft light over the counter.
        var moodLight = new GameObject("Mood Light").AddComponent<Light>();
        moodLight.transform.SetParent(root.transform, false);
        moodLight.transform.rotation = Quaternion.Euler(55f, -25f, 0f);
        moodLight.type = LightType.Directional;
        moodLight.shadows = LightShadows.None;

        var counterLight = new GameObject("Counter Light").AddComponent<Light>();
        counterLight.transform.SetParent(root.transform, false);
        counterLight.transform.position = new Vector3(0f, 2.4f, k_CounterCentre.z - 0.1f);
        counterLight.type = LightType.Point;
        counterLight.range = 2.6f;
        counterLight.intensity = 0.8f;
        counterLight.color = new Color(1f, 0.92f, 0.82f);
        counterLight.shadows = LightShadows.None;

        RenderSettings.skybox = null;
        RenderSettings.sun = moodLight;
        Note("Room", "set", "round shell r 3 m, h 3.2 m (Static), teleport floor, mood + counter light (no shadows)");
        return root;
    }

    // ------------------------------------------------------------------ Counter, pedestals, bottles

    sealed class BottleSpec
    {
        public string name;
        public Vector2[] body;
        public int bodySegments;
        public bool faceted;
        public float bodyRotation;
        public Vector2[] cap;
        public int capSegments;
        public bool capFaceted;
        public Color glass;
        public float glassSmoothness;
        public Color capColor;
        public float capMetallic;
        public float height;
    }

    static readonly BottleSpec[] k_Bottles =
    {
        // Fresh: faceted octagon, sharp shoulders, tall faceted cap. 5.6 cm wide, 12 cm tall.
        new BottleSpec
        {
            name = "Aurelia Citrine", bodySegments = 8, faceted = true, bodyRotation = 22.5f,
            body = new[] { V(0f, 0f), V(0.026f, 0f), V(0.0285f, 0.004f), V(0.0285f, 0.066f), V(0.019f, 0.08f), V(0.008f, 0.084f), V(0.008f, 0.092f), V(0f, 0.092f) },
            capSegments = 6, capFaceted = true,
            cap = new[] { V(0f, 0.09f), V(0.012f, 0.09f), V(0.012f, 0.112f), V(0.006f, 0.12f), V(0f, 0.12f) },
            glass = new Color(0.86f, 0.95f, 0.6f), glassSmoothness = 0.92f, capColor = new Color(0.9f, 0.9f, 0.86f), capMetallic = 0.9f, height = 0.12f,
        },
        // Floral: round, soft body and a ball stopper. 5.6 cm wide, 11.5 cm tall.
        new BottleSpec
        {
            name = "Velours Rose", bodySegments = 32, faceted = false,
            body = new[] { V(0f, 0f), V(0.018f, 0f), V(0.025f, 0.008f), V(0.028f, 0.022f), V(0.028f, 0.042f), V(0.025f, 0.058f), V(0.017f, 0.072f), V(0.008f, 0.08f), V(0.007f, 0.088f), V(0f, 0.088f) },
            capSegments = 24, capFaceted = false,
            cap = new[] { V(0f, 0.085f), V(0.009f, 0.087f), V(0.014f, 0.093f), V(0.016f, 0.1f), V(0.014f, 0.108f), V(0.009f, 0.113f), V(0f, 0.115f) },
            glass = new Color(0.96f, 0.64f, 0.74f), glassSmoothness = 0.85f, capColor = new Color(0.86f, 0.62f, 0.55f), capMetallic = 0.8f, height = 0.115f,
        },
        // Woody-amber: heavy squat square block, thick base, broad heavy cap. 5.7 cm wide, 10.5 cm tall.
        new BottleSpec
        {
            name = "Noir Ambre", bodySegments = 4, faceted = true, bodyRotation = 45f,
            body = new[] { V(0f, 0f), V(0.038f, 0f), V(0.0405f, 0.004f), V(0.0405f, 0.06f), V(0.034f, 0.068f), V(0.01f, 0.07f), V(0.01f, 0.076f), V(0f, 0.076f) },
            capSegments = 4, capFaceted = true,
            cap = new[] { V(0f, 0.074f), V(0.024f, 0.074f), V(0.024f, 0.1f), V(0.021f, 0.105f), V(0f, 0.105f) },
            glass = new Color(0.42f, 0.2f, 0.07f), glassSmoothness = 0.9f, capColor = new Color(0.06f, 0.05f, 0.045f), capMetallic = 0.6f, height = 0.105f,
        },
    };

    static Vector2 V(float r, float y) => new Vector2(r, y);

    static void BuildCounter(XROrigin origin)
    {
        var root = new GameObject(k_CounterRoot);
        root.transform.position = k_CounterCentre;

        var counterBody = LitMaterial("M_CounterBody", new Color(0.16f, 0.14f, 0.13f), 0.1f, 0.55f);
        var counterTop = LitMaterial("M_CounterTop", new Color(0.86f, 0.84f, 0.8f), 0f, 0.8f);
        var pedestalMat = LitMaterial("M_Pedestal", new Color(0.72f, 0.6f, 0.42f), 0.9f, 0.7f);

        // Oval counter: a lathe scaled to 1.3 m x 0.5 m.
        var bodyMesh = SaveMesh(Lathe("Counter_Body", new[] { V(0f, 0f), V(0.44f, 0f), V(0.46f, 0.02f), V(0.46f, 0.84f), V(0f, 0.84f) }, 48, false, outward: true));
        var topMesh = SaveMesh(Lathe("Counter_Top", new[] { V(0f, 0.84f), V(0.49f, 0.84f), V(0.5f, 0.86f), V(0.5f, 0.9f), V(0.49f, k_CounterTop), V(0f, k_CounterTop) }, 48, false, outward: true));
        var scale = new Vector3(1.3f, 1f, 0.5f);
        var body = Part("Counter Body", root.transform, bodyMesh, counterBody, Vector3.zero);
        body.transform.localScale = scale;
        body.AddComponent<MeshCollider>().sharedMesh = bodyMesh;
        var top = Part("Counter Top", root.transform, topMesh, counterTop, Vector3.zero);
        top.transform.localScale = scale;
        top.AddComponent<MeshCollider>().sharedMesh = topMesh;

        var pedestalMesh = SaveMesh(Lathe("Pedestal", new[] { V(0f, 0f), V(0.042f, 0f), V(0.045f, 0.004f), V(0.045f, 0.02f), V(0.042f, 0.025f), V(0f, 0.025f) }, 32, false, outward: true));

        for (var i = 0; i < k_Bottles.Length; i++)
        {
            var spec = k_Bottles[i];
            var pedestal = Part($"Pedestal {spec.name}", root.transform, pedestalMesh, pedestalMat, new Vector3(k_PedestalX[i], k_CounterTop, 0f));
            pedestal.AddComponent<MeshCollider>().sharedMesh = pedestalMesh;

            var socketObject = new GameObject("Socket");
            socketObject.transform.SetParent(pedestal.transform, false);
            socketObject.transform.localPosition = new Vector3(0f, 0.025f, 0f);
            var trigger = socketObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.05f, 0f);
            trigger.radius = 0.06f;
            var socketAttach = new GameObject("Attach");
            socketAttach.transform.SetParent(socketObject.transform, false);
            socketAttach.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            var socket = socketObject.AddComponent<XRSocketInteractor>();
            socket.attachTransform = socketAttach.transform;
            socket.interactionLayers = 1 << k_DefaultLayer;
            socket.showInteractableHoverMeshes = false;

            var bottle = BuildBottle(spec, root.transform, pedestal.transform.position + new Vector3(0f, 0.025f, 0f));
            socket.startingSelectedInteractable = bottle;
            EditorUtility.SetDirty(socket);
        }

        Note("Counter", "set", "oval counter 1.3 x 0.5 m, top at 0.92 m, 0.85 m in front of the start; three pedestals with XR Socket Interactors");
    }

    static XRGrabInteractable BuildBottle(BottleSpec spec, Transform parent, Vector3 position)
    {
        var id = spec.name.Replace(" ", "");
        var go = new GameObject($"Bottle {spec.name}");
        go.transform.SetParent(parent, false);
        go.transform.position = position;

        var glass = LitMaterial($"M_Glass_{id}", spec.glass, 0.1f, spec.glassSmoothness, emission: true);
        var cap = LitMaterial($"M_Cap_{id}", spec.capColor, spec.capMetallic, 0.75f, emission: true);
        var bodyMesh = SaveMesh(Lathe($"Bottle_{id}_Body", spec.body, spec.bodySegments, spec.faceted, outward: true, rotationDegrees: spec.bodyRotation));
        var capMesh = SaveMesh(Lathe($"Bottle_{id}_Cap", spec.cap, spec.capSegments, spec.capFaceted, outward: true, rotationDegrees: spec.bodyRotation));

        var body = Part("Body", go.transform, bodyMesh, glass, Vector3.zero, isStatic: false);
        var capPart = Part("Cap", go.transform, capMesh, cap, Vector3.zero, isStatic: false);

        var collider = go.AddComponent<MeshCollider>();
        collider.sharedMesh = bodyMesh;
        collider.convex = true;
        var capCollider = capPart.AddComponent<MeshCollider>();
        capCollider.sharedMesh = capMesh;
        capCollider.convex = true;

        var rigidbody = go.AddComponent<Rigidbody>();
        rigidbody.mass = 0.25f;
        rigidbody.useGravity = true;
        rigidbody.isKinematic = false;
        rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        var attach = new GameObject("Attach");
        attach.transform.SetParent(go.transform, false);
        attach.transform.localPosition = new Vector3(0f, 0.05f, 0f);

        var grab = go.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        grab.throwOnDetach = false;
        grab.smoothPosition = true;
        grab.attachTransform = attach.transform;
        grab.interactionLayers = 1 << k_DefaultLayer;

        var audio = go.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.minDistance = 0.3f;
        audio.maxDistance = 6f;

        BuildMist(go.transform, spec);
        return grab;
    }

    /// <summary>A burst-only mist at the nozzle: at most 150 particles, at most 1.2 s each.</summary>
    static void BuildMist(Transform bottle, BottleSpec spec)
    {
        var go = new GameObject("Mist");
        go.transform.SetParent(bottle, false);
        go.transform.localPosition = new Vector3(0f, spec.height - 0.008f, 0.012f);
        var system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = system.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.maxParticles = 150;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.022f);
        main.startColor = Color.Lerp(Color.white, spec.glass, 0.25f) * new Color(1f, 1f, 1f, 0.6f);
        main.gravityModifier = -0.02f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = system.emission;
        emission.rateOverTime = 0f;

        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 14f;
        shape.radius = 0.002f;

        var drag = system.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.drag = 2.5f;

        var fade = system.colorOverLifetime;
        fade.enabled = true;
        fade.color = FadeInOut(0.05f, 0.5f);

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = ParticleMaterial("M_Particle_Dot", SoftDot());
        renderer.maxParticleSize = 0.05f;
    }

    // ------------------------------------------------------------------ Neutral state (no mood system yet)

    static void ApplyNeutralStatic(GameObject room)
    {
        var neutral = NeutralLayer();
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = neutral.fogColor;
        RenderSettings.fogDensity = neutral.fogDensity;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = neutral.ambientColor;
        var light = room.GetComponentsInChildren<Light>().First(l => l.type == LightType.Directional);
        light.color = neutral.lightColor;
        light.intensity = neutral.lightIntensity;
        Note("Neutral state", "set", "warm grey room, soft even light, light fog");
    }

    /// <summary>Calm warm grey with soft even light and a quiet room tone.</summary>
    public static MoodLayer NeutralLayer() => new MoodLayer
    {
        label = "Neutral",
        primaryColor = new Color(0.55f, 0.52f, 0.48f), secondaryColor = new Color(0.36f, 0.34f, 0.32f), ambientColor = new Color(0.48f, 0.46f, 0.43f),
        lightColor = new Color(1f, 0.95f, 0.88f), lightIntensity = 0.75f,
        fogColor = new Color(0.5f, 0.48f, 0.45f), fogDensity = 0.015f,
        wallEmission = new Color(0.03f, 0.028f, 0.025f), surfaceSmoothness = 0.25f,
        particles = new ParticlePreset { shape = ParticleShape.Dot, color = new Color(0.8f, 0.76f, 0.7f, 0.5f), speed = 0.03f, size = 0.008f, rate = 5f, lifetime = 12f, direction = new Vector3(0.2f, 1f, 0.1f), spread = 0.02f, emitHeight = 1.4f },
        ambientClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{k_Audio}/RoomTone.wav"), ambientVolume = 0.25f,
    };

    // ------------------------------------------------------------------ Mesh kit

    /// <summary>
    /// Revolves a (radius, height) profile around Y. Faceted gives flat faces (split vertices); the
    /// winding is flipped automatically so normals point the requested way.
    /// </summary>
    static Mesh Lathe(string name, Vector2[] profile, int segments, bool faceted, bool outward, bool? facesUp = null, float rotationDegrees = 0f)
    {
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        var lengths = new float[profile.Length];
        for (var i = 1; i < profile.Length; i++)
            lengths[i] = lengths[i - 1] + Vector2.Distance(profile[i], profile[i - 1]);
        var total = Mathf.Max(1e-5f, lengths[profile.Length - 1]);
        var offset = rotationDegrees * Mathf.Deg2Rad;

        Vector3 Point(int i, int j)
        {
            var angle = offset + Mathf.PI * 2f * j / segments;
            return new Vector3(Mathf.Cos(angle) * profile[i].x, profile[i].y, Mathf.Sin(angle) * profile[i].x);
        }

        if (faceted)
        {
            for (var j = 0; j < segments; j++)
            {
                for (var i = 0; i < profile.Length - 1; i++)
                {
                    var b = vertices.Count;
                    vertices.Add(Point(i, j)); vertices.Add(Point(i, j + 1)); vertices.Add(Point(i + 1, j + 1)); vertices.Add(Point(i + 1, j));
                    float u0 = (float)j / segments, u1 = (float)(j + 1) / segments, v0 = lengths[i] / total, v1 = lengths[i + 1] / total;
                    uvs.Add(new Vector2(u0, v0)); uvs.Add(new Vector2(u1, v0)); uvs.Add(new Vector2(u1, v1)); uvs.Add(new Vector2(u0, v1));
                    triangles.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
                }
            }
        }
        else
        {
            for (var j = 0; j <= segments; j++)
            {
                for (var i = 0; i < profile.Length; i++)
                {
                    vertices.Add(Point(i, j));
                    uvs.Add(new Vector2((float)j / segments, lengths[i] / total));
                }
            }

            var rows = profile.Length;
            for (var j = 0; j < segments; j++)
            {
                for (var i = 0; i < rows - 1; i++)
                {
                    int a = j * rows + i, b = (j + 1) * rows + i;
                    triangles.AddRange(new[] { a, b + 1, b, a, a + 1, b + 1 });
                }
            }
        }

        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();

        // Orientation check: compare the summed normal with the wanted direction, flip if needed.
        var normals = mesh.normals;
        var verts = mesh.vertices;
        var score = 0f;
        for (var k = 0; k < verts.Length; k++)
        {
            if (facesUp.HasValue)
                score += normals[k].y * (facesUp.Value ? 1f : -1f);
            else
            {
                var radial = new Vector3(verts[k].x, 0f, verts[k].z);
                score += Vector3.Dot(normals[k], radial) * (outward ? 1f : -1f);
            }
        }

        if (score < 0f)
        {
            for (var t = 0; t < triangles.Count; t += 3)
                (triangles[t + 1], triangles[t + 2]) = (triangles[t + 2], triangles[t + 1]);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
        }

        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    static Mesh SaveMesh(Mesh mesh) => SaveAsset(mesh, $"{k_Meshes}/{mesh.name}.asset");

    static GameObject Part(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition, bool isStatic = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        if (isStatic)
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        return go;
    }

    // ------------------------------------------------------------------ Materials and textures

    static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int s_BaseMap = Shader.PropertyToID("_BaseMap");

    static Material LitMaterial(string name, Color color, float metallic, float smoothness, bool emission = false)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor(s_BaseColor, color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        if (emission)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }

        material.enableInstancing = false;
        return SaveAsset(material, $"{k_Materials}/{name}.mat");
    }

    /// <summary>Unlit, additive, no soft particles (they would need the depth texture).</summary>
    static Material ParticleMaterial(string name, Texture texture)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        material.SetColor(s_BaseColor, Color.white);
        material.SetTexture(s_BaseMap, texture);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 2f);
        material.SetFloat("_SoftParticlesEnabled", 0f);
        BaseShaderGUI.SetupMaterialBlendMode(material);
        material.DisableKeyword("_SOFTPARTICLES_ON");
        material.SetShaderPassEnabled("ShadowCaster", false);
        return SaveAsset(material, $"{k_Materials}/{name}.mat");
    }

    static Texture2D SoftDot() => SaveTexture("T_SoftDot", 64, (u, v) =>
    {
        var d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
        return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 2f));
    });

    static Texture2D Petal() => SaveTexture("T_Petal", 64, (u, v) =>
    {
        // A soft teardrop: wide and round at the bottom, pointed at the top.
        var y = v;
        var halfWidth = 0.42f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(y * 0.95f + 0.02f)), 0.7f) * (1f - 0.35f * y);
        var x = Mathf.Abs(u - 0.5f);
        var edge = Mathf.Clamp01((halfWidth - x) / 0.06f);
        var vein = 1f - 0.25f * Mathf.Exp(-x * x / 0.0006f);
        return new Color(vein, vein, vein, edge * Mathf.SmoothStep(0f, 0.12f, y));
    });

    static Texture2D SaveTexture(string name, int size, System.Func<float, float, Color> pixel)
    {
        EnsureFolder(k_Textures);
        var path = $"{k_Textures}/{name}.png";
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
                texture.SetPixel(x, y, pixel((x + 0.5f) / size, (y + 0.5f) / size));
        }

        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = size;
        importer.mipmapEnabled = true;
        var android = importer.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.maxTextureSize = size;
        android.format = TextureImporterFormat.ASTC_6x6;
        importer.SetPlatformTextureSettings(android);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Gradient FadeInOut(float fadeIn, float fadeOutStart)
    {
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeIn), new GradientAlphaKey(1f, fadeOutStart), new GradientAlphaKey(0f, 1f) });
        return gradient;
    }

    /// <summary>Creates the asset, or overwrites an existing one in place so its GUID and references survive.</summary>
    static T SaveAsset<T>(T asset, string path) where T : Object
    {
        EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        if (existing is Mesh existingMesh)
            existingMesh.Clear();
        EditorUtility.CopySerialized(asset, existing);
        existing.name = Path.GetFileNameWithoutExtension(path);
        Object.DestroyImmediate(asset);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    /// <summary>Assigns a serialized field (object, object array, number, bool, colour) by name.</summary>
    static void Set(Object target, string field, object value)
    {
        var serialized = new SerializedObject(target);
        var property = serialized.FindProperty(field);
        if (property == null)
            throw new System.InvalidOperationException($"{target.GetType().Name} has no serialized field '{field}'.");

        switch (value)
        {
            case null: property.objectReferenceValue = null; break;
            case Object reference: property.objectReferenceValue = reference; break;
            case IEnumerable<Object> references:
                var list = references.ToList();
                property.arraySize = list.Count;
                for (var i = 0; i < list.Count; i++)
                    property.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
                break;
            case float number: property.floatValue = number; break;
            case int whole: property.intValue = whole; break;
            case bool flag: property.boolValue = flag; break;
            case string text: property.stringValue = text; break;
            case Color color: property.colorValue = color; break;
            default: throw new System.InvalidOperationException($"Unsupported value type {value.GetType().Name} for '{field}'.");
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
