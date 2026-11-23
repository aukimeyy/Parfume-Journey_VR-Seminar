using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Perfume
{
    /// <summary>
    /// Turns on fixed foveated rendering once the XR display is running. Foveation is off until set at
    /// runtime. Needs the OpenXR Foveated Rendering feature and the SRP Foveation API (Meta Quest Support).
    /// </summary>
    public class QuestFoveation : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float m_Level = 1f;
        [SerializeField] float m_Timeout = 10f;

        static readonly List<XRDisplaySubsystem> s_Displays = new List<XRDisplaySubsystem>();

        IEnumerator Start()
        {
            var waited = 0f;
            while (waited < m_Timeout)
            {
                SubsystemManager.GetSubsystems(s_Displays);
                foreach (var display in s_Displays)
                {
                    if (!display.running)
                        continue;

                    // Fixed foveation: the only flag, GazeAllowed, is for eye-tracked foveation and stays off.
                    display.foveatedRenderingFlags = XRDisplaySubsystem.FoveatedRenderingFlags.None;
                    display.foveatedRenderingLevel = m_Level;
                    Debug.Log($"[Perfume] Fixed foveated rendering level {m_Level:0.0} on {display.subsystemDescriptor.id}.");
                    yield break;
                }

                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            Debug.Log("[Perfume] No running XR display; foveation not set (normal in the Editor without a headset).");
        }
    }
}
