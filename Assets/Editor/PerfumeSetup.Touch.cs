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
            var poke = hand.GetComponentInChildren<XRPokeInteractor>(true);
            Set(poke, "m_EnableUIInteraction", true);
            Set(poke, "m_ClickUIOnDown", true);
            ConfigureFingerReadout(hand.transform, poke.transform);
            Note($"Buttons '{hand.name}'", "set", "pressed by the tip of the index finger on contact; no ray and pinch");
        }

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
