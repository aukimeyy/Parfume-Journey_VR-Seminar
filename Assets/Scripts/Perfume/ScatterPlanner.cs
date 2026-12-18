using System;
using System.Collections.Generic;
using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// Plans where plants and rocks stand in a world (Phase 4 D): clusters placed by dart throwing, denser near the
    /// wash than on the open plain, never inside the clear circle around the standing spot, with a minimum spacing per
    /// species and a smaller one between species. Pure logic (no scene access), so the builder can use it and tests can
    /// check it; the same seed always gives the same plan.
    /// </summary>
    public static class ScatterPlanner
    {
        [Serializable]
        public class Rule
        {
            public string species;
            [Tooltip("Metres between two of this species.")] public float spacing = 3f;
            [Tooltip("Metres between this and any other species.")] public float otherSpacing = 0.8f;
            [Tooltip("Items per cluster, at least and at most.")] public int clusterMin = 1, clusterMax = 1;
            [Tooltip("Metres from a cluster's centre to its items.")] public float clusterRadius = 0f;
            [Tooltip("Items per 100 m² within washBand metres of the wash.")] public float densityWash;
            [Tooltip("Items per 100 m² on the open plain.")] public float densityPlain;
            public float washBand = 6f;
            [Tooltip("Metres from the standing spot: the ring this species fills.")] public float innerRadius = 6.15f, outerRadius = 60f;
            public float scaleMin = 0.8f, scaleMax = 1.2f;
            [Tooltip("Share of its height sunk into the ground (rocks: 0.2–0.4).")] public float sinkMin, sinkMax;
            [Tooltip("0 anywhere; 1 only on the visitor's left (x < 0).")] [Range(0f, 1f)] public float leftBias;
        }

        public struct Placement
        {
            public string species;
            public Vector2 position;
            public float yaw;
            public float scale;
            public float sink;
        }

        /// <param name="washDistance">Metres from a ground point (x, z) to the wash.</param>
        /// <param name="clearRadius">Nothing stands closer than this to the standing spot (the origin).</param>
        public static List<Placement> Plan(IReadOnlyList<Rule> rules, Func<Vector2, float> washDistance, float clearRadius, int seed)
        {
            var random = new System.Random(seed);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var placed = new List<Placement>();
            var grid = new Dictionary<Vector2Int, List<int>>();
            const float cell = 2f;

            bool Free(Vector2 p, Rule rule)
            {
                var reach = Mathf.Max(rule.spacing, rule.otherSpacing);
                var steps = Mathf.CeilToInt(reach / cell);
                var c = new Vector2Int(Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.y / cell));
                for (var dx = -steps; dx <= steps; dx++)
                {
                    for (var dy = -steps; dy <= steps; dy++)
                    {
                        if (!grid.TryGetValue(c + new Vector2Int(dx, dy), out var list))
                            continue;
                        foreach (var index in list)
                        {
                            var other = placed[index];
                            var min = other.species == rule.species ? rule.spacing : rule.otherSpacing;
                            if ((other.position - p).sqrMagnitude < min * min)
                                return false;
                        }
                    }
                }

                return true;
            }

            void Add(Placement item)
            {
                var c = new Vector2Int(Mathf.FloorToInt(item.position.x / cell), Mathf.FloorToInt(item.position.y / cell));
                if (!grid.TryGetValue(c, out var list))
                    grid[c] = list = new List<int>();
                list.Add(placed.Count);
                placed.Add(item);
            }

            foreach (var rule in rules)
            {
                var inner = Mathf.Max(rule.innerRadius, clearRadius);
                var outer = Mathf.Max(inner, rule.outerRadius);
                var area = Mathf.PI * (outer * outer - inner * inner);
                var peak = Mathf.Max(rule.densityWash, rule.densityPlain);
                if (peak <= 0f || area <= 0f)
                    continue;
                // Expected items if the whole ring had the plain's density, raised where the wash runs: estimate by sampling.
                var target = 0f;
                for (var i = 0; i < 400; i++)
                    target += Density(rule, RandomInRing(random, inner, outer), washDistance);
                target = target / 400f * area / 100f;
                var count = 0;
                for (var attempt = 0; attempt < target * 40 + 100 && count < target; attempt++)
                {
                    var centre = RandomInRing(random, inner, outer);
                    if (rule.leftBias > 0f && centre.x > 0f && random.NextDouble() < rule.leftBias)
                        continue;
                    if (random.NextDouble() > Density(rule, centre, washDistance) / peak)
                        continue;
                    var members = random.Next(Mathf.Max(1, rule.clusterMin), Mathf.Max(rule.clusterMin, rule.clusterMax) + 1);
                    for (var m = 0; m < members && count < target; m++)
                    {
                        var angle = R(0f, Mathf.PI * 2f);
                        var p = m == 0 ? centre : centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * R(0.3f, 1f) * rule.clusterRadius;
                        var r = p.magnitude;
                        if (r < inner || r > outer || !Free(p, rule))
                            continue;
                        Add(new Placement
                        {
                            species = rule.species,
                            position = p,
                            yaw = R(0f, 360f),
                            scale = R(rule.scaleMin, rule.scaleMax),
                            sink = R(rule.sinkMin, rule.sinkMax),
                        });
                        count++;
                    }
                }
            }

            return placed;
        }

        static float Density(Rule rule, Vector2 p, Func<Vector2, float> washDistance) =>
            washDistance != null && washDistance(p) <= rule.washBand ? rule.densityWash : rule.densityPlain;

        /// <summary>A point spread evenly over the ring between the two radii.</summary>
        static Vector2 RandomInRing(System.Random random, float inner, float outer)
        {
            var r = Mathf.Sqrt(Mathf.Lerp(inner * inner, outer * outer, (float)random.NextDouble()));
            var a = (float)random.NextDouble() * Mathf.PI * 2f;
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r;
        }
    }
}
