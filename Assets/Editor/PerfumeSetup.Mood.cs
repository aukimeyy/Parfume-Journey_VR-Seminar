using System.Linq;
using System.Reflection;
using Perfume;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

/// <summary>Phase 4 (mood system and bottle wiring) and Phase 5 (info panel).</summary>
public static partial class PerfumeSetup
{
    const int k_MoodParticleLimit = 250;

    // ------------------------------------------------------------------ Phase 4

    [MenuItem(k_Menu + "4 Wire Mood System", priority = 40)]
    public static void WireMood()
    {
        var scene = OpenOrCreateScene();
        var room = FindRoot(k_RoomRoot);
        var counter = FindRoot(k_CounterRoot);
        if (room == null || counter == null)
        {
            Debug.LogError("[Perfume] Run '2 Build Room' first.");
            return;
        }

        var profiles = LoadProfiles();
        if (profiles.Count < 3)
        {
            Debug.LogError("[Perfume] Run '3 Create Perfume Profiles' first.");
            return;
        }

        var keepPanel = FindRoot(k_SystemsRoot)?.GetComponentInChildren<PerfumeSession>(true);
        var panel = keepPanel != null ? new SerializedObject(keepPanel).FindProperty("m_Panel").objectReferenceValue : null;
        RemoveRoots(scene, k_SystemsRoot);

        var systems = new GameObject(k_SystemsRoot);
        systems.AddComponent<QuestFoveation>();

        var dot = ParticleMaterial("M_Particle_Dot", SoftDot());
        var petal = ParticleMaterial("M_Particle_Petal", Petal());
        var particlesA = MoodParticles("Mood Particles A", systems.transform, dot);
        var particlesB = MoodParticles("Mood Particles B", systems.transform, dot);

        AudioSource Loop(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(systems.transform, false);
            var source = go.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        var mood = systems.AddComponent<MoodController>();
        Set(mood, "m_Materials", room.GetComponent<MoodMaterials>());
        Set(mood, "m_Light", room.GetComponentsInChildren<Light>().First(l => l.type == LightType.Directional));
        Set(mood, "m_ParticlesA", particlesA);
        Set(mood, "m_ParticlesB", particlesB);
        Set(mood, "m_DotMaterial", dot);
        Set(mood, "m_PetalMaterial", petal);
        Set(mood, "m_AmbientA", Loop("Ambient A"));
        Set(mood, "m_AmbientB", Loop("Ambient B"));
        Set(mood, "m_SparkleA", Loop("Sparkle A"));
        Set(mood, "m_SparkleB", Loop("Sparkle B"));
        typeof(MoodController).GetField("m_Neutral", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(mood, NeutralLayer());
        EditorUtility.SetDirty(mood);

        var session = systems.AddComponent<PerfumeSession>();
        Set(session, "m_Mood", mood);
        if (panel != null)
            Set(session, "m_Panel", panel);

        var clink = Clip("Glass_Clink");
        var hiss = Clip("Spray_Hiss");
        var bottles = counter.GetComponentsInChildren<XRGrabInteractable>(true)
            .Select(grab =>
            {
                var profile = profiles.FirstOrDefault(p => grab.name == $"Bottle {p.displayName}");
                var bottle = grab.GetComponent<PerfumeBottle>() ?? grab.gameObject.AddComponent<PerfumeBottle>();
                Set(bottle, "m_Profile", profile);
                Set(bottle, "m_Session", session);
                Set(bottle, "m_GlowRenderers", grab.GetComponentsInChildren<MeshRenderer>(true).Cast<Object>().ToArray());
                Set(bottle, "m_Audio", grab.GetComponent<AudioSource>());
                Set(bottle, "m_Clink", clink);
                Set(bottle, "m_Hiss", hiss);
                Set(bottle, "m_Mist", grab.GetComponentInChildren<ParticleSystem>(true));
                if (profile == null)
                    Debug.LogError($"[Perfume] No profile named like '{grab.name}'.");
                return bottle;
            }).ToArray();
        Set(session, "m_Bottles", bottles.Cast<Object>().ToArray());

        SaveScene(scene);
        Note("Mood system", "set", $"MoodController (2.5 s blend, 3 s to neutral), 2 x {k_MoodParticleLimit} mood particles, 4 crossfading audio sources, {bottles.Length} bottles wired");
        Summary("Mood");
    }

    static ParticleSystem MoodParticles(string name, Transform parent, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = system.main;
        main.loop = true;
        main.playOnAwake = true;
        main.duration = 5f;
        main.maxParticles = k_MoodParticleLimit;
        main.startSpeed = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = system.emission;
        emission.rateOverTime = 0f;

        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;

        var velocity = system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var fade = system.colorOverLifetime;
        fade.enabled = true;
        fade.color = FadeInOut(0.15f, 0.75f);

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.maxParticleSize = 0.04f;
        renderer.sortMode = ParticleSystemSortMode.None;
        return system;
    }

    // ------------------------------------------------------------------ Phase 5

    [MenuItem(k_Menu + "5 Build Info Panel", priority = 50)]
    public static void BuildInfoPanel()
    {
        var scene = OpenOrCreateScene();
        RemoveRoots(scene, k_PanelRoot);
        if (TMP_Settings.defaultFontAsset == null)
        {
            Debug.LogError("[Perfume] TextMeshPro Essential Resources are missing (Window > TextMeshPro > Import TMP Essential Resources).");
            return;
        }

        // Beside the counter at 1.3 m, about 0.8 m from the start point, turned towards it.
        var position = new Vector3(0.62f, 1.3f, 0.5f);
        var viewer = new Vector3(0f, 1.3f, 0f);
        var root = new GameObject(k_PanelRoot, typeof(RectTransform));
        root.transform.SetPositionAndRotation(position, Quaternion.LookRotation(position - viewer));
        root.transform.localScale = Vector3.one * 0.001f;

        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var origin = All<Unity.XR.CoreUtils.XROrigin>().FirstOrDefault();
        if (origin != null)
            canvas.worldCamera = origin.Camera;
        root.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
        root.AddComponent<TrackedDeviceGraphicRaycaster>();
        var rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(460f, 260f);

        var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(root.transform, false);
        Stretch(background.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        background.GetComponent<Image>().color = new Color(0.07f, 0.065f, 0.06f, 0.92f);

        // Font sizes in millimetres at this scale: 26 mm for the name, 21 mm for the notes.
        var title = Text(root.transform, "Title", 34f, FontStyles.Bold, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.92f), new Color(0.97f, 0.94f, 0.88f));
        var tagline = Text(root.transform, "Tagline", 22f, FontStyles.Italic, new Vector2(0.06f, 0.4f), new Vector2(0.94f, 0.62f), new Color(0.8f, 0.76f, 0.7f));
        var layer = Text(root.transform, "Layer", 26f, FontStyles.Normal, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.4f), new Color(0.97f, 0.9f, 0.75f));

        var panel = root.AddComponent<MoodInfoPanel>();
        Set(panel, "m_Title", title);
        Set(panel, "m_Tagline", tagline);
        Set(panel, "m_Layer", layer);

        var session = FindRoot(k_SystemsRoot)?.GetComponentInChildren<PerfumeSession>(true);
        if (session != null)
            Set(session, "m_Panel", panel);
        else
            Debug.LogWarning("[Perfume] No PerfumeSession yet; run '4 Wire Mood System', then this step again.");

        title.text = "Pick up a bottle";
        SaveScene(scene);
        Note("Info panel", "set", "world-space TMP panel at 1.3 m, 0.8 m from the start, Tracked Device Graphic Raycaster");
        Summary("Info panel");
    }

    static TextMeshProUGUI Text(Transform parent, string name, float size, FontStyles style, Vector2 min, Vector2 max, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>(), min, max);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
