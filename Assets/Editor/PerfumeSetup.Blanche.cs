using System.IO;
using System.Linq;
using Perfume;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// The Blanche world (slot Perfume 4, study code 3): washing lines with white linen in a morning meadow, a pale wooden deck,
/// roses, peonies and violets. The models, pictures and baked light come from Tools/Blender/Blanche; this file only puts them
/// together. The parts all worlds share (rock, test paper, cards, teleport floor) come from the same code as in every world.
/// The sun stands still over the three tones, so the baked shadows are right in each; its colour, the sky and the air change.
/// </summary>
public static partial class PerfumeSetup
{
    const string k_Blanche = Root + "/Teams/Blanche";
    const string k_BlancheWorldPath = WorldsFolder + "/Perfume4_World.unity";
    const string k_BlancheProfilePath = ProfilesFolder + "/Perfume4.asset";
    // Where Blender baked the shadows: ahead to the left, the height of the sun in the sky photo.
    const float k_BlancheSunHeight = 41.8f, k_BlancheSunYaw = -38f;
    // The ingredients' table stands where the Mojave has its tray.
    static readonly Vector3 s_BlancheTray = new Vector3(0.445f, 0.953f, 0.945f);

    [MenuItem(k_Menu + "5h Build Blanche World", priority = 58)]
    public static void BuildBlancheWorld()
    {
        foreach (var model in new[] { "Blanche_World", "Blanche_Items" })
            ImportBlancheModel($"{k_Blanche}/Models/{model}.fbx");
        ImportWorldSounds("Blanche");
        WriteBlancheProfile();
        // Building a world writes the shared parts' meshes and materials again, without the light the Mojave bakes into its own
        // (the strip's stone): keep every file that other worlds use exactly as it was.
        var shared = new[] { "ReturnRock", "ReturnRing", "TeleportFloor", "TestPaperRest", "TestPaperStone" }.Select(n => $"{k_Meshes}/{n}.asset")
            .Concat(Directory.GetFiles(k_Materials, "*.mat").Select(f => f.Replace('\\', '/')).Where(f => !f.Contains("Blanche") && !f.Contains("Perfume4")))
            .Where(File.Exists).ToDictionary(f => f, File.ReadAllBytes);
        BuildWorldScene(k_BlancheWorldPath, k_BlancheProfilePath, PopulateBlanche);
        PointRegistryAt("Blanche", k_BlancheWorldPath);
        AssetDatabase.SaveAssets();
        foreach (var file in shared.Where(f => !File.ReadAllBytes(f.Key).SequenceEqual(f.Value)))
        {
            File.WriteAllBytes(file.Key, file.Value);
            AssetDatabase.ImportAsset(file.Key, ImportAssetOptions.ForceUpdate);
        }

        Summary("Blanche world");
    }

    static void ImportBlancheModel(string path)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importAnimation = importer.importCameras = importer.importLights = importer.importBlendShapes = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.isReadable = true;
        importer.meshCompression = ModelImporterMeshCompression.Off;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.generateSecondaryUV = false; // the second UV holds the baked light
        importer.useFileScale = true;
        importer.SaveAndReimport();
    }

    /// <summary>Blanche and Rose of No Man's Land swap their scenes, never their codes: the codes are in the data files' names.</summary>
    static void PointRegistryAt(string fragrance, string scene)
    {
        var registry = EnsureRegistry();
        var entry = registry.worlds.First(w => w.fragranceName == fragrance);
        if (entry.scenePath == scene)
            return;
        var other = registry.worlds.FirstOrDefault(w => w.scenePath == scene);
        if (other != null)
            other.scenePath = entry.scenePath;
        entry.scenePath = scene;
        EditorUtility.SetDirty(registry);
        Note("World registry", "set", $"{fragrance} (code {entry.code}) is {scene}; code {other?.code} is {other?.scenePath}");
    }

    // ------------------------------------------------------------------ Materials

    static Texture2D BlanchePicture(string name, bool normal = false, bool colour = true, int size = 1024, bool clamp = false, bool cutOut = false, int aniso = 1) =>
        WorldTexture($"{k_Blanche}/Textures/T_Blanche_{name}.png", normal, colour, size, clamp, cutOut, aniso: aniso);

    enum BlancheLight { Vertex, Atlas, Ground, Item }

    static Material BlancheMaterial(string name, Texture map, BlancheLight light, int group = GroupWorld, Color? tint = null, Vector4? wind = null,
        Texture lightMap = null, Texture relief = null, float reliefStrength = 0f, bool cutOut = false, bool twoSided = false, float macro = 0f, Vector2? tiling = null)
    {
        var m = new Material(Shader.Find("Perfume/Blanche"));
        m.SetTexture(s_BaseMap, map);
        m.SetTextureScale(s_BaseMap, tiling ?? Vector2.one);
        m.SetColor(s_BaseColor, tint ?? Color.white);
        m.SetFloat("_Light", (float)light);
        m.EnableKeyword(light switch { BlancheLight.Atlas => "_LIGHT_ATLAS", BlancheLight.Ground => "_LIGHT_GROUND", BlancheLight.Item => "_LIGHT_ITEM", _ => "_LIGHT_VERTEX" });
        if (lightMap != null)
            m.SetTexture("_LightMap", lightMap);
        if (relief != null)
        {
            m.SetTexture("_BumpMap", relief);
            m.SetFloat("_BumpScale", reliefStrength);
        }

        m.SetVector("_Wind", wind ?? Vector4.zero);
        m.SetFloat("_Macro", macro);
        m.SetFloat("_Group", group);
        m.SetFloat("_Cull", twoSided || cutOut ? 0f : 2f);
        if (cutOut)
        {
            m.SetFloat("_Cutout", 1f);
            m.EnableKeyword("_CUTOUT");
            m.SetFloat("_AlphaToMask", 1f);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }

        return SaveAsset(m, $"{k_Blanche}/Materials/M_Blanche_{name}.mat");
    }

    static Material BlancheSky()
    {
        Texture2D Strip(string tone)
        {
            var path = $"{k_Textures}/Sky/T_Sky_Blanche_{tone}.png";
            var strip = WorldTexture(path, size: 4096);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            return strip;
        }

        var m = new Material(Shader.Find("Perfume/Sky Photo"));
        m.SetTexture("_SkyDawn", Strip("Top"));
        m.SetTexture("_SkyMidday", Strip("Heart"));
        m.SetTexture("_SkySunset", Strip("Base"));
        m.SetFloat("_Group", GroupWorld);
        return SaveAsset(m, $"{k_Blanche}/Materials/M_Blanche_Sky.mat");
    }

    // ------------------------------------------------------------------ The scene

    static void PopulateBlanche(WorldRig rig, Transform[] groups)
    {
        var root = rig.transform;
        root.Find("Sky").GetComponent<MeshRenderer>().sharedMaterial = BlancheSky();

        var linen = BlanchePicture("Linen", size: 1024, aniso: 4);
        var linenRelief = BlanchePicture("Linen_Normal", normal: true);
        var plants = BlanchePicture("Plants", size: 2048, clamp: true, cutOut: true);
        var hinoki = BlanchePicture("Hinoki", size: 2048, aniso: 4);
        var hinokiRelief = BlanchePicture("Hinoki_Normal", normal: true);
        var linenLight = BlanchePicture("LinenLight", colour: false, size: 1024, clamp: true);
        var groundLight = BlanchePicture("GroundLight", colour: false, size: 2048, clamp: true);

        // Wind: metres of sway, waves per metre, speed, change of light on the cloth.
        var breeze = new Vector4(0.11f, 1f, 1f, 0.22f);
        var stir = new Vector4(0.028f, 1.6f, 1.25f, 0.10f);
        var hung = BlancheMaterial("LinenHung", linen, BlancheLight.Atlas, wind: breeze, lightMap: linenLight, relief: linenRelief, reliefStrength: 0.6f, twoSided: true);
        var folded = BlancheMaterial("LinenFolded", linen, BlancheLight.Vertex, relief: linenRelief, reliefStrength: 0.6f, twoSided: true);
        var wood = BlancheMaterial("Wood", hinoki, BlancheLight.Vertex, tint: Hex("#F2E2CC"));
        var lines = BlancheMaterial("Lines", null, BlancheLight.Vertex, tint: Hex("#DDD6C8"));
        var basket = BlancheMaterial("Basket", BlanchePicture("Basket"), BlancheLight.Vertex, twoSided: true);
        var sandal = BlancheMaterial("Sandalwood", hinoki, BlancheLight.Vertex, GroupBase, Hex("#EBC79F"));
        var deck = BlancheMaterial("Deck", hinoki, BlancheLight.Ground, lightMap: groundLight, relief: hinokiRelief, reliefStrength: 0.8f);
        var meadow = BlancheMaterial("Meadow", BlanchePicture("Meadow", size: 1024, aniso: 4), BlancheLight.Ground, lightMap: groundLight, tint: C(1.12f, 1.17f, 1.08f), macro: 0.75f);
        // The sky photo has a meadow of its own down to 7 degrees below the horizon (13 m from here): ours melts into it.
        meadow.SetVector("_Fade", new Vector4(13f, 34f, 0f, 0f));
        meadow.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        meadow.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        meadow.renderQueue = 2510; // after the sky, before glass, mist and panels
        EditorUtility.SetDirty(meadow);
        var grass = BlancheMaterial("Grass", plants, BlancheLight.Ground, tint: Hex("#F4F7DC"), wind: new Vector4(0.10f, 0.9f, 1.3f, 0.35f), lightMap: groundLight, cutOut: true);
        Material Flowers(string name, int group) => BlancheMaterial(name, plants, BlancheLight.Vertex, group, wind: stir, cutOut: true);

        var world = new GameObject("Landscape").transform;
        world.SetParent(root, false);
        var meshes = AssetDatabase.LoadAllAssetsAtPath($"{k_Blanche}/Models/Blanche_World.fbx").OfType<Mesh>().ToDictionary(m => m.name);
        // Blender's exporter turns the world's back to us: +Y (ahead) arrives as -Z.
        var turned = Quaternion.Euler(0f, 180f, 0f);
        GameObject Place(string mesh, Material material, Transform parent, string name = null, bool isStatic = true)
        {
            var part = Part(name ?? mesh, parent, meshes[mesh], material, Vector3.zero, isStatic);
            part.transform.localRotation = turned;
            return part;
        }

        for (var i = 0; i < 7; i++)
            Place($"Linen Sheet {i}", hung, world);
        Place("Linen in Basket", hung, world);
        Place("Basket", basket, world);
        Place("Wood", wood, world, "Posts, Bench and Table");
        Place("Pegs", wood, world);
        Place("Lines", lines, world);
        Place("Folded Linen", folded, world);
        Place("Grass", grass, world);
        Place("Meadow Daisies", Flowers("Daisies", GroupWorld), world);
        foreach (var (mesh, material) in new[] { ("Deck", deck), ("Meadow", meadow) })
        {
            var ground = Place(mesh, material, world);
            ground.AddComponent<MeshCollider>().sharedMesh = meshes[mesh];
        }

        // Between the boards it is dark, not green.
        var under = Part("Under the Deck", world, SaveBlancheMesh(BlancheMat(5.18f, 4.88f, "Blanche_UnderDeck")), BlancheMaterial("UnderDeck", null, BlancheLight.Vertex, tint: Hex("#2B2018")), new Vector3(0f, -0.032f, 0.25f));
        under.transform.localRotation = Quaternion.identity;

        // What comes with a tone and stays, as everywhere: the garden fills up from top to base.
        Place("Rose Centifolia", Flowers("Roses", GroupTop), groups[0], "Rose Bushes");
        Place("Peony", Flowers("Peonies", GroupHeart), groups[1], "Peony Bushes");
        Place("Violet", Flowers("Violets", GroupHeart), groups[1], "Violet Patch");
        Place("Sandalwood", sandal, groups[2], "Sandalwood on the Bench");
        var roses = groups[0].Find("Rose Bushes").GetComponent<Renderer>().bounds.center;
        if (roses.x > -1f || roses.z < 0f)
            throw new System.InvalidOperationException($"The model came in turned: the roses stand at {roses}, not ahead on the left.");

        // The shared stones keep their shape and place; only their sandstone becomes a pale limestone.
        var stone = DissolveMaterial("M_Blanche_Stone", Hex("#E9E2D6"), 0.1f, GroupWorld, map: SandTexture(), tiling: new Vector2(11f, 11f));
        foreach (var name in new[] { "Return Rock", "Test Paper Rest", "Test Paper Stone" })
            root.Find(name).GetComponent<MeshRenderer>().sharedMaterial = stone;

        // The table is solid for the cap and for held things only (Docs/AddYourPerfume.md, "A solid table").
        var solid = new GameObject("Table Solid") { layer = StaysOnTop.SolidLayer };
        solid.transform.SetParent(world, false);
        var top = solid.AddComponent<BoxCollider>();
        top.size = new Vector3(0.36f, 0.022f, 0.27f);
        top.center = s_BlancheTray - new Vector3(0f, 0.011f, 0f);
        top.excludeLayers = ~0;

        AddBlancheItems(rig, groups, linen, plants, hinoki);
        MapDeck(root.GetComponentInChildren<WorldSounds>(true));
        Note("Blanche world", "set", $"{meshes.Values.Sum(m => m.triangles.Length / 3):N0} triangles in {meshes.Count} parts");
    }

    /// <summary>Two things to pick up in each tone, side by side on the table, each only while its tone shows.</summary>
    static void AddBlancheItems(WorldRig rig, Transform[] groups, Texture linen, Texture plants, Texture hinoki)
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath($"{k_Blanche}/Models/Blanche_Items.fbx").OfType<Mesh>().ToDictionary(m => m.name);
        var items = new[]
        {
            (tone: 0, name: "Aldehyde", map: (Texture)null, tint: Hex("#F6F3EA"), cutOut: false, side: -1, yaw: 18f),
            (tone: 0, name: "Rose Centifolia", map: plants, tint: Color.white, cutOut: true, side: 1, yaw: -10f),
            (tone: 1, name: "Peony", map: plants, tint: Color.white, cutOut: true, side: 1, yaw: -10f),
            (tone: 1, name: "Violet", map: plants, tint: Color.white, cutOut: true, side: -1, yaw: 12f),
            (tone: 2, name: "Sandalwood", map: hinoki, tint: Hex("#EBC79F"), cutOut: false, side: 1, yaw: 0f),
            (tone: 2, name: "Musk", map: linen, tint: Color.white, cutOut: false, side: -1, yaw: 14f),
        };
        foreach (var item in items)
        {
            var material = BlancheMaterial($"Item_{item.name.Replace(" ", "")}", item.map, BlancheLight.Item, GroupOnlyTop + item.tone, item.tint, cutOut: item.cutOut, twoSided: true);
            var at = s_BlancheTray + new Vector3(item.side * 0.085f, 0.0015f, -0.015f);
            var part = Part(item.name, groups[item.tone], meshes["Item " + item.name], material, at, isStatic: false);
            part.transform.localRotation = Quaternion.Euler(0f, 180f + item.yaw, 0f);
        }

        // A linen mat under them, one for each tone: cards keep clear of what is called "Still Life".
        var mat = SaveBlancheMesh(BlancheMat(0.31f, 0.22f, "Blanche_Mat"));
        for (var tone = 0; tone < 3; tone++)
            Part("Still Life", groups[tone], mat, BlancheMaterial($"Mat_{tone}", linen, BlancheLight.Item, GroupOnlyTop + tone), s_BlancheTray + Vector3.up * 0.001f, isStatic: false);

        var profile = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(k_BlancheProfilePath);
        Note("Blanche ingredients", "set", string.Join(", ", MakeWorldIngredients(rig, profile)));
    }

    static Mesh SaveBlancheMesh(Mesh mesh) => SaveAsset(mesh, $"{k_Blanche}/Models/{mesh.name}.asset");

    /// <summary>A flat cloth, lying: photo at its real size, fully open to the light.</summary>
    static Mesh BlancheMat(float width, float depth, string name)
    {
        var mesh = new Mesh { name = name };
        float x = width / 2f, z = depth / 2f;
        var corners = new[] { new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), new Vector3(-x, 0f, z), new Vector3(x, 0f, z) };
        mesh.SetVertices(corners);
        mesh.SetNormals(Enumerable.Repeat(Vector3.up, 4).ToArray());
        mesh.SetTangents(Enumerable.Repeat(new Vector4(1f, 0f, 0f, -1f), 4).ToArray());
        mesh.SetUVs(0, corners.Select(c => new Vector2(c.x, c.z) * 2.2f).ToArray());
        mesh.SetUVs(1, Enumerable.Repeat(Vector2.one, 4).ToArray());
        mesh.SetColors(Enumerable.Repeat(Color.black, 4).ToArray());
        mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>Which steps sound where: boards (0) on the deck, grass (1) beside it, in half-metre cells over the teleport floor.</summary>
    static void MapDeck(WorldSounds sounds)
    {
        const int side = 28;
        const float cell = 0.5f;
        var kinds = new byte[side * side];
        for (var i = 0; i < kinds.Length; i++)
        {
            float x = (i % side + 0.5f - side / 2) * cell, z = (i / side + 0.5f - side / 2) * cell;
            kinds[i] = (byte)(Mathf.Abs(x) < 2.6f && z > -2.2f && z < 2.7f ? 0 : 1);
        }

        Set(sounds, "m_Ground", kinds);
        Set(sounds, "m_Cell", cell);
    }

    // ------------------------------------------------------------------ The perfume's data

    static AudioClip[] BlancheClips(string name, int count, string digits) =>
        Enumerable.Range(1, count).Select(i => Clip($"Blanche/{name}_{i.ToString(digits)}")).ToArray();

    static void WriteBlancheProfile()
    {
        var p = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(k_BlancheProfilePath);
        p.displayName = "Blanche";
        p.tagline = "A clean white linen world";
        p.topNotes = new[] { "Aldehyde", "Rose Centifolia" };
        p.heartNotes = new[] { "Peony", "Violet" };
        p.baseNotes = new[] { "Musks", "Sandalwood" };
        p.specCard = new SpecCardData
        {
            brand = "BYREDO",
            name = "BLANCHE",
            subtitle = "Eau de Parfum",
            rows = new[]
            {
                new SpecRow { label = "Inspiration", value = "Clean white linen in the sun" },
                new SpecRow { label = "Top notes", value = "Aldehyde, Rose Centifolia" },
                new SpecRow { label = "Heart notes", value = "Peony, Violet" },
                new SpecRow { label = "Base notes", value = "Musks, Sandalwood" },
            },
            ingredients = "",
            footer = EnterFooter,
        };
        p.worldLayers = BlancheTones();
        p.stepSurfaces = new[]
        {
            new StepSurface { name = "Deck", clips = BlancheClips("Step_Deck", 10, "00"), volume = 0.35f },
            new StepSurface { name = "Meadow", clips = BlancheClips("Step_Meadow", 8, "00"), volume = 0.35f },
        };
        p.ingredientResponses = BlancheResponses();
        EditorUtility.SetDirty(p);
        AssetDatabase.SaveAssets();
    }

    /// <summary>
    /// Early and fresh, bright and open, late and warm. The fog has the colour of each sky photo at the horizon. As in the
    /// Mojave no tone has floating motes (rate 0): the presets only colour the spray's puff and the smell moment's rise.
    /// </summary>
    static WorldLayer[] BlancheTones()
    {
        WorldLayer Tone(string name, string sky, string horizon, string ground, Color sun, float strength, Color ambient, string fog, float fogStart, float fogEnd, Color mote, float flaps) => new WorldLayer
        {
            label = name, spawnGroup = name,
            skyTop = Hex(sky), skyHorizon = Hex(horizon), skyGround = Hex(ground),
            sunColor = sun, sunIntensity = strength, sunPitch = k_BlancheSunHeight, sunYaw = k_BlancheSunYaw,
            ambientColor = ambient, fogColor = Hex(fog), fogStart = fogStart, fogEnd = fogEnd,
            particles = new ParticlePreset { shape = ParticleShape.Dot, color = mote, speed = 0.05f, size = 0.03f, rate = 0f, lifetime = 12f, direction = new Vector3(0.4f, 0.6f, -0.3f), spread = 0.04f, emitHeight = 0.6f },
            ambientClip = Clip($"Blanche/Blanche_Bed_{name}"), ambientVolume = 0.4f,
            // A sheet that catches the wind now and then, where the lines hang.
            calls = new[] { new DistantCalls { clips = BlancheClips("Blanche_Flap", 5, "0"), volume = 0.3f, gap = new Vector2(flaps, flaps * 2.4f), distance = new Vector2(2.5f, 4.5f), height = new Vector2(1f, 1.6f) } },
        };
        return new[]
        {
            Tone("Top", "#8FB4DA", "#DCE6EE", "#9DA88C", C(1f, 0.95f, 0.87f), 1.45f, C(0.66f, 0.74f, 0.86f), "#D3DEE6", 25f, 420f, C(1f, 1f, 1f, 0.35f), 9f),
            Tone("Heart", "#7FAADB", "#DDE6EC", "#9DA88C", C(1f, 0.97f, 0.91f), 1.75f, C(0.70f, 0.75f, 0.82f), "#D2DEE6", 60f, 900f, C(1f, 0.93f, 0.94f, 0.35f), 7f),
            Tone("Base", "#A9B2C0", "#F0DFC6", "#A59A7C", C(1f, 0.87f, 0.69f), 1.75f, C(0.84f, 0.79f, 0.74f), "#EADBC4", 20f, 380f, C(1f, 0.92f, 0.78f, 0.35f), 12f),
        };
    }

    /// <summary>
    /// Cards for all six notes. Only the aldehydes answer with more, as the Mojave's leading notes do: a handful of clear, soap-light
    /// bubbles and a small bright chime while the top tone shows, and the light turns a touch crisper.
    /// </summary>
    static IngredientResponse[] BlancheResponses()
    {
        var aldehyde = CardOnly("Aldehyde", C(0.14f, 0.15f, 0.17f), "Top Note · Sparkling",
            "Aldehyde opens Blanche with a crisp, soapy sparkle, like the first breath of freshly washed linen.");
        aldehyde.onlyInLayer = 0;
        aldehyde.sunTint = C(0.98f, 1f, 1.05f);
        aldehyde.sunIntensity = 1.08f;
        aldehyde.ambientTint = C(0.99f, 1.01f, 1.06f);
        aldehyde.fogDistance = 1.25f;
        aldehyde.blendSeconds = 2f;
        aldehyde.particles = new ParticlePreset { shape = ParticleShape.Dot, color = C(1f, 1f, 1f, 0.5f), speed = 0.05f, size = 0.014f, rate = 4f, lifetime = 6f, direction = new Vector3(0.2f, 1f, -0.1f), spread = 0.03f, emitHeight = 0.10f };
        aldehyde.sound = Clip("Blanche/Blanche_Aldehyde");
        aldehyde.soundVolume = 0.4f;
        return new[]
        {
            aldehyde,
            CardOnly("Rose Centifolia", C(0.17f, 0.10f, 0.11f), "Top Note · Floral",
                "Rose Centifolia gives Blanche a soft, dewy rose, fresh and light rather than sweet."),
            CardOnly("Peony", C(0.17f, 0.12f, 0.12f), "Heart Note · Floral",
                "Peony fills the heart of Blanche with an airy, tender bloom that keeps the fragrance bright."),
            CardOnly("Violet", C(0.12f, 0.08f, 0.17f), "Heart Note · Floral",
                "Violet lends Blanche a quiet, powdery softness, like clean cloth against the skin."),
            CardOnly("Musk", C(0.16f, 0.15f, 0.13f), "Base Note · Musky",
                "Musks leave a clean, skin-like warmth, the feeling of sun-dried linen that lingers."),
            CardOnly("Sandalwood", C(0.18f, 0.13f, 0.07f), "Base Note · Woody",
                "Sandalwood gives Blanche a smooth, pale woodiness that carries its clean freshness into the evening."),
        };
    }
}
