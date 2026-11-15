using System.Collections.Generic;
using UnityEngine;

namespace Essence
{
    /// <summary>The full set of notes, fragrance worlds and naming rules the experience offers.</summary>
    [CreateAssetMenu(menuName = "ESSENCE/Perfume Catalog", fileName = "PerfumeCatalog")]
    public class PerfumeCatalog : ScriptableObject
    {
        public List<PerfumeNoteDefinition> notes = new List<PerfumeNoteDefinition>();

        [Tooltip("Fragrance worlds a perfume can resolve to. Order breaks ties: earlier wins.")]
        public List<EnvironmentProfile> environments = new List<EnvironmentProfile>();

        public PerfumeNamingRules naming;

        [Header("How much each layer counts when choosing the world")]
        public float topWeight = 1f;
        public float heartWeight = 1.25f;
        public float baseWeight = 1f;

        /// <summary>Notes of one layer, in catalog order.</summary>
        public List<PerfumeNoteDefinition> NotesFor(NoteLayer layer)
        {
            var result = new List<PerfumeNoteDefinition>();
            foreach (var note in notes)
            {
                if (note != null && note.layer == layer)
                    result.Add(note);
            }

            return result;
        }

        /// <summary>Finds a note by its id, or returns null.</summary>
        public PerfumeNoteDefinition Find(string id)
        {
            foreach (var note in notes)
            {
                if (note != null && note.id == id)
                    return note;
            }

            return null;
        }

        /// <summary>Weight of a layer in the world mapping.</summary>
        public float WeightOf(NoteLayer layer)
        {
            switch (layer)
            {
                case NoteLayer.Top: return topWeight;
                case NoteLayer.Heart: return heartWeight;
                default: return baseWeight;
            }
        }
    }
}
