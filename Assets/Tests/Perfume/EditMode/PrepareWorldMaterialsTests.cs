using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>
    /// The teammates' "Prepare World Materials" menu on a throwaway copy of the starter world: an
    /// ordinary URP material under Spawn Heart becomes a Perfume material in the heart group, keeping its colour.
    /// </summary>
    public class PrepareWorldMaterialsTests
    {
        const string k_Template = "Assets/Scenes/Worlds/PerfumeWorld_Template.unity";
        const string k_Copy = "Assets/Scenes/Worlds/ZZ_TestWorld.unity";
        const string k_Materials = "Assets/Scenes/Worlds/ZZ_TestWorld_Materials";

        [TearDown]
        public void CleanUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.DeleteAsset(k_Copy);
            AssetDatabase.DeleteAsset(k_Materials);
        }

        [Test]
        public void ObjectsUnderASpawnGroup_GetThatTonesPerfumeMaterial()
        {
            Assert.IsTrue(AssetDatabase.CopyAsset(k_Template, k_Copy), "copy the starter world");
            var scene = EditorSceneManager.OpenScene(k_Copy, OpenSceneMode.Single);
            var rig = scene.GetRootGameObjects().Select(g => g.GetComponentInChildren<WorldRig>(true)).First(r => r != null);

            var red = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "TeammateRed" };
            red.SetColor("_BaseColor", Color.red);
            var flower = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flower.transform.SetParent(rig.SpawnGroup(1), false);
            flower.GetComponent<Renderer>().sharedMaterial = red;
            var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.transform.SetParent(rig.transform, false);
            rock.GetComponent<Renderer>().sharedMaterial = red;

            Assert.IsTrue(EditorApplication.ExecuteMenuItem("Tools/Perfume Tryout/Prepare World Materials (open world scene)"));

            var heart = flower.GetComponent<Renderer>().sharedMaterial;
            Assert.AreEqual("Perfume/Dissolve Lit", heart.shader.name);
            Assert.AreEqual(3f, heart.GetFloat("_Group"), "Spawn Heart: heart group");
            Assert.AreEqual(Color.red, heart.GetColor("_BaseColor"), "colour kept");
            Assert.IsTrue(AssetDatabase.Contains(heart), "saved as an asset next to the scene");

            var always = rock.GetComponent<Renderer>().sharedMaterial;
            Assert.AreEqual(1f, always.GetFloat("_Group"), "elsewhere under the rig: always in the world");
            Assert.AreNotSame(heart, always);
        }
    }
}
