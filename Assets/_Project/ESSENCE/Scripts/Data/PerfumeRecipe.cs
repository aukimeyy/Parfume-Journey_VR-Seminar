using System;
using System.Collections.Generic;

namespace Essence
{
    /// <summary>A simplified conceptual formula: one top, one heart and one base note.</summary>
    [Serializable]
    public class PerfumeRecipe
    {
        public PerfumeNoteDefinition Top;
        public PerfumeNoteDefinition Heart;
        public PerfumeNoteDefinition Base;

        public PerfumeRecipe()
        {
        }

        public PerfumeRecipe(PerfumeNoteDefinition top, PerfumeNoteDefinition heart, PerfumeNoteDefinition baseNote)
        {
            Top = top;
            Heart = heart;
            Base = baseNote;
        }

        /// <summary>True when all three layers have a note.</summary>
        public bool IsComplete => Top != null && Heart != null && Base != null;

        public PerfumeNoteDefinition Get(NoteLayer layer)
        {
            switch (layer)
            {
                case NoteLayer.Top: return Top;
                case NoteLayer.Heart: return Heart;
                default: return Base;
            }
        }

        public void Set(NoteLayer layer, PerfumeNoteDefinition note)
        {
            switch (layer)
            {
                case NoteLayer.Top: Top = note; break;
                case NoteLayer.Heart: Heart = note; break;
                default: Base = note; break;
            }
        }

        /// <summary>The selected notes in top, heart, base order, skipping empty layers.</summary>
        public IEnumerable<PerfumeNoteDefinition> Notes()
        {
            if (Top != null) yield return Top;
            if (Heart != null) yield return Heart;
            if (Base != null) yield return Base;
        }

        public PerfumeRecipe Clone() => new PerfumeRecipe(Top, Heart, Base);

        /// <summary>Compact id for logs, e.g. "bergamot+jasmine+cedarwood".</summary>
        public string ToId() => $"{IdOf(Top)}+{IdOf(Heart)}+{IdOf(Base)}";

        static string IdOf(PerfumeNoteDefinition note) => note != null ? note.id : "none";
    }

    /// <summary>A confirmed perfume: the recipe plus everything derived from it.</summary>
    public class CreatedPerfume
    {
        public PerfumeRecipe Recipe;
        public string Name;
        public string Impression;
        public string Story;
        /// <summary>The fragrance world this perfume belongs to (never the neutral studio).</summary>
        public EnvironmentProfile World;
        public List<string> AccentTags = new List<string>();
    }
}
