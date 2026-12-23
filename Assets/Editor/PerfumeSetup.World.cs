using System.Collections.Generic;
using System.IO;
using System.Linq;
using Perfume;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Object = UnityEngine.Object;

/// <summary>
/// World scenes. Each is authored with its origin at the entrance's start point and the floor at
/// y = 0, so loading it around the visitor moves nothing. The return rock stands exactly under the
/// table socket. Codes W1...: see Docs/STATUS_MojaveGhost.md.
/// </summary>
public static partial class PerfumeSetup
{
    const string k_WorldRoot = "World Rig";
    // The table socket: table at z 0.85, top 0.92 m, plus the 4 cm acrylic riser.
    static readonly Vector3 k_SocketBase = new Vector3(0f, 0.96f, 0.85f);
    const float k_PaperLength = 0.12f;
    // The test paper's stone rest (top centre): between the bottle and the tray, chosen by Ughurlu on 23 Dec 2026 (place A in Docs/review/2026-12-23/strip_places).
    static readonly Vector3 k_PaperRest = new Vector3(0.15f, 0.945f, 0.62f);

    [MenuItem(k_Menu + "5 Build Worlds (template + Mojave Ghost)", priority = 50)]
    public static void BuildWorlds()
    {
        var profile = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(MojaveProfilePath);
        if (profile == null)
        {
            Debug.LogError("[Perfume] Run '3 Create Perfume Profiles' first.");
            return;
        }

        EnsureFolder(WorldsFolder);
        s_SlotMaterials.Clear();
        BuildWorldScene(TemplateWorldPath, MojaveProfilePath, null);
        BuildWorldScene(MojaveWorldPath, MojaveProfilePath, PopulateMojave);
        AddSharedParts();
        Summary("Worlds");
    }

    [MenuItem(k_Menu + "5d Add Shared World Parts to Every World (test paper)", priority = 57)]
    public static void AddSharedPartsMenu()
    {
        TestPaperMaterial();
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        AddSharedParts();
        Summary("Shared world parts");
    }

    /// <summary>
    /// Gives every world in the registry and the template the parts all worlds share (the test paper on its rest, the motes
    /// for an ingredient's response), where they are still missing, and brings the hint cards up to date. Never replaces
    /// anything else, so a world a teammate has built keeps everything else.
    /// </summary>
    static void AddSharedParts()
    {
        var registry = LoadRegistry();
        if (registry == null)
        {
            Note("Shared world parts", "not available", "no world registry yet");
            return;
        }

        foreach (var path in registry.worlds.Select(w => w.scenePath).Append(TemplateWorldPath).Distinct())
        {
            var name = Path.GetFileNameWithoutExtension(path);
            if (!File.Exists(path))
            {
                Note($"Shared parts {name}", "not available", "no scene yet");
                continue;
            }

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var rig = scene.GetRootGameObjects().Select(g => g.GetComponent<WorldRig>()).FirstOrDefault(r => r != null);
            if (rig == null)
            {
                Note($"Shared parts {name}", "not available", "no World Rig");
                continue;
            }

            var added = new List<string>();
            if (rig.transform.Find("Test Paper") == null)
            {
                AddTestPaper(rig.transform, SandstoneMaterial(), BlobShadowMaterial("M_BlobShadow", GroupWorld, 0.42f));
                added.Add("test paper, its rest and stone");
            }
            else if (rig.transform.Find("Test Paper Stone") == null)
            {
                AddPaperStone(rig.transform, SandstoneMaterial());
                added.Add("test paper stone");
            }

            // 2026-12-23: the strip's new place, for worlds built before.
            if (PlaceTestPaper(rig.transform))
                added.Add("test paper moved to its place");

            // 2026-12-21: the spray hint, the same in every world (made once, then its words, kind and size kept up to date).
            EnsureHintCard(rig.transform, "Spray Card", SprayHintText, SprayHintCard.Kind.Aim, added);
            EnsureHintCard(rig.transform, "Pick Up Card", PickUpHintText, SprayHintCard.Kind.PickUp, added);
            EnsureHintCard(rig.transform, "Cap Card", PerfumeProfile.DefaultCapHint, SprayHintCard.Kind.RemoveCap, added);

            // Base notes step 3: every world can answer an ingredient's first pick-up with motes (its profile says which).
            if (rig.transform.Find("Ingredient Motes") == null)
            {
                var dot = new SerializedObject(rig).FindProperty("m_DotMaterial").objectReferenceValue as Material;
                Set(rig, "m_IngredientMotes", IngredientMotes(rig.transform, dot != null ? dot : ParticleMaterial("M_Particle_Dot", SoftDot())));
                added.Add("ingredient motes");
            }

            // Phase 5.6: footsteps and single calls; silent until the world's profile has clips.
            if (rig.transform.Find("World Sounds") == null)
            {
                Set(rig, "m_Sounds", AddWorldSounds(rig.transform));
                added.Add("footsteps and calls");
            }

            if (added.Count == 0)
            {
                Note($"Shared parts {name}", "already set", "test paper, ingredient motes, footsteps and calls, spray card, pick-up card, cap card");
                continue;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Note($"Shared parts {name}", "set", string.Join(", ", added));
        }
    }

    /// <summary>
    /// Motes round an ingredient once it has been picked up (base notes step 3), emitted one by one by the rig with the
    /// ingredient's own colour, size and life. At most 30 alive, whatever the profile says.
    /// </summary>
    static ParticleSystem IngredientMotes(Transform rig, Material dot)
    {
        var motes = MoodParticles("Ingredient Motes", rig, dot);
        var main = motes.main;
        main.maxParticles = 30;
        return motes;
    }

    /// <summary>Card 1's words (Phase 6.1), the same in every world; the card adds the other hand's by itself.</summary>
    public const string SprayHintText = SprayHintCard.AimWords;

    /// <summary>Card 2's words (Phase 6.3): shown above the damp strip until it is picked up.</summary>
    public const string PickUpHintText = SprayHintCard.PickUpWords;

    /// <summary>The board of every card in a world: dark, and only a little see-through, so it reads against the desert (Phase 6.3).</summary>
    static readonly Color s_CardBoard = new Color(0.07f, 0.055f, 0.045f, 0.88f);

    /// <summary>The hints' text size in mm.</summary>
    const float k_HintText = 10f;

    /// <summary>
    /// Makes a spray hint card on a world rig if it is missing; on an existing card it only brings the words and their size,
    /// the kind, and the board's size, colour and height up to date, so a second run changes nothing.
    /// </summary>
    static void EnsureHintCard(Transform rig, string name, string words, SprayHintCard.Kind kind, List<string> added)
    {
        var existing = rig.Find(name);
        if (existing == null)
        {
            AddSprayCard(rig, name, words, kind);
            added.Add(name);
            return;
        }

        var text = existing.GetComponentInChildren<TMPro.TMP_Text>(true);
        if (text != null && text.text != words)
        {
            text.text = words;
            EditorUtility.SetDirty(text);
            added.Add(name + " words");
        }

        var card = existing.GetComponent<SprayHintCard>();
        var kindProperty = card != null ? new SerializedObject(card).FindProperty("m_Kind") : null;
        if (kindProperty != null && kindProperty.enumValueIndex != (int)kind)
        {
            Set(card, "m_Kind", (int)kind);
            added.Add(name + " kind");
        }

        var board = existing.GetComponent<RectTransform>();
        if (board.sizeDelta != HintCardSize(kind))
        {
            board.sizeDelta = HintCardSize(kind);
            EditorUtility.SetDirty(board);
            added.Add(name + " size");
        }

        if (text != null && !Mathf.Approximately(text.fontSize, k_HintText))
        {
            text.fontSize = k_HintText;
            EditorUtility.SetDirty(text);
            added.Add(name + " text size");
        }

        var image = existing.GetComponentInChildren<UnityEngine.UI.Image>(true);
        if (image != null && image.color != s_CardBoard)
        {
            image.color = s_CardBoard;
            EditorUtility.SetDirty(image);
            added.Add(name + " board");
        }

        if (card != null && !Mathf.Approximately(new SerializedObject(card).FindProperty("m_Lift").floatValue, HintCardLift(kind)))
        {
            Set(card, "m_Lift", HintCardLift(kind));
            added.Add(name + " height");
        }
    }

    /// <summary>
    /// The board in mm: one line, or for the aim card two sentences in three lines. "Want to smell it? Pick it up." has two
    /// lines, so its card fits over the strip, between the bottle and the tray.
    /// </summary>
    static Vector2 HintCardSize(SprayHintCard.Kind kind) => kind switch
    {
        SprayHintCard.Kind.Aim => new Vector2(200f, 60f),
        SprayHintCard.Kind.PickUp => new Vector2(92f, 50f),
        _ => new Vector2(150f, 34f),
    };

    /// <summary>From the middle of the bottle or strip to the middle of the board (m): the board's lower edge is 11.5 cm up.</summary>
    static float HintCardLift(SprayHintCard.Kind kind) => 0.115f + HintCardSize(kind).y * 0.0005f;

    /// <summary>
    /// A spray hint (<see cref="SprayHintCard"/>) on a world rig: the ingredient card's dark board and Jost (10 mm),
    /// hidden until its rule shows it. Not interactive.
    /// </summary>
    static SprayHintCard AddSprayCard(Transform rig, string name = "Spray Card", string words = SprayHintText, SprayHintCard.Kind kind = SprayHintCard.Kind.Aim)
    {
        var canvas = WorldCanvas(name, rig, HintCardSize(kind), rig.position + new Vector3(0f, 1.2f, 0.5f), Quaternion.identity, false);
        Object.DestroyImmediate(canvas.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>());
        var fade = canvas.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 0f;
        fade.interactable = false;
        fade.blocksRaycasts = false;
        canvas.GetComponent<Canvas>().enabled = false;
        Panel(canvas, s_CardBoard);
        var text = Text(canvas, "Text", words, k_HintText, TMPro.FontStyles.Normal, new Vector2(0.07f, 0.12f), new Vector2(0.93f, 0.88f), new Color(0.97f, 0.93f, 0.86f), TMPro.TextAlignmentOptions.Center);
        text.lineSpacing = 4f;
        var card = canvas.gameObject.AddComponent<SprayHintCard>();
        Set(card, "m_Text", text);
        Set(card, "m_Kind", (int)kind);
        Set(card, "m_Lift", HintCardLift(kind));
        return card;
    }

    static Material SandstoneMaterial() => DissolveMaterial("M_World_Sandstone", Hex("#CDB49A"), 0.12f, GroupWorld, map: SandTexture(), tiling: new Vector2(3f, 3f));

    static Scene NewWorldScene(string path)
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            throw new System.OperationCanceledException("Scene switch cancelled.");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, path);
        return scene;
    }

    static void BuildWorldScene(string path, string profilePath, System.Action<WorldRig, Transform[]> populate)
    {
        var scene = NewWorldScene(path);
        // Opening a scene unloads assets loaded before it, so the profile (and its clips) load after.
        s_SlotMaterials.Clear();
        var first = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(profilePath).World(0);
        var root = new GameObject(k_WorldRoot);
        var rig = root.AddComponent<WorldRig>();

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.transform.SetParent(root.transform, false);
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.None;
        sun.color = first.sunColor;
        sun.intensity = first.sunIntensity;
        sun.transform.rotation = Quaternion.Euler(first.sunPitch, first.sunYaw + 180f, 0f);

        var skyMat = new Material(Shader.Find("Perfume/Sky"));
        skyMat.SetColor("_TopColor", first.skyTop);
        skyMat.SetColor("_HorizonColor", first.skyHorizon);
        skyMat.SetColor("_GroundColor", first.skyGround);
        skyMat.SetFloat("_Group", GroupWorld);
        skyMat = SaveAsset(skyMat, $"{k_Materials}/M_Sky_{Path.GetFileNameWithoutExtension(path)}.mat");
        var sky = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sky.name = "Sky";
        Object.DestroyImmediate(sky.GetComponent<Collider>());
        sky.transform.SetParent(root.transform, false);
        sky.transform.localScale = Vector3.one * 800f;
        var skyRenderer = sky.GetComponent<MeshRenderer>();
        skyRenderer.sharedMaterial = skyMat;
        skyRenderer.shadowCastingMode = ShadowCastingMode.Off;

        // W1: a plain sand floor for a new world. A world with its own landscape brings its own ground, which must
        // stay flat where the visitor can walk or teleport (radius 6 m).
        if (populate == null)
        {
            var sand = DissolveMaterial("M_World_Sand", Hex("#E2D3B8"), 0.08f, GroupWorld, map: SandTexture(), tiling: new Vector2(40f, 40f), specular: 0.05f);
            var groundMesh = SaveMesh(TerrainDisc("Terrain_Template", 25f));
            Part("Ground", root.transform, groundMesh, sand, Vector3.zero).AddComponent<MeshCollider>().sharedMesh = groundMesh;
        }

        var floorMesh = SaveMesh(Lathe("TeleportFloor", new[] { new Vector2(0f, 0.002f), new Vector2(6f, 0.002f) }, 48, false, outward: true, facesUp: true));
        var floor = new GameObject("Teleport Floor (6 m)");
        floor.transform.SetParent(root.transform, false);
        floor.AddComponent<MeshCollider>().sharedMesh = floorMesh;
        var area = floor.AddComponent<TeleportationArea>();
        area.interactionLayers = 1 << k_TeleportLayer;

        var groups = new Transform[3];
        var groupNames = new[] { "Top", "Heart", "Base" };
        for (var i = 0; i < 3; i++)
        {
            groups[i] = new GameObject($"Spawn {groupNames[i]}").transform;
            groups[i].SetParent(root.transform, false);
        }

        // Return rock: a sandstone block whose flat top is where the bottle stands, with a soft glowing ring.
        var rockMat = SandstoneMaterial();
        // Phase 4 (blender-product): a natural sandstone plinth, top flat at 0.96 with a soft engraved groove for the ring
        // glow. Saved under the old asset name, so every world that uses the return rock gets it.
        var rockMesh = SaveMesh(StoneMesh("ReturnStone", "ReturnRock"));
        var rock = Part("Return Rock", root.transform, rockMesh, rockMat, new Vector3(k_SocketBase.x, 0f, k_SocketBase.z));
        rock.AddComponent<MeshCollider>().sharedMesh = rockMesh;
        // Phase 4: an engraved circle in the stone instead of a bright marker; it glows softly only while the bottle or
        // the test paper is held near it (WorldRig drives _Glow). The groove is drawn by Perfume/RingGlow on a quad.
        var ringMat = new Material(Shader.Find("Perfume/RingGlow"));
        ringMat.SetFloat("_Group", GroupWorld);
        ringMat = SaveAsset(ringMat, $"{k_Materials}/M_World_ReturnRing.mat");
        var ringMesh = SaveMesh(RingQuad("ReturnRing", 0.046f / 0.8f));
        Part("Glow Ring", rock.transform, ringMesh, ringMat, new Vector3(0f, k_SocketBase.y + 0.001f, 0f), isStatic: false);

        // Particles and sound.
        var dot = ParticleMaterial("M_Particle_Dot", SoftDot());
        var petal = ParticleMaterial("M_Particle_Petal", Petal());
        var pa = MoodParticles("World Particles A", root.transform, dot);
        var pb = MoodParticles("World Particles B", root.transform, dot);
        var motes = IngredientMotes(root.transform, dot);
        AudioSource Loop(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(root.transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        var shadowMat = BlobShadowMaterial("M_BlobShadow", GroupWorld, 0.42f);
        var playerBlob = Shadow(root.transform, Vector3.zero, 0.55f, shadowMat, "Player Blob Shadow");
        Shadow(rock.transform, new Vector3(k_SocketBase.x, 0.01f, k_SocketBase.z), 0.9f, shadowMat);
        AddTestPaper(root.transform, rockMat, shadowMat);
        AddSprayCard(root.transform);
        AddSprayCard(root.transform, "Pick Up Card", PickUpHintText, SprayHintCard.Kind.PickUp);
        // 2026-12-21: while the bottle is held with its cap on (words from the profile at run time).
        AddSprayCard(root.transform, "Cap Card", PerfumeProfile.DefaultCapHint, SprayHintCard.Kind.RemoveCap);

        Set(rig, "m_Sun", sun);
        Set(rig, "m_Sky", skyRenderer);
        Set(rig, "m_SpawnGroups", groups.Cast<Object>().ToArray());
        Set(rig, "m_ReturnRock", rock.transform);
        Set(rig, "m_PlayerBlob", playerBlob);
        Set(rig, "m_ParticlesA", pa);
        Set(rig, "m_ParticlesB", pb);
        Set(rig, "m_IngredientMotes", motes);
        Set(rig, "m_DotMaterial", dot);
        Set(rig, "m_PetalMaterial", petal);
        Set(rig, "m_AmbientA", Loop("Ambient A"));
        Set(rig, "m_AmbientB", Loop("Ambient B"));
        Set(rig, "m_SparkleA", Loop("Sparkle A"));
        Set(rig, "m_SparkleB", Loop("Sparkle B"));
        Set(rig, "m_Sounds", AddWorldSounds(root.transform));

        populate?.Invoke(rig, groups);
        SetWorldLighting(AssetDatabase.LoadAssetAtPath<PerfumeProfile>(profilePath).World(0), rig);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Note($"World {Path.GetFileNameWithoutExtension(path)}", "set", path);
    }

    /// <summary>Footsteps and single calls (Phase 5.6), the same in every world; their clips come from the world's profile.</summary>
    static WorldSounds AddWorldSounds(Transform root)
    {
        var sounds = new GameObject("World Sounds");
        sounds.transform.SetParent(root, false);
        AudioSource Source(string name, float near, float far)
        {
            var go = new GameObject(name);
            go.transform.SetParent(sounds.transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.minDistance = near;
            source.maxDistance = far;
            return source;
        }

        var player = sounds.AddComponent<WorldSounds>();
        Set(player, "m_Steps", Source("Steps", 2f, 20f));
        Set(player, "m_Calls", Source("Calls", 6f, 80f));
        return player;
    }

    /// <summary>
    /// The test paper on its stone rest (Phase 3c), in every world at the same place: a 12 x 1 cm white strip
    /// standing upright in the rest's top, its face towards the visitor. Kinematic, picked up with a pinch.
    /// </summary>
    static void AddTestPaper(Transform root, Material stone, Material shadow)
    {
        var pillar = Lathe("TestPaperRest", new[] { new Vector2(0.045f, 0f), new Vector2(0.045f, k_PaperRest.y - 0.004f), new Vector2(0.04f, k_PaperRest.y), new Vector2(0f, k_PaperRest.y) },
            4, true, outward: true, rotationDegrees: 45f);
        var rest = Part("Test Paper Rest", root, SaveMesh(pillar), stone, Vector3.zero, isStatic: false);
        rest.AddComponent<BoxCollider>().center = new Vector3(0f, k_PaperRest.y * 0.5f, 0f);
        rest.GetComponent<BoxCollider>().size = new Vector3(0.064f, k_PaperRest.y, 0.064f);
        Shadow(rest.transform, Vector3.up * 0.01f, 0.16f, shadow);
        AddPaperStone(root, stone);

        var strip = new GameObject("Test Paper");
        strip.transform.SetParent(root, false);
        var paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
        paper.name = "Paper";
        Object.DestroyImmediate(paper.GetComponent<Collider>());
        paper.transform.SetParent(strip.transform, false);
        paper.transform.localScale = new Vector3(0.01f, k_PaperLength, 0.0015f);
        var renderer = paper.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = TestPaperMaterial();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        var box = strip.AddComponent<BoxCollider>();
        box.size = paper.transform.localScale;
        var body = strip.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        var grab = strip.AddComponent<XRGrabInteractable>();
        grab.interactionLayers = 1 << k_DefaultLayer;
        grab.colliders.Clear();
        grab.colliders.Add(box);
        // Instantaneous and kinematic: thin paper must not tunnel or fall; let go, it hangs where the fingers left it.
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.throwOnDetach = false;
        grab.useDynamicAttach = true;
        grab.matchAttachPosition = true;
        grab.matchAttachRotation = true;
        grab.snapToColliderVolume = true;
        var testPaper = strip.AddComponent<TestPaper>();
        Set(testPaper, "m_Renderer", renderer);
        Set(testPaper, "m_HalfLength", k_PaperLength * 0.5f);
        PlaceTestPaper(root);
    }

    /// <summary>White paper that stays light in the shade: at sunset the slab's far side left the strip as brown as the stone.</summary>
    static Material TestPaperMaterial()
    {
        var paper = DissolveMaterial("M_World_TestPaper", Hex("#F7F5EE"), 0.05f, GroupWorld);
        paper.SetFloat("_MinLight", 0.7f);
        // With all of the sunset's colour the lifted light turned the paper pink.
        paper.SetFloat("_NeutralLight", 0.5f);
        EditorUtility.SetDirty(paper);
        return paper;
    }

    /// <summary>Sets the strip, its rest and its stone on their place, turned towards the visitor. False if they were there already.</summary>
    static bool PlaceTestPaper(Transform root)
    {
        var turn = Quaternion.LookRotation(new Vector3(k_PaperRest.x, 0f, k_PaperRest.z));
        var moved = Put("Test Paper Rest", new Vector3(k_PaperRest.x, 0f, k_PaperRest.z), Quaternion.identity);
        moved |= Put("Test Paper Stone", k_PaperRest, turn);
        moved |= Put("Test Paper", k_PaperRest + Vector3.up * (k_PaperLength * 0.5f - 0.005f), turn);
        return moved;

        bool Put(string name, Vector3 at, Quaternion rotation)
        {
            var part = root.Find(name);
            if (Vector3.Distance(part.localPosition, at) < 0.0005f && Quaternion.Angle(part.localRotation, rotation) < 0.05f)
                return false;
            part.SetLocalPositionAndRotation(at, rotation);
            EditorUtility.SetDirty(part);
            return true;
        }
    }

    /// <summary>A flat square facing up, <paramref name="half"/> metres from its centre to each side, UV 0..1.</summary>
    static Mesh RingQuad(string name, float half)
    {
        var mesh = new Mesh { name = name };
        mesh.SetVertices(new[] { new Vector3(-half, 0f, -half), new Vector3(half, 0f, -half), new Vector3(-half, 0f, half), new Vector3(half, 0f, half) });
        mesh.SetNormals(Enumerable.Repeat(Vector3.up, 4).ToArray());
        mesh.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) });
        mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    const string k_WorldStones = Root + "/Models/WorldStones";

    /// <summary>A stone model by blender-product (Models/WorldStones), as one mesh around its pivot, saved as <paramref name="name"/>.</summary>
    static Mesh StoneMesh(string model, string name)
    {
        var filter = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_WorldStones}/{model}.fbx").GetComponentsInChildren<MeshFilter>(true).First();
        var pile = new Pile();
        pile.AddTextured(filter.sharedMesh, filter.transform.localToWorldMatrix);
        return pile.ToMesh(name);
    }

    /// <summary>The small natural stone the test paper stands in (a slot across the line of sight), on top of its rest.</summary>
    static void AddPaperStone(Transform root, Material stone)
    {
        var go = Part("Test Paper Stone", root, SaveMesh(StoneMesh("PaperRestStone", "TestPaperStone")), stone, k_PaperRest, isStatic: false);
        go.transform.localRotation = Quaternion.LookRotation(new Vector3(k_PaperRest.x, 0f, k_PaperRest.z));
    }

    static Transform Shadow(Transform parent, Vector3 worldPosition, float size, Material material, string name = "Blob Shadow")
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = worldPosition;
        go.transform.localScale = new Vector3(size, 1f, size);
        go.AddComponent<MeshFilter>().sharedMesh = GroundQuad();
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return go.transform;
    }

    static Material BlobShadowMaterial(string name, int group, float strength)
    {
        var m = new Material(Shader.Find("Perfume/Blob Shadow"));
        m.SetFloat("_Group", group);
        m.SetFloat("_Strength", strength);
        m.enableInstancing = true;
        return SaveAsset(m, $"{k_Materials}/{name}.mat");
    }

    // ------------------------------------------------------------------ World meshes

    static Mesh TerrainDisc(string name, float radius)
    {
        const int rings = 44, segs = 72;
        var verts = new List<Vector3> { Vector3.zero };
        var uvs = new List<Vector2> { Vector2.zero };
        var tris = new List<int>();
        for (var i = 1; i <= rings; i++)
        {
            var r = radius * Mathf.Pow((float)i / rings, 1.6f);
            for (var j = 0; j < segs; j++)
            {
                var a = 2f * Mathf.PI * j / segs;
                var x = Mathf.Sin(a) * r;
                var z = Mathf.Cos(a) * r;
                verts.Add(new Vector3(x, 0f, z));
                uvs.Add(new Vector2(x / radius, z / radius));
            }
        }

        for (var j = 0; j < segs; j++)
            tris.AddRange(new[] { 0, 1 + j, 1 + (j + 1) % segs });
        for (var i = 1; i < rings; i++)
        {
            for (var j = 0; j < segs; j++)
            {
                int a = 1 + (i - 1) * segs + j, b = 1 + (i - 1) * segs + (j + 1) % segs;
                int c = a + segs, d = b + segs;
                tris.AddRange(new[] { a, c, b, b, c, d });
            }
        }

        var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        if (mesh.normals[1].y < 0f)
        {
            for (var t = 0; t < tris.Count; t += 3)
                (tris[t + 1], tris[t + 2]) = (tris[t + 2], tris[t + 1]);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
        }

        mesh.RecalculateBounds();
        return mesh;
    }

    static Texture2D SandTexture() => SaveTexture("T_Sand", 128, (u, v) =>
    {
        // Tileable fine grain: noise blended with its own copies one tile over, so the edges meet.
        float Tile(float f, float o)
        {
            float N(float x, float y) => Mathf.PerlinNoise(x * f + o, y * f + o);
            return N(u, v) * (1f - u) * (1f - v) + N(u - 1f, v) * u * (1f - v) + N(u, v - 1f) * (1f - u) * v + N(u - 1f, v - 1f) * u * v;
        }

        var k = 0.88f + 0.08f * (Tile(8f, 3.1f) - 0.5f) + 0.06f * (Tile(32f, 7.7f) - 0.5f);
        return new Color(k, k * 0.98f, k * 0.95f, 1f);
    }, repeat: true);
}
