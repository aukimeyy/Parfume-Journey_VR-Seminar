using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>What "4d Update Spray Mist (all bottles)" made of every bottle's mist.</summary>
    public class SprayMistSetupTests
    {
        static IEnumerable<string> Bottles() => AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Perfume/Prefabs" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentInChildren<PerfumeBottle>(true) != null);

        static ParticleSystem[] Systems(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<ParticleSystem>(true);

        [Test]
        public void Mist_ComesFirst_WithItsCloudAndDropletsBelowIt([ValueSource(nameof(Bottles))] string path)
        {
            var systems = Systems(path);
            Assert.AreEqual(new[] { "Mist", "Mist Cloud", "Mist Droplets" }, systems.Select(s => s.name).ToArray());
            Assert.IsNotNull(systems[0].GetComponent<SprayMist>(), "the mist can puff");
            Assert.IsTrue(systems.Skip(1).All(s => s.transform.parent == systems[0].transform && s.transform.localPosition == Vector3.zero
                && s.transform.localRotation == Quaternion.identity), "the others leave the same nozzle in the same direction");

            var wired = new SerializedObject(systems[0].GetComponent<SprayMist>()).FindProperty("m_Systems");
            Assert.AreEqual(systems, Enumerable.Range(0, wired.arraySize).Select(i => wired.GetArrayElementAtIndex(i).objectReferenceValue).ToArray(), "all three wired, the stream first");
            var bottle = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<PerfumeBottle>(true);
            Assert.AreEqual(systems[0], new SerializedObject(bottle).FindProperty("m_Mist").objectReferenceValue, "the bottle still knows its mist");
        }

        [Test]
        public void Mist_StaysInBudget([ValueSource(nameof(Bottles))] string path)
        {
            var systems = Systems(path);
            Assert.IsTrue(systems.All(s => s.main.maxParticles <= 150), "150 per system");
            Assert.LessOrEqual(systems.Sum(s => s.main.maxParticles), 300, "300 together");
            Assert.IsTrue(systems.All(s => s.main.duration + s.main.startLifetime.constantMax < 2f), "gone within 2 s");
            foreach (var renderer in systems.Select(s => s.GetComponent<ParticleSystemRenderer>()))
            {
                StringAssert.Contains("Unlit", renderer.sharedMaterial.shader.name);
                Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, renderer.sharedMaterial.GetFloat("_DstBlend"),
                    $"{renderer.name}: covers what is behind it; added light would vanish before a pale sky");
            }
        }

        [Test]
        public void Mist_IsAShortNarrowConeThatMovesWithTheNozzle([ValueSource(nameof(Bottles))] string path)
        {
            var systems = Systems(path);
            var stream = systems[0];
            Assert.That(stream.main.duration, Is.InRange(0.15f, 0.25f), "the length of a puff");
            Assert.That(stream.shape.angle * 2f, Is.InRange(15f, 25f), "the whole cone");
            foreach (var system in systems)
            {
                Assert.AreEqual(ParticleSystemSimulationSpace.World, system.main.simulationSpace, $"{system.name}: what left the nozzle stays in the air");
                Assert.IsFalse(system.main.loop || system.main.playOnAwake, $"{system.name}: only on a puff");
            }
        }
    }
}
