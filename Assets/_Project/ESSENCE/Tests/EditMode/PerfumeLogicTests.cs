using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace Essence.Tests
{
    /// <summary>Checks the real catalog asset, so a data edit that breaks a rule fails here.</summary>
    public class PerfumeLogicTests
    {
        const string k_CatalogPath = "Assets/_Project/ESSENCE/ScriptableObjects/PerfumeCatalog.asset";

        PerfumeCatalog m_Catalog;

        [OneTimeSetUp]
        public void LoadCatalog()
        {
            m_Catalog = AssetDatabase.LoadAssetAtPath<PerfumeCatalog>(k_CatalogPath);
            Assert.IsNotNull(m_Catalog, "Run Tools/ESSENCE/Create Demo Data first.");
        }

        PerfumeRecipe Recipe(string top, string heart, string baseNote) =>
            new PerfumeRecipe(m_Catalog.Find(top), m_Catalog.Find(heart), m_Catalog.Find(baseNote));

        IEnumerable<PerfumeRecipe> AllRecipes()
        {
            foreach (var top in m_Catalog.NotesFor(NoteLayer.Top))
                foreach (var heart in m_Catalog.NotesFor(NoteLayer.Heart))
                    foreach (var baseNote in m_Catalog.NotesFor(NoteLayer.Base))
                        yield return new PerfumeRecipe(top, heart, baseNote);
        }

        [Test]
        public void Catalog_HasThreeNotesPerLayer_WithUniqueIds()
        {
            Assert.AreEqual(9, m_Catalog.notes.Count);
            Assert.AreEqual(3, m_Catalog.NotesFor(NoteLayer.Top).Count);
            Assert.AreEqual(3, m_Catalog.NotesFor(NoteLayer.Heart).Count);
            Assert.AreEqual(3, m_Catalog.NotesFor(NoteLayer.Base).Count);
            Assert.AreEqual(9, m_Catalog.notes.Select(n => n.id).Distinct().Count());
            foreach (var note in m_Catalog.notes)
            {
                Assert.IsNotEmpty(note.displayName);
                Assert.IsNotEmpty(note.description);
                Assert.IsNotEmpty(note.storyClause);
                Assert.IsNotEmpty(note.accentTag);
                Assert.IsNotEmpty(note.environmentInfluences);
            }
        }

        [Test]
        public void Validator_RejectsIncompleteRecipes()
        {
            Assert.IsFalse(PerfumeRecipeValidator.Validate(null, out _));
            Assert.IsFalse(PerfumeRecipeValidator.Validate(new PerfumeRecipe(), out var empty));
            StringAssert.Contains("top", empty);

            var missingBase = Recipe("bergamot", "jasmine", "missing");
            Assert.IsFalse(PerfumeRecipeValidator.Validate(missingBase, out var message));
            StringAssert.Contains("base", message);
            Assert.IsNull(PerfumeFactory.Create(m_Catalog, missingBase, out _));
        }

        [Test]
        public void Validator_RejectsNoteInWrongLayer()
        {
            var wrong = new PerfumeRecipe(m_Catalog.Find("jasmine"), m_Catalog.Find("bergamot"), m_Catalog.Find("cedarwood"));
            Assert.IsFalse(PerfumeRecipeValidator.Validate(wrong, out _));
        }

        [Test]
        public void Validator_AcceptsCompleteRecipe()
        {
            Assert.IsTrue(PerfumeRecipeValidator.Validate(Recipe("bergamot", "jasmine", "cedarwood"), out var message));
            Assert.IsEmpty(message);
        }

        [Test]
        public void Naming_MatchesTheDesignExamples()
        {
            Assert.AreEqual("Golden Grove", PerfumeNamingService.GetName(m_Catalog.naming, Recipe("bergamot", "jasmine", "cedarwood")));
            Assert.AreEqual("Coastal Reverie", PerfumeNamingService.GetName(m_Catalog.naming, Recipe("marine_accord", "lavender", "cedarwood")));
            Assert.AreEqual("Velvet Ember", PerfumeNamingService.GetName(m_Catalog.naming, Recipe("pink_pepper", "rose", "amber_accord")));
        }

        [Test]
        public void Naming_GivesAllTwentySevenRecipesADistinctName()
        {
            var names = AllRecipes().Select(r => PerfumeNamingService.GetName(m_Catalog.naming, r)).ToList();
            Assert.AreEqual(27, names.Count);
            Assert.AreEqual(27, names.Distinct().Count(), "Duplicate perfume names: " + string.Join(", ", names.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key)));
            CollectionAssert.DoesNotContain(names, m_Catalog.naming.fallbackName);
        }

        [Test]
        public void Story_IsBuiltFromTheChosenNotes()
        {
            var perfume = PerfumeFactory.Create(m_Catalog, Recipe("bergamot", "jasmine", "cedarwood"), out _);
            Assert.AreEqual("Bright · Floral · Woody", perfume.Impression);
            Assert.AreEqual(
                "Golden sunlight falls through a quiet grove. Bright bergamot opens the journey, delicate jasmine shapes its heart, and warm cedarwood gives it a grounded finish.",
                perfume.Story);

            foreach (var recipe in AllRecipes())
            {
                var story = PerfumeFactory.Create(m_Catalog, recipe, out _).Story;
                StringAssert.Contains(recipe.Heart.storyClause, story);
                StringAssert.Contains(recipe.Base.storyClause, story);
                Assert.Less(story.Length, 240, "Stories must stay short enough to read in VR.");
            }
        }

        [Test]
        public void World_IsDeterministic_AndNeverNeutral()
        {
            foreach (var recipe in AllRecipes())
            {
                var first = EnvironmentResolver.Resolve(m_Catalog, recipe);
                var second = EnvironmentResolver.Resolve(m_Catalog, recipe.Clone());
                Assert.IsNotNull(first, recipe.ToId());
                Assert.AreSame(first, second, recipe.ToId());
                Assert.IsFalse(first.isNeutral, recipe.ToId());
            }
        }

        [Test]
        public void World_FollowsTheDominantNotes()
        {
            Assert.AreEqual("citrus_grove", EnvironmentResolver.Resolve(m_Catalog, Recipe("bergamot", "jasmine", "cedarwood")).id);
            Assert.AreEqual("coastal_haze", EnvironmentResolver.Resolve(m_Catalog, Recipe("marine_accord", "lavender", "cedarwood")).id);
            Assert.AreEqual("amber_twilight", EnvironmentResolver.Resolve(m_Catalog, Recipe("pink_pepper", "rose", "amber_accord")).id);
            Assert.AreEqual("cedar_forest", EnvironmentResolver.Resolve(m_Catalog, Recipe("pink_pepper", "lavender", "cedarwood")).id);
            Assert.AreEqual("botanical_garden", EnvironmentResolver.Resolve(m_Catalog, Recipe("bergamot", "rose", "vanilla")).id);
        }

        [Test]
        public void World_EveryFragranceWorldIsReachable()
        {
            var reached = AllRecipes().Select(r => EnvironmentResolver.Resolve(m_Catalog, r).id).Distinct().ToList();
            CollectionAssert.AreEquivalent(m_Catalog.environments.Select(e => e.id), reached);
        }

        [Test]
        public void Factory_CollectsOneAccentTagPerNote()
        {
            var perfume = PerfumeFactory.Create(m_Catalog, Recipe("marine_accord", "rose", "vanilla"), out _);
            CollectionAssert.AreEqual(new[] { "Marine", "Rose", "Vanilla" }, perfume.AccentTags);
        }
    }
}
