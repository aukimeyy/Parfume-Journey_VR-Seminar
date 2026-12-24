using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Perfume.Tests
{
    /// <summary>Phase 6.1: the box a hand takes an item by is exactly as big as the item, with nothing added.</summary>
    public class ItemBoxTests
    {
        static readonly string[] s_Worlds = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes/Worlds" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        static readonly string[] s_Bottles = { "Assets/Perfume/Prefabs/MojaveGhost_Bottle.prefab", "Assets/Perfume/Prefabs/Empty_Bottle.prefab" };

        static void Same(Bounds item, BoxCollider box, string what)
        {
            Assert.IsNotNull(box, $"{what} has a box");
            Assert.Less(Vector3.Distance(item.center, box.center), 1e-4f, $"{what}: the box sits on the item");
            Assert.Less(Vector3.Distance(item.size, box.size), 1e-4f, $"{what}: item {item.size:F4}, box {box.size:F4}");
        }

        static Bounds MeshOf(Component part) => part.GetComponent<MeshFilter>().sharedMesh.bounds;

        [Test]
        public void Bottle_AndCap([ValueSource(nameof(s_Bottles))] string path)
        {
            var bottle = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var glass = bottle.GetComponentsInChildren<Transform>(true).First(t => t.name == "GlassBody");
            Same(MeshOf(glass), glass.GetComponent<BoxCollider>(), "the glass");
            var cap = bottle.GetComponentInChildren<PerfumeCap>(true);
            Same(MeshOf(cap), cap.GetComponent<BoxCollider>(), "the cap");
        }

        [Test]
        public void StripAndIngredients_InEveryWorld([ValueSource(nameof(s_Worlds))] string path)
        {
            var roots = EditorSceneManager.OpenScene(path, OpenSceneMode.Single).GetRootGameObjects();
            var strip = roots.SelectMany(r => r.GetComponentsInChildren<TestPaper>(true)).Single();
            Same(new Bounds(Vector3.zero, strip.transform.Find("Paper").localScale), strip.GetComponent<BoxCollider>(), "the test strip");

            foreach (var item in roots.SelectMany(r => r.GetComponentsInChildren<BaseIngredient>(true)))
                CheckIngredient(item);
        }

        /// <summary>Phase 6.2: the boutique's four, too.</summary>
        [Test]
        public void IngredientsOnTheBoutiqueTable()
        {
            var roots = EditorSceneManager.OpenScene(Showroom.ScenePath, OpenSceneMode.Single).GetRootGameObjects();
            var items = roots.SelectMany(r => r.GetComponentsInChildren<BaseIngredient>(true)).ToArray();
            Assert.AreEqual(4, items.Length, "the four ingredients on the table can be picked up");
            foreach (var item in items)
                CheckIngredient(item);
        }

        static void CheckIngredient(BaseIngredient item)
        {
            if (!item.TryGetComponent<IngredientBloom>(out var bloom))
            {
                Hugs(item, item.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name != "Hint Halo").ToArray(), item.name);
                return;
            }

            var wired = new SerializedObject(bloom);
            MeshFilter Shown(string field) => ((Component)wired.FindProperty(field).objectReferenceValue).GetComponent<MeshFilter>();
            var stem = item.GetComponent<MeshFilter>();
            Hugs(item, new[] { stem, Shown("m_Bud") }, item.name + ", closed");
            bloom.Scrub(1f);
            Hugs(item, new[] { stem, Shown("m_Open") }, item.name + ", open");
            bloom.Scrub(-1f);
        }

        // They lie a few millimetres apart, so a box or two end up to 8 mm short of the item, next to the neighbour.
        static readonly string[] s_NearlyTouching = { "Vetiver", "Cedar", "Musk", "Naseberry A", "Naseberry B" };

        /// <summary>The boxes together reach exactly as far as the item, and every corner of the item lies in one of them.</summary>
        static void Hugs(BaseIngredient item, MeshFilter[] meshes, string what)
        {
            var points = meshes.SelectMany(f => f.sharedMesh.vertices.Select(v => item.transform.InverseTransformPoint(f.transform.TransformPoint(v)))).ToArray();
            var size = new Bounds(points[0], Vector3.zero);
            foreach (var p in points)
                size.Encapsulate(p);
            var boxes = item.GetComponents<BoxCollider>().Select(b => new Bounds(b.center, b.size)).ToArray();
            Assert.IsNotEmpty(boxes, $"{what} has a box");
            var all = boxes[0];
            foreach (var b in boxes)
                all.Encapsulate(b);
            var spare = s_NearlyTouching.Contains(item.name) ? 0.008f : 1e-4f;
            Assert.Less(Mathf.Max(Vector3.Distance(size.min, all.min), Vector3.Distance(size.max, all.max)), spare, $"{what}: item {size:F4}, boxes {all:F4}");
            Assert.IsTrue(points.All(p => boxes.Any(b => b.SqrDistance(p) < spare * spare)), $"{what}: a part of it lies outside its boxes");
            Assert.LessOrEqual(boxes.Length, 12, $"{what}: few boxes");
            CollectionAssert.AreEquivalent(item.GetComponents<BoxCollider>(), item.GetComponent<XRGrabInteractable>().colliders, $"{what}: a hand can take it by every box");
        }
    }
}
