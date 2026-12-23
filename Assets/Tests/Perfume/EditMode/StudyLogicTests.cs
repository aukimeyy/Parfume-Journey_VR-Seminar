using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>World codes, the session file's name and lines, and what the registry's world scenes may contain.</summary>
    public class StudyLogicTests
    {
        static WorldRegistry Registry() => AssetDatabase.LoadAssetAtPath<WorldRegistry>("Assets/Perfume/WorldRegistry.asset");

        [TestCase(1, "Alto Astral")]
        [TestCase(2, "Mojave Ghost")]
        [TestCase(3, "Blanche")]
        [TestCase(4, "Rose of No Man's Land")]
        public void Registry_HasTheStudysCodes(int code, string fragrance)
        {
            var entry = Registry().Find(code);
            Assert.IsNotNull(entry);
            Assert.AreEqual(fragrance, entry.fragranceName);
            Assert.IsTrue(File.Exists(entry.scenePath), entry.scenePath);
        }

        [Test]
        public void Registry_RefusesUnknownAndMissingWorlds()
        {
            var registry = ScriptableObject.CreateInstance<WorldRegistry>();
            registry.worlds = new[]
            {
                new WorldEntry { code = 2, fragranceName = "Here", inBuild = true },
                new WorldEntry { code = 3, fragranceName = "Not yet" },
            };
            Assert.AreEqual("Here", registry.Choose(2, out var message).fragranceName);
            Assert.IsEmpty(message);
            Assert.IsNull(registry.Choose(3, out message));
            Assert.AreEqual("World 3 is not in this build yet", message);
            Assert.IsNull(registry.Choose(7, out message));
            Assert.AreEqual("There is no world 7. Choose 2, 3.", message);

            Assert.AreEqual(2, registry.OnlyReady(out message).code);
            Assert.IsEmpty(message);
            registry.worlds[1].inBuild = true;
            Assert.IsNull(registry.OnlyReady(out message), "never a guess between two worlds");
            Assert.AreEqual("More than one world is ready: 2, 3. Tick only one", message);
            registry.worlds[0].inBuild = registry.worlds[1].inBuild = false;
            Assert.IsNull(registry.OnlyReady(out message));
            Assert.AreEqual("No fragrance world is ready in this build", message);
            Object.DestroyImmediate(registry);
        }

        [Test]
        public void Registry_HasExactlyOneReadyWorld()
        {
            Assert.IsNotNull(Registry().OnlyReady(out var message), message);
        }

        [Test]
        public void Registry_EveryWorldHasOneBottle()
        {
            var shelf = AssetDatabase.LoadAssetAtPath<PerfumeShelf>("Assets/Perfume/Profiles/PerfumeShelf.asset");
            foreach (var world in Registry().worlds)
                Assert.AreEqual(1, shelf.profiles.Count(p => p.worldScenePath == world.scenePath), $"bottles for world {world.code}");
        }

        [Test]
        public void SessionFile_NameAndLines()
        {
            Assert.AreEqual("P07_W2.csv", SessionLogger.FileName("P07", 2));
            Assert.AreEqual("P07_W2_3.csv", SessionLogger.FileName("P07", 2, 3));
            var before = Thread.CurrentThread.CurrentCulture;
            try
            {
                // A German headset writes 1,5 for 1.5, which would split the column.
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
                Assert.AreEqual("1234.500,gaze,Mojave Ghost,1,", SessionLogger.Line(1234.5, "gaze", "Mojave Ghost", "1"));
                Assert.AreEqual("0.000,session_end,,,", SessionLogger.Line(0, "session_end", "", null));
                Assert.AreEqual("2.000,answer,Q1,\"calm, warm \"\"dry\"\"\",", SessionLogger.Line(2, "answer", "Q1", "calm, warm \"dry\""));
                Assert.AreEqual("3.000,spray,Mojave Ghost,12.50,one_hand", SessionLogger.Line(3, "spray", "Mojave Ghost", "12.50", SprayMethod.OneHand.Code()));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }

        [Test]
        public void SessionFile_HeaderAndEveryLine_HaveFiveFields_TheFirstFourAsBefore()
        {
            Assert.AreEqual("time,event,object,value,detail", SessionLogger.Header);
            foreach (var line in new[] { SessionLogger.Line(1, "gaze", "Mojave Ghost", "1"), SessionLogger.Line(1, "survey_end", "", ""), SessionLogger.Line(1, "spray", "Blanche", "3.00", "other_hand"), SessionLogger.Line(1, "leave", null, null, null) })
                Assert.AreEqual(SessionLogger.Header.Split(',').Length, line.Split(',').Length, line);
        }

        [TestCase(SprayMethod.OtherHand, "other_hand")]
        [TestCase(SprayMethod.OneHand, "one_hand")]
        [TestCase(SprayMethod.Thumb, "thumb")]
        [TestCase(SprayMethod.Controller, "controller")]
        public void SprayMethod_CodeInTheFile(SprayMethod method, string code) => Assert.AreEqual(code, method.Code());

        [TestCase("P07", true)]
        [TestCase("T01", true)]
        [TestCase("p07", false)]
        [TestCase("P7", false)]
        [TestCase("P071", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void ParticipantId_Format(string id, bool valid) => Assert.AreEqual(valid, ParticipantSession.IsValid(id));

        [Test]
        public void WorldScenes_HaveNoRigCameraEventSystemOrListener()
        {
            var forbidden = new[] { "XROrigin", "Camera", "EventSystem", "AudioListener", "XRInteractionManager" };
            foreach (var path in Registry().worlds.Select(w => w.scenePath).Append("Assets/Scenes/PerfumeRoom.unity"))
            {
                var scene = EditorSceneManager.OpenPreviewScene(path);
                try
                {
                    var found = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true)).Where(c => c != null).Select(c => c.GetType().Name).Intersect(forbidden).ToArray();
                    Assert.IsEmpty(found, $"{path} contains {string.Join(", ", found)}");
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }
        }
    }
}
