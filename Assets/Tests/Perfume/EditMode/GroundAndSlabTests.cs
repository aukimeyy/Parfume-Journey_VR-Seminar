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
        const float k_Floor = 6.15f, k_SlabTop = 0.935f, k_SlabTopWide = 1.6025f, k_SlabTopDeep = 0.7f;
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
            var top = slab.sharedMesh.vertices.Where(v => v.y > k_SlabTop - 0.0005f).ToArray();
            Assert.AreEqual(k_SlabTopWide, top.Max(v => v.x) - top.Min(v => v.x), 0.002f, "the top's width");
            Assert.AreEqual(k_SlabTopDeep, top.Max(v => v.z) - top.Min(v => v.z), 0.002f, "the top's depth");
        }

        // Phase 6.5: the visitor can walk round it, and from behind it was a grey block with a straight cut.
        [Test]
        public void TheSlab_IsBrokenIntoLedges_BehindAndAtTheSides_UpToItsEdge()
        {
            var verts = Named("Slab").Single().sharedMesh.vertices;
            var middle = new Vector2(0f, 0.5f * (verts.Min(v => v.z) + verts.Max(v => v.z)));
            foreach (var (name, yaw) in new[] { ("behind", 0f), ("left", -90f), ("right", 90f) })
            {
                foreach (var (low, high) in new[] { (0.2f, 0.6f), (0.6f, 0.9f) })
                {
                    var deep = verts.Where(v => v.y > low && v.y < high)
                        .GroupBy(v => Mathf.RoundToInt(Mathf.Atan2(v.x - middle.x, v.z - middle.y) * Mathf.Rad2Deg / 3f) * 3f)
                        .Where(g => Mathf.Abs(Mathf.DeltaAngle(g.Key, yaw)) < 25f)
                        .Select(g => g.Max(v => (new Vector2(v.x, v.z) - middle).magnitude) - g.Min(v => (new Vector2(v.x, v.z) - middle).magnitude)).ToArray();
                    Assert.Greater(deep.Average(), 0.05f, $"{name}, {low} to {high} m high: too smooth");
                }
            }
        }

        // Phase 6.5: where a ledge jumped back between two neighbouring points, the stone tore into dark slots like the teeth of a comb.
        [Test]
        public void TheSlab_StepsBackGently_SoNoLedgeTears()
        {
            var mesh = Named("Slab").Single().sharedMesh;
            var verts = mesh.vertices;
            var tris = mesh.triangles;
            var middle = new Vector2(0f, 0.5f * (verts.Min(v => v.z) + verts.Max(v => v.z)));
            var worst = (step: 0f, at: Vector3.zero);
            for (var i = 0; i < tris.Length; i++)
            {
                Vector3 a = verts[tris[i]], b = verts[tris[i % 3 == 2 ? i - 2 : i + 1]];
                if (Mathf.Max(a.y, b.y) > 0.9f)
                    continue;
                // How far one end of the edge lies behind the other: across the outline, a rounded rectangle 1.7 m by 0.75 m.
                var outwards = new Vector2(Mathf.Pow(a.x / 0.85f, 3f) / 0.85f, Mathf.Pow((a.z - middle.y) / 0.375f, 3f) / 0.375f).normalized;
                var step = Mathf.Abs(Vector2.Dot(new Vector2(a.x - b.x, a.z - b.z), outwards));
                if (step > worst.step)
                    worst = (step, a);
            }

            Assert.Less(worst.step, 0.045f, $"at {worst.at:F2}");
        }

        // Phase 6.5: the plants ended at full density where the distance picture begins, which drew a line.
        [Test]
        public void ThePlants_ThinOut_OverTheLastThirtyMetres()
        {
            var feet = new List<Vector4>();
            foreach (var plants in Named("Plants"))
            {
                var all = new List<Vector4>();
                plants.sharedMesh.GetUVs(3, all);
                feet.AddRange(all.Where(f => f.z > 0.5f).Distinct());
            }

            float Density(float from, float to) => feet.Count(f => new Vector2(f.x, f.y).magnitude is var r && r >= from && r < to) / (to * to - from * from);
            var full = Density(90f, 105f);
            Assert.Greater(full, 0f);
            Assert.Less(Density(105f, 120f), 0.8f * full, "105 to 120 m");
            Assert.Less(Density(120f, 128f), 0.45f * full, "120 to 128 m");
            Assert.Less(Density(128f, 136f), 0.2f * full, "the last metres");
        }
    }
}
