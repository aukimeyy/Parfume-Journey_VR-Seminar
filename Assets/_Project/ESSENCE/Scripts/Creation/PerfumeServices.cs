using System.Collections.Generic;

namespace Essence
{
    /// <summary>Checks that a recipe can be confirmed.</summary>
    public static class PerfumeRecipeValidator
    {
        /// <summary>Returns true for a complete, consistent recipe; otherwise explains what is missing.</summary>
        public static bool Validate(PerfumeRecipe recipe, out string message)
        {
            if (recipe == null)
            {
                message = "No fragrance has been started yet.";
                return false;
            }

            var missing = new List<string>();
            if (recipe.Top == null) missing.Add("top");
            if (recipe.Heart == null) missing.Add("heart");
            if (recipe.Base == null) missing.Add("base");
            if (missing.Count > 0)
            {
                message = $"Choose a {string.Join(" and a ", missing)} note first.";
                return false;
            }

            if (recipe.Top.layer != NoteLayer.Top || recipe.Heart.layer != NoteLayer.Heart || recipe.Base.layer != NoteLayer.Base)
            {
                message = "A note is in the wrong layer. Reset and choose again.";
                return false;
            }

            message = string.Empty;
            return true;
        }
    }

    /// <summary>Turns a recipe into its deterministic name.</summary>
    public static class PerfumeNamingService
    {
        public static string GetName(PerfumeNamingRules rules, PerfumeRecipe recipe)
        {
            if (rules == null || recipe == null || !recipe.IsComplete)
                return rules != null ? rules.fallbackName : "Signature Blend";

            foreach (var entry in rules.overrides)
            {
                if (entry.topNoteId == recipe.Top.id && entry.heartNoteId == recipe.Heart.id && entry.baseNoteId == recipe.Base.id)
                    return entry.name;
            }

            string first = null;
            foreach (var entry in rules.firstWords)
            {
                if (entry.topNoteId == recipe.Top.id && entry.heartNoteId == recipe.Heart.id)
                {
                    first = entry.word;
                    break;
                }
            }

            string second = null;
            foreach (var entry in rules.secondWords)
            {
                if (entry.baseNoteId == recipe.Base.id)
                {
                    second = entry.word;
                    break;
                }
            }

            return first != null && second != null ? $"{first} {second}" : rules.fallbackName;
        }
    }

    /// <summary>Builds the short texts shown for a perfume from the notes' own clauses.</summary>
    public static class PerfumeStoryService
    {
        /// <summary>"Bright · Floral · Woody"</summary>
        public static string GetImpression(PerfumeRecipe recipe)
        {
            var words = new List<string>();
            foreach (var note in recipe.Notes())
                words.Add(note.impression);
            return string.Join(" · ", words);
        }

        /// <summary>World opening sentence followed by one clause per note.</summary>
        public static string GetStory(PerfumeRecipe recipe, EnvironmentProfile world)
        {
            if (recipe == null || !recipe.IsComplete)
                return string.Empty;

            var opening = world != null && !string.IsNullOrEmpty(world.storyOpening) ? world.storyOpening.Trim() + " " : string.Empty;
            return $"{opening}{Capitalize(recipe.Top.storyClause)}, {recipe.Heart.storyClause}, and {recipe.Base.storyClause}.";
        }

        static string Capitalize(string text) =>
            string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
    }

    /// <summary>
    /// Chooses a perfume's fragrance world: every note adds its editable influence weights, scaled by
    /// its layer weight, and the world with the highest total wins. Ties go to the earlier catalog entry.
    /// This is a transparent design rule, not a model of how fragrance is perceived.
    /// </summary>
    public static class EnvironmentResolver
    {
        public static Dictionary<EnvironmentProfile, float> Score(PerfumeCatalog catalog, PerfumeRecipe recipe)
        {
            var scores = new Dictionary<EnvironmentProfile, float>();
            foreach (var world in catalog.environments)
            {
                if (world != null && !world.isNeutral)
                    scores[world] = 0f;
            }

            foreach (var note in recipe.Notes())
            {
                foreach (var influence in note.environmentInfluences)
                {
                    if (influence.profile != null && scores.ContainsKey(influence.profile))
                        scores[influence.profile] += influence.weight * catalog.WeightOf(note.layer);
                }
            }

            return scores;
        }

        public static EnvironmentProfile Resolve(PerfumeCatalog catalog, PerfumeRecipe recipe)
        {
            var scores = Score(catalog, recipe);
            EnvironmentProfile best = null;
            var bestScore = float.NegativeInfinity;
            foreach (var world in catalog.environments)
            {
                if (world == null || !scores.TryGetValue(world, out var score))
                    continue;

                if (score > bestScore + 0.0001f)
                {
                    best = world;
                    bestScore = score;
                }
            }

            return best;
        }
    }

    /// <summary>Creates the full perfume description for a validated recipe.</summary>
    public static class PerfumeFactory
    {
        /// <summary>Returns null and a message when the recipe is not valid.</summary>
        public static CreatedPerfume Create(PerfumeCatalog catalog, PerfumeRecipe recipe, out string message)
        {
            if (catalog == null)
            {
                message = "No perfume catalog is assigned.";
                return null;
            }

            if (!PerfumeRecipeValidator.Validate(recipe, out message))
                return null;

            var world = EnvironmentResolver.Resolve(catalog, recipe);
            var perfume = new CreatedPerfume
            {
                Recipe = recipe.Clone(),
                Name = PerfumeNamingService.GetName(catalog.naming, recipe),
                Impression = PerfumeStoryService.GetImpression(recipe),
                World = world,
                Story = PerfumeStoryService.GetStory(recipe, world),
            };

            foreach (var note in recipe.Notes())
            {
                if (!string.IsNullOrEmpty(note.accentTag) && !perfume.AccentTags.Contains(note.accentTag))
                    perfume.AccentTags.Add(note.accentTag);
            }

            return perfume;
        }
    }
}
