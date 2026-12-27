using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings;
#endif

namespace Perfume
{
    /// <summary>
    /// Asks the headset for its higher sustained speed (Phase 6.7): in the Quest test of 26 Dec it often ran slower than the
    /// level Meta documents as the default, and frames were lost. The headset may still slow down when it gets warm. Needs the
    /// OpenXR feature "XR Performance Settings" (menu 6l). Does nothing in the Editor.
    /// </summary>
    public class QuestPerformance : MonoBehaviour
    {
        static readonly List<XRDisplaySubsystem> s_Displays = new List<XRDisplaySubsystem>();

        IEnumerator Start()
        {
            while (!DisplayRuns())
                yield return null;
            Ask();
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused && DisplayRuns())
                Ask();
        }

        static bool DisplayRuns()
        {
            SubsystemManager.GetSubsystems(s_Displays);
            foreach (var display in s_Displays)
                if (display.running)
                    return true;
            return false;
        }

        static void Ask()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var cpu = XrPerformanceSettingsFeature.SetPerformanceLevelHint(PerformanceDomain.Cpu, PerformanceLevelHint.SustainedHigh);
            var gpu = XrPerformanceSettingsFeature.SetPerformanceLevelHint(PerformanceDomain.Gpu, PerformanceLevelHint.SustainedHigh);
            Debug.Log($"[Perfume] Asked for SustainedHigh: CPU {(cpu ? "accepted" : "refused")}, GPU {(gpu ? "accepted" : "refused")}.");
#endif
        }
    }
}
