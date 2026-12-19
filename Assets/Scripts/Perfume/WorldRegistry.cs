using System;
using System.Linq;
using UnityEngine;

namespace Perfume
{
    /// <summary>One fragrance world of the study.</summary>
    [Serializable]
    public class WorldEntry
    {
        [Tooltip("The world's number in the study and in the data file's name.")] public int code;
        public string fragranceName = "";
        [Tooltip("Must be the World Scene Path of the perfume's profile; that is how the bottle is found.")] public string scenePath = "";
        [Tooltip("Tick when the world is ready for participants, then run Tools > Perfume Tryout > 6c Update Build Scene List.")] public bool inBuild;
    }

    /// <summary>
    /// The study's world codes. Adding a world means adding a line to the asset (Assets/Perfume/WorldRegistry.asset);
    /// no code changes. It holds names and paths only, so the other worlds' textures and sounds stay out of memory.
    /// </summary>
    [CreateAssetMenu(menuName = "Perfume Tryout/World Registry", fileName = "WorldRegistry")]
    public class WorldRegistry : ScriptableObject
    {
        public WorldEntry[] worlds = Array.Empty<WorldEntry>();

        public WorldEntry Find(int code) => worlds.FirstOrDefault(w => w != null && w.code == code);

        /// <summary>The world for a code, or null with a message for the start panel.</summary>
        public WorldEntry Choose(int code, out string message)
        {
            var entry = Find(code);
            if (entry == null)
                message = $"There is no world {code}. Choose {string.Join(", ", worlds.Select(w => w.code))}.";
            else if (!entry.inBuild)
                message = $"World {code} is not in this build yet";
            else
                message = string.Empty;
            return message.Length == 0 ? entry : null;
        }

        /// <summary>
        /// The one world that is ready. The start panel asks for the ID only, so a build must have exactly one;
        /// otherwise null with a message, rather than a participant in the wrong world.
        /// </summary>
        public WorldEntry OnlyReady(out string message)
        {
            var ready = worlds.Where(w => w != null && w.inBuild).ToArray();
            message = ready.Length == 1 ? string.Empty
                : ready.Length == 0 ? "No fragrance world is ready in this build"
                : $"More than one world is ready: {string.Join(", ", ready.Select(w => w.code))}. Tick only one";
            return ready.Length == 1 ? ready[0] : null;
        }
    }
}
