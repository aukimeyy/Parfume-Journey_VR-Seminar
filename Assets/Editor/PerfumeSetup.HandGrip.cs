using System.Linq;
using Perfume;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Hands;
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
                ConfigureHandGrip(interactor, side);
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
}
