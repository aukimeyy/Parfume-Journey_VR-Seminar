using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>
    /// 2026-12-24: the things on the boutique's table and on the desert's tray are Mojave Ghost's own notes, each in its own
    /// tone, and the same models in both places; the two naseberry halves read as one cut fruit.
    /// </summary>
    public class RealItemsTests
    {
        const string k_World = "Assets/Scenes/Worlds/MojaveGhost_World.unity";
        const string k_Boutique = "Assets/Scenes/PerfumeRoom.unity";
        const string k_Atlas = "Assets/Perfume/Textures/Mojave/T_StillLife_Albedo.png";

        static PerfumeProfile Mojave => AssetDatabase.LoadAssetAtPath<PerfumeProfile>("Assets/Perfume/Profiles/MojaveGhost.asset");

        static BaseIngredient[] ItemsIn(string path) =>
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single).GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BaseIngredient>(true)).ToArray();

        /// <summary>The notes' names as the retailers print them; the session file calls the cedarwood "Cedar".</summary>
        static string[] LogNames(string[] notes) => notes.Select(n => n == "Cedarwood" ? "Cedar" : n).ToArray();

        [Test]
        public void TheTray_ShowsEachToneItsOwnNotes_NoneMissing_NoneInTwoTones()
        {
            var profile = Mojave;
            CollectionAssert.AreEquivalent(new[] { "Ambrette", "Naseberry" }, profile.topNotes);
            CollectionAssert.AreEquivalent(new[] { "Magnolia", "Sandalwood", "Violet" }, profile.heartNotes);
            CollectionAssert.AreEquivalent(new[] { "Cedarwood", "Musk", "Vetiver" }, profile.baseNotes);
            var items = ItemsIn(k_World);
            var notes = new[] { profile.topNotes, profile.heartNotes, profile.baseNotes };
            for (var tone = 0; tone < 3; tone++)
                CollectionAssert.AreEquivalent(LogNames(notes[tone]), items.Where(i => i.Layer == tone).Select(i => i.IngredientName).Distinct(), $"tone {tone}");
        }

        [Test]
        public void TheTwoNaseberryHalves_LieTogether_AsOneCutFruit()
        {
            var halves = ItemsIn(k_World).Where(i => i.IngredientName == "Naseberry").Select(Points).ToArray();
            Assert.AreEqual(2, halves.Length);
            var gap = halves[0].Min(a => halves[1].Min(b => Vector3.Distance(a, b)));
            Assert.Less(gap, 0.006f, "metres between the halves");
        }

        [Test]
        public void TheTable_ShowsTheSameModelsAsTheDesert_UnderTheirOwnTone()
        {
            var profile = Mojave;
            var items = ItemsIn(k_Boutique);
            CollectionAssert.AreEquivalent(profile.ingredients.Select(i => i.LogName), items.Select(i => i.IngredientName));
            var notes = new[] { ("TOP", profile.topNotes), ("HEART", profile.heartNotes), ("BASE", profile.baseNotes) };
            foreach (var shown in profile.ingredients)
                CollectionAssert.Contains(notes.Single(n => n.Item1 == shown.layer).Item2, shown.name, $"{shown.name} is labelled {shown.layer}");
            foreach (var item in items)
                foreach (var renderer in item.GetComponentsInChildren<MeshRenderer>(true))
                    Assert.AreEqual(k_Atlas, AssetDatabase.GetAssetPath(renderer.sharedMaterial.GetTexture("_BaseMap")), $"{item.name}: {renderer.name}");
        }

        static Vector3[] Points(BaseIngredient item) =>
            item.GetComponentsInChildren<MeshFilter>(true).SelectMany(f => f.sharedMesh.vertices.Select(f.transform.TransformPoint)).ToArray();
    }
}
