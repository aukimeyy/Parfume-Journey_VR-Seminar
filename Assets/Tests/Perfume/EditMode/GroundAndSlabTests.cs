using System.Collections.Generic;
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
        public void OnlyFlatPebbles_LieOnTheTeleportFloor_WithoutCollider_AwayFromTheVisitor()
        {
            var stones = Named("Stones");
            Assert.IsNotEmpty(stones);
            Assert.IsTrue(stones.All(s => s.GetComponent<Collider>() == null));
            var onFloor = stones.SelectMany(s => s.sharedMesh.vertices).Where(v => Reach(v) < k_Floor).ToArray();
            Assert.IsNotEmpty(onFloor);
            Assert.Less(onFloor.Max(v => v.y), 0.035f, "high enough to look like something to trip over");
            Assert.Greater(onFloor.Min(Reach), 1.4f, "at the visitor's feet");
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

        // Phase 5.4: the Mojave is a shrub desert, not a dune sea. A build that loses its plants would show bare sand again.
        [Test]
        public void TheDesert_IsCoveredInPlants_InEveryDirection()
        {
            var feet = new List<Vector4>();
            foreach (var plants in Named("Plants"))
            {
                var all = new List<Vector4>();
                plants.sharedMesh.GetUVs(3, all);
                feet.AddRange(all.Where(f => f.z > 0.5f).Distinct());
            }

            foreach (var (from, to, least) in new[] { (0f, 30f, 60), (30f, 80f, 300) })
            {
                for (var side = 0; side < 4; side++)
                {
                    var here = feet.Count(f => new Vector2(f.x, f.y).magnitude is var r && r >= from && r < to
                        && (Mathf.RoundToInt(Mathf.Atan2(f.x, f.y) / (0.5f * Mathf.PI)) + 4) % 4 == side);
                    Assert.Greater(here, least, $"plants {from} to {to} m away, side {side} (0 ahead, 1 right, 2 behind, 3 left)");
                }
            }

        }

        [Test]
        public void OnTheTeleportFloor_OnlyAnkleHighTuftsGrow_WithoutColliders_AwayFromTheVisitor()
        {
            var tufts = 0;
            foreach (var plants in Named("Plants"))
            {
                Assert.IsNull(plants.GetComponent<Collider>());
                var feet = new List<Vector4>();
                plants.sharedMesh.GetUVs(3, feet);
                var verts = plants.sharedMesh.vertices;
                for (var i = 0; i < verts.Length; i++)
                {
                    var foot = new Vector2(feet[i].x, feet[i].y).magnitude;
                    if (feet[i].z < 0.5f || foot >= k_Floor)
                        continue;
                    tufts++;
                    Assert.Greater(foot, 2.5f, "a tuft at the visitor's feet");
                    Assert.Less(verts[i].y, 0.2f, "higher than an ankle");
                }
            }

            Assert.Greater(tufts, 0);
        }

        // Phase 5.5: the flower that gave the perfume its name, in sight from the standing spot and out of the way of everything the visitor uses.
        [Test]
        public void GhostFlowers_StandInSight_ClearOfSlabPanelAndPaper_WithoutCollider()
        {
            var flowers = Named("Ghost Flowers").Single();
            Assert.IsEmpty(flowers.GetComponents<Collider>());
            Assert.IsEmpty(flowers.GetComponents<MonoBehaviour>(), "only to look at: nothing to pick up or to log");
            var mesh = flowers.sharedMesh;
            Assert.Less(mesh.bounds.max.y, 0.6f, "low plants");
            var slab = Named("Slab").Single().sharedMesh.bounds;
            var colours = mesh.colors;
            var verts = mesh.vertices;
            Assert.IsTrue(verts.All(v => v.x < slab.min.x || v.x > slab.max.x || v.z < slab.min.z || v.z > slab.max.z), "through the slab");
            Assert.Greater(verts.Min(Reach), 1.2f, "at the visitor's feet");
            foreach (var shown in new[] { 0.75f, 0.25f })
            {
                var petals = verts.Where((v, i) => Mathf.Abs(colours[i].a - shown) < 0.1f).ToArray();
                Assert.IsNotEmpty(petals, $"petals of state {shown}");
                Assert.IsTrue(petals.Any(v => v.z > 2.5f && Mathf.Abs(Mathf.Atan2(v.x, v.z)) < 20f * Mathf.Deg2Rad), "none ahead of the visitor");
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
