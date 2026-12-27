using System.Linq;
using Perfume;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

/// <summary>
/// Base notes step 1: the closed-hand grab. Each tracked hand's Near-Far interactor gets a <see cref="HandGripInput"/>
/// as its select input, wrapping the pinch reader it had (the sample's release-threshold reader), plus its own
/// <see cref="XRHandTrackingEvents"/> for the finger curl (the hand visuals' own ones are switched off until runtime
/// picks the platform). The bottle prefab gets <see cref="ClosedHandGrip"/> in BuildBottle. Safe to run again.
/// </summary>
public static partial class PerfumeSetup
{
    [MenuItem(k_Menu + "6d Closed-Hand Grab (hands in Core)", priority = 59)]
    public static void SetUpClosedHandGrab()
    {
        var scene = OpenScene(SessionManager.ScenePath);
        var origin = All<XROrigin>().FirstOrDefault();
        if (origin == null)
        {
            Debug.LogError("[Perfume] No XR Origin in Core: run '6a Build Core' first.");
            return;
        }

        ConfigureHandGrip(origin);
        SaveScene(scene);
        Summary("Closed-hand grab");
    }

    [MenuItem(k_Menu + "6e Thumb Press (hands in Core)", priority = 59)]
    public static void SetUpThumbPress()
    {
        var scene = OpenScene(SessionManager.ScenePath);
        var origin = All<XROrigin>().FirstOrDefault();
        if (origin == null)
        {
            Debug.LogError("[Perfume] No XR Origin in Core: run '6a Build Core' first.");
            return;
        }

        ConfigureThumbPress(origin);
        SaveScene(scene);
        Summary("Thumb press");
    }

    [MenuItem(k_Menu + "6h One-Hand Press (hands in Core)", priority = 59)]
    public static void SetUpOneHandPress()
    {
        var scene = OpenScene(SessionManager.ScenePath);
        var origin = All<XROrigin>().FirstOrDefault();
        if (origin == null)
        {
            Debug.LogError("[Perfume] No XR Origin in Core: run '6a Build Core' first.");
            return;
        }

        ConfigureHandGrip(origin);
        ConfigureOneHandPress(origin);
        SaveScene(scene);
        Summary("One-hand press");
    }

    [MenuItem(k_Menu + "6g Hand Tint Parts Off (hands in Core)", priority = 59)]
    public static void SwitchHandTintsOff()
    {
        var scene = OpenScene(SessionManager.ScenePath);
        var origin = All<XROrigin>().FirstOrDefault();
        if (origin == null)
        {
            Debug.LogError("[Perfume] No XR Origin in Core: run '6a Build Core' first.");
            return;
        }

        ConfigureHandTints(origin);
        SaveScene(scene);
        Summary("Hand tint parts");
    }

    /// <summary>
    /// Switches off the sample's objects that tint the hands and the pinch pointer on hover and grab. They write to the
    /// sample's own materials (a second hand material, _FingerColor_1, _BaseColor, _RimPower); with M_Hand they show
    /// nothing and log errors on every frame. Pointing them at M_Hand instead would hide the fade of
    /// <see cref="TrackedHand"/>: a property block for one material wins over the renderer's.
    /// </summary>
    static void ConfigureHandTints(XROrigin origin)
    {
        var modality = origin.GetComponentInChildren<XRInputModalityManager>(true);
        foreach (var hand in modality == null ? new GameObject[0] : new[] { modality.leftHand, modality.rightHand })
        {
            if (hand == null)
                continue;
#pragma warning disable CS0618 // The sample hands still use XRI's deprecated affordance system.
            var tints = hand.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.AffordanceSystem.Rendering.MaterialPropertyBlockHelper>(true);
#pragma warning restore CS0618
            foreach (var tint in tints)
            {
                tint.gameObject.SetActive(false);
                EditorUtility.SetDirty(tint.gameObject);
                PrefabUtility.RecordPrefabInstancePropertyModifications(tint.gameObject);
            }

            Note($"Hand tint '{hand.name}'", "off", $"{tints.Length} object(s) of the sample that tint materials our hands do not have");
        }
    }

    /// <summary>
    /// Spraying with the thumb while the bottle is held (2026-12-21): each tracked hand gets a 'Thumb Press' object with
    /// a <see cref="ThumbPress"/>: the thumb tip pushing down near the top of the bottle this hand holds sprays (no poke
    /// interactor since the second version; an old one is removed; third version: within 8 cm of the top, not below half
    /// its height). Needs the closed-hand grab (6d) for the hand's grip input and joint events. Also the 'Thumb Readout'
    /// tuning aid (<see cref="ThumbReadout"/>), off when first made; a rerun keeps it on or off (menu 6f switches it).
    /// Spray flow (2026-12-21): the ThumbPress components are switched off (code, objects and menu kept).
    /// Adds or updates, never duplicates.
    /// </summary>
    static void ConfigureThumbPress(XROrigin origin)
    {
        var modality = origin.GetComponentInChildren<XRInputModalityManager>(true);
        if (modality == null)
        {
            Note("Thumb press", "MISSING", "no XR Input Modality Manager, so no hands found");
            return;
        }

        var thumbs = new System.Collections.Generic.List<ThumbPress>();
        foreach (var (hand, side) in new[] { (modality.leftHand, Handedness.Left), (modality.rightHand, Handedness.Right) })
        {
            if (hand == null)
                continue;
            var grip = hand.GetComponentsInChildren<HandGripInput>(true).FirstOrDefault();
            var tracking = grip != null ? grip.GetComponent<XRHandTrackingEvents>() : null;
            if (grip == null || tracking == null)
            {
                Note($"Thumb press '{side}'", "MISSING", "no HandGripInput with joint events on this hand: run 6d first");
                continue;
            }

            var existing = hand.transform.Find("Thumb Press");
            var go = existing != null ? existing.gameObject : new GameObject("Thumb Press");
            go.transform.SetParent(hand.transform, false);
            // Second version (2026-12-21): no poke any more; the thumb pushes down near the top (ThumbPress).
            var oldPoke = go.GetComponent<XRPokeInteractor>();
            if (oldPoke != null)
                Object.DestroyImmediate(oldPoke);
            var thumb = go.GetComponent<ThumbPress>() ?? go.AddComponent<ThumbPress>();
            Set(thumb, "m_Tracking", tracking);
            Set(thumb, "m_Grip", grip);
            var values = new SerializedObject(thumb);
            values.FindProperty("m_Reach").floatValue = 0.08f;
            values.FindProperty("m_LowestFraction").floatValue = 0.5f;
            values.ApplyModifiedPropertiesWithoutUndo();
            // Spray flow (2026-12-21): the free hand's index sprays; the thumb press stays in the scene, switched off.
            thumb.enabled = false;
            foreach (var changed in new Object[] { go, thumb })
                EditorUtility.SetDirty(changed);
            thumbs.Add(thumb);
            Note($"Thumb press '{side}'", existing != null ? "updated" : "set", "kept but OFF (spray flow: the free hand's index sprays); when on, the thumb tip pushing down within 8 cm of the top");
        }

        ConfigureThumbReadout(origin, thumbs);
    }

    const string k_ThumbReadout = "Thumb Readout";

    static void ConfigureThumbReadout(XROrigin origin, System.Collections.Generic.List<ThumbPress> thumbs)
    {
        var existing = origin.transform.Find(k_ThumbReadout);
        if (existing != null && existing.TryGetComponent<ThumbReadout>(out var kept))
        {
            Set(kept, "m_Thumbs", thumbs.Cast<Object>());
            MakeReadoutUntouchable(existing.gameObject);
            EditorUtility.SetDirty(kept);
            Note("Thumb readout", existing.gameObject.activeSelf ? "ON" : "off", "already there; switch with menu 6f, keep off for participants");
            return;
        }

        var wasOn = false;
        var canvas = WorldCanvas(k_ThumbReadout, origin.transform, new Vector2(130f, 24f), origin.transform.position, Quaternion.identity, false);
        canvas.GetComponent<Canvas>().enabled = false;
        Panel(canvas, new Color(0f, 0f, 0f, 0.7f));
        var text = Text(canvas, "Text", "", 6f, TMPro.FontStyles.Normal, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), new Color(1f, 0.95f, 0.4f), TMPro.TextAlignmentOptions.Center);
        var readout = canvas.gameObject.AddComponent<ThumbReadout>();
        Set(readout, "m_Text", text);
        Set(readout, "m_Thumbs", thumbs.Cast<Object>());
        MakeReadoutUntouchable(canvas.gameObject);
        canvas.gameObject.SetActive(wasOn);
        Note("Thumb readout", wasOn ? "ON" : "off", "a tuning aid showing the thumb's distance and push above the held bottle; switch with menu 6f, keep off for participants");
    }

    /// <summary>
    /// The scan wants every world canvas to keep its Tracked Device Graphic Raycaster; the readout keeps it but blocks and
    /// catches nothing (no raycast targets, a canvas group that does not block).
    /// </summary>
    static void MakeReadoutUntouchable(GameObject readout)
    {
        if (!readout.TryGetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>(out _))
            readout.AddComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>();
        if (!readout.TryGetComponent<CanvasGroup>(out var group))
            group = readout.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        foreach (var graphic in readout.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
            graphic.raycastTarget = false;
    }

    [MenuItem(k_Menu + "6f Thumb Readout On or Off (tuning aid)", priority = 59)]
    public static void ToggleThumbReadout()
    {
        var scene = OpenScene(SessionManager.ScenePath);
        var origin = All<XROrigin>().FirstOrDefault();
        var readout = origin != null ? origin.transform.Find(k_ThumbReadout) : null;
        if (readout == null)
        {
            Debug.LogError("[Perfume] No Thumb Readout in Core: run '6e Thumb Press' first.");
            return;
        }

        SetThumbReadout(!readout.gameObject.activeSelf);
        SaveScene(scene);
    }

    /// <summary>Switches the thumb readout in the open Core scene; true if it was found.</summary>
    public static bool SetThumbReadout(bool on)
    {
        var origin = All<XROrigin>().FirstOrDefault();
        var readout = origin != null ? origin.transform.Find(k_ThumbReadout) : null;
        if (readout == null)
            return false;
        readout.gameObject.SetActive(on);
        EditorUtility.SetDirty(readout.gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(readout.gameObject.scene);
        Debug.Log($"[Perfume] Thumb readout {(on ? "ON (tuning only, not for participants)" : "off")}.");
        return true;
    }

    const string k_HandSettings = "Assets/Perfume/HandSettings.asset";

    /// <summary>Every value of the hand interaction; made once with the starting values, then kept as tuned.</summary>
    static HandSettings EnsureHandSettings()
    {
        var settings = AssetDatabase.LoadAssetAtPath<HandSettings>(k_HandSettings);
        if (settings != null)
            return settings;
        settings = ScriptableObject.CreateInstance<HandSettings>();
        AssetDatabase.CreateAsset(settings, k_HandSettings);
        AssetDatabase.SaveAssets();
        return settings;
    }

    /// <summary>
    /// Phase 6.1: each tracked hand gets a 'One-Hand Press' object (<see cref="OneHandPress"/>), and Core the 'One-Hand
    /// Readout' (<see cref="OneHandReadout"/>), off when first made; a rerun keeps it on or off (menu 6i switches it).
    /// Needs the closed-hand grab (6d) for the hand's joint events. Adds or updates, never duplicates.
    /// </summary>
    static void ConfigureOneHandPress(XROrigin origin)
    {
        var modality = origin.GetComponentInChildren<XRInputModalityManager>(true);
        if (modality == null)
        {
            Note("One-hand press", "MISSING", "no XR Input Modality Manager, so no hands found");
            return;
        }

        var presses = new System.Collections.Generic.List<Object>();
        foreach (var hand in new[] { modality.leftHand, modality.rightHand })
        {
            var grip = hand != null ? hand.GetComponentInChildren<HandGripInput>(true) : null;
            if (grip == null || !grip.TryGetComponent<XRHandTrackingEvents>(out var tracking))
            {
                Note("One-hand press", "MISSING", "a hand without HandGripInput and joint events: run 6d first");
                continue;
            }

            var existing = hand.transform.Find("One-Hand Press");
            var go = existing != null ? existing.gameObject : new GameObject("One-Hand Press");
            go.transform.SetParent(hand.transform, false);
            var press = go.GetComponent<OneHandPress>() ?? go.AddComponent<OneHandPress>();
            Set(press, "m_Tracking", tracking);
            Set(press, "m_Settings", EnsureHandSettings());
            EditorUtility.SetDirty(go);
            presses.Add(press);
            Note($"One-hand press '{hand.name}'", existing != null ? "updated" : "set", "the index finger of the hand that holds the bottle presses the nozzle");
        }

        ConfigureOneHandReadout(origin, presses);
    }

    const string k_OneHandReadout = "One-Hand Readout";

    static void ConfigureOneHandReadout(XROrigin origin, System.Collections.Generic.List<Object> presses)
    {
        var existing = origin.transform.Find(k_OneHandReadout);
        if (existing != null)
        {
            Set(existing.GetComponent<OneHandReadout>(), "m_Hands", presses);
            Note("One-hand readout", existing.gameObject.activeSelf ? "ON" : "off", "already there; switch with menu 6i, keep off for participants");
            return;
        }

        var canvas = WorldCanvas(k_OneHandReadout, origin.transform, new Vector2(150f, 34f), origin.transform.position, Quaternion.identity, false);
        canvas.GetComponent<Canvas>().enabled = false;
        Panel(canvas, new Color(0f, 0f, 0f, 0.7f));
        var text = Text(canvas, "Text", "", 6f, TMPro.FontStyles.Normal, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), new Color(1f, 0.95f, 0.4f), TMPro.TextAlignmentOptions.Center);
        var readout = canvas.gameObject.AddComponent<OneHandReadout>();
        Set(readout, "m_Text", text);
        Set(readout, "m_Hands", presses);
        MakeReadoutUntouchable(canvas.gameObject);
        canvas.gameObject.SetActive(false);
        Note("One-hand readout", "off", "a tuning aid that shows and records why a press did or did not spray; switch with menu 6i, keep off for participants");
    }

    [MenuItem(k_Menu + "6i One-Hand Readout On or Off (tuning aid)", priority = 59)]
    public static void ToggleOneHandReadout()
    {
        var scene = OpenScene(SessionManager.ScenePath);
        var origin = All<XROrigin>().FirstOrDefault();
        var readout = origin != null ? origin.transform.Find(k_OneHandReadout) : null;
        if (readout == null)
        {
            Debug.LogError("[Perfume] No One-Hand Readout in Core: run '6h One-Hand Press' first.");
            return;
        }

        readout.gameObject.SetActive(!readout.gameObject.activeSelf);
        EditorUtility.SetDirty(readout.gameObject);
        SetFingerReadouts(origin, readout.gameObject.activeSelf);
        SaveScene(scene);
        Debug.Log($"[Perfume] One-hand readout {(readout.gameObject.activeSelf ? "ON (tuning only, not for participants)" : "off")}.");
    }

    static void ConfigureHandGrip(XROrigin origin)
    {
        var modality = origin.GetComponentInChildren<XRInputModalityManager>(true);
        if (modality == null)
        {
            Note("Closed-hand grab", "MISSING", "no XR Input Modality Manager, so no hands found");
            return;
        }

        foreach (var (hand, side) in new[] { (modality.leftHand, Handedness.Left), (modality.rightHand, Handedness.Right) })
        {
            if (hand == null)
                continue;
            foreach (var interactor in hand.GetComponentsInChildren<NearFarInteractor>(true))
            {
                ConfigureHandGrip(interactor, side);
                ConfigureGripAnchor(interactor, side);
            }
        }
    }

    static void ConfigureHandGrip(NearFarInteractor interactor, Handedness side)
    {
        var go = interactor.gameObject;
        if (!go.TryGetComponent<HandGripInput>(out var input))
            input = go.AddComponent<HandGripInput>();
        if (!go.TryGetComponent<XRHandTrackingEvents>(out var tracking))
            tracking = go.AddComponent<XRHandTrackingEvents>();
        tracking.handedness = side;
        tracking.updateType = XRHandTrackingEvents.UpdateTypes.Dynamic;

        // On a second run the interactor already reads the HandGripInput: keep the pinch it wraps.
        var current = interactor.selectInput.inputSourceMode == XRInputButtonReader.InputSourceMode.ObjectReference
            ? interactor.selectInput.GetObjectReference()
            : null;
        var pinch = current is HandGripInput ? input.Pinch.GetObjectReference() : current;
        if (pinch == null || pinch is HandGripInput)
        {
            Note($"Closed-hand grab '{side}'", "MISSING", $"'{interactor.name}' has no pinch reader to wrap (select mode {interactor.selectInput.inputSourceMode}); left unchanged");
            return;
        }

        input.Wire(interactor, tracking, pinch);
        Set(input, "m_Settings", EnsureHandSettings());
        interactor.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ObjectReference;
        interactor.selectInput.SetObjectReference(input);
        // Among several things within reach the one whose surface is nearest, not the one whose middle is (Phase 6.2).
        interactor.nearCasterSortingStrategy = NearFarInteractor.NearCasterSortingStrategy.ClosestPointOnCollider;
        UseHandReach(interactor);
        // Quest test of 26 Dec: things flew to the hand from afar. Everything is within an arm's reach, so hands need no ray.
        interactor.enableFarCasting = false;
        SetPinchLimits(pinch as Component, EnsureHandSettings());

        foreach (var changed in new Object[] { interactor, input, tracking })
        {
            EditorUtility.SetDirty(changed);
            PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
        }

        Note($"Closed-hand grab '{side}'", "set", $"'{interactor.name}' selects through HandGripInput (fist on ClosedHandGrip objects, else pinch from '{(pinch as Component)?.name}')");
    }

    /// <summary>How close thumb and index must come for a pinch, and how far apart they let go (the sample's reader, not our code).</summary>
    static void SetPinchLimits(Object pinch, HandSettings settings)
    {
        var reader = new SerializedObject(pinch);
        reader.FindProperty("m_PressThreshold").floatValue = settings.pinchPress;
        reader.FindProperty("m_ReleaseThreshold").floatValue = settings.pinchRelease;
        reader.ApplyModifiedProperties();
    }

    /// <summary>
    /// The hand looks for near things with <see cref="HandReach"/>, on an object of its own (a hand's object takes only one
    /// caster), with the settings of the sample's caster it replaces. Safe to run again.
    /// </summary>
    static void UseHandReach(NearFarInteractor interactor)
    {
        if (interactor.nearInteractionCaster is HandReach || !(interactor.nearInteractionCaster is SphereInteractionCaster old))
            return;
        var go = new GameObject("Hand Reach");
        go.transform.SetParent(old.transform, false);
        var reach = go.AddComponent<HandReach>();
        var to = new SerializedObject(reach);
        var from = new SerializedObject(old).GetIterator();
        for (var enter = true; from.NextVisible(enter); enter = false)
            if (from.name != "m_Script")
                to.CopyFromSerializedProperty(from);
        to.ApplyModifiedPropertiesWithoutUndo();
        interactor.nearInteractionCaster = reach;
    }

    /// <summary>
    /// 2026-12-21: the hand holds things by a 'Grip Anchor' (<see cref="GripAnchor"/>) instead of the sample's pinch pose,
    /// which moves with the thumb: it copies the pinch pose until the hand picks up a closed-hand object, then keeps its
    /// place on the palm until it lets go. The interactor's attach controller follows it. On a second run the anchor
    /// keeps the pinch pose it copies. Adds or updates, never duplicates.
    /// </summary>
    static void ConfigureGripAnchor(NearFarInteractor interactor, Handedness side)
    {
        if (!interactor.TryGetComponent<InteractionAttachController>(out var attach))
        {
            Note($"Grip anchor '{side}'", "MISSING", $"'{interactor.name}' has no InteractionAttachController; left unchanged");
            return;
        }

        var hand = interactor.transform.parent;
        var existing = hand.Find("Grip Anchor");
        var go = existing != null ? existing.gameObject : new GameObject("Grip Anchor");
        go.transform.SetParent(hand, false);
        var anchor = go.GetComponent<GripAnchor>() ?? go.AddComponent<GripAnchor>();
        var kept = new SerializedObject(anchor).FindProperty("m_Pinch").objectReferenceValue as Transform;
        var pinch = attach.transformToFollow != null && attach.transformToFollow != go.transform ? attach.transformToFollow : kept;
        if (pinch == null)
        {
            Note($"Grip anchor '{side}'", "MISSING", $"'{interactor.name}' follows nothing to copy; left unchanged");
            return;
        }

        if (existing == null)
            go.transform.SetPositionAndRotation(pinch.position, pinch.rotation);
        Set(anchor, "m_Pinch", pinch);
        Set(anchor, "m_Interactor", interactor);
        Set(anchor, "m_Tracking", interactor.GetComponent<XRHandTrackingEvents>());
        Set(anchor, "m_Settings", EnsureHandSettings());
        attach.transformToFollow = go.transform;
        foreach (var changed in new Object[] { go, anchor, attach })
        {
            EditorUtility.SetDirty(changed);
            PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
        }

        Note($"Grip anchor '{side}'", existing != null ? "updated" : "set", $"'{interactor.name}' holds by the palm while closed round an object, else by '{pinch.name}'");
    }
}
