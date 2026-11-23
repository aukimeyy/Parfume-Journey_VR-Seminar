using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace Essence.EditorTools
{
    /// <summary>
    /// Builds the whole ESSENCE scene from code: atelier, bottle, presentation stage, fragrance worlds and
    /// all component wiring. It works on a copy of the course showroom and reuses that scene's XR rig,
    /// Interaction Manager, EventSystem, floor and Stage 3 objects. Running it again deletes only the
    /// objects it generated and rebuilds them, so nothing is ever duplicated.
    /// </summary>
    public static partial class EssenceSceneBuilder
    {
        const string k_AtelierRoot = "ESSENCE Atelier";
        const string k_PresentationRoot = "ESSENCE Presentation";
        const string k_SystemsRoot = "ESSENCE Systems";
        const string k_BottleName = "ESSENCE Bottle";
        const string k_FaderName = "ESSENCE Screen Fader";
        const string k_PracticeRoot = "Stage 3 Practice Table";

        // XRI interaction layers: 1 is the Stage 3 socket layer, 31 is Starter Assets' teleport layer.
        const int k_BottleLayer = 2;
        const int k_TeleportLayer = 31;

        static readonly Vector3 k_PresentationOrigin = new Vector3(0f, 0f, 100f);
        static readonly Vector3 k_AtelierStart = new Vector3(0f, 0f, -4.6f);

        static readonly Color k_Ink = new Color(0.07f, 0.065f, 0.06f, 0.95f);
        static readonly Color k_Ivory = new Color(0.96f, 0.93f, 0.87f);
        static readonly Color k_Muted = new Color(0.72f, 0.68f, 0.61f);
        static readonly Color k_Bronze = new Color(0.8f, 0.66f, 0.44f);

        /// <summary>Everything the build steps share.</summary>
        class Context
        {
            public Scene scene;
            public XROrigin origin;
            public Camera head;
            public TeleportationProvider teleport;
            public Light sun;
            public PerfumeCatalog catalog;
            public Palette palette;

            public Transform atelier;
            public Transform presentation;
            public Transform systems;

            public EssenceAudio audio;
            public PerfumeComposer composer;
            public PerfumeAtelierController atelierController;
            public ExperienceFlowController flow;
            public OnboardingController onboarding;
            public ResearchConsentController consent;
            public ExperienceCompletionController completion;
            public FragranceEnvironmentController environments;

            public PerfumeBottle bottle;
            public XRSocketInteractor atelierSocket;
            public XRSocketInteractor presentationSocket;
            public FormulaPanel formulaPanel;
            public GameObject formulaView;
            public FragranceStoryPresenter perfumeCard;
            public FragranceStoryPresenter presentationCard;
            public TMP_Text stationHint;
            public GameObject teleportMarker;
            public Transform atelierReturn;
            public Transform atelierStartAnchor;
            public Transform presentationArrival;
            public GameObject worldStage;
            public GameObject neutralRoot;

            public readonly TMP_Text[] sectionStatus = new TMP_Text[3];
            public readonly Renderer[] sectionAccents = new Renderer[3];
            public readonly List<IngredientSample> samples = new List<IngredientSample>();
            public readonly List<NoteInfoPoint> infoPoints = new List<NoteInfoPoint>();
            public readonly List<(EnvironmentProfile profile, EnvironmentPresetView view)> worlds = new List<(EnvironmentProfile, EnvironmentPresetView)>();
            public readonly List<Action> deferred = new List<Action>();
        }

        [MenuItem("Tools/ESSENCE/Build Scene (Atelier + Environments)", priority = 2)]
        public static void BuildScene()
        {
            if (AssetDatabase.LoadAssetAtPath<PerfumeCatalog>($"{EssencePaths.Data}/PerfumeCatalog.asset") == null)
                EssenceDataBuilder.CreateDemoData();

            if (TMP_Settings.defaultFontAsset == null)
            {
                Debug.LogError("[ESSENCE] TextMeshPro Essential Resources are missing. Run Tools/ESSENCE/Create Demo Data, wait for the import, then build again.");
                return;
            }

            // Opening a scene unloads assets nothing refers to yet, so the catalog is loaded afterwards.
            var context = new Context { scene = OpenEssenceScene() };
            context.catalog = AssetDatabase.LoadAssetAtPath<PerfumeCatalog>($"{EssencePaths.Data}/PerfumeCatalog.asset");
            context.origin = Object.FindObjectsByType<XROrigin>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            if (context.origin == null)
            {
                Debug.LogError("[ESSENCE] The scene has no XR Origin. Run Tools/Quest Setup/2 Scene Rig on the showroom first.");
                return;
            }

            context.origin = EssenceHands.EnsureHandRig(context.origin);
            context.head = context.origin.Camera;
            context.teleport = context.origin.GetComponentInChildren<TeleportationProvider>(true);
            context.sun = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(l => l.type == LightType.Directional && l.GetComponentInParent<XROrigin>(true) == null);
            if (context.sun == null)
            {
                context.sun = new GameObject("Directional Light").AddComponent<Light>();
                context.sun.type = LightType.Directional;
            }

            context.sun.shadows = LightShadows.Hard;
            context.sun.shadowStrength = 0.55f;

            RemoveGenerated(context.scene);
            EnsureInteractionLayer(k_BottleLayer, "Bottle");
            EnsureInteractionLayer(EssenceHands.HandTeleportLayer, "Hand Teleport");

            context.palette = new Palette();
            context.atelier = new GameObject(k_AtelierRoot).transform;
            context.presentation = new GameObject(k_PresentationRoot).transform;
            context.presentation.position = k_PresentationOrigin;
            context.systems = new GameObject(k_SystemsRoot).transform;

            BuildSystems(context);
            ArrangeCourseObjects(context);
            BuildAtelier(context);
            BuildBottle(context);
            BuildPresentation(context);
            BuildFader(context);
            WireSystems(context);
            foreach (var action in context.deferred)
                action();

            ApplyAtelierLighting(context);
            context.worldStage.SetActive(false);

            RegisterScene();
            EditorSceneManager.MarkSceneDirty(context.scene);
            EditorSceneManager.SaveScene(context.scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ESSENCE] Scene built: {EssencePaths.Scene} ({context.samples.Count} ingredient vials, {context.worlds.Count} fragrance worlds, {context.infoPoints.Count} info points).");
        }

        static Scene OpenEssenceScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(EssencePaths.Scene) == null)
            {
                EssencePaths.EnsureFolder(EssencePaths.Scenes);
                if (!AssetDatabase.CopyAsset(EssencePaths.SourceScene, EssencePaths.Scene))
                    throw new InvalidOperationException($"Could not copy {EssencePaths.SourceScene} to {EssencePaths.Scene}.");
                Debug.Log($"[ESSENCE] Created {EssencePaths.Scene} as a copy of {EssencePaths.SourceScene}; the course scene itself is left untouched.");
            }

            var active = SceneManager.GetActiveScene();
            if (active.path == EssencePaths.Scene)
                return active;

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                throw new OperationCanceledException("Scene switch cancelled.");
            return EditorSceneManager.OpenScene(EssencePaths.Scene, OpenSceneMode.Single);
        }

        static void RemoveGenerated(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == k_AtelierRoot || root.name == k_PresentationRoot || root.name == k_SystemsRoot || root.name == k_BottleName)
                    Object.DestroyImmediate(root);
            }

            foreach (var fader in Object.FindObjectsByType<ScreenFader>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(fader.gameObject);
        }

        // The course showroom stays the first ticked build scene (Session 3, Stage 2); ESSENCE is listed but
        // unticked and builds through Tools/ESSENCE/Build Android APK, which names its scene explicitly.
        static void RegisterScene()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != EssencePaths.Scene).ToList();
            scenes.Add(new EditorBuildSettingsScene(EssencePaths.Scene, false));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // Same call the Starter Assets validation fix makes; XRI keeps this settings class internal.
        static void EnsureInteractionLayer(int index, string layerName)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var type = typeof(XRInteractionManager).Assembly.GetType("UnityEngine.XR.Interaction.Toolkit.InteractionLayerSettings");
            var settings = type?.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null) as ScriptableObject;
            var getName = type?.GetMethod("GetLayerNameAt", flags);
            var setName = type?.GetMethod("SetLayerNameAt", flags);
            if (settings == null || getName == null || setName == null)
            {
                Debug.LogWarning($"[ESSENCE] MANUAL: name XRI Interaction Layer {index} '{layerName}' in Project Settings > XR Plug-in Management > XR Interaction Toolkit.");
                return;
            }

            var current = (string)getName.Invoke(settings, new object[] { index });
            if (current == layerName)
                return;

            if (!string.IsNullOrEmpty(current))
            {
                Debug.LogWarning($"[ESSENCE] Interaction Layer {index} is named '{current}', expected '{layerName}'. It is used for the bottle sockets regardless of its name.");
                return;
            }

            setName.Invoke(settings, new object[] { index, layerName });
            EditorUtility.SetDirty(settings);
        }

        // ------------------------------------------------------------------ Systems

        static void BuildSystems(Context c)
        {
            var audioObject = Node("Audio", c.systems);
            var feedback = audioObject.AddComponent<AudioSource>();
            feedback.playOnAwake = false;
            feedback.spatialBlend = 0f;
            c.audio = audioObject.AddComponent<EssenceAudio>();
            Set(c.audio, "m_Source", feedback);
            foreach (var (field, clip) in new[]
            {
                ("click", "sfx_ui_click"), ("noteSelect", "sfx_note_select"), ("noteClear", "sfx_note_clear"), ("invalid", "sfx_invalid"),
                ("bottleGrab", "sfx_bottle_grab"), ("perfumeCreated", "sfx_perfume_created"), ("portalReady", "sfx_portal_ready"),
                ("transition", "sfx_transition"), ("complete", "sfx_complete"),
            })
                Set(c.audio, field, AssetDatabase.LoadAssetAtPath<AudioClip>($"{EssencePaths.Audio}/{clip}.wav"));

            c.composer = Node("Perfume Composer", c.systems).AddComponent<PerfumeComposer>();
            Set(c.composer, "m_Catalog", c.catalog);

            c.atelierController = Node("Atelier Controller", c.systems).AddComponent<PerfumeAtelierController>();
            c.onboarding = Node("Onboarding", c.systems).AddComponent<OnboardingController>();
            c.environments = Node("Environments", c.systems).AddComponent<FragranceEnvironmentController>();
            c.flow = Node("Experience Flow", c.systems).AddComponent<ExperienceFlowController>();
        }

        static void WireSystems(Context c)
        {
            var ambience = Node("Ambience", c.systems).AddComponent<AudioSource>();
            ambience.playOnAwake = false;
            ambience.loop = true;
            ambience.spatialBlend = 0f;
            ambience.volume = 0f;

            var transition = Node("Transition", c.systems).AddComponent<EnvironmentTransitionController>();
            Set(transition, "m_Fader", Object.FindObjectsByType<ScreenFader>(FindObjectsInactive.Include, FindObjectsSortMode.None).First());
            Set(transition, "m_TeleportationProvider", c.teleport);
            Set(transition, "m_Origin", c.origin);
            Set(transition, "m_Audio", c.audio);

            var attention = Node("Product Attention (head-direction proxy)", c.systems).AddComponent<ProductAttentionTracker>();
            Set(attention, "m_Head", c.head.transform);
            Set(attention, "m_Product", c.bottle.transform);

            var session = Node("Study Session", c.systems).AddComponent<StudySessionManager>();
            Set(session, "m_Config", EssenceResearch.EnsureStudyConfiguration());
            Set(session, "m_Attention", attention);

            Set(c.atelierController, "m_Composer", c.composer);
            Set(c.atelierController, "m_Bottle", c.bottle);
            Set(c.atelierController, "m_FormulaPanel", c.formulaPanel);
            Set(c.atelierController, "m_FormulaView", c.formulaView);
            Set(c.atelierController, "m_PerfumeCard", c.perfumeCard);
            Set(c.atelierController, "m_Audio", c.audio);
            Set(c.atelierController, "m_SectionStatus", c.sectionStatus);
            Set(c.atelierController, "m_SectionAccents", c.sectionAccents);

            var practice = Object.FindObjectsByType<XRGrabInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(g => g.transform.parent != null && g.transform.parent.name == k_PracticeRoot).ToArray();
            Set(c.onboarding, "m_StationHint", c.stationHint);
            Set(c.onboarding, "m_PracticeObjects", practice);
            Set(c.onboarding, "m_Rig", c.origin.transform);
            Set(c.onboarding, "m_TeleportMarker", c.teleportMarker);
            Set(c.onboarding, "m_Composer", c.composer);

            Set(c.environments, "m_AtelierProfile", SpaceProfile("atelier"));
            Set(c.environments, "m_NeutralProfile", SpaceProfile("neutral_studio"));
            Set(c.environments, "m_NeutralRoot", c.neutralRoot);
            Set(c.environments, "m_AtelierRoot", c.atelier.gameObject);
            Set(c.environments, "m_WorldStageRoot", c.worldStage);
            Set(c.environments, "m_Sun", c.sun);
            Set(c.environments, "m_Ambience", ambience);
            var environments = new SerializedObject(c.environments);
            var worlds = environments.FindProperty("m_Worlds");
            worlds.arraySize = c.worlds.Count;
            for (var i = 0; i < c.worlds.Count; i++)
            {
                worlds.GetArrayElementAtIndex(i).FindPropertyRelative("profile").objectReferenceValue = c.worlds[i].profile;
                worlds.GetArrayElementAtIndex(i).FindPropertyRelative("view").objectReferenceValue = c.worlds[i].view;
            }

            environments.ApplyModifiedPropertiesWithoutUndo();

            Set(c.flow, "m_Composer", c.composer);
            Set(c.flow, "m_Atelier", c.atelierController);
            Set(c.flow, "m_Bottle", c.bottle);
            Set(c.flow, "m_Environments", c.environments);
            Set(c.flow, "m_Transition", transition);
            Set(c.flow, "m_Onboarding", c.onboarding);
            Set(c.flow, "m_Completion", c.completion);
            Set(c.flow, "m_PresentationCard", c.presentationCard);
            Set(c.flow, "m_InfoPoints", c.infoPoints.ToArray());
            Set(c.flow, "m_Samples", c.samples.ToArray());
            Set(c.flow, "m_Audio", c.audio);
            Set(c.flow, "m_Session", session);
            Set(c.flow, "m_Consent", c.consent);
            Set(c.flow, "m_AtelierStart", c.atelierStartAnchor);
            Set(c.flow, "m_AtelierReturn", c.atelierReturn);
            Set(c.flow, "m_PresentationArrival", c.presentationArrival);
            Set(c.flow, "m_AtelierSocket", c.atelierSocket);
            Set(c.flow, "m_PresentationSocket", c.presentationSocket);
        }

        static EnvironmentProfile SpaceProfile(string id) =>
            AssetDatabase.LoadAssetAtPath<EnvironmentProfile>($"{EssencePaths.Data}/Environments/{id}.asset");

        // The showroom's Stage 3 objects become the tutorial's practice table instead of being deleted.
        static void ArrangeCourseObjects(Context c)
        {
            var rig = c.origin.transform;
            rig.SetPositionAndRotation(k_AtelierStart, Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rig);

            var group = c.scene.GetRootGameObjects().FirstOrDefault(g => g.name == k_PracticeRoot);
            if (group == null)
            {
                group = new GameObject(k_PracticeRoot);
                foreach (var name in new[] { "Table", "Product_1", "Product_2", "Product_3", "ProductSocket", "InfoPanelCanvas" })
                {
                    var existing = c.scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
                    if (existing != null)
                        existing.transform.SetParent(group.transform, true);
                }
            }

            group.transform.SetPositionAndRotation(new Vector3(2.3f, 0f, -3.4f), Quaternion.Euler(0f, 40f, 0f));

            var floor = c.scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Floor");
            if (floor != null && floor.TryGetComponent<Renderer>(out var floorRenderer))
                floorRenderer.sharedMaterial = c.palette.floorStone;
        }

        // ------------------------------------------------------------------ Bottle

        static void BuildBottle(Context c)
        {
            var p = c.palette;
            var root = new GameObject(k_BottleName);
            var visual = Node("Visual", root.transform);

            var liquid = Prim(PrimitiveType.Cube, "Liquid", visual.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.054f, 0.066f, 0.026f), p.liquid, isStatic: false);
            Prim(PrimitiveType.Cube, "Glass", visual.transform, new Vector3(0f, 0.045f, 0f), new Vector3(0.062f, 0.09f, 0.034f), p.glass, isStatic: false, shadows: false);
            Prim(PrimitiveType.Cylinder, "Neck", visual.transform, new Vector3(0f, 0.095f, 0f), new Vector3(0.018f, 0.005f, 0.018f), p.glass, isStatic: false, shadows: false);
            var collar = Prim(PrimitiveType.Cylinder, "Collar", visual.transform, new Vector3(0f, 0.103f, 0f), new Vector3(0.026f, 0.003f, 0.026f), p.accentMetal, isStatic: false);
            Prim(PrimitiveType.Cylinder, "Cap", visual.transform, new Vector3(0f, 0.123f, 0f), new Vector3(0.03f, 0.017f, 0.03f), p.lacquer, isStatic: false);
            var capRing = Prim(PrimitiveType.Cylinder, "Cap Ring", visual.transform, new Vector3(0f, 0.1405f, 0f), new Vector3(0.024f, 0.0006f, 0.024f), p.accentMetal, isStatic: false);
            Prim(PrimitiveType.Cube, "Label", visual.transform, new Vector3(0f, 0.04f, -0.0174f), new Vector3(0.046f, 0.03f, 0.0008f), p.label, isStatic: false, shadows: false);
            var band = Prim(PrimitiveType.Cube, "Label Band", visual.transform, new Vector3(0f, 0.0265f, -0.0179f), new Vector3(0.046f, 0.0012f, 0.0004f), p.accentMetal, isStatic: false, shadows: false);

            var nameLabel = Text3D("Name", visual.transform, new Vector3(0f, 0.045f, -0.0181f), Quaternion.identity, new Vector2(0.042f, 0.014f), "ESSENCE", 0.05f, new Color(0.13f, 0.11f, 0.09f), FontStyles.Bold, 6f);
            var notesLabel = Text3D("Notes", visual.transform, new Vector3(0f, 0.033f, -0.0181f), Quaternion.identity, new Vector2(0.042f, 0.008f), "your fragrance", 0.022f, new Color(0.3f, 0.26f, 0.22f), FontStyles.Normal, 0f);

            var attach = Node("Attach", root.transform, new Vector3(0f, 0.06f, 0f));
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.07f, 0f);
            box.size = new Vector3(0.062f, 0.14f, 0.034f);

            var body = root.AddComponent<Rigidbody>();
            body.mass = 0.25f;
            body.useGravity = true;
            body.isKinematic = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var grab = root.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.throwOnDetach = false;
            grab.smoothPosition = true;
            grab.attachTransform = attach.transform;
            grab.interactionLayers = 1 | (1 << k_BottleLayer);

            c.bottle = root.AddComponent<PerfumeBottle>();
            Set(c.bottle, "m_LiquidRenderer", liquid.GetComponent<Renderer>());
            Set(c.bottle, "m_AccentRenderers", new[] { collar.GetComponent<Renderer>(), capRing.GetComponent<Renderer>(), band.GetComponent<Renderer>() });
            Set(c.bottle, "m_NameLabel", nameLabel);
            Set(c.bottle, "m_NotesLabel", notesLabel);
            Set(c.bottle, "m_Audio", c.audio);

            var socketAttach = c.atelierSocket.attachTransform != null ? c.atelierSocket.attachTransform : c.atelierSocket.transform;
            root.transform.SetPositionAndRotation(socketAttach.position - socketAttach.rotation * attach.transform.localPosition, socketAttach.rotation);
            c.atelierSocket.startingSelectedInteractable = grab;
        }

        static XRSocketInteractor BottleSocket(string name, Transform parent, Vector3 localPosition)
        {
            var socketObject = Node(name, parent, localPosition);
            var trigger = socketObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.1f;
            var socket = socketObject.AddComponent<XRSocketInteractor>();
            socket.interactionLayers = 1 << k_BottleLayer;
            socket.showInteractableHoverMeshes = false;
            socket.attachTransform = Node("Attach", socketObject.transform).transform;
            return socket;
        }

        static void BuildFader(Context c)
        {
            // Inside-out sphere around the head. Its material is double-sided, so no custom shader is needed.
            var fader = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fader.name = k_FaderName;
            Object.DestroyImmediate(fader.GetComponent<Collider>());
            fader.transform.SetParent(c.head.transform, false);
            fader.transform.localScale = Vector3.one * 0.5f;
            var faderRenderer = fader.GetComponent<MeshRenderer>();
            faderRenderer.sharedMaterial = c.palette.fade;
            faderRenderer.shadowCastingMode = ShadowCastingMode.Off;
            faderRenderer.receiveShadows = false;
            faderRenderer.enabled = false;
            Set(fader.AddComponent<ScreenFader>(), "m_Renderer", faderRenderer);
        }

        static void ApplyAtelierLighting(Context c)
        {
            var profile = SpaceProfile("atelier");
            RenderSettings.skybox = profile.skybox;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = profile.ambientSky;
            RenderSettings.ambientEquatorColor = profile.ambientEquator;
            RenderSettings.ambientGroundColor = profile.ambientGround;
            RenderSettings.fog = profile.fog;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = profile.fogColor;
            RenderSettings.fogDensity = profile.fogDensity;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = c.palette.reflection;
            RenderSettings.reflectionIntensity = 0.7f;
            c.sun.color = profile.sunColor;
            c.sun.intensity = profile.sunIntensity;
            c.sun.transform.rotation = Quaternion.Euler(profile.sunEuler);
        }

        // ------------------------------------------------------------------ Object helpers

        static GameObject Node(string name, Transform parent, Vector3 localPosition = default, Quaternion? localRotation = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation ?? Quaternion.identity;
            return go;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material material,
            bool collider = false, bool isStatic = true, bool shadows = true, Quaternion? rotation = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.transform.localScale = localScale;
            if (!collider)
                Object.DestroyImmediate(go.GetComponent<Collider>());
            Finish(go, material, isStatic, shadows);
            return go;
        }

        static GameObject Shape(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition, Vector3? localScale = null,
            bool isStatic = true, bool shadows = true, Quaternion? rotation = null)
        {
            var go = Node(name, parent, localPosition, rotation);
            go.transform.localScale = localScale ?? Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>();
            Finish(go, material, isStatic, shadows);
            return go;
        }

        static void Finish(GameObject go, Material material, bool isStatic, bool shadows)
        {
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (isStatic)
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        static void MarkStatic(GameObject root)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(child.gameObject, StaticEditorFlags.BatchingStatic);
        }

        static Light Lamp(string name, Transform parent, Vector3 localPosition, LightType type, Color color, float intensity, float range, float spotAngle = 60f, Vector3? aimAt = null)
        {
            var go = Node(name, parent, localPosition);
            var light = go.AddComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = spotAngle;
            light.innerSpotAngle = spotAngle * 0.55f;
            light.shadows = LightShadows.None;
            if (aimAt.HasValue)
                go.transform.rotation = Quaternion.LookRotation(parent.TransformPoint(aimAt.Value) - go.transform.position);
            else if (type == LightType.Spot)
                go.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            return light;
        }

        static ParticleSystem Particles(string name, Transform parent, Vector3 localPosition, Material material, int max, float rate, float lifetime,
            float size, float speed, Color color, ParticleSystemShapeType shape, Vector3 shapeScale, bool playOnAwake, float gravity = 0f)
        {
            var go = Node(name, parent, localPosition);
            var system = go.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = playOnAwake;
            main.loop = playOnAwake;
            main.maxParticles = max;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = playOnAwake;

            var emission = system.emission;
            emission.rateOverTime = rate;

            var shapeModule = system.shape;
            shapeModule.shapeType = shape;
            shapeModule.scale = shapeScale;
            shapeModule.radius = 0.5f;

            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.3f;

            var particleRenderer = go.GetComponent<ParticleSystemRenderer>();
            particleRenderer.sharedMaterial = material;
            particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
            return system;
        }

        /// <summary>Assigns a private [SerializeField] the same way the Inspector would.</summary>
        static void Set(Object target, string field, object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
                throw new InvalidOperationException($"{target.GetType().Name} has no serialized field '{field}'.");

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
                case bool flag: property.boolValue = flag; break;
                case string text: property.stringValue = text; break;
                case Color color: property.colorValue = color; break;
                case Enum choice: property.intValue = Convert.ToInt32(choice); break;
                default: throw new InvalidOperationException($"Unsupported value type {value.GetType().Name} for '{field}'.");
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ UI helpers

        const float k_PixelsPerMeter = 1000f;

        static RectTransform Panel(Context c, string name, Transform parent, Vector3 localPosition, Quaternion localRotation, Vector2 sizeMeters, bool background = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster));
            go.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.localPosition = localPosition;
            rect.localRotation = localRotation;
            rect.sizeDelta = sizeMeters * k_PixelsPerMeter;
            rect.localScale = Vector3.one / k_PixelsPerMeter;

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = c.head;
            go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;

            if (background)
            {
                var image = UIChild("Background", rect, typeof(Image)).GetComponent<Image>();
                Stretch((RectTransform)image.transform);
                image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 0.5f;
                image.color = k_Ink;
            }

            return rect;
        }

        static RectTransform UIChild(string name, RectTransform parent, params Type[] components)
        {
            var go = new GameObject(name, new[] { typeof(RectTransform) }.Concat(components).ToArray());
            go.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>Text placed by normalised anchors (0..1 of the parent), so layouts read like a sketch.</summary>
        static TextMeshProUGUI Label(RectTransform parent, string name, string text, float size, Color color, Vector2 anchorMin, Vector2 anchorMax,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal, float spacing = 0f)
        {
            var rect = UIChild(name, parent, typeof(TextMeshProUGUI));
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var label = rect.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.fontStyle = style;
            label.characterSpacing = spacing;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }

        static Button MakeButton(Context c, RectTransform parent, string name, string text, Vector2 anchor, Vector2 sizePixels, bool primary, out TextMeshProUGUI label, params UnityAction[] actions)
        {
            var rect = UIChild(name, parent, typeof(Image), typeof(Button));
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = sizePixels;
            var image = rect.GetComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 0.35f;
            image.color = primary ? k_Bronze : new Color(0.24f, 0.22f, 0.2f);

            var button = rect.GetComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            colors.selectedColor = Color.white;
            colors.colorMultiplier = 1f;
            button.colors = colors;

            label = Label(rect, "Label", text, Mathf.Min(34f, sizePixels.y * 0.4f), primary ? new Color(0.1f, 0.08f, 0.06f) : k_Ivory, Vector2.zero, Vector2.one, TextAlignmentOptions.Center, FontStyles.Bold, 4f);
            foreach (var action in actions)
                UnityEventTools.AddVoidPersistentListener(button.onClick, action);
            UnityEventTools.AddVoidPersistentListener(button.onClick, c.audio.PlayClick);
            return button;
        }

        static TextMeshPro Text3D(string name, Transform parent, Vector3 localPosition, Quaternion localRotation, Vector2 size, string text, float maxFontSize,
            Color color, FontStyles style, float spacing)
        {
            var go = Node(name, parent, localPosition, localRotation);
            var label = go.AddComponent<TextMeshPro>();
            label.rectTransform.sizeDelta = size;
            label.text = text;
            label.color = color;
            label.fontStyle = style;
            label.characterSpacing = spacing;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = maxFontSize * 0.25f;
            label.fontSizeMax = maxFontSize;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }
    }
}
