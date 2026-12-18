using System.Linq;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// One bottle's place on the showroom table: its riser, socket, bottle, ingredient coasters, label plates and spec
    /// card. The showroom shows a slot only when its world is ticked "in build" in the world registry, so an unbuilt
    /// slot and its placeholder card never reach a participant.
    /// </summary>
    public class ShowroomSlot : MonoBehaviour
    {
        [SerializeField] PerfumeProfile m_Profile;
        [SerializeField] GameObject[] m_Parts;

        public PerfumeProfile Profile => m_Profile;
        public bool IsShown { get; private set; } = true;

        /// <summary>True when the slot's world is in the build (or there is no registry to ask).</summary>
        public static bool InBuild(WorldRegistry registry, PerfumeProfile profile)
        {
            if (registry == null)
                return true;
            return profile != null && profile.HasWorld && registry.worlds.Any(w => w.inBuild && w.scenePath == profile.worldScenePath);
        }

        public void Show(bool shown)
        {
            IsShown = shown;
            foreach (var part in m_Parts)
            {
                if (part != null)
                    part.SetActive(shown);
            }
        }
    }
}
