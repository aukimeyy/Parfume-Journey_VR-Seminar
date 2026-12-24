using System.Collections.Generic;
using System.IO;
using System.Linq;
using Perfume;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Phase 6.2: every ingredient can be picked up, in the boutique and in every world, through one builder step
/// (<see cref="MakeIngredient"/>) and the profile's data. An item's grab boxes follow its shape: a few boxes, together
/// exactly as big as the item, so a branching item leaves the space between its branches to its neighbours.
/// </summary>
public static partial class PerfumeSetup
{
    // The most boxes one item gets for its shape, and in all where it nearly touches a neighbour; the share of the item's one
    // big box a split must save to be worth it; and the metres left free between the boxes of two neighbours.
    const int k_MostItemBoxes = 8, k_MostBoxesNearNeighbour = 12;
    const float k_LeastBoxGain = 0.02f;
    const float k_BoxGap = 0.0005f;

    /// <summary>
    /// Makes <paramref name="item"/> a picked-up ingredient: boxes in its shape, a kinematic closed-hand grab on the Default
    /// layer and <see cref="BaseIngredient"/>. In a world (<paramref name="group"/>, its tone's spawn group) also a sound
    /// source and its card; on the boutique table (no group) neither.
    /// </summary>
    static BaseIngredient MakeIngredient(GameObject item, Transform group, string ingredientName, int layer, int partCount = 1, Renderer glow = null, float haloSize = 0f)
    {
        var body = item.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        var grab = item.AddComponent<XRGrabInteractable>();
        // Default only, which both hands reach; not the bottle's layer, which the sockets (table, rock) accept.
        grab.interactionLayers = 1 << k_DefaultLayer;
        // As the test paper: kinematic and instantaneous, held where the fingers closed on it.
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.throwOnDetach = false;
        grab.useDynamicAttach = true;
        grab.matchAttachPosition = true;
        grab.matchAttachRotation = true;
        grab.snapToColliderVolume = true;
        FitItemBoxes(new[] { item });
        item.AddComponent<ClosedHandGrip>();
        var ingredient = item.AddComponent<BaseIngredient>();
        Set(ingredient, "m_IngredientName", ingredientName);
        Set(ingredient, "m_Layer", layer);
        Set(ingredient, "m_PartCount", partCount);
        if (group == null)
        {
            Set(ingredient, "m_InBoutique", true);
            return ingredient;
        }

        // The response's one tone sounds from the branch, like the bottle's sounds from the bottle.
        var audio = item.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.loop = false;
        audio.spatialBlend = 1f;
        audio.minDistance = 0.3f;
        audio.maxDistance = 6f;
        Set(ingredient, "m_Audio", audio);
        if (glow != null)
            Set(ingredient, "m_GlowRenderer", glow);
        if (haloSize > 0f)
            Set(ingredient, "m_GlowHalo", AddHintHalo(item.transform, glow != null ? glow : item.GetComponent<Renderer>(), haloSize));
        AddIngredientCard(group, ingredient);
        return ingredient;
    }

    // ------------------------------------------------------------------ The boutique table

    [MenuItem(k_Menu + "6j Ingredients on the Table Can Be Picked Up", priority = 60)]
    public static void MakeTableIngredients()
    {
        var scene = OpenScene(ScenePath);
        foreach (var slot in All<ShowroomSlot>().Where(s => s.Profile != null))
        {
            var parts = new SerializedObject(slot).FindProperty("m_Parts");
            var coasters = Enumerable.Range(0, parts.arraySize).Select(i => parts.GetArrayElementAtIndex(i).objectReferenceValue as GameObject).Where(p => p != null).ToList();
            foreach (var display in slot.Profile.ingredients)
            {
                var coaster = coasters.FirstOrDefault(c => c.name == $"Coaster {display.name}");
                if (coaster != null && coaster.transform.childCount > 0)
                    MakeTableIngredient(coaster.transform.GetChild(0).gameObject, display);
            }
        }

        SaveScene(scene);
        Note("Table ingredients", "set", string.Join(", ", All<BaseIngredient>().Select(i => i.IngredientName)));
        Summary("Table ingredients");
    }

    /// <summary>
    /// A coaster's ingredient from the desert's still life: the same models, turned to the visitor as they lie on the tray
    /// (stilllife_layout.json), around the middle of their footprint, and by <paramref name="turn"/> degrees more. The front is +Z, as BuildCoasters expects.
    /// </summary>
    static GameObject BuildTablePrefab(string prefabPath, float turn, string[] models)
    {
        var layout = JsonUtility.FromJson<StillLifeLayout>(File.ReadAllText($"{k_StillLife}/stilllife_layout.json"));
        var places = layout.tones.dawn.Concat(layout.tones.midday).Concat(layout.tones.sunset).ToArray();
        var material = DissolveMaterial("M_Table_StillLife", Color.white, 0.2f, GroupEntrance, map: MojaveTexture("T_StillLife_Albedo", size: 2048), twoSided: true);
        var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
        foreach (var model in models)
        {
            var place = places.Single(p => p.model == model);
            var item = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{k_StillLife}/{model}"), root.transform);
            item.name = Path.GetFileNameWithoutExtension(model);
            // On the tray an item's front looks at the visitor, who stands at the origin.
            var toFront = Quaternion.Euler(0f, 180f + turn - Mathf.Atan2(place.position[0], place.position[2]) * Mathf.Rad2Deg, 0f);
            item.transform.localPosition = toFront * new Vector3(place.position[0], place.position[1], place.position[2]);
            item.transform.localRotation = toFront * new Quaternion(place.quaternion[0], place.quaternion[1], place.quaternion[2], place.quaternion[3]) * item.transform.localRotation;
            foreach (var renderer in item.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        var points = root.GetComponentsInChildren<MeshFilter>(true).SelectMany(f => f.sharedMesh.vertices.Select(f.transform.TransformPoint)).ToArray();
        Vector3 low = points.Aggregate(Vector3.Min), high = points.Aggregate(Vector3.Max);
        var foot = new Vector3((low.x + high.x) / 2f, low.y, (low.z + high.z) / 2f);
        foreach (Transform item in root.transform)
            item.localPosition -= foot;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        Note($"Prefab {Path.GetFileNameWithoutExtension(prefabPath)}", "set", string.Join(", ", models));
        return prefab;
    }

    /// <summary>The ingredient on a coaster can be picked up and floats back to it. Safe to run again: then only its boxes are fitted.</summary>
    static void MakeTableIngredient(GameObject model, IngredientDisplay display)
    {
        if (!model.TryGetComponent<BaseIngredient>(out var ingredient))
            ingredient = MakeIngredient(model, null, display.LogName, 0);
        FitItemBoxes(new[] { model });
        Set(ingredient, "m_IngredientName", display.LogName);
    }

    // ------------------------------------------------------------------ Any world

    [MenuItem(k_Menu + "5f Make Ingredients Movable (open world scene)", priority = 57)]
    static void MakeWorldIngredientsMenu()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var rig = All<WorldRig>().FirstOrDefault();
        var profile = AssetDatabase.FindAssets("t:PerfumeProfile").Select(g => AssetDatabase.LoadAssetAtPath<PerfumeProfile>(AssetDatabase.GUIDToAssetPath(g)))
            .FirstOrDefault(p => p.worldScenePath == scene.path);
        if (rig == null || profile == null)
        {
            Debug.LogError("[Perfume] Open your world scene first; its path must be the World Scene Path of your perfume's profile.");
            return;
        }

        var made = MakeWorldIngredients(rig, profile);
        SaveScene(scene);
        Note($"Ingredients of {scene.name}", "set", made.Count > 0 ? string.Join(", ", made) : "no new ones");
        Summary("World ingredients");
    }

    /// <summary>
    /// Makes every object in a spawn group movable that is named after one of the profile's Ingredient Responses, e.g.
    /// "Rose", or "Fig A" and "Fig B" for an ingredient of two pieces. Its tone is its group's. Returns the new ones; safe to
    /// run again: those that are movable already get their tone, number of pieces and boxes brought up to date.
    /// </summary>
    public static List<string> MakeWorldIngredients(WorldRig rig, PerfumeProfile profile)
    {
        var made = new List<string>();
        foreach (var name in profile.ingredientResponses.Select(r => r.name).Where(n => n.Length > 0))
        {
            for (var layer = 0; layer < 3; layer++)
            {
                var group = rig.SpawnGroup(layer);
                if (group == null)
                    continue;
                var items = group.Cast<Transform>().Where(t => t.GetComponentInChildren<MeshFilter>(true) != null)
                    .Where(t => t.name == name || t.name.Length == name.Length + 2 && t.name.StartsWith(name + " ")).Select(t => t.gameObject).ToList();
                foreach (var item in items)
                {
                    if (item.TryGetComponent<BaseIngredient>(out var ingredient))
                    {
                        // Moved to another tone, or a second piece was added since.
                        Set(ingredient, "m_Layer", layer);
                        Set(ingredient, "m_PartCount", items.Count);
                        foreach (var card in rig.GetComponentsInChildren<IngredientCard>(true))
                            if (new SerializedObject(card).FindProperty("m_Ingredient").objectReferenceValue == ingredient)
                                card.transform.SetParent(group, true);
                        continue;
                    }

                    foreach (var old in item.GetComponentsInChildren<Collider>(true))
                        Object.DestroyImmediate(old);
                    foreach (var part in item.GetComponentsInChildren<Transform>(true))
                        GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
                    MakeIngredient(item, group, name, layer, items.Count, item.GetComponentInChildren<Renderer>(true));
                    made.Add(item.name);
                }
            }
        }

        for (var layer = 0; layer < 3; layer++)
            FitGroupBoxes(rig.SpawnGroup(layer));
        return made;
    }

    // ------------------------------------------------------------------ Grab boxes

    [MenuItem(k_Menu + "5e Fit Item Boxes (all worlds)", priority = 57)]
    public static void FitItemBoxes()
    {
        var registry = LoadRegistry();
        foreach (var path in registry.worlds.Select(w => w.scenePath).Append(TemplateWorldPath).Distinct().Where(File.Exists))
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var changed = All<WorldRig>().SelectMany(rig => Enumerable.Range(0, 3).Select(rig.SpawnGroup)).SelectMany(FitGroupBoxes).ToList();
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

    /// <summary>Fits the boxes of all ingredients of one tone, which lie side by side. Returns the names of those that changed.</summary>
    static List<string> FitGroupBoxes(Transform group) =>
        group == null ? new List<string>() : FitItemBoxes(group.GetComponentsInChildren<BaseIngredient>(true).Select(i => i.gameObject).ToArray());

    /// <summary>
    /// Gives ingredients that lie side by side their grab boxes: each in its own shape (<see cref="ItemShape"/>), none
    /// reaching into another's. Returns the names of those that changed.
    /// </summary>
    static List<string> FitItemBoxes(GameObject[] items)
    {
        var shapes = items.Select(item => item.TryGetComponent<IngredientBloom>(out var bloom)
            ? new ItemShape(item, item.GetComponent<MeshFilter>(), BloomPart(bloom, "m_Bud"))
            : new ItemShape(item)).ToArray();
        ItemShape.KeepApart(shapes);
        return items.Where((item, i) => WriteBoxes(item, shapes[i].Boxes)).Select(item => item.name).ToList();
    }

    static MeshFilter BloomPart(IngredientBloom bloom, string field) =>
        ((Renderer)new SerializedObject(bloom).FindProperty(field).objectReferenceValue).GetComponent<MeshFilter>();

    /// <summary>
    /// Writes an ingredient's boxes; one that opens (the magnolia) keeps two sets, closed and open, and uses as many boxes
    /// for both. True if that changed anything.
    /// </summary>
    static bool WriteBoxes(GameObject item, List<Bounds> closed)
    {
        if (!item.TryGetComponent<IngredientBloom>(out var bloom))
            return SetBoxes(item, closed);

        var wired = new SerializedObject(bloom);
        var open = new ItemShape(item, item.GetComponent<MeshFilter>(), BloomPart(bloom, "m_Open")).Boxes;
        while (closed.Count < open.Count)
            closed.Add(closed[closed.Count - 1]);
        while (open.Count < closed.Count)
            open.Add(open[open.Count - 1]);
        var changed = SetBoxes(item, closed);

        void Write(string field, List<Bounds> boxes)
        {
            var list = wired.FindProperty(field);
            list.arraySize = boxes.Count;
            for (var i = 0; i < boxes.Count; i++)
                list.GetArrayElementAtIndex(i).boundsValue = boxes[i];
        }

        Write("m_ClosedBoxes", closed);
        Write("m_OpenBoxes", open);
        var colliders = item.GetComponents<BoxCollider>();
        var wires = wired.FindProperty("m_Boxes");
        wires.arraySize = colliders.Length;
        for (var i = 0; i < colliders.Length; i++)
            wires.GetArrayElementAtIndex(i).objectReferenceValue = colliders[i];
        return wired.ApplyModifiedPropertiesWithoutUndo() || changed;
    }

    static bool SetBoxes(GameObject item, List<Bounds> boxes)
    {
        var have = item.GetComponents<BoxCollider>();
        if (have.Length == boxes.Count && have.Zip(boxes, (c, b) => c.center == b.center && c.size == b.size && c.excludeLayers == ~0).All(same => same))
            return false;
        foreach (var extra in have.Skip(boxes.Count))
            Object.DestroyImmediate(extra);
        var grab = item.GetComponent<XRGrabInteractable>();
        grab.colliders.Clear();
        for (var i = 0; i < boxes.Count; i++)
        {
            var box = i < have.Length ? have[i] : item.AddComponent<BoxCollider>();
            box.center = boxes[i].center;
            box.size = boxes[i].size;
            // For the hands to find only: it never pushes the bottle, the cap or another item.
            box.excludeLayers = ~0;
            grab.colliders.Add(box);
            EditorUtility.SetDirty(box);
        }

        EditorUtility.SetDirty(grab);
        return true;
    }

    /// <summary>
    /// The boxes that follow an item's shape: starting from the one box round everything, the split that saves the most empty
    /// space is made again and again. Every triangle lies in one box, so together they reach exactly as far as the item.
    /// </summary>
    class ItemShape
    {
        readonly Transform m_Item;
        readonly Bounds[] m_Triangles;
        readonly List<int[]> m_Pieces = new List<int[]>();
        readonly float m_Thin;

        /// <summary>The boxes, in the item's own space.</summary>
        public List<Bounds> Boxes { get; } = new List<Bounds>();

        /// <summary>The shape of <paramref name="meshes"/>, or of all the item has.</summary>
        public ItemShape(GameObject item, params MeshFilter[] meshes)
        {
            m_Item = item.transform;
            if (meshes.Length == 0)
                meshes = item.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name != "Hint Halo").ToArray();
            m_Triangles = meshes.SelectMany(filter =>
            {
                var toItem = m_Item.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var corners = filter.sharedMesh.vertices.Select(v => toItem.MultiplyPoint3x4(v)).ToArray();
                var indices = filter.sharedMesh.triangles;
                return Enumerable.Range(0, indices.Length / 3).Select(t =>
                {
                    var box = new Bounds(corners[indices[t * 3]], Vector3.zero);
                    box.Encapsulate(corners[indices[t * 3 + 1]]);
                    box.Encapsulate(corners[indices[t * 3 + 2]]);
                    return box;
                });
            }).ToArray();

            var all = Enumerable.Range(0, m_Triangles.Length).ToArray();
            var whole = Around(all);
            // A flat box still counts as this thick, so splitting flat things is worth something too.
            m_Thin = Mathf.Max(whole.size.x, whole.size.y, whole.size.z) * 0.02f;
            Add(all);
            var splits = new List<(float gain, int[] left, int[] right)> { Split(all) };
            while (Boxes.Count < k_MostItemBoxes)
            {
                var next = splits.IndexOf(splits.OrderByDescending(s => s.gain).First());
                var (gain, left, right) = splits[next];
                if (gain <= Volume(whole) * k_LeastBoxGain)
                    break;
                splits.RemoveAt(next);
                Replace(next, left, right);
                splits.Add(Split(left));
                splits.Add(Split(right));
            }
        }

        /// <summary>
        /// Where the boxes of two neighbours still reach into each other, the larger one is split further; what is left after
        /// <see cref="k_MostBoxesNearNeighbour"/> boxes is trimmed off (a few millimetres where two items nearly touch).
        /// </summary>
        public static void KeepApart(ItemShape[] shapes)
        {
            while (true)
            {
                var deepest = 0f;
                (ItemShape shape, int box) split = default;
                foreach (var (a, i, b, j) in Pairs(shapes))
                {
                    var gap = a.InWorld(i).Gap(b.InWorld(j)) - k_BoxGap;
                    if (gap >= deepest)
                        continue;
                    var larger = new[] { (shape: a, box: i), (shape: b, box: j) }
                        .Where(s => s.shape.Boxes.Count < k_MostBoxesNearNeighbour && s.shape.m_Pieces[s.box].Length > 1)
                        .OrderByDescending(s => s.shape.Volume(s.shape.Boxes[s.box])).ToArray();
                    if (larger.Length > 0)
                        (deepest, split) = (gap, larger[0]);
                }

                if (split.shape == null)
                    break;
                var piece = split.shape.m_Pieces[split.box];
                var (_, left, right) = split.shape.Split(piece);
                if (left == null)
                {
                    var size = split.shape.Boxes[split.box].size;
                    var axis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
                    var sorted = piece.OrderBy(t => split.shape.m_Triangles[t].center[axis]).ToArray();
                    left = sorted.Take(sorted.Length / 2).ToArray();
                    right = sorted.Skip(sorted.Length / 2).ToArray();
                }

                split.shape.Replace(split.box, left, right);
            }

            foreach (var (a, i, b, j) in Pairs(shapes).ToList())
            {
                if (a.InWorld(i).Gap(b.InWorld(j)) >= k_BoxGap * 0.9f)
                    continue;
                var offA = a.InWorld(i).LeastTrim(b.InWorld(j));
                var offB = b.InWorld(j).LeastTrim(a.InWorld(i));
                if (offA.by == float.MaxValue && offB.by == float.MaxValue)
                {
                    Debug.LogWarning($"[Perfume] '{a.m_Item.name}' and '{b.m_Item.name}' lie inside each other, so their grab boxes overlap: move them further apart");
                    continue;
                }

                if (offA.by <= offB.by)
                    a.Trim(i, offA);
                else
                    b.Trim(j, offB);
            }
        }

        static IEnumerable<(ItemShape a, int i, ItemShape b, int j)> Pairs(ItemShape[] shapes)
        {
            for (var a = 0; a < shapes.Length; a++)
                for (var b = a + 1; b < shapes.Length; b++)
                    for (var i = 0; i < shapes[a].Boxes.Count; i++)
                        for (var j = 0; j < shapes[b].Boxes.Count; j++)
                            yield return (shapes[a], i, shapes[b], j);
        }

        void Trim(int box, (float by, int axis, float side) off)
        {
            var now = Boxes[box];
            var by = Vector3.zero;
            by[off.axis] = off.by / InWorld(box).Scale(off.axis);
            Boxes[box] = new Bounds(now.center - by * (off.side * 0.5f), now.size - by);
            Debug.Log($"[Perfume] {m_Item.name}: a grab box trimmed by {off.by * 1000f:F1} mm next to a neighbour");
        }

        void Add(int[] piece)
        {
            m_Pieces.Add(piece);
            Boxes.Add(Around(piece));
        }

        void Replace(int box, int[] left, int[] right)
        {
            m_Pieces.RemoveAt(box);
            Boxes.RemoveAt(box);
            Add(left);
            Add(right);
        }

        Bounds Around(int[] piece)
        {
            var box = m_Triangles[piece[0]];
            foreach (var t in piece)
                box.Encapsulate(m_Triangles[t]);
            return box;
        }

        float Volume(Bounds b) => (b.size.x + m_Thin) * (b.size.y + m_Thin) * (b.size.z + m_Thin);

        /// <summary>The split of <paramref name="piece"/> in two that saves the most space; no parts if none saves any.</summary>
        (float gain, int[] left, int[] right) Split(int[] piece)
        {
            var best = (gain: 0f, left: (int[])null, right: (int[])null);
            var now = Volume(Around(piece));
            var after = new float[piece.Length];
            for (var axis = 0; axis < 3; axis++)
            {
                var sorted = piece.OrderBy(t => m_Triangles[t].center[axis]).ToArray();
                var box = m_Triangles[sorted[sorted.Length - 1]];
                for (var i = sorted.Length - 1; i > 0; i--)
                {
                    box.Encapsulate(m_Triangles[sorted[i]]);
                    after[i] = Volume(box);
                }

                box = m_Triangles[sorted[0]];
                for (var i = 1; i < sorted.Length; i++)
                {
                    var gain = now - Volume(box) - after[i];
                    if (gain > best.gain)
                        best = (gain, sorted.Take(i).ToArray(), sorted.Skip(i).ToArray());
                    box.Encapsulate(m_Triangles[sorted[i]]);
                }
            }

            return best;
        }

        TurnedBox InWorld(int box) => new TurnedBox(m_Item, Boxes[box]);
    }

    /// <summary>A box as it lies in the world, for the distance between two that are turned differently.</summary>
    readonly struct TurnedBox
    {
        readonly Vector3 m_Centre, m_Half, m_Scale;
        readonly Vector3[] m_Axes;

        public TurnedBox(Transform item, Bounds box)
        {
            m_Centre = item.TransformPoint(box.center);
            // Along the item's own axes as they lie in the world, so a stretched or mirrored item is right too.
            var axes = new[] { item.TransformVector(Vector3.right), item.TransformVector(Vector3.up), item.TransformVector(Vector3.forward) };
            m_Scale = new Vector3(axes[0].magnitude, axes[1].magnitude, axes[2].magnitude);
            m_Half = Vector3.Scale(box.extents, m_Scale);
            m_Axes = axes.Select(a => a.normalized).ToArray();
        }

        /// <summary>World metres per metre of the item along one of its axes.</summary>
        public float Scale(int axis) => m_Scale[axis];

        float Reach(Vector3 along)
        {
            var reach = 0f;
            for (var i = 0; i < 3; i++)
                reach += Mathf.Abs(Vector3.Dot(m_Axes[i], along)) * m_Half[i];
            return reach;
        }

        /// <summary>Metres between the two along the direction that parts them best; negative: how deep they overlap.</summary>
        public float Gap(TurnedBox other)
        {
            var axes = m_Axes;
            var mine = this;
            var between = other.m_Centre - m_Centre;
            return axes.Concat(other.m_Axes).Concat(axes.SelectMany(a => other.m_Axes.Select(b => Vector3.Cross(a, b))).Where(c => c.sqrMagnitude > 1e-6f).Select(c => c.normalized))
                .Max(n => Mathf.Abs(Vector3.Dot(between, n)) - mine.Reach(n) - other.Reach(n));
        }

        /// <summary>The least that must come off one side of this box, and off which, so it ends before <paramref name="other"/>; a millimetre must be left of it.</summary>
        public (float by, int axis, float side) LeastTrim(TurnedBox other)
        {
            var best = (by: float.MaxValue, axis: 0, side: 1f);
            for (var axis = 0; axis < 3; axis++)
            {
                var ahead = Vector3.Dot(other.m_Centre - m_Centre, m_Axes[axis]);
                foreach (var side in new[] { 1f, -1f })
                {
                    var by = m_Half[axis] - side * ahead + other.Reach(m_Axes[axis]) + k_BoxGap;
                    if (by < best.by && by < m_Half[axis] * 2f - 0.001f)
                        best = (by, axis, side);
                }
            }

            return best;
        }
    }
}
