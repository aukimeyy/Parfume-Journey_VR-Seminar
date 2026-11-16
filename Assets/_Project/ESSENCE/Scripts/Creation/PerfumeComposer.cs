using System;
using UnityEngine;

namespace Essence
{
    /// <summary>
    /// Holds the visitor's current note choices and turns a complete set into a perfume.
    /// It knows nothing about UI or scene objects; those listen to its events.
    /// </summary>
    public class PerfumeComposer : MonoBehaviour
    {
        [SerializeField] PerfumeCatalog m_Catalog;

        readonly PerfumeRecipe m_Recipe = new PerfumeRecipe();

        /// <summary>Raised when a layer gets a note, a different note, or is cleared (note is null).</summary>
        public event Action<NoteLayer, PerfumeNoteDefinition> SelectionChanged;

        /// <summary>Raised when locking changes, so samples can switch their interaction on or off.</summary>
        public event Action<bool> LockChanged;

        public PerfumeCatalog Catalog => m_Catalog;
        public PerfumeRecipe Recipe => m_Recipe;
        public bool Locked { get; private set; }

        /// <summary>Chooses a note for its layer, replacing any earlier choice there.</summary>
        public bool Select(PerfumeNoteDefinition note)
        {
            if (note == null || Locked)
                return false;

            if (m_Recipe.Get(note.layer) == note)
                return true;

            m_Recipe.Set(note.layer, note);
            SelectionChanged?.Invoke(note.layer, note);
            return true;
        }

        /// <summary>Clears all three layers.</summary>
        public void ResetSelections()
        {
            foreach (NoteLayer layer in Enum.GetValues(typeof(NoteLayer)))
            {
                if (m_Recipe.Get(layer) == null)
                    continue;

                m_Recipe.Set(layer, null);
                SelectionChanged?.Invoke(layer, null);
            }
        }

        /// <summary>Stops (or allows) changes, e.g. once the perfume exists or during a research session.</summary>
        public void SetLocked(bool locked)
        {
            if (Locked == locked)
                return;

            Locked = locked;
            LockChanged?.Invoke(locked);
        }

        /// <summary>Builds the perfume for the current choices. Fails with a readable message if incomplete.</summary>
        public bool TryCreate(out CreatedPerfume perfume, out string message)
        {
            perfume = PerfumeFactory.Create(m_Catalog, m_Recipe, out message);
            return perfume != null;
        }
    }
}
