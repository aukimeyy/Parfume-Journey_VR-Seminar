using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Essence;
using NUnit.Framework;
using Perfume;
using Unity.Profiling;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;
using PerfumeBottle = Perfume.PerfumeBottle;

namespace Performance.Tests
{
    /// <summary>
    /// Session 7, phase 1: a repeatable baseline of what every space costs to draw. Each space is shown the
    /// way a visitor sees it (the course showroom, the ESSENCE atelier, its worlds and the neutral studio,
    /// the perfume entrance, the Mojave Ghost dissolve and its three times of day), the rig camera is turned
    /// to four directions at standing height, and the Profiler's render counters are averaged over 30 frames
    /// per direction. Writes Docs/perf/baseline_editor.md and .json. Draw calls, SetPass calls and triangles
    /// carry over to the headset; the millisecond values are the Editor's and only useful for comparing runs.
    /// </summary>
    [Category("Performance")]
    public class PerformanceBaseline
    {
        const string k_Showroom = "Assets/Scenes/Showroom.unity";
        const string k_Essence = "Assets/_Project/ESSENCE/Scenes/Essence.unity";
        const string k_ReportPath = "Docs/perf/baseline_editor.md";
        const string k_JsonPath = "Docs/perf/baseline_editor.json";
        const int k_Frames = 30;
        const int k_Size = 1024;
        const float k_EyeHeight = 1.6f;
        static readonly float[] k_Yaws = { 0f, 90f, 180f, 270f };

        [Serializable]
        class ViewResult
        {
            public string scene, state, view;
            public float batches, setPassCalls, drawCalls, triangles, vertices, mainThreadMs, gcKbPerFrame;
            public long maxBatches, maxTriangles;
        }

        [Serializable]
        class SpaceResult
        {
            public string scene, state;
            public int activeRenderers, transparentRenderers, realtimeLights, shadowCastingLights, particlesAlive, texturesOver2K;
            public long activeTriangles;
        }

        [Serializable]
        class Report
        {
            public string unity, date, cameraRendering;
            public List<ViewResult> views = new List<ViewResult>();
            public List<SpaceResult> spaces = new List<SpaceResult>();
        }

        ProfilerRecorder m_Batches, m_SetPass, m_DrawCalls, m_Triangles, m_Vertices, m_MainThread, m_Gc;
        Report m_Report;
        Camera m_Camera;
        RenderTexture m_Target;
        bool m_LoopRenders;

        [UnitySetUp]
        public IEnumerator Begin()
        {
            Time.timeScale = 1f;
            m_Report = new Report
            {
                unity = Application.unityVersion,
                date = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            };
            m_Batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            m_SetPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            m_DrawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            m_Triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            m_Vertices = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count");
            m_MainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
            m_Gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            m_Target = new RenderTexture(k_Size, k_Size, 24);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator End()
        {
            Time.timeScale = 1f;
            m_Batches.Dispose();
            m_SetPass.Dispose();
            m_DrawCalls.Dispose();
            m_Triangles.Dispose();
            m_Vertices.Dispose();
            m_MainThread.Dispose();
            m_Gc.Dispose();
            if (m_Camera != null)
                m_Camera.targetTexture = null;
            Object.Destroy(m_Target);
            yield return null;
        }

        [UnityTest, Explicit("Rewrites Docs/perf/baseline_editor.*; run by name to re-measure")]
        public IEnumerator Measure_EverySpace()
        {
            Assert.IsTrue(m_Batches.Valid && m_Triangles.Valid, "The render counters are not available in this Editor.");

            yield return Load(k_Showroom);
            yield return TakeCamera();
            yield return MeasureViews("Course showroom", "start", RigEye());

            yield return Load(k_Essence);
            yield return TakeCamera();
            yield return MeasureEssence();

            yield return Load(SessionManager.ScenePath);
            yield return TakeCamera();
            yield return MeasurePerfume();

            WriteReport();
            Assert.IsNotEmpty(m_Report.views);
        }

        IEnumerator MeasureEssence()
        {
            var environments = Object.FindFirstObjectByType<FragranceEnvironmentController>();
            Assert.IsNotNull(environments, "ESSENCE: FragranceEnvironmentController missing");
            var catalog = FindSerialized<PerfumeCatalog>();
            Assert.IsNotNull(catalog, "ESSENCE: no PerfumeCatalog referenced in the scene");
            var arrival = FindSerializedField<Transform>(Object.FindFirstObjectByType<ExperienceFlowController>(), "m_PresentationArrival");

            environments.ShowAtelier();
            yield return Frames(5);
            yield return MeasureViews("ESSENCE", "atelier", RigEye());

            // One recipe per world: the first combination the resolver sends there.
            var perWorld = new Dictionary<EnvironmentProfile, CreatedPerfume>();
            foreach (var top in catalog.NotesFor(NoteLayer.Top))
            foreach (var heart in catalog.NotesFor(NoteLayer.Heart))
            foreach (var baseNote in catalog.NotesFor(NoteLayer.Base))
            {
                var perfume = PerfumeFactory.Create(catalog, new PerfumeRecipe(top, heart, baseNote), out _);
                if (perfume?.World != null && !perWorld.ContainsKey(perfume.World))
                    perWorld[perfume.World] = perfume;
            }

            var eye = arrival != null ? arrival.position + Vector3.up * k_EyeHeight : RigEye();
            foreach (var pair in perWorld.OrderBy(p => p.Key.id))
            {
                environments.ShowWorld(pair.Value, false);
                yield return Frames(10);
                yield return MeasureViews("ESSENCE", "world: " + pair.Key.id, eye);
            }

            environments.ShowWorld(perWorld.Values.FirstOrDefault(), true);
            yield return Frames(10);
            yield return MeasureViews("ESSENCE", "neutral studio", eye);
        }

        IEnumerator MeasurePerfume()
        {
            var worlds = Object.FindFirstObjectByType<PerfumeWorldManager>();
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            var manager = Object.FindFirstObjectByType<XRInteractionManager>();
            Assert.IsNotNull(worlds, "Perfume: PerfumeWorldManager missing");
            Assert.IsNotNull(session, "Perfume: PerfumeSession missing");
            SessionLogger.Folder = Path.Combine(Application.temporaryCachePath, "PerfumeReview");
            Assert.IsTrue(SessionManager.Instance.Begin("T01", 2, out var message), message);
            yield return WaitFor(() => worlds.Current == PerfumeWorldManager.State.Entrance, 10f, "the showroom");
            var bottle = session.Assigned;

            var eye = RigEye();
            yield return MeasureViews("Perfume tryout", "entrance", eye);

            var hand = new GameObject("Performance Hand");
            // Into the scene that stays: made in the showroom, it would go with it, and the bottle would leave the hand.
            SceneManager.MoveGameObjectToScene(hand, manager.gameObject.scene);
            hand.transform.position = new Vector3(0.12f, 1.3f, 0.3f);
            hand.AddComponent<SphereCollider>().isTrigger = true;
            var interactor = hand.AddComponent<XRDirectInteractor>();
            yield return null;
            manager.SelectEnter((IXRSelectInteractor)interactor, bottle.GetComponent<XRGrabInteractable>());
            yield return Wait(0.5f);
            yield return MeasureView("Perfume tryout", "holding a bottle, Enter prompt", "yaw 0", eye, 0f, null);
            session.Enter();

            // The key moment: entrance and world are both drawn while the dissolve runs.
            yield return WaitFor(() => worlds.Current == PerfumeWorldManager.State.Entering, 10f, "the dissolve to start");
            yield return Wait(worlds.EnterSeconds * 0.5f);
            Time.timeScale = 0f;
            CaptureSpace("Perfume tryout", "dissolve (T1, half way)");
            yield return MeasureView("Perfume tryout", "dissolve (T1, half way)", "yaw 0", eye, 0f, null);
            Time.timeScale = 1f;

            yield return WaitFor(() => worlds.Current == PerfumeWorldManager.State.InWorld, 10f, "the world");
            string[] layerNames = { "dawn (top)", "midday (heart)", "sunset (base)" };
            for (var layer = 0; layer < 3; layer++)
            {
                session.ChooseLayer(layer);
                yield return Wait(2.5f);
                var state = "Mojave Ghost " + layerNames[layer];
                yield return MeasureViews("Perfume tryout", state, eye);

                // The bottle sprays only with its cap off: out of the view for this one measurement, then back on.
                bottle.Cap.TakeOff(Vector3.down * 0.6f);
                bottle.Cap.GetComponent<Rigidbody>().isKinematic = true;
                var puffs = 0;
                yield return MeasureView("Perfume tryout", state, "yaw 0, spraying", eye, 0f, frame =>
                {
                    if (frame % 8 == 0 && bottle.Spray())
                        puffs++;
                });
                bottle.Cap.PutBack();
                Assert.Greater(puffs, 0, $"the bottle really sprayed while it was measured (held: {bottle.IsHeld}, refused: {bottle.LastRefusal})");
            }
        }

        // ---------- measuring ----------

        IEnumerator MeasureViews(string scene, string state, Vector3 eye)
        {
            CaptureSpace(scene, state);
            foreach (var yaw in k_Yaws)
                yield return MeasureView(scene, state, $"yaw {yaw:0}", eye, yaw, null);
        }

        IEnumerator MeasureView(string scene, string state, string view, Vector3 eye, float yaw, Action<int> perFrame)
        {
            m_Camera.transform.SetPositionAndRotation(eye, Quaternion.Euler(8f, yaw, 0f));
            for (var i = 0; i < 3; i++)
            {
                RenderIfNeeded();
                yield return null;
            }

            double batches = 0, setPass = 0, drawCalls = 0, triangles = 0, vertices = 0, mainNs = 0, gc = 0;
            long maxBatches = 0, maxTriangles = 0;
            for (var i = 0; i < k_Frames; i++)
            {
                perFrame?.Invoke(i);
                RenderIfNeeded();
                yield return null;
                batches += m_Batches.LastValue;
                setPass += m_SetPass.LastValue;
                drawCalls += m_DrawCalls.LastValue;
                triangles += m_Triangles.LastValue;
                vertices += m_Vertices.LastValue;
                mainNs += m_MainThread.LastValue;
                gc += m_Gc.LastValue;
                maxBatches = Math.Max(maxBatches, m_Batches.LastValue);
                maxTriangles = Math.Max(maxTriangles, m_Triangles.LastValue);
            }

            m_Report.views.Add(new ViewResult
            {
                scene = scene,
                state = state,
                view = view,
                batches = (float)(batches / k_Frames),
                setPassCalls = (float)(setPass / k_Frames),
                drawCalls = (float)(drawCalls / k_Frames),
                triangles = (float)(triangles / k_Frames),
                vertices = (float)(vertices / k_Frames),
                mainThreadMs = (float)(mainNs / k_Frames * 1e-6),
                gcKbPerFrame = (float)(gc / k_Frames / 1024.0),
                maxBatches = maxBatches,
                maxTriangles = maxTriangles,
            });
        }

        void RenderIfNeeded()
        {
            if (!m_LoopRenders)
                m_Camera.Render();
        }

        /// <summary>
        /// Uses the rig camera, aimed by hand (without a headset the tracked pose driver has nothing to follow),
        /// and finds out whether the player loop renders it by itself so no frame is drawn twice.
        /// </summary>
        IEnumerator TakeCamera()
        {
            var origin = Object.FindFirstObjectByType<XROrigin>();
            m_Camera = origin != null && origin.Camera != null ? origin.Camera : Camera.main;
            Assert.IsNotNull(m_Camera, $"{SceneManager.GetActiveScene().name}: no camera");
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                if (camera != m_Camera)
                    camera.enabled = false;
            }

            foreach (var behaviour in m_Camera.GetComponents<Behaviour>())
            {
                if (behaviour.GetType().Name.Contains("TrackedPoseDriver"))
                    behaviour.enabled = false;
            }

            m_Camera.targetTexture = m_Target;
            yield return Frames(3);
            m_LoopRenders = m_Batches.LastValue > 0;
            m_Report.cameraRendering = m_LoopRenders ? "player loop" : "Camera.Render() once per frame";
        }

        Vector3 RigEye()
        {
            var origin = Object.FindFirstObjectByType<XROrigin>();
            var floor = origin != null ? origin.transform.position : Vector3.zero;
            return floor + Vector3.up * k_EyeHeight;
        }

        void CaptureSpace(string scene, string state)
        {
            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .Where(r => r.enabled && r.gameObject.activeInHierarchy).ToList();
            var result = new SpaceResult { scene = scene, state = state, activeRenderers = renderers.Count };
            var bigTextures = new HashSet<Texture>();
            foreach (var renderer in renderers)
            {
                var materials = renderer.sharedMaterials;
                if (materials.Any(m => m != null && m.renderQueue > 2500))
                    result.transparentRenderers++;
                foreach (var material in materials.Where(m => m != null))
                {
                    foreach (var id in material.GetTexturePropertyNameIDs())
                    {
                        var texture = material.GetTexture(id);
                        if (texture != null && (texture.width > 2048 || texture.height > 2048))
                            bigTextures.Add(texture);
                    }
                }

                result.activeTriangles += Triangles(renderer, materials.Length);
            }

            result.texturesOver2K = bigTextures.Count;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.isActiveAndEnabled))
            {
                if (!light.bakingOutput.isBaked)
                    result.realtimeLights++;
                if (light.shadows != LightShadows.None)
                    result.shadowCastingLights++;
            }

            foreach (var particles in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Where(p => p.gameObject.activeInHierarchy))
                result.particlesAlive += particles.particleCount;
            m_Report.spaces.Add(result);
        }

        /// <summary>Triangles one renderer draws; for statically batched renderers only its own sub-meshes count.</summary>
        static long Triangles(Renderer renderer, int materialCount)
        {
            Mesh mesh = null;
            var first = 0;
            if (renderer is SkinnedMeshRenderer skinned)
                mesh = skinned.sharedMesh;
            else if (renderer is MeshRenderer meshRenderer && renderer.TryGetComponent(out MeshFilter filter))
            {
                mesh = filter.sharedMesh;
                first = meshRenderer.subMeshStartIndex;
            }

            if (mesh == null)
                return 0;
            long count = 0;
            var last = Math.Min(mesh.subMeshCount, first + Math.Max(1, materialCount));
            for (var i = first; i < last; i++)
                count += mesh.GetIndexCount(i) / 3;
            return count;
        }

        // ---------- report ----------

        void WriteReport()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(k_ReportPath));
            File.WriteAllText(k_JsonPath, JsonUtility.ToJson(m_Report, true));

            var md = new StringBuilder();
            md.AppendLine("# Performance baseline (Editor)");
            md.AppendLine();
            md.AppendLine($"Generated by `Assets/Tests/Performance/PerformanceBaseline.cs` on {m_Report.date}, Unity {m_Report.unity}. " +
                          $"Camera at standing height ({k_EyeHeight} m), 8° down, four directions, {k_Frames} frames each, {k_Size}×{k_Size} target, rendered by {m_Report.cameraRendering}. " +
                          "One eye: the headset renders both eyes in one pass (multiview), so draw calls stay about the same and triangles roughly double. " +
                          "Main-thread milliseconds are the Editor's and only useful for comparing runs; the headset numbers come from the device profiler.");
            md.AppendLine();
            md.AppendLine("Budgets from the Session 7 slides: under about 150 draw calls (batches) and under 1 million triangles in view, no frame over 13.9 ms on the headset.");
            md.AppendLine();
            md.AppendLine("## Per space (average of the directions, worst direction in brackets)");
            md.AppendLine();
            md.AppendLine("| Scene | State | Batches | SetPass | Triangles in view | Main thread ms (Editor) | GC KB/frame |");
            md.AppendLine("|---|---|---|---|---|---|---|");
            foreach (var group in m_Report.views.GroupBy(v => (v.scene, v.state)))
            {
                var views = group.ToList();
                md.AppendLine($"| {group.Key.scene} | {group.Key.state} | {views.Average(v => v.batches):0} ({views.Max(v => v.maxBatches)}) | " +
                              $"{views.Average(v => v.setPassCalls):0} ({views.Max(v => v.setPassCalls):0}) | " +
                              $"{views.Average(v => v.triangles):N0} ({views.Max(v => v.maxTriangles):N0}) | " +
                              $"{views.Average(v => v.mainThreadMs):0.0} ({views.Max(v => v.mainThreadMs):0.0}) | " +
                              $"{views.Average(v => v.gcKbPerFrame):0.0} |");
            }

            md.AppendLine();
            md.AppendLine("## What is switched on in each space");
            md.AppendLine();
            md.AppendLine("| Scene | State | Renderers | Transparent | Triangles (all active) | Real-time lights | Shadow-casting lights | Particles alive | Textures over 2K |");
            md.AppendLine("|---|---|---|---|---|---|---|---|---|");
            foreach (var s in m_Report.spaces)
                md.AppendLine($"| {s.scene} | {s.state} | {s.activeRenderers} | {s.transparentRenderers} | {s.activeTriangles:N0} | {s.realtimeLights} | {s.shadowCastingLights} | {s.particlesAlive} | {s.texturesOver2K} |");

            md.AppendLine();
            md.AppendLine("## Every direction");
            md.AppendLine();
            md.AppendLine("| Scene | State | View | Batches | SetPass | Draw calls | Triangles | Vertices | Main thread ms | GC KB/frame |");
            md.AppendLine("|---|---|---|---|---|---|---|---|---|---|");
            foreach (var v in m_Report.views)
                md.AppendLine($"| {v.scene} | {v.state} | {v.view} | {v.batches:0} | {v.setPassCalls:0} | {v.drawCalls:0} | {v.triangles:N0} | {v.vertices:N0} | {v.mainThreadMs:0.0} | {v.gcKbPerFrame:0.0} |");

            File.WriteAllText(k_ReportPath, md.ToString().Replace("\r\n", "\n"));
            Debug.Log($"[Performance] Baseline written to {k_ReportPath} ({m_Report.views.Count} views, {m_Report.spaces.Count} spaces).");
        }

        // ---------- helpers ----------

        static IEnumerator Load(string path)
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(Path.GetFileNameWithoutExtension(path));
#endif
            yield return Frames(5);
        }

        static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
                yield return null;
        }

        static IEnumerator Wait(float seconds)
        {
            var elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        static IEnumerator WaitFor(Func<bool> condition, float timeout, string what)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > timeout)
                    Assert.Fail($"Timed out waiting for {what}.");
                yield return null;
            }
        }

        const BindingFlags k_Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>The first asset of type T referenced by a serialized field of any behaviour in the scene.</summary>
        static T FindSerialized<T>() where T : Object
        {
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                foreach (var field in behaviour.GetType().GetFields(k_Fields).Where(f => f.FieldType == typeof(T)))
                {
                    if (field.GetValue(behaviour) is T value && value != null)
                        return value;
                }
            }

            return null;
        }

        static T FindSerializedField<T>(object owner, string name) where T : class
        {
            return owner?.GetType().GetField(name, k_Fields)?.GetValue(owner) as T;
        }
    }
}
