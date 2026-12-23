using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>
    /// Phase 3d: the world is the study's control variable, so everything but the world itself sits in the same
    /// place in all four worlds: the return rock under the bottle spot, and the test paper on its rest.
    /// </summary>
    public class WorldTemplateTests
    {
        const string k_Template = "Assets/Scenes/Worlds/PerfumeWorld_Template.unity";
        static readonly Vector3 s_Paper = new Vector3(0.15f, 1f, 0.62f);
        static readonly Vector2 s_BottleSpot = new Vector2(0f, 0.85f);

        static string[] WorldScenes() =>
            AssetDatabase.LoadAssetAtPath<WorldRegistry>("Assets/Perfume/WorldRegistry.asset").worlds.Select(w => w.scenePath).Append(k_Template).Distinct().ToArray();

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        /// <summary>At sunset the strip stands in the shade; without this it was as brown there as the stone behind it.</summary>
        [Test]
        public void TheStrip_StaysLightInTheShade()
        {
            var paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/Perfume/Materials/M_World_TestPaper.mat");
            Assert.GreaterOrEqual(paper.GetFloat("_MinLight"), 0.6f, "as a share of full light");
        }

        [Test]
        public void EveryWorld_HasTheSharedParts_InTheSamePlaces()
        {
            var worlds = WorldScenes();
            Assert.AreEqual(5, worlds.Length, "four worlds and the template");
            foreach (var path in worlds)
            {
                var scene = EditorSceneManager.OpenPreviewScene(path);
                try
                {
                    var rig = scene.GetRootGameObjects().Select(g => g.GetComponent<WorldRig>()).FirstOrDefault(r => r != null);
                    Assert.IsNotNull(rig, $"{path}: World Rig");
                    Assert.AreEqual(Vector3.zero, rig.transform.position, $"{path}: the world is authored around the visitor's start");

                    Assert.IsNotNull(rig.ReturnRock, $"{path}: return rock");
                    Assert.Less(Vector2.Distance(Flat(rig.ReturnRock.position), s_BottleSpot), 0.005f, $"{path}: the return rock stands under the bottle spot");

                    var papers = rig.GetComponentsInChildren<TestPaper>(true);
                    Assert.AreEqual(1, papers.Length, $"{path}: one test paper");
                    Assert.Less(Vector3.Distance(papers[0].transform.position, s_Paper), 0.005f, $"{path}: test paper at the template spot");
                    var sounds = rig.GetComponentsInChildren<WorldSounds>(true);
                    Assert.AreEqual(1, sounds.Length, $"{path}: footsteps and calls");
                    Assert.IsTrue(sounds[0].Steps != null && sounds[0].Calls != null, $"{path}: their sources");
                    Assert.AreSame(sounds[0], new SerializedObject(rig).FindProperty("m_Sounds").objectReferenceValue, $"{path}: the rig drives them");
                    var rest = rig.transform.Find("Test Paper Rest");
                    Assert.IsNotNull(rest, $"{path}: the paper's stone rest");
                    Assert.Less(Vector2.Distance(Flat(rest.position), Flat(s_Paper)), 0.005f, $"{path}: rest under the paper");
                    var stone = rig.transform.Find("Test Paper Stone");
                    Assert.IsNotNull(stone, $"{path}: the paper's stone");
                    Assert.Less(Vector2.Distance(Flat(stone.position), Flat(s_Paper)), 0.005f, $"{path}: stone under the paper");
                    var towards = Quaternion.LookRotation(new Vector3(s_Paper.x, 0f, s_Paper.z));
                    Assert.Less(Quaternion.Angle(papers[0].transform.rotation, towards), 0.5f, $"{path}: the paper faces the visitor");
                    Assert.Less(Quaternion.Angle(stone.rotation, towards), 0.5f, $"{path}: and so does the slot it stands in");
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }
        }
    }
}
