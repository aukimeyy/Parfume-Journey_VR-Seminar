using System.Collections.Generic;
using System.Linq;
using Perfume;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Bottle and ingredient prefabs from the Blender models. Materials are assigned by the Blender slot
/// name. The bottle never dissolves; entrance ingredients dissolve with the entrance.
/// </summary>
public static partial class PerfumeSetup
{
    const string k_Prefabs = Root + "/Prefabs";
    const string k_ModelBottle = Root + "/Models/MojaveGhost/MojaveGhost.fbx";
    const string k_ModelIngredients = Root + "/Models/Ingredients";
    const string k_ModelWorld = Root + "/Models/World";
    public const string MojaveBottlePrefab = k_Prefabs + "/MojaveGhost_Bottle.prefab";
    /// <summary>The Mojave Ghost shape with no liquid and no label: the bottle of every empty slot.</summary>
    public const string EmptyBottlePrefab = k_Prefabs + "/Empty_Bottle.prefab";

    static readonly Dictionary<string, Material> s_SlotMaterials = new Dictionary<string, Material>();

    [MenuItem(k_Menu + "4 Build Bottle and Ingredient Prefabs", priority = 40)]
    public static void BuildPrefabs()
    {
        var profile = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(MojaveProfilePath);
        if (profile == null)
        {
            Debug.LogError("[Perfume] Run '3 Create Perfume Profiles' first.");
            return;
        }

        EnsureFolder(k_Prefabs);
        s_SlotMaterials.Clear();
        profile.bottlePrefab = BuildBottle(MojaveBottlePrefab, empty: false);
        BuildBottle(EmptyBottlePrefab, empty: true);
        var files = new[] { "Ingredient_Nesberry", "Ingredient_Violet", "Ingredient_Magnolia", "Ingredient_Cedar" };
        for (var i = 0; i < profile.ingredients.Length && i < files.Length; i++)
            profile.ingredients[i].prefab = BuildModelPrefab($"{k_ModelIngredients}/{files[i]}.fbx", $"{k_Prefabs}/{files[i]}.prefab", GroupEntrance);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Summary("Prefabs");
    }

    // ------------------------------------------------------------------ Material slots

    /// <summary>The Perfume material for a Blender slot name in a dissolve group.</summary>
    static Material SlotMaterial(string slot, int group)
    {
        slot = slot.Replace(" (Instance)", "");
        var key = slot + "_" + group;
        if (s_SlotMaterials.TryGetValue(key, out var cached) && cached != null)
            return cached;

        var baseMat = BaseSlotMaterial(slot);
        var mat = WithGroup(baseMat, group);
        s_SlotMaterials[key] = mat;
        return mat;
    }

    static Material BaseSlotMaterial(string slot)
    {
        Texture2D Tex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var w = GroupWorld;
        switch (slot)
        {
            case "Nesberry_Skin": return DissolveMaterial("M_Nesberry_Skin", Hex("#7A5A3C"), 0.15f, w, specular: 0.1f);
            case "Nesberry_Scar": return DissolveMaterial("M_Nesberry_Scar", Hex("#3A2A1C"), 0.1f, w);
            case "Nesberry_Flesh": return DissolveMaterial("M_Nesberry_Flesh", Hex("#A8642C"), 0.75f, w, specular: 0.6f);
            case "Nesberry_Centre": return DissolveMaterial("M_Nesberry_Centre", Hex("#E8D2A8"), 0.4f, w);
            case "Nesberry_Seed": return DissolveMaterial("M_Nesberry_Seed", Hex("#121110"), 0.9f, w, specular: 0.8f);
            case "Violet_Petal": return DissolveMaterial("M_Violet_Petal", Hex("#4B2A7A"), 0.3f, w, twoSided: true);
            case "Violet_Throat": return DissolveMaterial("M_Violet_Throat", Hex("#EFE6F4"), 0.3f, w, twoSided: true);
            case "Violet_Stem": return DissolveMaterial("M_Violet_Stem", Hex("#5C7A3A"), 0.3f, w);
            case "Violet_Leaf": return DissolveMaterial("M_Violet_Leaf", Hex("#2F5A26"), 0.45f, w, twoSided: true);
            case "Violet_Thread": return DissolveMaterial("M_Violet_Thread", Hex("#D8C8A8"), 0.2f, w);
            case "Magnolia_Petal": return DissolveMaterial("M_Magnolia_Petal", Hex("#F4EFE4"), 0.55f, w, twoSided: true, specular: 0.4f);
            case "Magnolia_Blush": return DissolveMaterial("M_Magnolia_Blush", Hex("#E8B4B8"), 0.5f, w, twoSided: true);
            case "Magnolia_Cone": return DissolveMaterial("M_Magnolia_Cone", Hex("#B8C87A"), 0.3f, w);
            case "Magnolia_Stamen": return DissolveMaterial("M_Magnolia_Stamen", Hex("#E8C040"), 0.3f, w);
            case "Magnolia_Leaf": return DissolveMaterial("M_Magnolia_Leaf", Hex("#244A22"), 0.75f, w, twoSided: true, specular: 0.5f);
            case "Magnolia_Branch": return DissolveMaterial("M_Magnolia_Branch", Hex("#5A4632"), 0.2f, w);
            case "Cedar_Side": return DissolveMaterial("M_Cedar_Side", Hex("#B7774A"), 0.25f, w, twoSided: true);
            case "Cedar_End": return DissolveMaterial("M_Cedar_End", Color.white, 0.2f, w, map: Tex($"{k_ModelIngredients}/T_CedarEnd.png"));
            case "Cedar_Bark": return DissolveMaterial("M_Cedar_Bark", Color.white, 0.1f, w, map: Tex($"{k_ModelIngredients}/T_Bark.png"));
            case "Ghost_Stem": return DissolveMaterial("M_Ghost_Stem", Hex("#8E9C78"), 0.2f, w);
            case "Ghost_Leaf": return DissolveMaterial("M_Ghost_Leaf", Hex("#A8B890"), 0.2f, w, twoSided: true);
            case "Ghost_Petal": return PetalMaterial("M_Ghost_Petal", Color.white, w, Tex($"{k_ModelWorld}/T_GhostPetal.png"), 0.75f, bloom: true);
            case "Ghost_PetalLower": return PetalMaterial("M_Ghost_PetalLower", Color.white, w, Tex($"{k_ModelWorld}/T_GhostPetalLower.png"), 0.75f, bloom: true);
            case "Ghost_Stamen": return PetalMaterial("M_Ghost_Stamen", Hex("#E8C040"), w, null, 0.3f, bloom: true);
            case "Joshua_Bark": return DissolveMaterial("M_Joshua_Bark", Hex("#9A8A76"), 0.1f, w, map: Tex($"{k_ModelIngredients}/T_Bark.png"), tiling: new Vector2(2f, 6f));
            case "Joshua_Leaf": return DissolveMaterial("M_Joshua_Leaf", Hex("#6A7A48"), 0.3f, w, twoSided: true);
            case "Creosote_Stem": return DissolveMaterial("M_Creosote_Stem", Hex("#5A4A3A"), 0.1f, w);
            case "Creosote_Leaf": return DissolveMaterial("M_Creosote_Leaf", Hex("#5E6E3A"), 0.25f, w);
            case "Cedar_Needles": return DissolveMaterial("M_Cedar_Needles", Hex("#3A5A3A"), 0.2f, w);
            case "Sandal_Wood": return DissolveMaterial("M_Sandal_Wood", Hex("#A08060"), 0.15f, w, map: Tex($"{k_ModelIngredients}/T_Bark.png"));
            case "Sandal_End": return DissolveMaterial("M_Sandal_End", Hex("#D8B080"), 0.2f, w, map: Tex($"{k_ModelIngredients}/T_CedarEnd.png"));
            case "Cedar_LogBark": return DissolveMaterial("M_Cedar_LogBark", Hex("#8A6A50"), 0.1f, w, map: Tex($"{k_ModelIngredients}/T_Bark.png"));
            case "Ambrette_Stem": return DissolveMaterial("M_Ambrette_Stem", Hex("#8A7A5A"), 0.1f, w);
            case "Ambrette_Pod": return DissolveMaterial("M_Ambrette_Pod", Hex("#7A6040"), 0.2f, w);
            default:
                Debug.LogWarning($"[Perfume] No material defined for slot '{slot}'; using grey.");
                return DissolveMaterial("M_Slot_" + slot, Color.grey, 0.2f, w);
        }
    }

    static void ApplySlotMaterials(GameObject root, int group)
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (var i = 0; i < mats.Length; i++)
                mats[i] = SlotMaterial(mats[i] != null ? mats[i].name : "Default", group);
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    /// <summary>An instance of an FBX with Perfume materials for a group (not linked to the model asset).</summary>
    static GameObject ModelInstance(string fbxPath, int group, Transform parent = null)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (model == null)
            throw new System.InvalidOperationException($"Model missing: {fbxPath} (run the Blender scripts in Tools/Blender).");
        var go = Object.Instantiate(model, parent);
        go.name = model.name;
        ApplySlotMaterials(go, group);
        return go;
    }

    static GameObject BuildModelPrefab(string fbxPath, string prefabPath, int group)
    {
        var go = ModelInstance(fbxPath, group);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);
        Note($"Prefab {System.IO.Path.GetFileNameWithoutExtension(prefabPath)}", "set", prefabPath);
        return prefab;
    }

    // ------------------------------------------------------------------ Mojave Ghost bottle (and its empty twin)

    [MenuItem(k_Menu + "4b Update Bottle Glass", priority = 41)]
    public static void UpdateGlass()
    {
        GlassMaterial();
        LabelMaterial();
        AssetDatabase.SaveAssets();
        Summary("Bottle glass");
    }

    /// <summary>
    /// Phase 6.0: every bottle prefab sprays only with its cap off, a teammate's own bottle too. Changes that one
    /// setting and saves only prefabs that had it wrong, so nothing else is rebuilt. Safe to run again.
    /// </summary>
    [MenuItem(k_Menu + "4c Spray Only With the Cap Off (all bottles)", priority = 42)]
    public static void SprayOnlyWithCapOff()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { k_Prefabs }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var bottles = prefab.GetComponentsInChildren<PerfumeBottle>(true);
            if (bottles.Length == 0)
                continue;

            var changed = false;
            foreach (var bottle in bottles)
            {
                var values = new SerializedObject(bottle);
                var capOff = values.FindProperty("m_SprayRequiresCapOff");
                if (capOff.boolValue)
                    continue;
                capOff.boolValue = true;
                values.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            if (changed)
                PrefabUtility.SavePrefabAsset(prefab);
            Note($"Spray '{prefab.name}'", changed ? "set" : "already set", $"{path}: sprays only with the cap off");
        }

        Summary("Spray only with the cap off");
    }

    /// <summary>The glass of every bottle. <c>BottleVisibilityTests</c> checks that it never disappears.</summary>
    static Material GlassMaterial()
    {
        // Phase 4: clear glass with Fresnel reflections, a thick base and a rim glow from the sun (Perfume/BottleGlass).
        // It reflects the sky photo of the current tone.
        var glass = new Material(Shader.Find("Perfume/BottleGlass"));
        glass.SetTexture("_CubeDawn", SkyCube("Dawn"));
        glass.SetTexture("_CubeMidday", SkyCube("Midday"));
        glass.SetTexture("_CubeSunset", SkyCube("Sunset"));
        glass.SetFloat("_ToneCubes", 1f);
        glass.EnableKeyword("_TONE_CUBES");
        // Round 1 (shader-artist): hue-neutral clear glass that stays visible against pale skies and walls
        // (BottleVisibilityTests), with a soft sun rim and a brightness floor so it stays the cleanest object in view.
        glass.SetColor("_Tint", new Color(0.80f, 0.83f, 0.82f, 0.03f));
        glass.SetColor("_EdgeTint", new Color(0.30f, 0.35f, 0.33f, 0.55f));
        glass.SetFloat("_EdgeStart", 0.35f);
        glass.SetColor("_BaseTint", new Color(0.50f, 0.60f, 0.57f, 0.30f));
        glass.SetFloat("_BaseLine", 0.6f);
        glass.SetFloat("_Refraction", 0.3f);
        glass.SetFloat("_F0", 0.05f);
        glass.SetFloat("_Reflectivity", 1f);
        glass.SetFloat("_RimStrength", 0.3f);
        glass.SetFloat("_RimHue", 0.5f);
        glass.SetFloat("_RimPower", 4f);
        glass.SetFloat("_NeutralLight", 1f);
        glass.SetFloat("_ReflectionHue", 0.3f);
        glass.SetFloat("_MinLight", 0.35f);
        glass.SetFloat("_MaxLight", 0.8f);
        glass.SetFloat("_HighlightStrength", 1f);
        glass.renderQueue = 3010;
        return SaveAsset(glass, $"{k_Materials}/MG_Glass.mat");
    }

    static Material LabelMaterial()
    {
        var label = DissolveMaterial("MG_Label", Color.white, 0.1f, GroupNever, map: AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Models/MojaveGhost/MG_Label.png"),
            specular: 0.05f, twoSided: true, backPlain: true);
        // The label is the same white with black type in every tone: tones may light it, never recolour it.
        label.SetFloat("_NeutralLight", 1f);
        // ... and never sinks into shade (round 1: at sunset it was mid-grey, darker than the scene).
        label.SetFloat("_MinLight", 0.75f);
        // ... nor is lit past white, which washed out the thin type in the dawn sun (Phase 5.1).
        label.SetFloat("_MaxLight", 1f);
        EditorUtility.SetDirty(label);
        return label;
    }

    static GameObject BuildBottle(string prefabPath, bool empty)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(k_ModelBottle);
        if (model == null)
            throw new System.InvalidOperationException($"Bottle model missing: {k_ModelBottle} (run Tools/Blender/build_mojave_ghost_bottle.py).");

        var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(prefabPath));
        var modelGo = Object.Instantiate(model, root.transform);
        modelGo.name = "Model";
        Transform Part(string n) => modelGo.GetComponentsInChildren<Transform>(true).First(t => t.name == n);

        // The label must face the visitor, who stands on the -Z side of the table.
        var label = Part("Label").GetComponent<Renderer>();
        if (label.bounds.center.z > 0f)
            modelGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        var glass = GlassMaterial();
        // The liquid stays level when the bottle tilts (Perfume/Liquid): the plane through its centre, at its upright top.
        var liquidMesh = Part("Liquid").GetComponent<MeshFilter>().sharedMesh.bounds;
        var liquid = SaveAsset(new Material(Shader.Find("Perfume/Liquid")) { renderQueue = 3000 }, $"{k_Materials}/MG_Liquid.mat");
        liquid.SetVector("_FillCentre", liquidMesh.center);
        liquid.SetFloat("_Fill", liquidMesh.extents.y - 0.0005f);
        // Below the wall thickness over the inner radius (2 mm / 28 mm), or the widened liquid pokes through the glass.
        liquid.SetFloat("_Refraction", 0.06f);
        liquid.SetFloat("_NeutralLight", 1f);
        liquid.SetFloat("_MinLight", 0.35f);
        liquid.SetFloat("_MaxLight", 0.8f);
        liquid.SetColor("_Color", new Color(0.80f, 0.74f, 0.52f, 0.18f));
        liquid.SetColor("_SurfaceColor", new Color(0.90f, 0.85f, 0.68f, 0.14f));
        liquid.SetColor("_EdgeColor", new Color(1f, 0.98f, 0.92f, 0.65f));
        liquid.SetFloat("_LineWidth", 0.0012f);
        liquid.SetFloat("_LineShade", 0.3f);
        EditorUtility.SetDirty(liquid);
        // A true glossy black (round 1 review: the cap read mid-grey, because it reflected 35 % of the bright sky).
        var cap = DissolveMaterial("MG_Cap", Hex("#111111"), 0.85f, GroupNever, specular: 1f, reflectivity: 0.08f);
        var metal = DissolveMaterial("MG_Metal", new Color(0.35f, 0.36f, 0.37f), 0.85f, GroupNever, specular: 0.9f, reflectivity: 0.95f);
        var labelMat = LabelMaterial();

        // The solid base: 10 mm of glass above the bottom of the glass mesh (blender-product, 100 ml model).
        glass.SetFloat("_BaseBottom", Part("GlassBody").GetComponent<MeshFilter>().sharedMesh.bounds.min.y);
        glass.SetFloat("_BaseThickness", 0.010f);
        EditorUtility.SetDirty(glass);
        Part("GlassBody").GetComponent<Renderer>().sharedMaterial = glass;
        Part("Liquid").GetComponent<Renderer>().sharedMaterial = liquid;
        Part("Collar").GetComponent<Renderer>().sharedMaterial = metal;
        Part("Sprayer").GetComponent<Renderer>().sharedMaterial = metal;
        Part("SprayHole").GetComponent<Renderer>().sharedMaterial = cap;
        Part("Cap").GetComponent<Renderer>().sharedMaterial = cap;
        label.sharedMaterial = labelMat;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // Physics: a box around the glass (cap excluded), gravity on, not kinematic. Boxes are far cheaper
        // than mesh colliders on moving objects (Session 7, CPU suspects) and fit this squared flacon well.
        var bodyCollider = FitBox(Part("GlassBody").gameObject);
        var body = root.AddComponent<Rigidbody>();
        body.mass = 0.34f;
        body.useGravity = true;
        body.isKinematic = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        var attach = new GameObject("Attach").transform;
        attach.SetParent(root.transform, false);
        attach.localPosition = new Vector3(0f, 0.028f, 0f);

        var grab = root.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        grab.throwOnDetach = false;
        // A hand holds the bottle where its fingers touched it (dynamic attach, kept on the glass), not by the
        // middle of the glass, so the fingers rest on the surface. No smoothing: the bottle must not trail the hand.
        // Sockets still seat it by the fixed attach point.
        grab.useDynamicAttach = true;
        grab.matchAttachPosition = true;
        grab.matchAttachRotation = true;
        grab.snapToColliderVolume = true;
        grab.smoothPosition = false;
        grab.smoothRotation = false;
        grab.attachTransform = attach;
        grab.interactionLayers = (1 << k_DefaultLayer) | (1 << k_BottleLayer);
        grab.colliders.Clear();
        grab.colliders.Add(bodyCollider);
        // Tracked hands pick the bottle up with a closed hand, not a pinch (base notes step 1); controllers as before.
        root.AddComponent<ClosedHandGrip>();

        var audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.minDistance = 0.3f;
        audio.maxDistance = 6f;

        // Cap: separate grab (taken off only while the bottle is held), magnetic seat, kinematic while on, falls once let go.
        var capTf = Part("Cap");
        var seat = new GameObject("CapSeat").transform;
        seat.SetParent(root.transform, false);
        seat.SetPositionAndRotation(capTf.position, capTf.rotation);
        capTf.SetParent(root.transform, true);
        var capCollider = FitBox(capTf.gameObject);
        // Kinematic while seated (it rides on the bottle); PerfumeCap makes it dynamic once it is let go off the bottle.
        // Light, and with continuous collision, so the small cap never falls through a thin table top. No interpolation
        // while seated (an interpolated kinematic child lags behind the moving bottle); PerfumeCap turns it on when loose.
        var capBody = capTf.gameObject.AddComponent<Rigidbody>();
        capBody.mass = 0.03f;
        capBody.isKinematic = true;
        capBody.useGravity = false;
        capBody.interpolation = RigidbodyInterpolation.None;
        capBody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        var capGrab = capTf.gameObject.AddComponent<XRGrabInteractable>();
        capGrab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        capGrab.throwOnDetach = false;
        capGrab.retainTransformParent = false;
        capGrab.interactionLayers = 1 << k_DefaultLayer;
        capGrab.colliders.Clear();
        capGrab.colliders.Add(capCollider);
        var capAudio = capTf.gameObject.AddComponent<AudioSource>();
        capAudio.playOnAwake = false;
        capAudio.spatialBlend = 1f;
        capAudio.minDistance = 0.3f;
        var capComp = capTf.gameObject.AddComponent<PerfumeCap>();
        Set(capComp, "m_Seat", seat);
        Set(capComp, "m_Audio", capAudio);
        Set(capComp, "m_Click", Clip("Cap_Click"));

        // Mist from the actuator's hole, away from the visitor (2026-12-21): the label side faces the visitor, so the hole
        // (modelled on the label side) is turned to the other side of the nozzle, and the mist leaves it k_MistRise degrees
        // above the horizontal, out of the hole, never at the face.
        var hole = Part("SprayHole");
        var front = new Vector3(label.bounds.center.x, 0f, label.bounds.center.z).normalized;
        var axis = new Vector3(root.transform.position.x, 0f, root.transform.position.z);
        if (Vector3.Dot(new Vector3(hole.position.x, 0f, hole.position.z) - axis, front) > 0f)
            hole.RotateAround(axis, Vector3.up, 180f);
        var mist = BuildMist(root.transform, hole.position - front * 0.002f, MistDirection(front));
        // Where a puff counts as reaching the strip, and where the strip flies when the cap comes off: 12 cm out on the
        // mist's side, 2 cm below the hole (about 9.5 degrees below level, so 19.5 degrees from the 10-degree mist).
        var stripAim = new GameObject("Strip Aim");
        stripAim.transform.SetParent(root.transform, false);
        stripAim.transform.position = hole.position + StripAimOffset(front);

        // Press to spray: a fingertip pushing the nozzle 6 mm down, with the cap off (with it on, the bottle refuses the press).
        const float travel = 0.006f;
        var sprayer = Part("Sprayer");
        var nozzle = sprayer.GetComponent<Renderer>().bounds;
        var capTop = capTf.GetComponent<Renderer>().bounds.max.y;
        var press = new GameObject("Press");
        press.transform.SetParent(root.transform, false);
        press.transform.localPosition = new Vector3(nozzle.center.x, capTop - travel, nozzle.center.z);
        var pad = press.AddComponent<BoxCollider>();
        pad.center = new Vector3(0f, travel * 0.5f, 0f);
        pad.size = new Vector3(0.026f, travel, 0.026f);
        var pressable = press.AddComponent<XRSimpleInteractable>();
        pressable.interactionLayers = 1 << k_DefaultLayer;
        pressable.colliders.Clear();
        pressable.colliders.Add(pad);
        var poke = press.AddComponent<XRPokeFilter>();
        poke.pokeInteractable = pressable;
        poke.pokeCollider = pad;
        poke.pokeConfiguration = new PokeThresholdDatumProperty(new PokeThresholdData
        {
            // NegativeY: the fingertip travels down (XRI flips the plain axes: Y would mean a push upwards).
            pokeDirection = PokeAxis.NegativeY,
            interactionDepthOffset = 0f,
            enablePokeAngleThreshold = true,
            pokeAngleThreshold = 45f,
        });
        var pressToSpray = press.AddComponent<PressToSpray>();
        Set(pressToSpray, "m_CapOnHeight", capTop - travel);
        Set(pressToSpray, "m_CapOffHeight", nozzle.max.y - travel);
        Set(pressToSpray, "m_Dip", new Object[] { sprayer, hole });

        var glow = new List<Object> { capTf.GetComponent<Renderer>() };
        if (empty)
        {
            // Nothing inside and nothing printed: the slot's owner replaces it with their own bottle.
            Object.DestroyImmediate(Part("Liquid").gameObject);
            Object.DestroyImmediate(label.gameObject);
            glow.Add(Part("Collar").GetComponent<Renderer>());
        }
        else
        {
            glow.Add(label);
        }

        var bottle = root.AddComponent<PerfumeBottle>();
        Set(bottle, "m_Cap", capComp);

        // A soft contact shadow, only while the bottle stands somewhere (off in the prefab, ContactShadow shows it).
        var contact = PerfumeSetup.Part("Contact Shadow", root.transform, GroundQuad(), BlobShadowMaterial("M_BottleShadow", GroupNever, 0.85f), new Vector3(0f, 0.0015f, 0f), isStatic: false);
        contact.transform.localScale = new Vector3(0.15f, 1f, 0.15f);
        contact.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        contact.SetActive(false);
        var contactShadow = root.AddComponent<ContactShadow>();
        Set(contactShadow, "m_Bottle", bottle);
        Set(contactShadow, "m_Shadow", contact);
        if (!empty)
            Set(root.AddComponent<LiquidWobble>(), "m_Liquid", Part("Liquid").GetComponent<Renderer>());
        Set(bottle, "m_GlowRenderers", glow.ToArray());
        Set(bottle, "m_Audio", audio);
        Set(bottle, "m_Clink", Clip("Glass_Clink"));
        Set(bottle, "m_Hiss", Clip("Spray_Hiss"));
        Set(bottle, "m_Mist", mist);
        Set(bottle, "m_StripAim", stripAim.transform);
        Set(capComp, "m_Bottle", bottle);
        Set(pressToSpray, "m_Bottle", bottle);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        var tris = prefab.GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh.triangles.Length / 3);
        Note(empty ? "Empty bottle prefab" : "Bottle prefab", "set", $"{prefabPath}, {tris} triangles, materials: " + (empty ? "glass, cap, metal (no liquid, no label)" : "glass, liquid, cap, metal + label"));
        return prefab;
    }

    /// <summary>A box collider around a part's mesh.</summary>
    static BoxCollider FitBox(GameObject part)
    {
        var bounds = part.GetComponent<MeshFilter>().sharedMesh.bounds;
        var box = part.AddComponent<BoxCollider>();
        box.center = bounds.center;
        box.size = bounds.size;
        return box;
    }

    /// <summary>Degrees above the horizontal at which the mist leaves the nozzle.</summary>
    const float k_MistRise = 10f;

    /// <summary>The mist's direction: away from the label side (<paramref name="front"/>, towards the visitor), tilted up.</summary>
    public static Vector3 MistDirection(Vector3 front)
    {
        var away = -new Vector3(front.x, 0f, front.z).normalized;
        return (away * Mathf.Cos(k_MistRise * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(k_MistRise * Mathf.Deg2Rad)).normalized;
    }

    /// <summary>The strip's aim point from the nozzle: 12 cm out, away from the label side, and 3 cm down.</summary>
    public static Vector3 StripAimOffset(Vector3 front) => -new Vector3(front.x, 0f, front.z).normalized * 0.12f + Vector3.down * 0.02f;

    /// <summary>A burst-only mist: at most 150 particles, at most 1.2 s each.</summary>
    static ParticleSystem BuildMist(Transform parent, Vector3 worldPosition, Vector3 direction)
    {
        var go = new GameObject("Mist");
        go.transform.SetParent(parent, false);
        go.transform.position = worldPosition;
        go.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        var system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.maxParticles = 150;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.022f);
        main.startColor = new Color(1f, 1f, 0.97f, 0.55f);
        main.gravityModifier = -0.02f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = system.emission;
        emission.rateOverTime = 0f;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 14f;
        shape.radius = 0.001f;
        var drag = system.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.drag = 2.5f;
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        fade.color = FadeInOut(0.05f, 0.5f);
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = ParticleMaterial("M_Particle_Dot", SoftDot());
        renderer.maxParticleSize = 0.05f;
        return system;
    }
}
