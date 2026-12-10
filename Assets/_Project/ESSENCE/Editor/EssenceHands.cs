using System;
using System.Collections.Generic;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.XR.Hands.OpenXR;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using Sample = UnityEditor.PackageManager.UI.Sample;

namespace Essence.EditorTools
{
    /// <summary>
    /// Hand tracking for ESSENCE. Imports XRI's Hands Interaction Demo sample, whose
    /// "XR Origin Hands (XR Rig)" is a variant of the Starter Assets rig already in the scene, enables the
    /// OpenXR hand features for Android (XR Hands then adds the hand-tracking entries to the Android
    /// manifest), and swaps the scene's rig for the hands variant while keeping its overrides. Hands and
    /// controllers both work; the rig switches to whichever is tracked.
    /// </summary>
    public static class EssenceHands
    {
        // The demo's hand visuals are variants of the XR Hands HandVisualizer models, so both are needed.
        static readonly (string package, string sample)[] k_Samples =
        {
            ("com.unity.xr.hands", "HandVisualizer"),
            ("com.unity.xr.interaction.toolkit", "Hands Interaction Demo"),
        };

        const string k_HandsDemoFolder = "Assets/Samples/XR Interaction Toolkit/3.3.2/Hands Interaction Demo";
        public const string HandsRigPath = "Assets/Samples/XR Interaction Toolkit/3.3.2/Hands Interaction Demo/Prefabs/XR Origin Hands (XR Rig).prefab";

        /// <summary>XRI interaction layer of the floor spots; hand Near-Far interactors include it.</summary>
        public const int HandTeleportLayer = 3;

        // Looked up by type: XR Hands' HandTracking shares its feature id string with OpenXR's
        // MicrosoftHandInteraction profile, which must stay off.
        static readonly Type[] k_HandFeatures = { typeof(HandTracking), typeof(MetaHandTrackingAim), typeof(HandInteractionProfile) };

        [MenuItem("Tools/ESSENCE/Enable Hand Tracking (Sample + OpenXR)", priority = 4)]
        public static void EnableHandTracking()
        {
            ImportHandsSample();
            EnableOpenXRFeatures();
        }

        /// <summary>
        /// Imports the samples that are missing. Prefabs imported before the models they derive from are
        /// re-imported afterwards. Sample scripts compile on the next domain reload.
        /// </summary>
        public static void ImportHandsSample()
        {
            var imported = false;
            foreach (var (package, sampleName) in k_Samples)
            {
                var sample = Sample.FindByPackage(package, string.Empty).FirstOrDefault(s => s.displayName == sampleName);
                if (string.IsNullOrEmpty(sample.displayName))
                {
                    Debug.LogError($"[ESSENCE] Sample '{sampleName}' not found in {package}.");
                    continue;
                }

                if (sample.isImported)
                {
                    Debug.Log($"[ESSENCE] Sample '{sampleName}' already imported at {sample.importPath}.");
                    continue;
                }

                var ok = sample.Import(Sample.ImportOptions.HideImportWindow | Sample.ImportOptions.OverridePreviousImports);
                imported |= ok;
                Debug.Log($"[ESSENCE] Sample '{sampleName}' import {(ok ? "ok" : "FAILED")} -> {sample.importPath}.");
            }

            AssetDatabase.Refresh();
            if (imported && AssetDatabase.IsValidFolder(k_HandsDemoFolder))
                AssetDatabase.ImportAsset($"{k_HandsDemoFolder}/Prefabs", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
        }

        public static void EnableOpenXRFeatures()
        {
            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (settings == null)
            {
                Debug.LogError("[ESSENCE] No OpenXR settings for Android.");
                return;
            }

            foreach (var type in k_HandFeatures)
            {
                var feature = settings.GetFeature(type);
                if (feature == null)
                {
                    Debug.LogError($"[ESSENCE] OpenXR feature {type.Name} not found for Android.");
                    continue;
                }

                feature.enabled = true;
                EditorUtility.SetDirty(feature);
            }

            // The HoloLens hand profile is switched off by name: its type is obsolete in this OpenXR version.
            foreach (var feature in settings.GetFeatures())
            {
                if (feature == null || !feature.enabled || feature.GetType().Name != "MicrosoftHandInteraction")
                    continue;
                feature.enabled = false;
                EditorUtility.SetDirty(feature);
            }

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[ESSENCE] Android OpenXR hand features: " + string.Join(", ", k_HandFeatures.Select(type => $"{type.Name}={IsFeatureEnabled(type)}")));
        }

        public static bool IsFeatureEnabled(Type type)
        {
            var feature = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android)?.GetFeature(type);
            return feature != null && feature.enabled;
        }

        public static bool AllFeaturesEnabled() => k_HandFeatures.All(IsFeatureEnabled);

        /// <summary>
        /// Replaces the scene's Starter Assets rig with the hands variant (matched by hierarchy, so the
        /// course and ESSENCE overrides stay) and lets the hand interactors reach the floor spots.
        /// Returns the rig's XR Origin; without the sample the controller-only rig is kept.
        /// </summary>
        public static XROrigin EnsureHandRig(XROrigin origin)
        {
            var handsRig = AssetDatabase.LoadAssetAtPath<GameObject>(HandsRigPath);
            if (handsRig == null)
            {
                Debug.LogWarning("[ESSENCE] Hands rig not found; the rig stays controller-only. Run Tools/ESSENCE/Enable Hand Tracking first.");
                return origin;
            }

            var root = PrefabUtility.GetOutermostPrefabInstanceRoot(origin.gameObject);
            if (root == null)
            {
                Debug.LogWarning("[ESSENCE] The XR Origin is not a prefab instance; the rig stays controller-only.");
                return origin;
            }

            if (PrefabUtility.GetCorrespondingObjectFromSource(root) != handsRig)
            {
                PrefabUtility.ReplacePrefabAssetOfPrefabInstance(root, handsRig, new PrefabReplacingSettings
                {
                    objectMatchMode = ObjectMatchMode.ByHierarchy,
                    prefabOverridesOptions = PrefabOverridesOptions.KeepAllPossibleOverrides,
                    changeRootNameToAssetName = false,
                }, InteractionMode.AutomatedAction);
                Debug.Log($"[ESSENCE] XR rig now uses {handsRig.name} (hands and controllers).");
            }

            origin = root.GetComponent<XROrigin>();
            foreach (var interactor in HandNearFarInteractors(origin))
            {
                interactor.interactionLayers = interactor.interactionLayers.value | (1 << HandTeleportLayer);
                EditorUtility.SetDirty(interactor);
            }

            return origin;
        }

        /// <summary>The Near-Far interactors on the rig's left and right hand objects.</summary>
        public static IEnumerable<NearFarInteractor> HandNearFarInteractors(XROrigin origin)
        {
            var modality = origin != null ? origin.GetComponentInChildren<XRInputModalityManager>(true) : null;
            if (modality == null)
                return Enumerable.Empty<NearFarInteractor>();

            return new[] { modality.leftHand, modality.rightHand }
                .Where(hand => hand != null)
                .SelectMany(hand => hand.GetComponentsInChildren<NearFarInteractor>(true));
        }
    }
}
