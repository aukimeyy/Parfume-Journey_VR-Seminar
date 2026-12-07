using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace Essence.EditorTools
{
    /// <summary>Research Mode setup: the study configuration asset and a readable summary of it.</summary>
    public static class EssenceResearch
    {
        const string k_ConfigPath = EssencePaths.Data + "/StudyConfiguration.asset";

        /// <summary>Returns the study configuration, creating it with defaults once. Team edits are never overwritten.</summary>
        public static StudyConfiguration EnsureStudyConfiguration()
        {
            var config = AssetDatabase.LoadAssetAtPath<StudyConfiguration>(k_ConfigPath);
            if (config != null)
                return config;

            EssencePaths.EnsureFolder(EssencePaths.Data);
            config = ScriptableObject.CreateInstance<StudyConfiguration>();
            AssetDatabase.CreateAsset(config, k_ConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        [MenuItem("Tools/ESSENCE/Prepare Research Mode", priority = 3)]
        public static void PrepareResearchMode()
        {
            var config = EnsureStudyConfiguration();
            var catalog = AssetDatabase.LoadAssetAtPath<PerfumeCatalog>($"{EssencePaths.Data}/PerfumeCatalog.asset");
            if (catalog == null)
            {
                Debug.LogError("[ESSENCE] No perfume catalog. Run Tools/ESSENCE/Create Demo Data first.");
                return;
            }

            var recipe = new PerfumeRecipe(catalog.Find(config.topNoteId), catalog.Find(config.heartNoteId), catalog.Find(config.baseNoteId));
            var perfume = PerfumeFactory.Create(catalog, recipe, out var message);
            if (perfume == null)
            {
                Debug.LogError($"[ESSENCE] The standardised study perfume in {k_ConfigPath} is invalid: {message}");
                return;
            }

            Debug.Log($"[ESSENCE] Research Mode ready. Study '{config.studyId}'. Standardised perfume: {perfume.Name} ({recipe.ToId()}). " +
                      $"Condition A = neutral studio, Condition B = {perfume.World.displayName}. Assignment: {config.assignment}. " +
                      $"Evaluation: Finish after {config.minimumEvaluationSeconds:0} s, prompt at {config.evaluationWindowSeconds:0} s. " +
                      $"Data folder on the headset: /sdcard/Android/data/{PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)}/files/{config.dataFolderName}/");
            Selection.activeObject = config;
        }

        [MenuItem("Tools/ESSENCE/Configure Project Identity", priority = 4)]
        public static void ConfigureProjectIdentity()
        {
            PlayerSettings.productName = "ESSENCE";
            PlayerSettings.companyName = "TUM MGTHN0183";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.tum.mgthn0183.essence");
            AssetDatabase.SaveAssets();
            Debug.Log($"[ESSENCE] Project identity: {PlayerSettings.productName} {PlayerSettings.bundleVersion}, {PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)}.");
        }
    }

    /// <summary>Checks that the built scene is completely wired. Nothing here changes the scene.</summary>
    public static class EssenceValidator
    {
        // Fields that may legitimately stay empty.
        static readonly HashSet<string> k_Optional = new HashSet<string> { "m_Label", "icon", "selectCue", "m_NotesLabel" };

        [MenuItem("Tools/ESSENCE/Validate Scene", priority = 20)]
        public static void ValidateScene()
        {
            Validate();
        }

        public static bool Validate()
        {
            if (SceneManager.GetActiveScene().path != EssencePaths.Scene)
                EditorSceneManager.OpenScene(EssencePaths.Scene, OpenSceneMode.Single);

            var failures = 0;
            var checks = 0;
            void Check(bool pass, string what)
            {
                checks++;
                if (pass)
                    return;

                failures++;
                Debug.LogError("[ESSENCE] CHECK FAIL: " + what);
            }

            T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            Check(All<XROrigin>().Length == 1, $"exactly one XR Origin (found {All<XROrigin>().Length})");
            Check(All<XRInteractionManager>().Length == 1, $"exactly one XR Interaction Manager (found {All<XRInteractionManager>().Length})");
            var eventSystems = All<EventSystem>();
            Check(eventSystems.Length == 1 && eventSystems[0].GetComponent<XRUIInputModule>() != null, "exactly one EventSystem with XR UI Input Module");
            Check(All<Camera>().All(camera => camera.GetComponentInParent<XROrigin>(true) != null), "no camera outside the XR rig");

            // Every serialized reference on every ESSENCE component must be assigned.
            foreach (var behaviour in All<MonoBehaviour>().Where(b => b != null && b.GetType().Namespace == "Essence"))
            {
                var serialized = new SerializedObject(behaviour);
                var property = serialized.GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference || property.name == "m_Script")
                        continue;

                    var root = property.propertyPath.Split('.')[0];
                    if (k_Optional.Contains(root))
                        continue;

                    Check(property.objectReferenceValue != null, $"{behaviour.GetType().Name} on '{behaviour.name}': '{property.propertyPath}' is assigned");
                }
            }

            foreach (var canvas in All<Canvas>().Where(canvas => canvas.isRootCanvas))
            {
                Check(canvas.renderMode == RenderMode.WorldSpace, $"canvas '{canvas.name}' is World Space");
                Check(canvas.GetComponent<TrackedDeviceGraphicRaycaster>() != null && canvas.GetComponent<GraphicRaycaster>() == null, $"canvas '{canvas.name}' uses Tracked Device Graphic Raycaster");
            }

            foreach (var button in All<Button>())
            {
                var count = button.onClick.GetPersistentEventCount();
                var wired = count > 0;
                for (var i = 0; i < count; i++)
                    wired &= button.onClick.GetPersistentTarget(i) != null && !string.IsNullOrEmpty(button.onClick.GetPersistentMethodName(i));
                Check(wired, $"button '{button.name}' has valid On Click targets");
            }

            foreach (var text in All<TMP_Text>())
                Check(text.font != null, $"text '{text.name}' has a font");

            foreach (var renderer in All<Renderer>())
            {
                foreach (var material in renderer.sharedMaterials)
                    Check(material != null && material.shader != null && material.shader.isSupported && !material.shader.name.Contains("InternalError"),
                        $"renderer '{renderer.name}' at {renderer.transform.position} has a working material ({(material != null ? material.shader.name : "none")})");
            }

            var catalog = AssetDatabase.LoadAssetAtPath<PerfumeCatalog>($"{EssencePaths.Data}/PerfumeCatalog.asset");
            var samples = All<IngredientSample>();
            Check(catalog != null && samples.Length == catalog.notes.Count, $"one vial per catalog note (found {samples.Length})");
            if (catalog != null)
                Check(catalog.notes.All(note => samples.Count(sample => sample.Note == note) == 1), "every note has exactly one vial");
            foreach (var sample in samples)
            {
                var grab = sample.GetComponent<XRGrabInteractable>();
                var body = sample.GetComponent<Rigidbody>();
                Check(sample.GetComponentsInChildren<Collider>().Any(collider => !collider.isTrigger), $"vial '{sample.name}' has a collider");
                Check(body != null && body.isKinematic && grab.movementType != XRBaseInteractable.MovementType.VelocityTracking, $"vial '{sample.name}' is kinematic and not velocity tracked");
            }

            var bottles = All<PerfumeBottle>();
            Check(bottles.Length == 1, $"exactly one perfume bottle (found {bottles.Length})");
            var sockets = All<XRSocketInteractor>().Where(socket => socket.name.Contains("Socket") && socket.GetComponentInParent<PerfumeBottle>() == null).ToList();
            foreach (var bottle in bottles)
            {
                var grab = bottle.GetComponent<XRGrabInteractable>();
                var body = bottle.GetComponent<Rigidbody>();
                Check(bottle.GetComponentsInChildren<Collider>().Any(collider => !collider.isTrigger), "bottle has a collider");
                Check(!body.isKinematic && body.useGravity, "bottle Rigidbody uses gravity and is not kinematic");
                Check((grab.interactionLayers.value & 1) != 0, "bottle can be grabbed by the Near-Far interactors");
                var bottleSockets = sockets.Where(socket => (socket.interactionLayers.value & grab.interactionLayers.value) != 0).ToList();
                Check(bottleSockets.Count(socket => socket.name != "ProductSocket") == 2, $"two display sockets accept the bottle (found {bottleSockets.Count(socket => socket.name != "ProductSocket")})");
                Check(All<XRGrabInteractable>().Where(g => g != grab).All(g => bottleSockets.Where(socket => socket.name != "ProductSocket").All(socket => (socket.interactionLayers.value & g.interactionLayers.value) == 0)),
                    "display sockets accept nothing but the bottle");
            }

            var areas = All<TeleportationArea>();
            Check(areas.Length >= 2, $"atelier and presentation floor are Teleportation Areas (found {areas.Length})");
            foreach (var area in areas)
                Check(area.GetComponentsInChildren<Collider>(true).Any(collider => !collider.isTrigger) && (area.interactionLayers.value & (1 << 31)) != 0, $"teleport area '{area.name}' has a collider and the Teleport layer");

            // Hands: OpenXR features, the hands rig and floor spots a hand ray can land on.
            Check(EssenceHands.AllFeaturesEnabled(), "Android OpenXR Hand Tracking, Meta Hand Tracking Aim and Hand Interaction Profile are enabled");
            var origin = All<XROrigin>().FirstOrDefault();
            var handsRig = AssetDatabase.LoadAssetAtPath<GameObject>(EssenceHands.HandsRigPath);
            var rigRoot = origin != null ? PrefabUtility.GetOutermostPrefabInstanceRoot(origin.gameObject) : null;
            Check(handsRig != null && rigRoot != null && PrefabUtility.GetCorrespondingObjectFromSource(rigRoot) == handsRig, "XR rig is XRI's hands rig (hands and controllers)");
            var handInteractors = EssenceHands.HandNearFarInteractors(origin).ToList();
            Check(handInteractors.Count == 2 && handInteractors.All(i => (i.interactionLayers.value & (1 << EssenceHands.HandTeleportLayer)) != 0 && (i.interactionLayers.value & 1) != 0),
                $"both hands have a Near-Far interactor on the Default and Hand Teleport layers (found {handInteractors.Count})");
            var spots = All<TeleportSpot>();
            Check(spots.Length >= 3, $"atelier has hand teleport spots (found {spots.Length})");
            foreach (var spot in spots)
            {
                var anchor = spot.GetComponent<TeleportationAnchor>();
                Check(anchor != null && anchor.teleportationProvider != null && anchor.teleportAnchorTransform != null && (anchor.interactionLayers.value & (1 << EssenceHands.HandTeleportLayer)) != 0 && spot.GetComponent<Collider>() != null,
                    $"teleport spot '{spot.name}' is an anchor a hand can select");
            }

            foreach (var controller in All<FragranceEnvironmentController>())
            {
                var worlds = new SerializedObject(controller).FindProperty("m_Worlds");
                Check(catalog != null && worlds.arraySize == catalog.environments.Count, $"every fragrance world has a scene preset ({worlds.arraySize})");
                for (var i = 0; i < worlds.arraySize; i++)
                {
                    var profile = worlds.GetArrayElementAtIndex(i).FindPropertyRelative("profile").objectReferenceValue as EnvironmentProfile;
                    var view = worlds.GetArrayElementAtIndex(i).FindPropertyRelative("view").objectReferenceValue as EnvironmentPresetView;
                    Check(profile != null && view != null, $"world {i} has a profile and a view");
                    if (profile == null || view == null || catalog == null)
                        continue;

                    Check(catalog.environments.Contains(profile), $"world '{profile.id}' is in the catalog");
                    Check(profile.skybox != null && profile.ambience != null, $"world '{profile.id}' has a sky and an ambience clip");
                    var groups = new SerializedObject(view).FindProperty("m_AccentGroups");
                    var names = Enumerable.Range(0, groups.arraySize).Select(index => groups.GetArrayElementAtIndex(index).objectReferenceValue).Where(o => o != null).Select(o => o.name).ToList();
                    Check(catalog.notes.All(note => names.Contains("Accent_" + note.accentTag)), $"world '{profile.id}' has an accent group for every note");
                }
            }

            foreach (var hub in All<EssenceAudio>())
            {
                foreach (var field in typeof(EssenceAudio).GetFields().Where(f => f.FieldType == typeof(AudioClip)))
                    Check(field.GetValue(hub) != null, $"audio clip '{field.Name}' is assigned");
            }

            foreach (var simulator in All<XRDeviceSimulator>())
                Check(simulator.CompareTag("EditorOnly"), $"'{simulator.name}' is tagged EditorOnly (stripped from device builds)");

            Check(EditorBuildSettings.scenes.Any(scene => scene.path == EssencePaths.Scene), "the ESSENCE scene is in the build list");

            var config = AssetDatabase.LoadAssetAtPath<StudyConfiguration>($"{EssencePaths.Data}/StudyConfiguration.asset");
            Check(config != null && catalog != null && catalog.Find(config.topNoteId) != null && catalog.Find(config.heartNoteId) != null && catalog.Find(config.baseNoteId) != null,
                "the study configuration names three existing notes");

            Debug.Log($"[ESSENCE] VALIDATION: {checks - failures} of {checks} checks passed{(failures == 0 ? "." : $", {failures} FAILED.")}");
            return failures == 0;
        }
    }

    /// <summary>Headless build and still previews.</summary>
    public static class EssenceBuild
    {
        const string k_ApkPath = "Builds/Essence.apk";
        const string k_ProfilingApkPath = "Builds/Essence_profiling.apk";

        /// <summary>Data, scene, research setup and validation in one go (batch-mode entry point).</summary>
        [MenuItem("Tools/ESSENCE/Run All (Data, Scene, Validate)", priority = 0)]
        public static void RunAll()
        {
            EssenceDataBuilder.CreateDemoData();
            EssenceResearch.ConfigureProjectIdentity();
            // The manifest only declares hands once the rig can be driven by them.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(EssenceHands.HandsRigPath) != null)
                EssenceHands.EnableOpenXRFeatures();
            EssenceSceneBuilder.BuildScene();
            EssenceResearch.PrepareResearchMode();
            EssenceValidator.Validate();
        }

        [MenuItem("Tools/ESSENCE/Build Android APK (no install)", priority = 21)]
        public static void BuildApk() => Build(k_ApkPath, BuildOptions.None);

        /// <summary>
        /// Development build that connects to the Editor's Profiler on start (Session 7): open Window &gt;
        /// Analysis &gt; Profiler, launch the app on the headset over USB and the device frames appear.
        /// </summary>
        [MenuItem("Tools/ESSENCE/Build Profiling APK (development, Autoconnect Profiler)", priority = 23)]
        public static void BuildProfilingApk() => Build(k_ProfilingApkPath, BuildOptions.Development | BuildOptions.ConnectWithProfiler);

        static void Build(string apkPath, BuildOptions options)
        {
            if (!EssenceValidator.Validate())
            {
                Debug.LogError("[ESSENCE] Build aborted: fix the CHECK FAIL items first.");
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                return;
            }

            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { EssencePaths.Scene },
                locationPathName = apkPath,
                targetGroup = BuildTargetGroup.Android,
                target = BuildTarget.Android,
                options = options,
            });

            var summary = report.summary;
            Debug.Log($"[ESSENCE] BUILD {summary.result}: {summary.outputPath}, {summary.totalErrors} error(s), {summary.totalWarnings} warning(s), {summary.totalTime}.");
            if (Application.isBatchMode && summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        /// <summary>
        /// Renders still images of the atelier and of every space to Builds/Previews, for review without a
        /// headset. The scene is not saved. These stills are not evidence of how it looks or runs on Quest.
        /// </summary>
        [MenuItem("Tools/ESSENCE/Capture Previews", priority = 22)]
        public static void CapturePreviews()
        {
            var scene = EditorSceneManager.OpenScene(EssencePaths.Scene, OpenSceneMode.Single);
            var catalog = AssetDatabase.LoadAssetAtPath<PerfumeCatalog>($"{EssencePaths.Data}/PerfumeCatalog.asset");
            Directory.CreateDirectory("Builds/Previews");

            // Without this the first stills use the editor's placeholder shader while variants compile.
            var asyncCompilation = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;

            var cameraObject = new GameObject("Preview Camera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 80f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 400f;
            foreach (var rigCamera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(c => c != camera))
                rigCamera.enabled = false;

            void Shot(string name, Vector3 position, Vector3 lookAt)
            {
                camera.transform.position = position;
                camera.transform.rotation = Quaternion.LookRotation(lookAt - position);
                foreach (var text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    text.ForceMeshUpdate();
                Canvas.ForceUpdateCanvases();
                var target = RenderTexture.GetTemporary(1280, 800, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                target.antiAliasing = 4;
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes($"Builds/Previews/{name}.png", image.EncodeToPNG());
                RenderTexture.active = null;
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
            }

            GameObject Root(string name) => scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
            var atelier = Root("ESSENCE Atelier");
            var presentation = Root("ESSENCE Presentation");
            var sun = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(light => light.type == LightType.Directional);

            var eye = new Vector3(0f, 1.6f, 0f);
            Shot("atelier_00_warmup", new Vector3(0f, 1.6f, -3.6f), new Vector3(0f, 1.3f, 0f));
            Shot("atelier_01_start", new Vector3(0f, 1.6f, -4.6f), new Vector3(0f, 1.3f, 0f));
            Shot("atelier_01b_start_side", new Vector3(0.8f, 1.6f, -4.2f), new Vector3(0f, 1.3f, 0f));
            Shot("atelier_02_stations", new Vector3(0f, 1.6f, -0.35f), new Vector3(0f, 1.1f, 1.4f));
            Shot("atelier_03_top_notes", eye, new Vector3(-1.25f, 1.0f, 0.22f));
            Shot("atelier_04_your_fragrance", eye, new Vector3(1.25f, 1.25f, 0.22f));
            Shot("atelier_05_welcome", new Vector3(0f, 1.6f, -4.6f), new Vector3(-1.55f, 1.45f, -2.85f));
            Shot("atelier_06_doorway", new Vector3(0f, 1.6f, 2.8f), new Vector3(0.4f, 1.4f, 5.8f));
            Shot("atelier_07_overview", new Vector3(-5.2f, 3.2f, -5.2f), new Vector3(0.5f, 0.8f, 0.8f));

            // Show each space the way the runtime controller would, with a recipe that exercises its accents.
            atelier.SetActive(false);
            var stage = presentation.transform.Find("World Stage").gameObject;
            stage.SetActive(true);
            foreach (var hidden in stage.GetComponentsInChildren<Canvas>(true))
                hidden.gameObject.SetActive(true);
            var origin = presentation.transform.position;

            void ShowSpace(EnvironmentProfile profile, GameObject root, CreatedPerfume perfume)
            {
                foreach (Transform world in presentation.transform.Find("Worlds"))
                    world.gameObject.SetActive(world.gameObject == root);
                RenderSettings.skybox = profile.skybox;
                RenderSettings.ambientSkyColor = profile.ambientSky;
                RenderSettings.ambientEquatorColor = profile.ambientEquator;
                RenderSettings.ambientGroundColor = profile.ambientGround;
                RenderSettings.fog = profile.fog;
                RenderSettings.fogColor = profile.fogColor;
                RenderSettings.fogDensity = profile.fogDensity;
                sun.color = profile.sunColor;
                sun.intensity = profile.sunIntensity;
                sun.transform.rotation = Quaternion.Euler(profile.sunEuler);
                var view = root.GetComponent<EnvironmentPresetView>();
                if (view != null)
                    view.Apply(perfume);
                foreach (var particles in root.GetComponentsInChildren<ParticleSystem>())
                    particles.Simulate(6f, true, true);
                foreach (var card in stage.GetComponentsInChildren<FragranceStoryPresenter>(true))
                    card.Show(perfume, true);
                foreach (var point in stage.GetComponentsInChildren<NoteInfoPoint>(true))
                    point.SetNote(perfume.Recipe.Get(point.Layer));
            }

            CreatedPerfume Perfume(string top, string heart, string baseNote) =>
                PerfumeFactory.Create(catalog, new PerfumeRecipe(catalog.Find(top), catalog.Find(heart), catalog.Find(baseNote)), out _);

            var recipes = new Dictionary<string, CreatedPerfume>
            {
                { "citrus_grove", Perfume("bergamot", "jasmine", "cedarwood") },
                { "botanical_garden", Perfume("bergamot", "rose", "vanilla") },
                { "cedar_forest", Perfume("pink_pepper", "lavender", "cedarwood") },
                { "amber_twilight", Perfume("pink_pepper", "rose", "amber_accord") },
                { "coastal_haze", Perfume("marine_accord", "lavender", "cedarwood") },
            };

            foreach (var pair in recipes)
            {
                var profile = pair.Value.World;
                var root = presentation.transform.Find("Worlds/" + profile.displayName).gameObject;
                ShowSpace(profile, root, pair.Value);
                Shot($"world_{pair.Key}_arrival", origin + new Vector3(0f, 1.6f, -2.2f), origin + new Vector3(0f, 1.25f, 1f));
                Shot($"world_{pair.Key}_wide", origin + new Vector3(-3.2f, 2.1f, -5.5f), origin + new Vector3(0.5f, 1.4f, 3f));
            }

            var neutral = AssetDatabase.LoadAssetAtPath<EnvironmentProfile>($"{EssencePaths.Data}/Environments/neutral_studio.asset");
            ShowSpace(neutral, presentation.transform.Find("Worlds/Neutral Studio").gameObject, recipes["citrus_grove"]);
            Shot("world_neutral_studio_arrival", origin + new Vector3(0f, 1.6f, -2.2f), origin + new Vector3(0f, 1.25f, 1f));

            ShaderUtil.allowAsyncCompilation = asyncCompilation;
            Object.DestroyImmediate(cameraObject);
            Debug.Log("[ESSENCE] Previews written to Builds/Previews (scene not saved).");
        }
    }
}
