using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perfume.Tests
{
    /// <summary>
    /// Phase 5.2: the Mojave's ground got sand, stones and a new slab to look at. What the visitor stands on and touches
    /// must not have changed: a flat, clear teleport floor, the slab's top height, and a slab that hands and bottle pass through.
    /// </summary>
    public class GroundAndSlabTests
    {
        const float k_Floor = 6.15f, k_SlabTop = 0.935f;
        Scene m_World;

        [OneTimeSetUp]
        public void OpenWorld() => m_World = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Worlds/MojaveGhost_World.unity");

        [OneTimeTearDown]
        public void CloseWorld() => EditorSceneManager.ClosePreviewScene(m_World);

        MeshFilter[] Named(string start) => m_World.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true)).Where(f => f.name.StartsWith(start)).ToArray();

        static float Reach(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        [Test]
        public void TheTeleportFloor_IsFlat()
        {
            var ground = Named("Ground").Single(f => f.name == "Ground");
            Assert.AreSame(ground.sharedMesh, ground.GetComponent<MeshCollider>().sharedMesh);
            Assert.Less(ground.sharedMesh.vertices.Where(v => Reach(v) < k_Floor).Max(v => Mathf.Abs(v.y)), 0.001f);
        }

        [Test]
        public void NoStone_StandsOnTheTeleportFloor()
        {
            var stones = Named("Stones");
            Assert.IsNotEmpty(stones);
            Assert.Greater(stones.SelectMany(s => s.sharedMesh.vertices).Min(Reach), k_Floor);
        }

        [Test]
        public void LooseSand_OnTheFloor_OnlyLiesAtTheSlabsFoot_WithoutCollider()
        {
            var sand = Named("Ground Ring").Single();
            Assert.IsNull(sand.GetComponent<Collider>());
            var slab = Named("Slab").Single().sharedMesh.bounds;
            slab.Expand(new Vector3(0.95f, 1f, 0.95f));
            foreach (var v in sand.sharedMesh.vertices.Where(v => Reach(v) < k_Floor - 0.5f))
            {
                Assert.IsTrue(slab.Contains(v), $"sand at {v}");
                Assert.Less(v.y, 0.25f, "up the stone");
                Assert.Less(Mathf.Min(v.y, 0.01f), v.z < 0.2f ? 0.01f : 1f, "none at the visitor's feet");
            }
        }

        [Test]
        public void TheSlab_KeepsItsTop_AndIsNotSolid()
        {
            var slab = Named("Slab").Single();
            Assert.AreEqual(k_SlabTop, slab.sharedMesh.bounds.max.y, 0.0005f);
            // A solid slab knocks the held bottle over while the visitor sprays the strip.
            Assert.IsNull(slab.GetComponent<Collider>());
        }
    }
}
