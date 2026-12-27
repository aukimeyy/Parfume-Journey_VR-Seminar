using System.Collections.Generic;
using System.Linq;
using Perfume;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

/// <summary>
/// The entrance: a calm boutique in the round room with one long display table. Each perfume on the
/// shelf gets a slot: its bottle on a clear acrylic riser (the socket), its ingredients on stone
/// coasters with engraved labels, and a store-style spec card. Also the builders of the floating menu
/// (Enter prompt, tone panel) and of the socket on the worlds' return rock, which live in Core.
/// Codes R1...R7, C1...: Docs/STATUS_MojaveGhost.md.
/// </summary>
public static partial class PerfumeSetup
{
    const float k_TableTop = 0.92f;
    const float k_RiserHeight = 0.04f;
    static readonly Vector3 k_TableCentre = new Vector3(0f, 0f, 0.85f);
    static readonly Vector2 k_TableSize = new Vector2(1.2f, 0.55f);
    const float k_SlotWidth = 0.9f;
    static float s_TableWidth = 1.2f;
    const string k_FontPath = Root + "/Fonts/Jost-Variable.ttf";
    const string k_FontAssetPath = Root + "/Fonts/Jost SDF.asset";

    [MenuItem(k_Menu + "6 Build Entrance (room, table, bottles)", priority = 60)]
    public static void BuildEntrance()
    {
        var profiles = LoadProfiles();
        if (profiles.Count == 0 || profiles.Any(p => p.bottlePrefab == null))
        {
            Debug.LogError("[Perfume] Run '3 Create Perfume Profiles' and '4 Build Bottle and Ingredient Prefabs' first.");
            return;
        }

        var scene = OpenScene(ScenePath);
        // Opening the scene unloads assets loaded before it: load the profiles again.
        s_SlotMaterials.Clear();
        profiles = LoadProfiles();
        // Everything in this scene is generated, so it starts empty. The rig and the systems are in Core.
        foreach (var root in scene.GetRootGameObjects())
            Object.DestroyImmediate(root);

        // One slot (riser, coasters, card) needs about 0.9 m; the table grows past 1.2 m for more perfumes.
        s_TableWidth = Mathf.Max(k_TableSize.x, k_SlotWidth * profiles.Count);
        var room = BuildBoutique();
        var table = new GameObject(k_TableRoot).transform;
        table.position = k_TableCentre;
        BuildTable(table);
        var bottlesRoot = new GameObject(k_BottlesRoot).transform;

        var bottles = new List<PerfumeBottle>();
        var showroomRoot = new GameObject(k_ShowroomRoot);
        var slots = new List<ShowroomSlot>();
        for (var i = 0; i < profiles.Count; i++)
        {
            // The card sits right of each bottle, so slots shift left by half the card's reach.
            var x = profiles.Count == 1 ? 0f : -s_TableWidth / 2f + k_SlotWidth * (i + 0.5f) - 0.14f;
            int tableBefore = table.childCount, bottlesBefore = bottlesRoot.childCount;
            bottles.Add(BuildSlot(profiles[i], x, table, bottlesRoot));
            // Everything this slot added to the table and the bottles root belongs to it (shown only when its world is built).
            var parts = Enumerable.Range(tableBefore, table.childCount - tableBefore).Select(c => table.GetChild(c).gameObject)
                .Concat(Enumerable.Range(bottlesBefore, bottlesRoot.childCount - bottlesBefore).Select(c => bottlesRoot.GetChild(c).gameObject));
            var slot = new GameObject($"Slot {profiles[i].displayName}").AddComponent<ShowroomSlot>();
            slot.transform.SetParent(showroomRoot.transform, false);
            Set(slot, "m_Profile", profiles[i]);
            Set(slot, "m_Parts", parts.Cast<Object>().ToArray());
            Set(slot, "m_CentreX", k_TableCentre.x + x);
            // What stands empty during the survey: the card's stand and the plates without their texts, and the riser without its bottle.
            Object[] Named(params string[] starts) => parts.Where(p => starts.Any(s => p.name.StartsWith(s))).Select(p => p.GetComponent<Renderer>()).Where(r => r != null).Cast<Object>().ToArray();
            Set(slot, "m_CardHolders", Named("Card ", "Label "));
            Set(slot, "m_Riser", Named("Riser ").Single());
            // A slot may slide to the table's middle when others are hidden, so its parts can't be static-batched.
            foreach (var go in parts.SelectMany(p => p.GetComponentsInChildren<Transform>(true)).Select(c => c.gameObject))
                GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(go) & ~StaticEditorFlags.BatchingStatic);
            slots.Add(slot);
        }

        var showroom = showroomRoot.AddComponent<Showroom>();
        Set(showroom, "m_Roots", new Object[] { room.transform, table });
        Set(showroom, "m_Lights", room.GetComponentsInChildren<Light>(true).Cast<Object>().ToArray());
        Set(showroom, "m_Mood", BuildMood(showroomRoot.transform, room));
        Set(showroom, "m_Bottles", bottles.Cast<Object>().ToArray());
        Set(showroom, "m_Slots", slots.Cast<Object>().ToArray());
        Set(showroom, "m_TableX", k_TableCentre.x);
        Set(showroom, "m_SlotWidth", k_SlotWidth);
        Set(showroom, "m_SlotOffset", -0.14f);

        SaveScene(scene);
        AssetDatabase.SaveAssets();
        Note("Entrance", "set", $"{profiles.Count} slot(s): {string.Join(", ", profiles.Select(p => p.displayName))}");
        Summary("Entrance");
    }

    // ------------------------------------------------------------------ R1 room, R5 lights, R6 neutral

    static GameObject BuildBoutique()
    {
        var root = new GameObject(k_RoomRoot);
        var neutral = NeutralLayer();
        var wallMat = DissolveMaterial("M_Wall", neutral.primaryColor, 0.15f, GroupEntrance, emission: neutral.wallEmission, specular: 0.1f);
        var floorMat = DissolveMaterial("M_Floor", neutral.secondaryColor, 0.3f, GroupEntrance, specular: 0.15f);
        var ceilingMat = DissolveMaterial("M_Ceiling", Hex("#F1EEE8"), 0.05f, GroupEntrance, emission: neutral.wallEmission);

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

        // Two realtime lights, no shadows: soft overall light and a warm light over the table.
        var moodLight = new GameObject("Mood Light").AddComponent<Light>();
        moodLight.transform.SetParent(root.transform, false);
        moodLight.transform.rotation = Quaternion.Euler(60f, -25f, 0f);
        moodLight.type = LightType.Directional;
        moodLight.shadows = LightShadows.None;
        moodLight.color = neutral.lightColor;
        moodLight.intensity = neutral.lightIntensity;
        var tableLight = new GameObject("Table Light").AddComponent<Light>();
        tableLight.transform.SetParent(root.transform, false);
        tableLight.transform.position = new Vector3(0f, 2.3f, k_TableCentre.z - 0.15f);
        tableLight.type = LightType.Point;
        tableLight.range = 2.8f;
        tableLight.intensity = 0.55f;
        tableLight.color = new Color(1f, 0.94f, 0.86f);
        tableLight.shadows = LightShadows.None;

        RenderSettings.skybox = null;
        RenderSettings.sun = moodLight;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = neutral.fogColor;
        RenderSettings.fogDensity = neutral.fogDensity;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = neutral.ambientColor;
        Note("Room", "set", "round boutique r 3 m, h 3.2 m (Static), walls #E9E4DC, floor #CFC8BD, mood + table light, no shadows");
        return root;
    }

    // ------------------------------------------------------------------ R2 display table

    static void BuildTable(Transform table)
    {
        var white = DissolveMaterial("M_Table_White", Hex("#C7C5C2"), 0.12f, GroupEntrance, specular: 0.08f);
        var oak = DissolveMaterial("M_Table_Oak", Hex("#C9A57A"), 0.3f, GroupEntrance, map: AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_ModelIngredients}/T_CedarEnd.png"), tiling: new Vector2(6f, 0.4f));
        var plinthMat = DissolveMaterial("M_Table_Plinth", Hex("#E9E5DE"), 0.1f, GroupEntrance);
        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        GameObject Box(string n, Material m, Vector3 centre, Vector3 size)
        {
            var go = Part(n, table, cube, m, centre);
            go.transform.localScale = size;
            go.AddComponent<BoxCollider>();
            return go;
        }

        // Matte white top over a thin light-oak edge band; a recessed white plinth below.
        Box("Top", white, new Vector3(0f, k_TableTop - 0.009f, 0f), new Vector3(s_TableWidth - 0.004f, 0.018f, k_TableSize.y - 0.004f));
        Box("Oak Edge", oak, new Vector3(0f, k_TableTop - 0.027f, 0f), new Vector3(s_TableWidth, 0.018f, k_TableSize.y));
        Box("Plinth", plinthMat, new Vector3(0f, (k_TableTop - 0.036f) / 2f, 0.02f), new Vector3(s_TableWidth - 0.2f, k_TableTop - 0.036f, k_TableSize.y - 0.16f));
        Note("Table", "set", $"{s_TableWidth:0.##} x {k_TableSize.y} m, top at {k_TableTop} m, matte white with a light-oak edge, {k_TableCentre.z} m in front of the start");
    }

    // ------------------------------------------------------------------ One perfume slot

    static PerfumeBottle BuildSlot(PerfumeProfile profile, float x, Transform table, Transform bottlesRoot)
    {
        var worldBase = new Vector3(k_TableCentre.x + x, k_TableTop, k_TableCentre.z);

        // Clear acrylic riser, 4 cm.
        var acrylic = PetalMaterial("M_Acrylic", new Color(0.92f, 0.96f, 1f, 0.22f), GroupEntrance, null, 0.2f, queueOffset: -5);
        // No underside: it would lie in the table top's own plane and flicker through the clear riser.
        var riserMesh = SaveMesh(Lathe("Riser", new[] { new Vector2(0.044f, 0f), new Vector2(0.046f, 0.002f), new Vector2(0.046f, k_RiserHeight - 0.002f), new Vector2(0.044f, k_RiserHeight), new Vector2(0f, k_RiserHeight) }, 40, false, outward: true));
        var riser = Part($"Riser {profile.displayName}", table, riserMesh, acrylic, new Vector3(x, k_TableTop, 0f));
        riser.AddComponent<MeshCollider>().sharedMesh = riserMesh;

        // The bottle (kept through every transition) seated in its socket on the riser.
        var bottleGo = (GameObject)PrefabUtility.InstantiatePrefab(profile.bottlePrefab);
        bottleGo.transform.SetParent(bottlesRoot, false);
        bottleGo.transform.position = worldBase + new Vector3(0f, k_RiserHeight, 0f);
        var grab = bottleGo.GetComponent<XRGrabInteractable>();
        var attachOffset = grab.attachTransform != null ? grab.attachTransform.localPosition : Vector3.zero;
        var socketGo = new GameObject($"Socket {profile.displayName}");
        socketGo.transform.SetParent(bottlesRoot, false);
        socketGo.transform.position = worldBase + new Vector3(0f, k_RiserHeight, 0f);
        var trigger = socketGo.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 0.05f, 0f);
        trigger.radius = 0.07f;
        var socketAttach = new GameObject("Attach").transform;
        socketAttach.SetParent(socketGo.transform, false);
        socketAttach.localPosition = attachOffset;
        var socket = socketGo.AddComponent<XRSocketInteractor>();
        socket.attachTransform = socketAttach;
        socket.interactionLayers = 1 << k_BottleLayer;
        socket.showInteractableHoverMeshes = false;
        socket.startingSelectedInteractable = grab;

        var bottle = bottleGo.GetComponent<PerfumeBottle>();
        Set(bottle, "m_Profile", profile);
        Set(bottle, "m_HomeSocket", socket);

        BuildCoasters(profile, table, x);
        BuildSpecCard(profile, table, x + 0.33f);
        if (profile.showBox)
            BuildBox(profile, table, x);
        return bottle;
    }

    // ------------------------------------------------------------------ Ingredients on stone coasters

    static void BuildCoasters(PerfumeProfile profile, Transform table, float x)
    {
        var stone = DissolveMaterial("M_Coaster_Stone", Hex("#A3A09C"), 0.35f, GroupEntrance, specular: 0.2f);
        var coasterMesh = SaveMesh(Lathe("Coaster", new[] { new Vector2(0f, 0f), new Vector2(0.043f, 0f), new Vector2(0.045f, 0.002f), new Vector2(0.045f, 0.01f), new Vector2(0.043f, 0.012f), new Vector2(0f, 0.012f) }, 40, false, outward: true));
        var plate = DissolveMaterial("M_LabelPlate", Hex("#E6E4E1"), 0.3f, GroupEntrance, specular: 0.15f);
        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var count = profile.ingredients.Length;
        for (var i = 0; i < count; i++)
        {
            var item = profile.ingredients[i];
            // A gentle arc in front of the bottle, ordered top to base from left to right.
            var a = count == 1 ? 0f : Mathf.Lerp(-54f, 54f, i / (float)(count - 1)) * Mathf.Deg2Rad;
            var local = new Vector3(x + Mathf.Sin(a) * 0.21f, k_TableTop, -Mathf.Cos(a) * 0.15f);
            var coaster = Part($"Coaster {item.name}", table, coasterMesh, stone, local);
            coaster.AddComponent<MeshCollider>().sharedMesh = coasterMesh;
            if (item.prefab != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(item.prefab);
                model.transform.SetParent(coaster.transform, false);
                model.transform.localPosition = new Vector3(0f, 0.012f, 0f);
                model.transform.localRotation = Quaternion.Euler(0f, 180f + Mathf.Rad2Deg * a * 0.5f, 0f);
                // Two coasters are 12 cm apart: a branch may reach past its own, but not into its neighbour.
                model.transform.localScale = Vector3.one * FitScale(model, 0.115f);
                MakeTableIngredient(model, item);
            }

            // Engraved label plate on the table's front edge, below its coaster.
            var plateGo = Part($"Label {item.name}", table, cube, plate, new Vector3(local.x, k_TableTop + 0.012f, -k_TableSize.y / 2f + 0.035f));
            plateGo.transform.localScale = new Vector3(0.11f, 0.004f, 0.05f);
            plateGo.transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            var canvas = WorldCanvas($"Label Text {item.name}", plateGo.transform.parent, new Vector2(108f, 48f), plateGo.transform.position + plateGo.transform.up * 0.0025f,
                plateGo.transform.rotation * Quaternion.Euler(90f, 0f, 0f), false);
            var name = Text(canvas, "Name", item.name.ToUpperInvariant(), 17f, FontStyles.Normal, new Vector2(0.03f, 0.48f), new Vector2(0.97f, 0.98f), Hex("#3C3833"), TextAlignmentOptions.Center);
            name.enableAutoSizing = true;
            name.fontSizeMin = 9f;
            name.fontSizeMax = 17f;
            name.characterSpacing = 4f;
            Text(canvas, "Layer", item.layer, 9f, FontStyles.Bold, new Vector2(0.03f, 0.27f), new Vector2(0.97f, 0.5f), Hex("#7A7064"), TextAlignmentOptions.Center).characterSpacing = 12f;
            Text(canvas, "Description", item.description, 7.5f, FontStyles.Italic, new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.28f), Hex("#5A544C"), TextAlignmentOptions.Center);
        }
    }

    /// <summary>Uniform scale that keeps a model within the given footprint (real size unless it is larger).</summary>
    static float FitScale(GameObject model, float maxSize)
    {
        var renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return 1f;
        var b = renderers[0].bounds;
        foreach (var r in renderers)
            b.Encapsulate(r.bounds);
        var size = Mathf.Max(b.size.x, b.size.z);
        return size > maxSize ? maxSize / size : 1f;
    }

    // ------------------------------------------------------------------ C1... spec card, generated from the profile's data

    static void BuildSpecCard(PerfumeProfile profile, Transform table, float x)
    {
        // Board 40 x 30 cm on a stand leaning back 20 degrees (70 degrees to the table), right of the bottle.
        var lean = 20f;
        var bottom = new Vector3(k_TableCentre.x + x, k_TableTop + 0.012f, k_TableCentre.z + 0.04f);
        var rotation = Quaternion.Euler(lean, 0f, 0f);
        var centre = bottom + rotation * new Vector3(0f, 0.15f, 0f);
        var stand = DissolveMaterial("M_Card_Stand", Hex("#C9A57A"), 0.3f, GroupEntrance);
        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var standGo = Part("Card Stand", table, cube, stand, table.InverseTransformPoint(bottom + rotation * new Vector3(0f, 0.15f, 0.012f)));
        standGo.transform.localRotation = rotation;
        standGo.transform.localScale = new Vector3(0.404f, 0.304f, 0.012f);
        var foot = Part("Card Foot", table, cube, stand, table.InverseTransformPoint(bottom + new Vector3(0f, -0.004f, 0.06f)));
        foot.transform.localScale = new Vector3(0.36f, 0.012f, 0.14f);

        var canvas = WorldCanvas($"Spec Card {profile.displayName}", table, new Vector2(400f, 300f), centre + rotation * new Vector3(0f, 0f, -0.0005f), rotation, true);
        FillSpecCard(canvas, profile);
        Note("Spec card", "set", $"{profile.displayName}: 40 x 30 cm at 70 degrees right of the bottle, generated from the profile's spec card data");
    }

    /// <summary>The perfume card's board, lines and texts on a 400 x 300 canvas or panel; without a profile it waits for one.</summary>
    static SpecCardView FillSpecCard(Transform canvas, PerfumeProfile profile)
    {
        var bg = new GameObject("Board", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvas, false);
        Stretch(bg.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        bg.GetComponent<Image>().color = Hex("#FAF8F4");

        var ink = Hex("#1F1C19");
        var soft = Hex("#6E665C");
        var brand = Text(canvas, "Brand", "", 12f, FontStyles.Normal, new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.96f), ink, TextAlignmentOptions.Left);
        brand.characterSpacing = 30f;
        var title = Text(canvas, "Name", "", 30f, FontStyles.Normal, new Vector2(0.06f, 0.75f), new Vector2(0.94f, 0.89f), ink, TextAlignmentOptions.Left);
        title.characterSpacing = 6f;
        var subtitle = Text(canvas, "Subtitle", "", 12f, FontStyles.Italic, new Vector2(0.06f, 0.69f), new Vector2(0.94f, 0.76f), soft, TextAlignmentOptions.Left);
        var rule = new GameObject("Rule", typeof(RectTransform), typeof(Image));
        rule.transform.SetParent(canvas, false);
        Stretch(rule.GetComponent<RectTransform>(), new Vector2(0.06f, 0.675f), new Vector2(0.94f, 0.679f));
        rule.GetComponent<Image>().color = Hex("#D9D2C6");
        var rows = Text(canvas, "Rows", "", 10.5f, FontStyles.Normal, new Vector2(0.06f, 0.215f), new Vector2(0.685f, 0.66f), ink, TextAlignmentOptions.TopLeft);
        rows.lineSpacing = 12f;
        // Shrinks a little rather than run into the ingredients when a row wraps.
        rows.enableAutoSizing = true;
        rows.fontSizeMin = 8.5f;
        rows.fontSizeMax = 10.5f;

        // A small three-tier pyramid: top narrow, base wide.
        var tiers = new[] { ("TOP", 0.45f, Hex("#E9D9C9")), ("HEART", 0.7f, Hex("#DCC6B3")), ("BASE", 0.95f, Hex("#CBB29C")) };
        var pyramidTexts = new TMP_Text[3];
        for (var i = 0; i < 3; i++)
        {
            var (label, width, colour) = tiers[i];
            var y0 = 0.56f - i * 0.115f;
            var bar = new GameObject($"Tier {label}", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(canvas, false);
            var cx = 0.82f;
            var half = 0.13f * width;
            Stretch(bar.GetComponent<RectTransform>(), new Vector2(cx - half, y0), new Vector2(cx + half, y0 + 0.1f));
            bar.GetComponent<Image>().color = colour;
            var t = Text(bar.transform, "Label", label, 8f, FontStyles.Bold, new Vector2(0f, 0.45f), new Vector2(1f, 1f), ink, TextAlignmentOptions.Center);
            t.characterSpacing = 10f;
            pyramidTexts[i] = Text(bar.transform, "Notes", "", 6f, FontStyles.Normal, new Vector2(0.02f, 0f), new Vector2(0.98f, 0.5f), ink, TextAlignmentOptions.Center);
            pyramidTexts[i].enableAutoSizing = true;
            pyramidTexts[i].fontSizeMin = 4.5f;
            pyramidTexts[i].fontSizeMax = 6f;
        }

        var ingredients = Text(canvas, "Ingredients", "", 7f, FontStyles.Normal, new Vector2(0.06f, 0.075f), new Vector2(0.94f, 0.2f), soft, TextAlignmentOptions.TopLeft);
        var footer = Text(canvas, "Footer", "", 10f, FontStyles.Italic, new Vector2(0.06f, 0.015f), new Vector2(0.94f, 0.075f), ink, TextAlignmentOptions.Left);

        var view = canvas.gameObject.AddComponent<SpecCardView>();
        Set(view, "m_Profile", profile);
        Set(view, "m_Brand", brand);
        Set(view, "m_Title", title);
        Set(view, "m_Subtitle", subtitle);
        Set(view, "m_Rows", rows);
        Set(view, "m_PyramidTop", pyramidTexts[0]);
        Set(view, "m_PyramidHeart", pyramidTexts[1]);
        Set(view, "m_PyramidBase", pyramidTexts[2]);
        Set(view, "m_Ingredients", ingredients);
        Set(view, "m_Footer", footer);
        view.Apply();
        return view;
    }

    // ------------------------------------------------------------------ Optional box (profile.showBox)

    static void BuildBox(PerfumeProfile profile, Transform table, float x)
    {
        var white = DissolveMaterial("M_Box_White", Hex("#F6F5F2"), 0.1f, GroupEntrance, specular: 0.05f);
        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        // 172 x 134 x 78 mm, landscape, standing behind the bottle.
        var box = Part("Box", table, cube, white, new Vector3(x - 0.02f, k_TableTop + 0.067f, 0.13f));
        box.transform.localScale = new Vector3(0.172f, 0.134f, 0.078f);
        box.AddComponent<BoxCollider>();
        var canvas = WorldCanvas("Box Label", table, new Vector2(100f, 62f), box.transform.position + new Vector3(0f, 0f, -0.0395f), Quaternion.identity, false);
        var ink = Hex("#1A1A1A");
        Text(canvas, "Brand", profile.specCard.brand, 6f, FontStyles.Normal, new Vector2(0f, 0.75f), new Vector2(1f, 0.9f), ink, TextAlignmentOptions.Center).characterSpacing = 20f;
        Text(canvas, "Name", profile.specCard.name, 10f, FontStyles.Normal, new Vector2(0f, 0.48f), new Vector2(1f, 0.7f), ink, TextAlignmentOptions.Center).characterSpacing = 6f;
        Text(canvas, "Kind", "EAU DE PARFUM", 5f, FontStyles.Normal, new Vector2(0f, 0.3f), new Vector2(1f, 0.42f), ink, TextAlignmentOptions.Center).characterSpacing = 12f;
        Text(canvas, "Spray", "VAPORISATEUR NATURAL SPRAY", 3f, FontStyles.Normal, new Vector2(0f, 0.2f), new Vector2(1f, 0.3f), ink, TextAlignmentOptions.Center).characterSpacing = 8f;
        Text(canvas, "Volume", "℮100ml 3.3 FL.OZ.", 4.5f, FontStyles.Normal, new Vector2(0f, 0.06f), new Vector2(1f, 0.19f), Hex("#E2E0DC"), TextAlignmentOptions.Center);
    }

    // ------------------------------------------------------------------ Return rock socket and floating menu

    /// <summary>The socket on every world's rock (in front of the start point), where the bottle rests. The session switches it on only inside a world.</summary>
    static XRSocketInteractor BuildWorldReturn(Transform parent)
    {
        var go = new GameObject("World Return Socket");
        go.transform.SetParent(parent, false);
        go.transform.position = k_SocketBase;
        var trigger = go.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 0.05f, 0f);
        trigger.radius = 0.07f;
        var attach = new GameObject("Attach").transform;
        attach.SetParent(go.transform, false);
        var socket = go.AddComponent<XRSocketInteractor>();
        socket.attachTransform = attach;
        socket.interactionLayers = 1 << k_BottleLayer;
        socket.showInteractableHoverMeshes = false;
        socket.socketActive = false;
        return socket;
    }

    /// <summary>The Enter prompt (in front, while holding a bottle) and the tone panel (at the side, inside a world).</summary>
    static PerfumeMenu BuildMenu(Transform parent, PerfumeSession session)
    {
        var root = new GameObject("Perfume Menu");
        root.transform.SetParent(parent, false);
        var menu = root.AddComponent<PerfumeMenu>();
        var board = Hex("#FAF8F4");
        board.a = 0.96f;
        var ink = Hex("#1F1C19");
        var soft = Hex("#6E665C");
        var sand = Hex("#C9A57A");
        var pale = Hex("#E9E5DE");
        var spot = new Vector3(0f, 1.4f, 0.6f);

        // Prompt: 24 x 12 cm, in front of the visitor.
        var prompt = WorldCanvas("Enter Prompt", root.transform, new Vector2(240f, 120f), spot, Quaternion.identity, true);
        var promptGroup = prompt.gameObject.AddComponent<CanvasGroup>();
        Panel(prompt, board);
        var promptTitle = Text(prompt, "Name", "", 20f, FontStyles.Normal, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.92f), ink, TextAlignmentOptions.Center);
        promptTitle.characterSpacing = 6f;
        promptTitle.enableAutoSizing = true;
        promptTitle.fontSizeMin = 12f;
        promptTitle.fontSizeMax = 20f;
        Text(prompt, "Question", k_PromptText, 10f, FontStyles.Normal, new Vector2(0.06f, 0.45f), new Vector2(0.94f, 0.62f), soft, TextAlignmentOptions.Center);
        var (enter, _, enterLabel) = UIButton(prompt, "Enter Button", "ENTER", new Vector2(0.22f, 0.1f), new Vector2(0.78f, 0.4f), sand, ink, 13f);
        enterLabel.characterSpacing = 12f;
        // The perfume card once more, 20 x 15 cm beside the prompt: the bottle in the hand hides the one on the table.
        var cardRect = new GameObject("Perfume Card", typeof(RectTransform)).GetComponent<RectTransform>();
        cardRect.SetParent(prompt, false);
        cardRect.sizeDelta = new Vector2(400f, 300f);
        cardRect.localScale = Vector3.one * 0.5f;
        var promptCard = FillSpecCard(cardRect, null);
        foreach (var graphic in cardRect.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        // Tones: 16.5 x 24 cm, below eye height on the slab's left side (placed by PerfumeMenu). Sizes in mm; the notes
        // cover at least the angle they did on the old, larger panel at 0.62 m, and nothing is italic (Meta's typography
        // guide: italics render poorly in immersive scenes).
        var tones = WorldCanvas("Tone Panel", root.transform, new Vector2(165f, 240f), spot, Quaternion.identity, true);
        var tonesGroup = tones.gameObject.AddComponent<CanvasGroup>();
        // A slightly warm grey board: unlit white was the brightest thing in the world and outshone the bottle.
        Panel(tones, new Color(0.84f, 0.82f, 0.78f, 0.94f));
        var tonesTitle = Text(tones, "Name", "", 15f, FontStyles.Normal, new Vector2(0.07f, 0.9f), new Vector2(0.93f, 0.97f), ink, TextAlignmentOptions.Center);
        tonesTitle.characterSpacing = 6f;
        tonesTitle.enableAutoSizing = true;
        tonesTitle.fontSizeMin = 9f;
        tonesTitle.fontSizeMax = 15f;
        Text(tones, "Hint", "CHOOSE A TONE", 7.5f, FontStyles.Normal, new Vector2(0.07f, 0.85f), new Vector2(0.93f, 0.9f), soft, TextAlignmentOptions.Center).characterSpacing = 14f;
        var names = new[] { "TOP", "HEART", "BASE" };
        var buttons = new Object[3];
        var backgrounds = new Object[3];
        var labels = new Object[3];
        var notes = new Object[3];
        for (var i = 0; i < 3; i++)
        {
            var top = 0.82f - i * 0.22f;
            var (button, image, label) = UIButton(tones, $"Tone {names[i]}", names[i], new Vector2(0.07f, top - 0.2f), new Vector2(0.93f, top), pale, ink, 12f);
            Stretch(label.rectTransform, new Vector2(0.05f, 0.5f), new Vector2(0.95f, 0.92f));
            label.characterSpacing = 12f;
            var noteText = Text(button.transform, "Notes", "", 8.5f, FontStyles.Normal, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.5f), ink, TextAlignmentOptions.Center);
            noteText.enableAutoSizing = true;
            noteText.fontSizeMin = 7f;
            noteText.fontSizeMax = 8.5f;
            buttons[i] = button;
            backgrounds[i] = image;
            labels[i] = label;
            notes[i] = noteText;
        }

        var (leave, _, leaveLabel) = UIButton(tones, "Back Button", "BACK TO THE BOUTIQUE", new Vector2(0.08f, 0.035f), new Vector2(0.92f, 0.13f), sand, ink, 8.5f);
        leaveLabel.characterSpacing = 6f;

        Set(menu, "m_Session", session);
        Set(menu, "m_Prompt", promptGroup);
        Set(menu, "m_PromptTitle", promptTitle);
        Set(menu, "m_PromptDrop", k_PromptDrop);
        Set(menu, "m_PromptCard", promptCard);
        Set(menu, "m_EnterButton", enter);
        Set(menu, "m_Tones", tonesGroup);
        Set(menu, "m_TonesTitle", tonesTitle);
        Set(menu, "m_ToneButtons", buttons);
        Set(menu, "m_ToneBackgrounds", backgrounds);
        Set(menu, "m_ToneLabels", labels);
        Set(menu, "m_ToneNotes", notes);
        Set(menu, "m_LeaveButton", leave);
        Note("Menu", "set", "Enter prompt (24 x 12 cm, 50 cm in front while holding a bottle), tone panel (16.5 x 24 cm, below eye height left of the slab inside a world)");
        return menu;
    }

    /// <summary>Phase 6.6: puts the Enter prompt of the Core scene over the perfume card (a rebuilt Core has it there already).</summary>
    [MenuItem(k_Menu + "6k Enter Prompt over the Card (panels in Core)", priority = 59)]
    public static void PlaceEnterPrompt()
    {
        var scene = OpenScene(SessionManager.ScenePath);
        var menu = Object.FindFirstObjectByType<PerfumeMenu>(FindObjectsInactive.Include);
        Set(menu, "m_PromptDrop", k_PromptDrop);
        var text = menu.EnterButton.transform.parent.Find("Question").GetComponent<TMP_Text>();
        text.text = k_PromptText;
        EditorUtility.SetDirty(text);
        SaveScene(scene);
        Note("Enter prompt", "set", $"{k_PromptDrop * 100f:0} cm below eye height");
        Summary("Enter prompt");
    }

    const float k_PromptDrop = 0.03f;

    // The hand that holds the bottle presses no button.
    const string k_PromptText = "Touch ENTER with your other hand";

    static void Panel(Transform canvas, Color color)
    {
        var bg = new GameObject("Board", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvas, false);
        Stretch(bg.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        var image = bg.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    /// <summary>
    /// A flat button for a fingertip (<see cref="FingerButton"/>): coloured board, bold centred label, a tint while a finger
    /// is near and a clearly darker one when pressed.
    /// </summary>
    static (Button, Image, TextMeshProUGUI) UIButton(Transform parent, string name, string label, Vector2 min, Vector2 max, Color background, Color ink, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(FingerButton));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>(), min, max);
        var image = go.GetComponent<Image>();
        image.color = background;
        var button = go.GetComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.8f, 0.8f, 0.8f);
        colors.pressedColor = new Color(0.55f, 0.55f, 0.55f);
        colors.selectedColor = Color.white;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var text = Text(go.transform, "Label", label, size, FontStyles.Bold, Vector2.zero, Vector2.one, ink, TextAlignmentOptions.Center);
        return (button, image, text);
    }

    // ------------------------------------------------------------------ Systems

    static MoodController BuildMood(Transform systems, GameObject room)
    {
        var dot = ParticleMaterial("M_Particle_Dot", SoftDot());
        var petal = ParticleMaterial("M_Particle_Petal", Petal());
        AudioSource Loop(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(systems, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        var mood = systems.gameObject.AddComponent<MoodController>();
        Set(mood, "m_Materials", room.GetComponent<MoodMaterials>());
        Set(mood, "m_Light", room.GetComponentsInChildren<Light>().First(l => l.type == LightType.Directional));
        Set(mood, "m_ParticlesA", MoodParticles("Mood Particles A", systems, dot));
        Set(mood, "m_ParticlesB", MoodParticles("Mood Particles B", systems, dot));
        Set(mood, "m_DotMaterial", dot);
        Set(mood, "m_PetalMaterial", petal);
        Set(mood, "m_AmbientA", Loop("Ambient A"));
        Set(mood, "m_AmbientB", Loop("Ambient B"));
        Set(mood, "m_SparkleA", Loop("Sparkle A"));
        Set(mood, "m_SparkleB", Loop("Sparkle B"));
        typeof(MoodController).GetField("m_Neutral", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(mood, NeutralLayer());
        EditorUtility.SetDirty(mood);
        return mood;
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
        main.maxParticles = 250;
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
        renderer.maxParticleSize = 0.2f;
        renderer.sortMode = ParticleSystemSortMode.None;
        return system;
    }

    // ------------------------------------------------------------------ Text

    static TMP_FontAsset JostFont()
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(k_FontAssetPath);
        if (existing != null)
            return existing;
        var font = AssetDatabase.LoadAssetAtPath<Font>(k_FontPath);
        if (font == null)
            return TMP_Settings.defaultFontAsset;
        var asset = TMP_FontAsset.CreateFontAsset(font);
        asset.name = "Jost SDF";
        AssetDatabase.CreateAsset(asset, k_FontAssetPath);
        asset.material.name = "Jost SDF Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        foreach (var atlas in asset.atlasTextures)
        {
            atlas.name = "Jost SDF Atlas";
            AssetDatabase.AddObjectToAsset(atlas, asset);
        }

        AssetDatabase.SaveAssets();
        return asset;
    }

    /// <summary>A world-space canvas where one unit is one millimetre.</summary>
    static Transform WorldCanvas(string name, Transform parent, Vector2 sizeMm, Vector3 worldPosition, Quaternion worldRotation, bool raycaster)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(worldPosition, worldRotation);
        go.transform.localScale = Vector3.one * 0.001f;
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var origin = All<XROrigin>().FirstOrDefault();
        if (origin != null)
            canvas.worldCamera = origin.Camera;
        go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;
        go.AddComponent<TrackedDeviceGraphicRaycaster>();
        go.GetComponent<RectTransform>().sizeDelta = sizeMm;
        return go.transform;
    }

    static TextMeshProUGUI Text(Transform parent, string name, string value, float size, FontStyles style, Vector2 min, Vector2 max, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>(), min, max);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.font = JostFont();
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = align;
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
