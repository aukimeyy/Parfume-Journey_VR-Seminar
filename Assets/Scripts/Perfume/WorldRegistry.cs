using System;
using System.Linq;
using UnityEngine;

namespace Perfume
{
    /// <summary>One fragrance world of the study.</summary>
    [Serializable]
    public class WorldEntry
    {
        [Tooltip("The number the experimenter types.")] public int code;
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
    }
}
