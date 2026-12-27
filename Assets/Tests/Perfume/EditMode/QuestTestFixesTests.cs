using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>What the Quest test of 26 Dec asked for besides the hands (Phase 6.7).</summary>
    public class QuestTestFixesTests
    {
        /// <summary>The hand that holds the bottle presses no button, so the prompt says which one does.</summary>
        [Test]
        public void EnterPrompt_SaysWhichHand()
        {
            var scene = EditorSceneManager.OpenScene(SessionManager.ScenePath, OpenSceneMode.Single);
            var menu = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<PerfumeMenu>(true)).First(m => m != null);
            var prompt = menu.EnterButton.transform.parent;
            Assert.IsTrue(prompt.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text == "Touch ENTER with your other hand"));
        }

        /// <summary>The headset ran slower than it may and lost frames: Core asks for more, and the build may ask.</summary>
        [Test]
        public void Core_AsksForTheHeadsetsHigherSpeed()
        {
            var scene = EditorSceneManager.OpenScene(SessionManager.ScenePath, OpenSceneMode.Single);
            Assert.AreEqual(1, scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Count(b => b != null && b.GetType().Name == "QuestPerformance"));
            var feature = AssetDatabase.LoadAllAssetsAtPath("Assets/XR/Settings/OpenXRPackageSettings.asset").Single(a => a != null && a.name == "XrPerformanceSettingsFeature Android");
            Assert.IsTrue(new SerializedObject(feature).FindProperty("m_enabled").boolValue, "the OpenXR feature is off for Android");
        }

        /// <summary>The bee at midday sounded as if it were at the ear.</summary>
        [Test]
        public void SingleCalls_ComeFromAFewMetresAway()
        {
            var profile = AssetDatabase.LoadAssetAtPath<PerfumeProfile>("Assets/Perfume/Profiles/MojaveGhost.asset");
            var bee = profile.worldLayers.SelectMany(l => l.calls).Single(c => c.clips.Any(clip => clip.name.StartsWith("Mojave_Bee")));
            Assert.GreaterOrEqual(bee.distance.x, 6f);
            Assert.LessOrEqual(bee.volume, 0.08f);
        }
    }
}
