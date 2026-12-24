using System.Collections.Generic;
using System.Linq;
using Perfume;
using TMPro;
using UnityEditor;
using UnityEngine;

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

    // Where each model lies in its tone's still life (model file name), noted while the mesh is put together.
    static readonly Dictionary<string, StillLifePart> s_StillLifeParts = new Dictionary<string, StillLifePart>();

    // What becomes its own object in each tone, besides the magnolia: model, object, ingredient (the name in the profile's
    // responses and the session file), and how many objects the ingredient has. All others stay part of the still life.
    static readonly (string model, string name, string ingredient, int parts)[][] s_StillLifeItems =
    {
        new[]
        {
            ("StillLife_AmbrettePods.fbx", "Ambrette", "Ambrette", 1),
            (k_NaseberryModelA, "Naseberry A", "Naseberry", 2),
            (k_NaseberryModelB, "Naseberry B", "Naseberry", 2),
        },
        new[]
        {
            ("StillLife_Sandalwood.fbx", "Sandalwood", "Sandalwood", 1),
            (k_VioletsModel, "Violet", "Violet", 1),
        },
        new[]
        {
            ("StillLife_Vetiver.fbx", "Vetiver", "Vetiver", 1),
            (k_CedarModel, "Cedar", "Cedar", 1),
            (k_MuskModel, "Musk", "Musk", 1),
        },
    };

    const string k_MuskModel = "StillLife_MuskDish.fbx";
    const string k_VioletsModel = "StillLife_Violets.fbx";

    const string k_MagnoliaModel = "StillLife_Magnolia.fbx";
    const string k_MagnoliaStemModel = "StillLife_Magnolia_Stem.fbx";
    const string k_MagnoliaOpenModel = "StillLife_Magnolia_Open.fbx";
    const string k_MagnoliaFoldedModel = "StillLife_Magnolia_Bud.fbx";
    const string k_MagnoliaBudModel = "StillLife_Magnolia_BudPetals.fbx";

    /// <summary>
    /// The midday magnolia (2026-12-21): cut out of the baked still life as its stem (branch and leaves) and its open
    /// flower; the closed bud is a shape of its own (Tools/Blender/build_magnolia_closed_bud.py). The folded flower
    /// (build_magnolia_bud.py: the open flower's vertices, each petal turned shut) is only the pose the petals open from, and
    /// lies inside the bud. The stem is the object; the bud and the open flower are its children, the bud shown, the open
    /// flower hidden until it blooms.
    /// </summary>
    static GameObject AddMagnolia(Transform group, Mesh stem, Mesh open, Texture albedo, Texture normals)
    {
        var foldedFilter = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_StillLife}/{k_MagnoliaFoldedModel}").GetComponentsInChildren<MeshFilter>(true).Single();
        var folded = Object.Instantiate(open);
        Debug.Assert(foldedFilter.sharedMesh.vertexCount == open.vertexCount, "the folded flower has the open flower's vertices");
        folded.SetVertices(foldedFilter.sharedMesh.vertices.Select(v => foldedFilter.transform.localToWorldMatrix.MultiplyPoint3x4(v)).ToList());
        var seat = FoldInside(folded, open);
        var bud = MagnoliaBudMesh(open, seat);

        // Its own material, as the cedar's: the bud's glow and the bloom's fade go on copies of it.
        var material = DesertMaterial("M_Mojave_Magnolia", GroupOnlyTop + 1, albedo, normals: normals);
        material.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(material);
        var magnolia = Part("Magnolia", group, SaveMesh(stem), material, Vector3.zero, isStatic: false);
        magnolia.transform.localPosition = s_StillLifeParts[k_MagnoliaStemModel].Position;
        magnolia.transform.localRotation = s_StillLifeParts[k_MagnoliaStemModel].Rotation;
        magnolia.transform.localScale = Vector3.one * s_StillLifeParts[k_MagnoliaStemModel].Scale;
        var budMaterial = DesertMaterial("M_Mojave_MagnoliaBud", GroupOnlyTop + 1, albedo, normals: normals);
        var budPart = Part("Bud", magnolia.transform, SaveMesh(bud), budMaterial, Vector3.zero, isStatic: false);
        var openPart = Part("Open Flower", magnolia.transform, SaveMesh(open), material, Vector3.zero, isStatic: false);
        openPart.SetActive(false);

        // The bud's hint: its glow and, so it reads from the standing spot, a soft halo 20 cm wide breathing with it.
        var ingredient = MakeIngredient(magnolia, group, "Magnolia", 1, glow: budPart.GetComponent<Renderer>(), haloSize: 0.2f);

        // The bloom: the bud dissolves away and the open flower in (Perfume/Desert _BLOOM, on this material only), growing
        // from its centre, where a faint gold light rises. The centre: the middle of the open flower's vertices (its petals
        // spread evenly round it), in the object's space.
        material.EnableKeyword("_BLOOM");
        material.SetFloat("_UseBloom", 1f);
        material.SetFloat("_Fade", 0f);
        material.SetFloat("_FadeIn", 0f);
        material.SetFloat("_FadeScale", 60f);
        // In the midday sun: petals with folds and shading, never brighter than 91 % of white on the screen.
        material.SetFloat("_PetalShade", 0.8f);
        material.SetFloat("_Brightest", 0.8f);
        material.SetFloat("_BumpScale", 1.5f);
        var openVertices = openPart.GetComponent<MeshFilter>().sharedMesh.vertices;
        var centre = openVertices.Aggregate(Vector3.zero, (s, v) => s + v) / openVertices.Length;
        centre = new Vector3((float)System.Math.Round(centre.x, 4), (float)System.Math.Round(centre.y, 4), (float)System.Math.Round(centre.z, 4));
        material.SetVector("_GlowCentre", new Vector4(centre.x, centre.y, centre.z, 0.035f));
        material.SetColor("_BloomGlow", Color.black);
        EditorUtility.SetDirty(material);
        // The closed bud: the same, a little creamier than the open petals, and with less of their relief on its smooth sides.
        budMaterial.CopyPropertiesFromMaterial(material);
        budMaterial.SetColor("_BaseColor", new Color(1f, 0.955f, 0.86f));
        budMaterial.SetFloat("_PetalShade", 0.88f);
        budMaterial.SetFloat("_BumpScale", 0.8f);
        EditorUtility.SetDirty(budMaterial);
        var bloom = magnolia.AddComponent<IngredientBloom>();
        Set(bloom, "m_Ingredient", ingredient);
        Set(bloom, "m_Bud", budPart.GetComponent<Renderer>());
        Set(bloom, "m_Open", openPart.GetComponent<Renderer>());
        // A closed hand takes it by the branch and the bud, once open by the branch and the open flower.
        FitItemBoxes(new[] { magnolia });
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
        // out with the inner ring; the cone does not move. The bud stays
        // while the outer petals leave it and fades from 0.9 to 2 s, its glow with it, as the middle ones come out: it hides
        // the folded ones inside, which look grey and angular.
        Set(bloom, "m_Mode", (int)IngredientBloom.BloomMode.PetalSplit);
        Set(bloom, "m_BudStaysSeconds", 0.9f);
        Set(bloom, "m_BudFadeSeconds", 1.1f);
        Set(bloom, "m_BudOverScale", 1.01f);
        Set(bloom, "m_GoldFrom", 0.43f);
        var starts = new[] { 0f, 0.06f, 0.12f, 0.22f, 0.28f, 0.34f, 0.43f, 0.49f, 0.55f };
        var specs = starts.Select((start, i) => new BloomPieceSpec($"StillLife_Magnolia_Petal_{i + 1}.fbx", $"Petal {i + 1}", start, 0.45f)).ToList();
        specs.Add(new BloomPieceSpec("StillLife_Magnolia_Stamens.fbx", "Stamens", 0.43f, 0.57f));
        specs.Add(new BloomPieceSpec("StillLife_Magnolia_Centre.fbx", "Centre", 0f, 1f));
        var pieces = AddBloomPieces(magnolia, bloom, openPart.GetComponent<MeshFilter>().sharedMesh, folded,
                                    material, k_StillLife, "Mojave_Magnolia", specs);
        Object.DestroyImmediate(folded);
        Note("Magnolia petals", "set", pieces);
        return magnolia;
    }

    /// <summary>Makes the folded petals smaller towards their foot, so they lie inside the closed bud. Returns which points do not fold: the centre, with the seat on the stalk.</summary>
    static bool[] FoldInside(Mesh folded, Mesh open)
    {
        const float size = 0.9f;
        Vector3[] closed = folded.vertices, opened = open.vertices;
        var moves = closed.Select((v, i) => (v - opened[i]).sqrMagnitude > 1e-10f).ToArray();
        var foot = Vector3.zero;
        for (var i = 0; i < closed.Length; i++)
            foot += moves[i] ? Vector3.zero : closed[i];
        foot /= moves.Count(m => !m);
        folded.SetVertices(closed.Select((v, i) => moves[i] ? foot + (v - foot) * size : v).ToList());
        return moves.Select(m => !m).ToArray();
    }

    /// <summary>
    /// The closed bud in the magnolia's own space. Its light: the sun and sky that the open flower's petals get from the
    /// bake, dimmed by how much sky each point sees between the petals (the model's vertex colour).
    /// The open flower's <paramref name="seat"/> on the stalk belongs to it too.
    /// </summary>
    static Mesh MagnoliaBudMesh(Mesh open, bool[] seat)
    {
        var filter = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_StillLife}/{k_MagnoliaBudModel}").GetComponentsInChildren<MeshFilter>(true).Single();
        var shape = filter.sharedMesh;
        var toItem = filter.transform.localToWorldMatrix;
        var turn = toItem.inverse.transpose;
        var bud = new Mesh { name = "Mojave_Magnolia_Bud" };
        var own = Enumerable.Range(0, seat.Length).Where(i => seat[i]).ToArray();
        var place = own.Select((v, i) => (v, i)).ToDictionary(p => p.v, p => p.i + shape.vertexCount);
        Vector3[] openPoints = open.vertices, openNormals = open.normals;
        var openUVs = open.uv;
        var openTriangles = open.triangles;
        bud.SetVertices(shape.vertices.Select(v => toItem.MultiplyPoint3x4(v)).Concat(own.Select(i => openPoints[i])).ToList());
        bud.SetNormals(shape.normals.Select(n => turn.MultiplyVector(n).normalized).Concat(own.Select(i => openNormals[i])).ToList());
        bud.SetUVs(0, shape.uv.Concat(own.Select(i => openUVs[i])).ToArray());
        bud.SetTriangles(shape.triangles.Concat(Enumerable.Range(0, openTriangles.Length).Where(t => seat[openTriangles[t / 3 * 3]]).Select(t => place[openTriangles[t]])).ToArray(), 0);
        bud.RecalculateTangents();
        // The brighter half of the open flower's points: the others lie in its own folds.
        var baked = open.colors;
        float Bright(System.Func<Color, float> channel) => baked.Select(channel).OrderByDescending(v => v).Take(baked.Length / 2).Average();
        var light = new Color(Bright(c => c.r), Bright(c => c.g), Bright(c => c.b), Bright(c => c.a));
        bud.SetColors(shape.colors.Select(c =>
        {
            var sky = Mathf.Lerp(0.35f, 1f, c.r);
            return new Color(light.r * sky, light.g * sky, light.b * sky, light.a * sky);
        }).Concat(own.Select(i => baked[i])).ToList());
        bud.RecalculateBounds();
        return bud;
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

    /// <summary>
    /// The card beside an ingredient while it is held (<see cref="IngredientCard"/>): 19 x 12.5 cm, a dark board with three
    /// blocks of Jost to read at the 0.4 to 0.6 m a held branch is from the eyes (body 9 mm, title 14 mm; Phase 6.3: 7 mm on
    /// a thinner board was hard to read against the desert). The words come from the profile while the visit runs, so they
    /// are left empty here. Not interactive: no raycaster. Sits in the ingredient's spawn group, not under the
    /// ingredient, because it turns to the visitor on its own.
    /// </summary>
    static IngredientCard AddIngredientCard(Transform group, BaseIngredient ingredient)
    {
        var canvas = WorldCanvas($"{ingredient.name} Card", group, new Vector2(190f, 125f), ingredient.transform.position + Vector3.up * 0.12f, Quaternion.identity, false);
        Object.DestroyImmediate(canvas.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>());
        var group2 = canvas.gameObject.AddComponent<CanvasGroup>();
        group2.alpha = 0f;
        group2.interactable = false;
        group2.blocksRaycasts = false;
        canvas.GetComponent<Canvas>().enabled = false;
        Panel(canvas, s_CardBoard);
        var ink = new Color(0.97f, 0.93f, 0.86f);
        var sand = new Color(0.9f, 0.76f, 0.56f);
        var title = Text(canvas, "Title", "", 14f, FontStyles.Normal, new Vector2(0.07f, 0.79f), new Vector2(0.93f, 0.96f), ink, TextAlignmentOptions.Left);
        title.characterSpacing = 8f;
        var subtitle = Text(canvas, "Subtitle", "", 9f, FontStyles.Normal, new Vector2(0.07f, 0.67f), new Vector2(0.93f, 0.79f), sand, TextAlignmentOptions.Left);
        subtitle.characterSpacing = 3f;
        var body = Text(canvas, "Body", "", 9f, FontStyles.Normal, new Vector2(0.07f, 0.05f), new Vector2(0.93f, 0.65f), ink, TextAlignmentOptions.TopLeft);
        body.lineSpacing = 4f;
        var card = canvas.gameObject.AddComponent<IngredientCard>();
        Set(card, "m_Ingredient", ingredient);
        Set(card, "m_Title", title);
        Set(card, "m_Subtitle", subtitle);
        Set(card, "m_Body", body);
        Set(card, "m_Lift", 0.13f);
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
        Panel(canvas, s_CardBoard);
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

    /// <summary>
    /// Cuts <paramref name="items"/> (model file, object name) out of a tone's still life, each as a mesh of its own. The last
    /// one in the mesh goes first, so the runs of the others stay where they were noted.
    /// </summary>
    static Dictionary<string, Mesh> CutOut(ref Mesh still, IEnumerable<(string model, string name)> items)
    {
        var pieces = new Dictionary<string, Mesh>();
        foreach (var (model, name) in items.OrderByDescending(i => s_StillLifeParts[i.model].FirstVertex))
            pieces[model] = SplitOff(still, s_StillLifeParts[model], $"Mojave_{name.Replace(' ', '_')}", out still);
        return pieces;
    }

    /// <summary>
    /// One picked-up ingredient cut out of its tone's still life (the cedar, the naseberry halves; all since Phase 6.2): its own object
    /// at its place on the tray, a closed-hand grab on the Default layer, a sound source for its response, its card.
    /// </summary>
    static GameObject AddIngredient(string objectName, string ingredientName, int layer, StillLifePart part, Transform group, Mesh mesh, Material material, int partCount = 1)
    {
        // SaveMesh writes into the existing asset on a rerun and destroys the mesh passed in: use what it returns.
        mesh = SaveMesh(mesh);
        var item = Part(objectName, group, mesh, material, Vector3.zero, isStatic: false);
        item.transform.localPosition = part.Position;
        item.transform.localRotation = part.Rotation;
        item.transform.localScale = Vector3.one * part.Scale;
        MakeIngredient(item, group, ingredientName, layer, partCount);
        return item;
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
        // Behind the object it surrounds, so the object's own shape stays clear.
        material.SetFloat("_TowardsEye", -0.05f);
        material = SaveAsset(material, $"{k_Materials}/M_HintHalo_G{group}.mat");
        var centre = target != null ? target.transform.InverseTransformPoint(target.bounds.center) : Vector3.zero;
        var go = Part("Hint Halo", target != null ? target.transform : parent, SaveMesh(quad), material, centre, isStatic: false);
        go.transform.localScale = Vector3.one * size / Mathf.Max(1e-4f, (target != null ? target.transform : parent).lossyScale.x);
        var renderer = go.GetComponent<Renderer>();
        renderer.enabled = false;
        return renderer;
    }
}
