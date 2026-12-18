using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>Phase 4 D: the scatter plan keeps its distances, its clear circle and its preference for the wash.</summary>
    public class ScatterPlannerTests
    {
        // A straight wash along x = 10.
        static float Wash(Vector2 p) => Mathf.Abs(p.x - 10f);

        static ScatterPlanner.Rule Creosote() => new ScatterPlanner.Rule
        {
            species = "creosote", spacing = 3f, otherSpacing = 1f, clusterMin = 1, clusterMax = 3, clusterRadius = 4f,
            densityWash = 4f, densityPlain = 1f, washBand = 6f, innerRadius = 0f, outerRadius = 40f,
        };

        static ScatterPlanner.Rule Rock() => new ScatterPlanner.Rule
        {
            species = "rock", spacing = 2f, otherSpacing = 0.8f, densityWash = 1f, densityPlain = 1f, outerRadius = 40f, sinkMin = 0.2f, sinkMax = 0.4f,
        };

        [Test]
        public void SameSeed_SamePlan()
        {
            var a = ScatterPlanner.Plan(new[] { Creosote(), Rock() }, Wash, 6.15f, 7);
            var b = ScatterPlanner.Plan(new[] { Creosote(), Rock() }, Wash, 6.15f, 7);
            Assert.Greater(a.Count, 20);
            Assert.IsTrue(a.Select(p => p.position).SequenceEqual(b.Select(p => p.position)));
        }

        [Test]
        public void NothingInsideTheClearCircle()
        {
            var plan = ScatterPlanner.Plan(new[] { Creosote(), Rock() }, Wash, 6.15f, 3);
            Assert.IsTrue(plan.All(p => p.position.magnitude >= 6.15f));
        }

        [Test]
        public void Spacing_HeldWithinAndBetweenSpecies()
        {
            var plan = ScatterPlanner.Plan(new[] { Creosote(), Rock() }, Wash, 6.15f, 5);
            for (var i = 0; i < plan.Count; i++)
            {
                for (var j = i + 1; j < plan.Count; j++)
                {
                    var d = Vector2.Distance(plan[i].position, plan[j].position);
                    // Same species: its own spacing. Different species: the later rule's (the rocks', 0.8 m).
                    var min = plan[i].species != plan[j].species ? 0.8f : plan[i].species == "creosote" ? 3f : 2f;
                    Assert.GreaterOrEqual(d + 1e-4f, min, $"{plan[i].species} and {plan[j].species} {d:0.00} m apart");
                }
            }
        }

        [Test]
        public void DenserNearTheWash()
        {
            var plan = ScatterPlanner.Plan(new[] { Creosote() }, Wash, 6.15f, 11);
            var nearArea = 0f;
            var farArea = 0f;
            var random = new System.Random(1);
            for (var i = 0; i < 20000; i++)
            {
                var p = new Vector2((float)random.NextDouble() * 80f - 40f, (float)random.NextDouble() * 80f - 40f);
                if (p.magnitude < 6.15f || p.magnitude > 40f)
                    continue;
                if (Wash(p) <= 6f)
                    nearArea++;
                else
                    farArea++;
            }

            var near = plan.Count(p => Wash(p.position) <= 6f) / nearArea;
            var far = plan.Count(p => Wash(p.position) > 6f) / farArea;
            Assert.Greater(near, far * 2f, "at least twice as dense along the wash");
        }

        [Test]
        public void Rocks_AreSunk()
        {
            var plan = ScatterPlanner.Plan(new[] { Rock() }, Wash, 6.15f, 2);
            Assert.IsTrue(plan.All(p => p.sink >= 0.2f && p.sink <= 0.4f));
        }
    }
}
