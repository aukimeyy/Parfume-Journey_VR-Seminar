using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Perfume;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perfume.Tests
{
    /// <summary>
    /// The session log notes whether the visitor looks at the bottle with a ray against everything solid on the
    /// Default layer. So in every world the line from the eyes to the bottle on its rock must be free, for tall and
    /// short visitors and for a step to the side. And nothing solid may stand where the visitor walks.
    /// </summary>
    public class GazeLineTests
    {
        const int k_Default = 1;

        static IEnumerable<string> Worlds() => Directory.GetFiles("Assets/Scenes/Worlds", "*.unity").Select(p => p.Replace('\\', '/')).OrderBy(p => p);

        [TearDown]
        public void Close() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [Test]
        public void NothingBetweenEyesAndBottle([ValueSource(nameof(Worlds))] string path)
        {
            var rock = Open(path).ReturnRock.position;
            var blocked = new List<string>();
            foreach (var height in new[] { 1.1f, 1.35f, 1.6f, 1.85f })
            foreach (var x in new[] { -0.5f, -0.25f, 0f, 0.25f, 0.5f })
            foreach (var z in new[] { -0.6f, -0.3f, 0f, 0.2f })
            foreach (var up in new[] { 0.015f, 0.05f, 0.1f })
            {
                var eye = new Vector3(x, height, z);
                if (Physics.Linecast(eye, new Vector3(rock.x, 0.96f + up, rock.z), out var hit, k_Default, QueryTriggerInteraction.Ignore))
                    blocked.Add($"{eye} to {up * 100f:0.#} cm up the bottle: {hit.collider.name}");
            }

            Assert.IsEmpty(blocked, string.Join("\n", blocked.Take(5)));
        }

        [Test]
        public void StandingSpotIsFree([ValueSource(nameof(Worlds))] string path)
        {
            Open(path);
            var solid = Physics.OverlapCapsule(new Vector3(0f, 0.35f, 0f), new Vector3(0f, 1.7f, 0f), 0.3f, k_Default, QueryTriggerInteraction.Ignore);
            Assert.IsEmpty(solid.Select(c => c.name));
            foreach (var at in new[] { Vector3.zero, new Vector3(4f, 0f, 0f), new Vector3(-4f, 0f, 0f), new Vector3(0f, 0f, -4f), new Vector3(0f, 0f, 5.9f) })
            {
                Assert.IsTrue(Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out var floor, 2f, k_Default, QueryTriggerInteraction.Ignore), $"no ground at {at}");
                Assert.AreEqual(0f, floor.point.y, 0.01f, $"the ground is level at {at}");
            }
        }

        static WorldRig Open(string path)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Physics.SyncTransforms();
            return scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<WorldRig>(true)).First(r => r != null);
        }
    }
}
