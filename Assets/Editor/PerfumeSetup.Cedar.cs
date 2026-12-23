using System.Collections.Generic;
using System.Linq;
using Perfume;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Base notes step 2: the cedar branch of the sunset still life becomes its own object, "Cedar", in Spawn Base. It is
/// cut out of the sunset still-life mesh after the light is baked into it, so its vertices, colours and light stay
/// exactly as they were; only the object around them is new. A closed hand picks it up (<see cref="ClosedHandGrip"/>,
/// as the bottle); let go, it floats back to its place (<see cref="BaseIngredient"/>). Built by "5a Build Mojave Ghost World".
/// </summary>
public static partial class PerfumeSetup
{
    const string k_CedarModel = "StillLife_CedarBranch.fbx";
    // Naseberry (2026-12-21, top tone): both halves on the dawn tray, each its own object; either one is the naseberry.
    const string k_NaseberryModelA = "StillLife_NaseberryHalf_A.fbx";
    const string k_NaseberryModelB = "StillLife_NaseberryHalf_B.fbx";

    /// <summary>Where one still-life item sits in its tone's mesh: a run of vertices, a run of triangle indices, and its place.</summary>
    struct StillLifePart
    {
        public int FirstVertex, VertexCount, FirstIndex, IndexCount;
        public Vector3 Position;
        public Quaternion Rotation;
        public float Scale;

        public Matrix4x4 Place => Matrix4x4.TRS(Position, Rotation, Vector3.one * Scale);
    }

    static StillLifePart s_Cedar, s_NaseberryA, s_NaseberryB, s_MagnoliaStem, s_MagnoliaOpen;

    const string k_MagnoliaModel = "StillLife_Magnolia.fbx";
    const string k_MagnoliaStemModel = "StillLife_Magnolia_Stem.fbx";
    const string k_MagnoliaOpenModel = "StillLife_Magnolia_Open.fbx";
    const string k_MagnoliaBudModel = "StillLife_Magnolia_Bud.fbx";

    /// <summary>
    /// The midday magnolia (2026-12-21): cut out of the baked still life as its stem (branch and leaves) and its open
    /// flower; the bud is the open flower's mesh with the bud model's shape (Tools/Blender/build_magnolia_bud.py keeps the
    /// vertex order), so it keeps the open flower's baked light. The stem is the object; the bud and the open flower are
    /// its children, the bud shown, the open flower hidden until it blooms.
    /// </summary>
    static GameObject AddMagnolia(Transform group, ref Mesh still, Texture albedo, Texture normals)
    {
        // The open flower lies after the stem in the mesh: take it out first, so the stem's runs stay where they were noted.
        Debug.Assert(s_MagnoliaOpen.FirstVertex > s_MagnoliaStem.FirstVertex, "the magnolia's flower follows its stem in the midday mesh");
        var open = SplitOff(still, s_MagnoliaOpen, "Mojave_Magnolia_Open", out still);
        var stem = SplitOff(still, s_MagnoliaStem, "Mojave_Magnolia_Stem", out still);
        var bud = Object.Instantiate(open);
        bud.name = "Mojave_Magnolia_Bud";
        var budRoot = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_StillLife}/{k_MagnoliaBudModel}");
        var budFilter = budRoot.GetComponentsInChildren<MeshFilter>(true).Single();
        var shape = budFilter.sharedMesh;
        Debug.Assert(shape.vertexCount == open.vertexCount, "the bud has the open flower's vertices");
        // In the item's own space, as SplitOff leaves the open flower: the import's own turn and scale applied.
        var toItem = budFilter.transform.localToWorldMatrix;
        var turn = toItem.inverse.transpose;
        bud.SetVertices(shape.vertices.Select(v => toItem.MultiplyPoint3x4(v)).ToList());
        bud.SetNormals(shape.normals.Select(n => turn.MultiplyVector(n).normalized).ToList());
        if (shape.tangents.Length == shape.vertexCount)
            bud.SetTangents(shape.tangents.Select(t =>
            {
                var d = toItem.MultiplyVector(new Vector3(t.x, t.y, t.z)).normalized;
                return new Vector4(d.x, d.y, d.z, t.w);
            }).ToList());
        bud.RecalculateBounds();

        // Its own material, as the cedar's: the bud's glow and the bloom's fade go on copies of it.
        var material = DesertMaterial("M_Mojave_Magnolia", GroupOnlyTop + 1, albedo, normals: normals);
        material.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(material);
        var magnolia = Part("Magnolia", group, SaveMesh(stem), material, Vector3.zero, isStatic: false);
        magnolia.transform.localPosition = s_MagnoliaStem.Position;
        magnolia.transform.localRotation = s_MagnoliaStem.Rotation;
        magnolia.transform.localScale = Vector3.one * s_MagnoliaStem.Scale;
        var budPart = Part("Bud", magnolia.transform, SaveMesh(bud), material, Vector3.zero, isStatic: false);
        var openPart = Part("Open Flower", magnolia.transform, SaveMesh(open), material, Vector3.zero, isStatic: false);
        openPart.SetActive(false);

        // A closed hand takes it by the whole branch and bud, once open by the branch and the open flower (IngredientBloom).
        var reach = ItemBounds(magnolia, budPart);
        // The bud's hint: its glow and, so it reads from the standing spot, a soft halo 20 cm wide breathing with it.
        var ingredient = MakeIngredient(magnolia, group, reach, "Magnolia", 1, glow: budPart.GetComponent<Renderer>(), haloSize: 0.2f);

        // The bloom: the bud dissolves away and the open flower in (Perfume/Desert _BLOOM, on this material only), growing
        // from its centre, where a faint gold light rises. The centre: the middle of the open flower's vertices (its petals
        // spread evenly round it), in the object's space.
        material.EnableKeyword("_BLOOM");
        material.SetFloat("_UseBloom", 1f);
        material.SetFloat("_Fade", 0f);
        material.SetFloat("_FadeIn", 0f);
        material.SetFloat("_FadeScale", 60f);
        var openVertices = openPart.GetComponent<MeshFilter>().sharedMesh.vertices;
        var centre = openVertices.Aggregate(Vector3.zero, (s, v) => s + v) / openVertices.Length;
        centre = new Vector3((float)System.Math.Round(centre.x, 4), (float)System.Math.Round(centre.y, 4), (float)System.Math.Round(centre.z, 4));
        material.SetVector("_GlowCentre", new Vector4(centre.x, centre.y, centre.z, 0.035f));
        material.SetColor("_BloomGlow", Color.black);
        EditorUtility.SetDirty(material);
        var bloom = magnolia.AddComponent<IngredientBloom>();
        Set(bloom, "m_Ingredient", ingredient);
        Set(bloom, "m_Bud", budPart.GetComponent<Renderer>());
        Set(bloom, "m_Open", openPart.GetComponent<Renderer>());
        FitItemBox(magnolia);
        Set(bloom, "m_Seconds", 4f);
        // From about the bud's size, so the open flower seems to unfold out of it rather than cover it at once.
        Set(bloom, "m_FromScale", 0.45f);
        // The sounds (Tools/generate_perfume_audio.py): a breath of air at the pick-up, a gentle tone through the bloom.
        Set(bloom, "m_PickUpSound", AssetDatabase.LoadAssetAtPath<AudioClip>($"{k_Audio}/Magnolia_Breath.wav"));
        Set(bloom, "m_PickUpVolume", 0.2f);
        Set(bloom, "m_BloomSound", AssetDatabase.LoadAssetAtPath<AudioClip>($"{k_Audio}/Magnolia_Bloom.wav"));
        Set(bloom, "m_BloomVolume", 0.25f);
        // The pad of the open flower at midday: its own looping source, quiet, in 3D like the other sounds.
        var loop = magnolia.AddComponent<AudioSource>();
        loop.playOnAwake = false;
        loop.loop = true;
        loop.spatialBlend = 1f;
        loop.minDistance = 0.6f;
        loop.maxDistance = 8f;
        Set(ingredient, "m_LoopAudio", loop);
        var bloomCentre = new SerializedObject(bloom);
        bloomCentre.FindProperty("m_Centre").vector3Value = centre;
        bloomCentre.ApplyModifiedPropertiesWithoutUndo();

        // The petal split (the default way to open; the crossfade above stays for comparison, IngredientBloom's Mode): the
        // open flower in pieces (Tools/Blender/build_magnolia_petals.py), each closed as in the bud. Outer ring, middle,
        // inner, each petal 1.8 s of the 4 s, starting a little after the one before, over the first 55%; the stamens grow
        // out with the inner ring; the cone does not move. The bud fades in the first second, its glow with it.
        Set(bloom, "m_Mode", (int)IngredientBloom.BloomMode.PetalSplit);
        Set(bloom, "m_BudFadeSeconds", 1f);
        Set(bloom, "m_BudOverScale", 1.01f);
        Set(bloom, "m_GoldFrom", 0.43f);
        var starts = new[] { 0f, 0.06f, 0.12f, 0.22f, 0.28f, 0.34f, 0.43f, 0.49f, 0.55f };
        var specs = starts.Select((start, i) => new BloomPieceSpec($"StillLife_Magnolia_Petal_{i + 1}.fbx", $"Petal {i + 1}", start, 0.45f)).ToList();
        specs.Add(new BloomPieceSpec("StillLife_Magnolia_Stamens.fbx", "Stamens", 0.43f, 0.57f));
        specs.Add(new BloomPieceSpec("StillLife_Magnolia_Centre.fbx", "Centre", 0f, 1f));
        var pieces = AddBloomPieces(magnolia, bloom, openPart.GetComponent<MeshFilter>().sharedMesh, budPart.GetComponent<MeshFilter>().sharedMesh,
                                    material, k_StillLife, "Mojave_Magnolia", specs);
        Note("Magnolia petals", "set", pieces);
        return magnolia;
    }

    /// <summary>
    /// Takes <paramref name="part"/> out of <paramref name="whole"/>: returns the part as a mesh in the item's own
    /// space (its place becomes the object's transform), and <paramref name="rest"/> as the mesh without it. Every
    /// vertex keeps all its data (normals, tangents, UVs, baked colours).
    /// </summary>
    static Mesh SplitOff(Mesh whole, StillLifePart part, string name, out Mesh rest)
    {
        Debug.Assert(whole.subMeshCount == 1, "the still life is one submesh");
        int v0 = part.FirstVertex, vn = part.VertexCount, v1 = v0 + vn;
        var indices = whole.triangles;
        var own = indices.Skip(part.FirstIndex).Take(part.IndexCount).ToArray();
        var others = indices.Take(part.FirstIndex).Concat(indices.Skip(part.FirstIndex + part.IndexCount)).ToArray();
        Debug.Assert(own.All(i => i >= v0 && i < v1) && others.All(i => i < v0 || i >= v1), "the item's triangles use only its own vertices");

        var toLocal = part.Place.inverse;
        // Normals go back with the transpose of the place (the inverse of the inverse-transpose they were turned by).
        var turnBack = part.Place.transpose;
        var piece = new Mesh { name = name };
        var restMesh = new Mesh { name = whole.name, indexFormat = whole.indexFormat };
        IEnumerable<T> Own<T>(IEnumerable<T> all) => all.Skip(v0).Take(vn);
        IEnumerable<T> Rest<T>(IEnumerable<T> all) => all.Take(v0).Concat(all.Skip(v1));

        var vertices = whole.vertices;
        piece.SetVertices(Own(vertices).Select(v => toLocal.MultiplyPoint3x4(v)).ToList());
        restMesh.SetVertices(Rest(vertices).ToList());
        var normals = whole.normals;
        if (normals.Length == vertices.Length)
        {
            piece.SetNormals(Own(normals).Select(n => turnBack.MultiplyVector(n).normalized).ToList());
            restMesh.SetNormals(Rest(normals).ToList());
        }

        var tangents = whole.tangents;
        if (tangents.Length == vertices.Length)
        {
            piece.SetTangents(Own(tangents).Select(t =>
            {
                var d = toLocal.MultiplyVector(new Vector3(t.x, t.y, t.z)).normalized;
                return new Vector4(d.x, d.y, d.z, t.w);
            }).ToList());
            restMesh.SetTangents(Rest(tangents).ToList());
        }

        var colours = whole.colors;
        if (colours.Length == vertices.Length)
        {
            piece.SetColors(Own(colours).ToList());
            restMesh.SetColors(Rest(colours).ToList());
        }

        for (var channel = 0; channel < 8; channel++)
        {
            var uvs = new List<Vector4>();
            whole.GetUVs(channel, uvs);
            if (uvs.Count != vertices.Length)
                continue;
            piece.SetUVs(channel, Own(uvs).ToList());
            restMesh.SetUVs(channel, Rest(uvs).ToList());
        }

        piece.SetTriangles(own.Select(i => i - v0).ToArray(), 0);
        restMesh.SetTriangles(others.Select(i => i >= v1 ? i - vn : i).ToArray(), 0);
        piece.RecalculateBounds();
        restMesh.RecalculateBounds();
        rest = restMesh;
        return piece;
    }

    /// <summary>The cedar as its own object in Spawn Base, at its place on the tray, drawn with its own copy of the sunset still-life material.</summary>
    /// <summary>
    /// The card beside an ingredient while it is held (<see cref="IngredientCard"/>): 16 x 10.5 cm, a dark see-through board
    /// with three lines of Jost, sized to read at the 0.4 to 0.6 m a held branch is from the eyes (body text 7 mm, title 11 mm,
    /// about 16 and 22 mm at 1 m: Meta's guidance for comfortable reading). The words come from the profile while the visit
    /// runs, so they are left empty here. Not interactive: no raycaster. Sits in the ingredient's spawn group, not under the
    /// ingredient, because it turns to the visitor on its own.
    /// </summary>
    static IngredientCard AddIngredientCard(Transform group, BaseIngredient ingredient)
    {
        var canvas = WorldCanvas($"{ingredient.name} Card", group, new Vector2(160f, 105f), ingredient.transform.position + Vector3.up * 0.12f, Quaternion.identity, false);
        Object.DestroyImmediate(canvas.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>());
        var group2 = canvas.gameObject.AddComponent<CanvasGroup>();
        group2.alpha = 0f;
        group2.interactable = false;
        group2.blocksRaycasts = false;
        canvas.GetComponent<Canvas>().enabled = false;
        Panel(canvas, new Color(0.07f, 0.055f, 0.045f, 0.62f));
        var ink = new Color(0.97f, 0.93f, 0.86f);
        var sand = new Color(0.9f, 0.76f, 0.56f);
        var title = Text(canvas, "Title", "", 11f, FontStyles.Normal, new Vector2(0.07f, 0.76f), new Vector2(0.93f, 0.93f), ink, TextAlignmentOptions.Left);
        title.characterSpacing = 8f;
        var subtitle = Text(canvas, "Subtitle", "", 6.5f, FontStyles.Normal, new Vector2(0.07f, 0.65f), new Vector2(0.93f, 0.76f), sand, TextAlignmentOptions.Left);
        subtitle.characterSpacing = 3f;
        var body = Text(canvas, "Body", "", 7f, FontStyles.Normal, new Vector2(0.07f, 0.07f), new Vector2(0.93f, 0.62f), ink, TextAlignmentOptions.TopLeft);
        body.lineSpacing = 4f;
        body.enableAutoSizing = true;
        body.fontSizeMin = 6f;
        body.fontSizeMax = 7f;
        var card = canvas.gameObject.AddComponent<IngredientCard>();
        Set(card, "m_Ingredient", ingredient);
        Set(card, "m_Title", title);
        Set(card, "m_Subtitle", subtitle);
        Set(card, "m_Body", body);
        return card;
    }

    /// <summary>
    /// The naseberry's look-around card (2026-12-21): the same card component as a follow-up, body only, fixed in front of
    /// the standing spot, above the tray and the bottle (they lie lower, about 0.9 m ahead), a little left, facing the eyes
    /// of a visitor standing there (1.6 m). Larger than the held cards (42 x 11 cm, 12-14 pt): it is read from about 1 m
    /// (30 x 8 cm at 9-11 pt read too small in the Editor stills).
    /// </summary>
    static IngredientCard AddFollowUpCard(string name, Transform group, BaseIngredient[] parts)
    {
        var at = new Vector3(-0.05f, 1.47f, 0.95f);
        var facing = Quaternion.LookRotation(at - new Vector3(0f, 1.6f, 0f), Vector3.up);
        var canvas = WorldCanvas(name, group, new Vector2(420f, 110f), at, facing, false);
        Object.DestroyImmediate(canvas.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>());
        var fade = canvas.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 0f;
        fade.interactable = false;
        fade.blocksRaycasts = false;
        canvas.GetComponent<Canvas>().enabled = false;
        // Darker than the other cards: it hangs in front of the sunlit plants (2026-12-23).
        Panel(canvas, new Color(0.07f, 0.055f, 0.045f, 0.86f));
        var body = Text(canvas, "Body", "", 14f, FontStyles.Normal, new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.88f), new Color(0.97f, 0.93f, 0.86f), TextAlignmentOptions.Left);
        body.lineSpacing = 4f;
        body.enableAutoSizing = true;
        body.fontSizeMin = 12f;
        body.fontSizeMax = 14f;
        var card = canvas.gameObject.AddComponent<IngredientCard>();
        Set(card, "m_Kind", (int)IngredientCard.CardKind.FollowUp);
        Set(card, "m_Ingredient", parts[0]);
        Set(card, "m_Watch", parts);
        Set(card, "m_Body", body);
        Set(card, "m_FadeSeconds", 0.5f);
        return card;
    }

    static GameObject AddCedar(Transform baseGroup, Mesh mesh, Material material) =>
        AddIngredient("Cedar", "Cedar", 2, s_Cedar, baseGroup, mesh, material);

    /// <summary>
    /// One picked-up ingredient cut out of its tone's still life (the cedar; the naseberry halves, 2026-12-21): its own object
    /// at its place on the tray, a closed-hand grab on the Default layer, a sound source for its response, its card.
    /// </summary>
    static GameObject AddIngredient(string objectName, string ingredientName, int layer, StillLifePart part, Transform group, Mesh mesh, Material material, int partCount = 1)
    {
        // SaveMesh writes into the existing asset on a rerun and destroys the mesh passed in: use what it returns.
        mesh = SaveMesh(mesh);
        var cedar = Part(objectName, group, mesh, material, Vector3.zero, isStatic: false);
        cedar.transform.localPosition = part.Position;
        cedar.transform.localRotation = part.Rotation;
        cedar.transform.localScale = Vector3.one * part.Scale;
        MakeIngredient(cedar, group, mesh.bounds, ingredientName, layer, partCount);
        return cedar;
    }

    /// <summary>
    /// Makes <paramref name="cedar"/> a picked-up ingredient: a solid box round <paramref name="bounds"/> (its own space),
    /// a kinematic closed-hand grab on the Default layer, a sound source, <see cref="BaseIngredient"/> and its card.
    /// </summary>
    static BaseIngredient MakeIngredient(GameObject cedar, Transform group, Bounds bounds, string ingredientName, int layer, int partCount = 1, Renderer glow = null,
                                         float haloSize = 0f)
    {
        // Exactly as big as the item (Phase 6.1), so the fingers rest on it; the hands' 10 cm reach finds even a flat branch.
        var box = cedar.AddComponent<BoxCollider>();
        box.center = bounds.center;
        box.size = bounds.size;
        var body = cedar.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        var grab = cedar.AddComponent<XRGrabInteractable>();
        // Default only, which both hands reach; not the bottle's layer, which the sockets (table, rock) accept.
        grab.interactionLayers = 1 << k_DefaultLayer;
        grab.colliders.Clear();
        grab.colliders.Add(box);
        // As the test paper: kinematic and instantaneous, held where the fingers closed on it.
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.throwOnDetach = false;
        grab.useDynamicAttach = true;
        grab.matchAttachPosition = true;
        grab.matchAttachRotation = true;
        grab.snapToColliderVolume = true;
        cedar.AddComponent<ClosedHandGrip>();
        // The response's one tone sounds from the branch, like the bottle's sounds from the bottle.
        var audio = cedar.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.loop = false;
        audio.spatialBlend = 1f;
        audio.minDistance = 0.3f;
        audio.maxDistance = 6f;
        var ingredient = cedar.AddComponent<BaseIngredient>();
        Set(ingredient, "m_IngredientName", ingredientName);
        Set(ingredient, "m_Layer", layer);
        Set(ingredient, "m_PartCount", partCount);
        Set(ingredient, "m_Audio", audio);
        if (glow != null)
            Set(ingredient, "m_GlowRenderer", glow);
        if (haloSize > 0f)
            Set(ingredient, "m_GlowHalo", AddHintHalo(cedar.transform, glow != null ? glow : cedar.GetComponent<Renderer>(), haloSize));
        AddIngredientCard(group, ingredient);
        return ingredient;
    }

    [MenuItem(k_Menu + "5e Fit Item Boxes (all worlds)", priority = 57)]
    public static void FitItemBoxes()
    {
        var registry = LoadRegistry();
        foreach (var path in registry.worlds.Select(w => w.scenePath).Append(TemplateWorldPath).Distinct().Where(System.IO.File.Exists))
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
            var changed = All<BaseIngredient>().Where(i => FitItemBox(i.gameObject)).Select(i => i.name).ToList();
            foreach (var strip in All<TestPaper>())
            {
                var box = strip.GetComponent<BoxCollider>();
                var paper = strip.transform.Find("Paper").localScale;
                if (box.size == paper)
                    continue;
                box.size = paper;
                EditorUtility.SetDirty(box);
                changed.Add(strip.name);
            }

            if (changed.Count > 0)
                SaveScene(scene);
            Note($"Item boxes {scene.name}", changed.Count > 0 ? "set" : "already set", changed.Count > 0 ? string.Join(", ", changed) : "every box is as big as its item");
        }

        Summary("Item boxes");
    }

    /// <summary>The size of an item in its own space: its mesh, with <paramref name="part"/> (a child in its place) if it has one.</summary>
    static Bounds ItemBounds(GameObject item, GameObject part = null)
    {
        var bounds = item.GetComponent<MeshFilter>().sharedMesh.bounds;
        if (part != null)
            bounds.Encapsulate(part.GetComponent<MeshFilter>().sharedMesh.bounds);
        return bounds;
    }

    /// <summary>
    /// Makes an ingredient's box exactly as big as the item (Phase 6.1), and for one that opens as big as the closed and the
    /// open one. True if that changed anything.
    /// </summary>
    static bool FitItemBox(GameObject item)
    {
        var box = item.GetComponent<BoxCollider>();
        var closed = ItemBounds(item);
        var changed = false;
        if (item.TryGetComponent<IngredientBloom>(out var bloom))
        {
            var wired = new SerializedObject(bloom);
            GameObject Shown(string field) => ((Renderer)wired.FindProperty(field).objectReferenceValue).gameObject;
            closed = ItemBounds(item, Shown("m_Bud"));
            wired.FindProperty("m_Box").objectReferenceValue = box;
            wired.FindProperty("m_ClosedBox").boundsValue = closed;
            wired.FindProperty("m_OpenBox").boundsValue = ItemBounds(item, Shown("m_Open"));
            changed = wired.ApplyModifiedPropertiesWithoutUndo();
        }

        if (box.center == closed.center && box.size == closed.size)
            return changed;
        box.center = closed.center;
        box.size = closed.size;
        EditorUtility.SetDirty(box);
        return true;
    }

    /// <summary>
    /// A hint halo (Perfume/HintHalo, 2026-12-21) round <paramref name="target"/>: one quad, <paramref name="size"/>
    /// metres wide, at the middle of the target's bounds; it faces the eye by itself. Off until the hint glows; its colour
    /// is the ingredient's response's haloColor (profile), its strength the glow's. Shared by every world's ingredients.
    /// </summary>
    static Renderer AddHintHalo(Transform parent, Renderer target, float size)
    {
        var quad = new Mesh { name = "Perfume_HintHalo_Quad" };
        quad.SetVertices(new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) });
        quad.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) });
        quad.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
        // Bounds big enough for any turn towards the eye (the shader moves the corners).
        quad.bounds = new Bounds(Vector3.zero, Vector3.one * 1.5f);
        // It shows and dissolves with the object it surrounds: the same reveal group (one material per group).
        var group = target != null && target.sharedMaterial != null && target.sharedMaterial.HasProperty("_Group")
            ? Mathf.RoundToInt(target.sharedMaterial.GetFloat("_Group")) : GroupWorld;
        var material = new Material(Shader.Find("Perfume/HintHalo")) { name = $"M_HintHalo_G{group}" };
        material.SetFloat("_Group", group);
        material = SaveAsset(material, $"{k_Materials}/M_HintHalo_G{group}.mat");
        var centre = target != null ? target.transform.InverseTransformPoint(target.bounds.center) : Vector3.zero;
        var go = Part("Hint Halo", target != null ? target.transform : parent, SaveMesh(quad), material, centre, isStatic: false);
        go.transform.localScale = Vector3.one * size / Mathf.Max(1e-4f, (target != null ? target.transform : parent).lossyScale.x);
        var renderer = go.GetComponent<Renderer>();
        renderer.enabled = false;
        return renderer;
    }
}
