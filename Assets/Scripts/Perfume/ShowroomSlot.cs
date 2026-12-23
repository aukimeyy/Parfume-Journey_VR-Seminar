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
        [SerializeField, Tooltip("World x of the slot's riser, as built.")] float m_CentreX;
        [SerializeField, Tooltip("What holds the card and the label texts: gone when they are.")] Renderer[] m_CardHolders;
        [SerializeField, Tooltip("The bottle's riser: gone when the bottle is put away for the survey.")] Renderer m_Riser;

        public PerfumeProfile Profile => m_Profile;
        public bool IsShown { get; private set; } = true;
        public float CentreX => m_CentreX;

        /// <summary>True when the slot's world is in the build (or there is no registry to ask).</summary>
        public static bool InBuild(WorldRegistry registry, PerfumeProfile profile)
        {
            if (registry == null)
                return true;
            return profile != null && profile.HasWorld && registry.worlds.Any(w => w.inBuild && w.scenePath == profile.worldScenePath);
        }

        /// <summary>Moves the whole slot sideways along the table.</summary>
        public void Shift(float dx)
        {
            m_CentreX += dx;
            foreach (var part in m_Parts)
            {
                if (part != null)
                    part.transform.position += new Vector3(dx, 0f, 0f);
            }
        }

        public void ShowCardHolders(bool shown)
        {
            foreach (var holder in m_CardHolders)
                holder.enabled = shown;
        }

        public void ShowRiser(bool shown) => m_Riser.enabled = shown;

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
