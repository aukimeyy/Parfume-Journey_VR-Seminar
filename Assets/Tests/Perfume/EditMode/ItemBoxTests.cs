using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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
            {
                var size = MeshOf(item);
                if (item.TryGetComponent<IngredientBloom>(out var bloom))
                {
                    var wired = new SerializedObject(bloom);
                    var open = size;
                    size.Encapsulate(MeshOf((Component)wired.FindProperty("m_Bud").objectReferenceValue));
                    open.Encapsulate(MeshOf((Component)wired.FindProperty("m_Open").objectReferenceValue));
                    var box = item.GetComponent<BoxCollider>();
                    Assert.AreSame(box, wired.FindProperty("m_Box").objectReferenceValue);
                    Same(size, box, item.name + ", closed");
                    bloom.Scrub(1f);
                    Same(open, box, item.name + ", open");
                    bloom.Scrub(-1f);
                }

                Same(size, item.GetComponent<BoxCollider>(), item.name);
            }
        }
    }
}
