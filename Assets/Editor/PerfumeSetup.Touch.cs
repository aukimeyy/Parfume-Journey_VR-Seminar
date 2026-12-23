using System.Collections.Generic;
using System.Linq;
using Perfume;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;

/// <summary>
/// Touching buttons with a fingertip (Phase 6.3), in Core: what the hands press buttons with, the buttons' click and the
/// view that shows whether the pressing point is the tracked fingertip. Part of "6a Build Core".
/// </summary>
public static partial class PerfumeSetup
{
    const string k_FingerReadout = "Finger Readout";

    /// <summary>
    /// On each tracked hand only the tip of the index finger reaches the buttons (its Poke Interactor, on contact); the far
    /// ray and pinch no longer do. Controllers, which only the team uses, keep theirs. Adds or updates, never duplicates.
    /// </summary>
    static void ConfigureTouch(XROrigin origin, Transform systems)
    {
        var modality = origin.GetComponentInChildren<XRInputModalityManager>(true);
        foreach (var hand in new[] { modality.leftHand, modality.rightHand })
        {
            foreach (var far in hand.GetComponentsInChildren<NearFarInteractor>(true))
                Set(far, "m_EnableUIInteraction", false);
            var poke = EnsureFingerPoke(origin, hand.GetComponentInChildren<XRPokeInteractor>(true));
            Set(poke, "m_EnableUIInteraction", true);
            Set(poke, "m_ClickUIOnDown", true);
            ConfigureFingerReadout(hand.transform, poke.transform);
            Note($"Buttons '{hand.name}'", "set", "pressed by the tip of the index finger on contact; no ray and pinch");
        }

        // An empty panel, out of sight. The toolkit (3.3.2) remembers a finger's last button until the finger is 10 cm away,
        // and meanwhile takes only buttons drawn before that one: on the start panel no OK after a digit. Every other panel
        // makes it forget, each frame; while the ID is typed this is the only other one.
        WorldCanvas("Finger Memory Reset", systems, Vector2.one, new Vector3(0f, -10f, 0f), Quaternion.identity, true);

        var click = new GameObject("Button Click");
        click.transform.SetParent(systems, false);
        var audio = click.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.clip = Clip("Button_Click");
        audio.volume = 0.6f;
        audio.spatialBlend = 1f;
        audio.minDistance = 0.5f;
        click.AddComponent<ButtonClick>();
        Note("Button click", audio.clip != null ? "set" : "MISSING", "Button_Click.wav, from the pressed button");
    }

    /// <summary>
    /// The rig's own Poke Interactor becomes ours (<see cref="FingerPoke"/>), with the same settings; everything in the rig
    /// that pointed to the old one points to the new one. Does nothing where that is done.
    /// </summary>
    static XRPokeInteractor EnsureFingerPoke(XROrigin origin, XRPokeInteractor old)
    {
        if (old is FingerPoke)
            return old;
        var users = new List<(Component component, string path)>();
        foreach (var component in origin.GetComponentsInChildren<Component>(true).Where(c => c != null && c != old))
        {
            var reference = new SerializedObject(component).GetIterator();
            while (reference.Next(true))
                if (reference.propertyType == SerializedPropertyType.ObjectReference && reference.objectReferenceValue == old)
                    users.Add((component, reference.propertyPath));
        }

        // One object holds only one interactor, so the settings wait elsewhere while the old one makes room.
        var place = old.gameObject;
        var parked = new GameObject("Parked") { hideFlags = HideFlags.HideAndDontSave };
        parked.SetActive(false);
        var settings = parked.AddComponent<XRPokeInteractor>();
        CopySettings(old, settings);
        Object.DestroyImmediate(old);
        var poke = place.AddComponent<FingerPoke>();
        CopySettings(settings, poke);
        Object.DestroyImmediate(parked);
        foreach (var (component, path) in users)
        {
            var user = new SerializedObject(component);
            user.FindProperty(path).objectReferenceValue = poke;
            user.ApplyModifiedPropertiesWithoutUndo();
        }

        Note($"Fingertip '{poke.transform.parent.name}'", "set", $"FingerPoke in place of the toolkit's Poke Interactor, {users.Count} references moved");
        return poke;
    }

    static void CopySettings(Component from, Component to)
    {
        var target = new SerializedObject(to);
        var property = new SerializedObject(from).GetIterator();
        for (var more = property.NextVisible(true); more; more = property.NextVisible(false))
            if (property.name != "m_Script")
                target.CopyFromSerializedProperty(property);
        target.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>The two points and their distance on one hand (<see cref="FingerReadout"/>); off when made, a rerun keeps it on or off.</summary>
    static void ConfigureFingerReadout(Transform hand, Transform poke)
    {
        var existing = hand.Find(k_FingerReadout);
        var on = existing != null && existing.gameObject.activeSelf;
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);
        var go = new GameObject(k_FingerReadout);
        go.transform.SetParent(hand, false);
        var canvas = WorldCanvas("Distance", go.transform, new Vector2(60f, 10f), hand.position, Quaternion.identity, false);
        var text = Text(canvas, "Text", "", 8f, TMPro.FontStyles.Normal, Vector2.zero, Vector2.one, new Color(1f, 0.95f, 0.4f), TMPro.TextAlignmentOptions.Center);
        var readout = go.AddComponent<FingerReadout>();
        Set(readout, "m_Tracking", hand.GetComponentInChildren<XRHandTrackingEvents>(true));
        Set(readout, "m_Poke", poke);
        Set(readout, "m_PokeDot", FingerDot("Pressing Point", go.transform, Hex("#E0A050"), 0.006f));
        Set(readout, "m_TipDot", FingerDot("Tracked Tip", go.transform, Hex("#3FA0FF"), 0.004f));
        Set(readout, "m_Text", text);
        MakeReadoutUntouchable(canvas.gameObject);
        go.SetActive(on);
    }

    static Transform FingerDot(string name, Transform parent, Color color, float size)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        material.SetColor("_BaseColor", color);
        var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dot.name = name;
        Object.DestroyImmediate(dot.GetComponent<Collider>());
        dot.transform.SetParent(parent, false);
        dot.transform.localScale = Vector3.one * size;
        var renderer = dot.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = SaveAsset(material, $"{k_Materials}/M_Finger_{name.Replace(" ", "")}.mat");
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return dot.transform;
    }

    /// <summary>Switches the finger points of both hands on or off, together with the one-hand readout.</summary>
    static void SetFingerReadouts(XROrigin origin, bool on)
    {
        foreach (var readout in origin.GetComponentsInChildren<FingerReadout>(true))
        {
            readout.gameObject.SetActive(on);
            EditorUtility.SetDirty(readout.gameObject);
        }
    }
}
