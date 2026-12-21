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

    /// <summary>
    /// Spraying with the thumb while the bottle is held (2026-12-21): each tracked hand gets a 'Thumb Press' object with
    /// a <see cref="ThumbPress"/> and its own poke interactor (off until the hand holds a bottle with the thumb straight,
    /// not pinching), sized like the sample's index poke, on the Default interaction layer (the press target's), no UI.
    /// Needs the closed-hand grab (6d) for the hand's grip input and joint events. Adds or updates, never duplicates.
    /// </summary>
    static void ConfigureThumbPress(XROrigin origin)
    {
        var modality = origin.GetComponentInChildren<XRInputModalityManager>(true);
        if (modality == null)
        {
            Note("Thumb press", "MISSING", "no XR Input Modality Manager, so no hands found");
            return;
        }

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
            var poke = go.GetComponent<XRPokeInteractor>() ?? go.AddComponent<XRPokeInteractor>();
            poke.handedness = side == Handedness.Left ? InteractorHandedness.Left : InteractorHandedness.Right;
            poke.interactionLayers = 1 << k_DefaultLayer;
            poke.attachTransform = go.transform;
            poke.pokeDepth = 0.1f;
            poke.pokeWidth = 0.0075f;
            poke.pokeSelectWidth = 0.015f;
            poke.pokeHoverRadius = 0.015f;
            poke.pokeInteractionOffset = 0.005f;
            poke.enableUIInteraction = false;
            poke.enabled = false;
            var thumb = go.GetComponent<ThumbPress>() ?? go.AddComponent<ThumbPress>();
            Set(thumb, "m_Tracking", tracking);
            Set(thumb, "m_Grip", grip);
            Set(thumb, "m_Poke", poke);
            foreach (var changed in new Object[] { go, poke, thumb })
                EditorUtility.SetDirty(changed);
            Note($"Thumb press '{side}'", existing != null ? "updated" : "set", "a thumb-tip poke, on only while this hand holds a bottle with the thumb straight");
        }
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
        interactor.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ObjectReference;
        interactor.selectInput.SetObjectReference(input);

        foreach (var changed in new Object[] { interactor, input, tracking })
        {
            EditorUtility.SetDirty(changed);
            PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
        }

        Note($"Closed-hand grab '{side}'", "set", $"'{interactor.name}' selects through HandGripInput (fist on ClosedHandGrip objects, else pinch from '{(pinch as Component)?.name}')");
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
        attach.transformToFollow = go.transform;
        foreach (var changed in new Object[] { go, anchor, attach })
        {
            EditorUtility.SetDirty(changed);
            PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
        }

        Note($"Grip anchor '{side}'", existing != null ? "updated" : "set", $"'{interactor.name}' holds by the palm while closed round an object, else by '{pinch.name}'");
    }
}
