using System.Collections.Generic;
using System.IO;
using System.Linq;
using Perfume;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Phase 4: the Mojave's land and plants from the art agents. The ground, the wash and three layers of volcanic ranges
/// (blender-environment), and the plants and stones (blender-flora) placed by <see cref="ScatterPlanner"/> from their
/// rules (Assets/Perfume/Models/MojaveFlora/scatter_rules.json, made by Tools/Art/convert_flora_rules.py). Plants and
/// stones are merged into one mesh per quarter of the view, each at the detail level its distance from the standing spot
/// needs, so the whole desert costs a handful of draw calls.
/// </summary>
public static partial class PerfumeSetup
{
    const string k_Land = Root + "/Models/MojaveLand";
    const string k_Flora = Root + "/Models/MojaveFlora";
    // Small stones, their drifts and the bank at the slab are modelled up to here; beyond, the texture is enough.
    const float k_ReliefRadius = 9.5f;
    // The sand skirt round the slab: points outwards, points round.
    const int k_SkirtOut = 12, k_SkirtRound = 192;

    // The wave-1 land was modelled with a wrong axis rule (Docs/art/AgentRules.md), so Unity shows it turned by 180°.
    static readonly Matrix4x4 s_LandTurn = Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f));

    [System.Serializable]
    class FloraRule
    {
        public string species;
        public string[] assets;
        public float[] weights, scaleMins, scaleMaxs, lodEnds;
        public float spacing, otherSpacing, clusterRadius, densityWash, densityPlain, washBand, innerRadius, outerRadius;
        public float scaleMin, scaleMax, tiltMax, sinkMin, sinkMax, sinkMetres, cull;
        public int clusterMin, clusterMax;
        // low: a knee-high shrub made of cards; its last detail level is one card that faces the standing spot.
        // floor: ankle-high, allowed on the teleport floor.
        public bool rock, low, floor;
    }

    [System.Serializable]
    class FloraFixed
    {
        public string species, asset;
        public float x, z, scale, yaw, cull;
        public float[] lodEnds;
    }

    [System.Serializable]
    class WashCobble
    {
        public float x, y, z, scale, yaw;
    }

    [System.Serializable]
    class FloraPlan
    {
        public FloraRule[] rules;
        public FloraFixed[] @fixed;
        public WashCobble[] washCobbles;
    }

    /// <summary>One named part of a model in world space: the import's own turn, then <paramref name="place"/>.</summary>
    static Mesh WorldMesh(string model, string part, string name, Matrix4x4 place, bool keepColours)
    {
        var filter = AssetDatabase.LoadAssetAtPath<GameObject>(model).GetComponentsInChildren<MeshFilter>(true).First(f => f.name == part);
        var pile = new Pile();
        pile.AddTextured(filter.sharedMesh, place * filter.transform.localToWorldMatrix, keepColours);
        return pile.ToMesh(name);
    }

    /// <summary>The ground near the standing spot (0–60 m), the ring beyond it (to 200 m) and the ranges (200–985 m).</summary>
    static (Mesh near, Mesh ring, Mesh ranges) MojaveLand()
    {
        var ground = $"{k_Land}/MojaveGround.fbx";
        var near = WorldMesh(ground, "Ground_Near", "Mojave_GroundNear", s_LandTurn, true);
        var ring = WorldMesh(ground, "Ground_Ring", "Mojave_GroundRing", s_LandTurn, true);
        var ranges = new Pile();
        foreach (var layer in new[] { "Near", "Mid", "Far" })
        {
            var filter = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_Land}/MojaveRange_{layer}.fbx").GetComponentsInChildren<MeshFilter>(true)
                // The lighter detail level: 600–980 m away and veiled by fog, the silhouette barely changes (budget).
                .First(f => f.name == $"MojaveRange_{layer}_LOD1");
            ranges.AddTextured(filter.sharedMesh, s_LandTurn * filter.transform.localToWorldMatrix);
        }

        return (near, ring, ranges.ToMesh("Mojave_Ranges"));
    }

    // The outer ring's collider while the world is being built: the near ground ends at 60 m.
    static Collider s_OuterLand;

    /// <summary>The height of the land under (x, z), from its collider, or from the outer ring's beyond its edge.</summary>
    static float GroundAt(Collider land, float x, float z)
    {
        var down = new Ray(new Vector3(x, 300f, z), Vector3.down);
        return land.Raycast(down, out var hit, 600f) || (s_OuterLand != null && s_OuterLand.Raycast(down, out hit, 600f)) ? hit.point.y : 0f;
    }

    /// <summary>
    /// A coarse dome, 1 m across and high, standing on the ground: what a low shrub blocks of the light. Every other side is
    /// open, as light falls through the twigs; a closed one left a black pad on the ground.
    /// </summary>
    static Mesh CushionMesh()
    {
        const int sides = 6;
        var corners = new List<Vector3> { Vector3.up };
        var tris = new List<int>();
        for (var i = 0; i < sides; i++)
        {
            var a = 2f * Mathf.PI * i / sides;
            var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            corners.Add(side * 0.42f + Vector3.up * 0.65f);
            corners.Add(side * 0.5f);
            int high = 1 + 2 * i, nextHigh = 1 + 2 * ((i + 1) % sides);
            if (i % 2 == 0)
                tris.AddRange(new[] { 0, nextHigh, high, high, nextHigh, high + 1, high + 1, nextHigh, nextHigh + 1 });
        }

        var mesh = new Mesh();
        mesh.SetVertices(corners);
        mesh.SetNormals(corners);
        mesh.SetTriangles(tris, 0);
        return mesh;
    }

    /// <summary>
    /// Where shrubs and grass would hide the wash: on its bed, and ahead of the visitor on most of the near bank and in a
    /// winding gap further out, so the pale sand leads the eye towards the mountains.
    /// </summary>
    static bool KeepsWashOpen(Vector2 at)
    {
        if (WashDistance(at.x, at.y) < 2f)
            return true;
        if (at.y <= 0f)
            return false;
        var angle = Mathf.Atan2(at.x, at.y) * Mathf.Rad2Deg;
        if (at.magnitude < 10f)
            return Mathf.Abs(angle) < 28f && Mathf.PerlinNoise(at.x * 0.45f + 31f, at.y * 0.45f + 17f) < 0.52f;
        return at.magnitude < 45f && Mathf.Abs(angle - 5f * Mathf.Sin(at.magnitude * 0.16f)) < 4.5f;
    }

    /// <summary>Logs whether the wash bed lies ahead of the visitor, as it must if the land's turn is right.</summary>
    static void CheckLandTurn(Collider land)
    {
        float ahead = GroundAt(land, -1f, 10.8f), behind = GroundAt(land, 1f, -10.8f);
        var ok = ahead < behind - 0.05f;
        Note("Mojave land turn", ok ? "set" : "not available", $"ground {ahead:0.00} m at the wash ahead (-1, 10.8), {behind:0.00} m opposite (1, -10.8)");
        if (!ok)
            Debug.LogWarning("[Perfume] The wash is not lower ahead of the visitor: check the land's 180 degree turn.");
    }

    /// <summary>Whether something <paramref name="height"/> tall and <paramref name="reach"/> wide to each side at <paramref name="at"/> stands between the slab and the sun.</summary>
    static bool ShadesSlab(Vector2 at, float height, float reach, Vector3 sun)
    {
        var towards = new Vector2(sun.x, sun.z);
        var from = at - new Vector2(k_SocketBase.x, k_SocketBase.z);
        var along = Vector2.Dot(from, towards.normalized);
        var aside = (from - towards.normalized * along).magnitude;
        return along > 0f && along * sun.y / towards.magnitude < height && aside < 1.2f + Mathf.Max(0.3f * height, reach);
    }

    static int Quarter(Vector2 at) => (Mathf.RoundToInt(Mathf.Atan2(at.x, at.y) / (0.5f * Mathf.PI)) + 4) % 4;

    /// <summary>
    /// Places the plants and stones from the flora rules on <paramref name="land"/>: plants into <paramref name="plants"/>,
    /// stones into <paramref name="stones"/>, one pile per quarter. Keeps clear of <paramref name="avoid"/> (the rock face).
    /// What the plants block of the light goes into <paramref name="shade"/>: the plants themselves, or a cushion for a low shrub.
    /// Trees whose shadow would fall on the slab under one of the <paramref name="suns"/> are left out.
    /// Stones near the visitor that are large enough to hold a drift of sand go into <paramref name="nearStones"/> (x, z, radius).
    /// </summary>
    static string ScatterFlora(Collider land, Pile[] plants, Pile[] shade, Pile[] stones, IReadOnlyList<(Vector2 at, float radius)> avoid, List<Vector3> nearStones, Vector3[] suns)
    {
        var plan = JsonUtility.FromJson<FloraPlan>(File.ReadAllText($"{k_Flora}/scatter_rules.json"));
        ScatterPlanner.Rule Rule(FloraRule r) => new ScatterPlanner.Rule
        {
            species = r.species, spacing = r.spacing, otherSpacing = r.otherSpacing, clusterMin = r.clusterMin, clusterMax = r.clusterMax,
            clusterRadius = r.clusterRadius, densityWash = r.densityWash, densityPlain = r.densityPlain, washBand = r.washBand,
            innerRadius = r.innerRadius, outerRadius = r.outerRadius, scaleMin = r.scaleMin, scaleMax = r.scaleMax, sinkMin = r.sinkMin, sinkMax = r.sinkMax,
        };
        var bySpecies = plan.rules.ToDictionary(r => r.species);
        // Nothing grows inside a Joshua tree's foot (round 1 review: a cactus stood in one).
        avoid = avoid.Concat(plan.@fixed.Select(f => (new Vector2(f.x, f.z), 2f))).ToList();
        var placements = ScatterPlanner.Plan(plan.rules.Where(r => !r.floor).Select(Rule).ToList(), p => WashDistance(p.x, p.y), k_FlatRadius, 4242)
            .Concat(ScatterPlanner.Plan(plan.rules.Where(r => r.floor).Select(Rule).ToList(), null, 0f, 77)).ToList();
        var random = new System.Random(99);
        var picks = new System.Random(99);
        float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
        var counts = new Dictionary<string, int>();
        var meshes = new Dictionary<string, MeshFilter>();
        var cushion = CushionMesh();

        MeshFilter Lod(string asset, int lod)
        {
            for (var level = lod; level >= 0; level--)
            {
                var key = $"{asset}_LOD{level}";
                if (meshes.TryGetValue(key, out var found))
                    return found;
                var filter = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_Flora}/{asset}.fbx")?.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == key);
                if (filter != null)
                    return meshes[key] = filter;
            }

            throw new System.InvalidOperationException($"No LOD of {asset} in {k_Flora}.");
        }

        void Place(string species, string asset, float[] lodEnds, float cull, Vector2 at, float yaw, float scale, float sink, float sinkMetres, float tilt, bool rock, bool low = false)
        {
            // Every plant has its own dice, so one plant more or less never changes the others.
            random = new System.Random(Mathf.RoundToInt(at.x * 100f) * 7919 + Mathf.RoundToInt(at.y * 100f));
            var distance = at.magnitude;
            // Small things gather at the foot of the rock face; larger ones keep clear of it.
            var extra = species.StartsWith("tall_") || species.StartsWith("more_");
            var tuft = species == "floor_tufts";
            if ((low || extra) && !tuft && distance >= k_FlatRadius && KeepsWashOpen(at))
                return;
            // The first shrubs stand in bays and points, not in a ring round the floor.
            if (low && !tuft && Mathf.PerlinNoise(at.x * 0.55f + 71f, at.y * 0.55f + 13f) < 0.55f - 0.2f * (distance - k_FlatRadius))
                return;
            var room = low || species.StartsWith("plain_") || species == "dead_branches" ? 0.6f : extra ? 0.8f : 1f;
            if (distance > cull || species != "rock_foot" && avoid.Any(a => (a.at - at).magnitude < a.radius * room))
                return;
            var lod = 0;
            while (lod < lodEnds.Length - 1 && distance > lodEnds[lod])
                lod++;
            var filter = Lod(asset, lod);
            // Low shrubs grow wide or tall, so no two mounds look alike.
            var shape = low ? new Vector3(R(0.8f, 1.25f), R(0.75f, 1.5f), R(0.8f, 1.25f)) * scale : Vector3.one * scale;
            // The same for the five Joshua trees, seen side by side.
            if (species.StartsWith("joshua_"))
                shape = Vector3.Scale(shape, new Vector3(R(0.86f, 1.15f), R(0.95f, 1.2f), R(0.86f, 1.15f)));
            var height = filter.sharedMesh.bounds.size.y * filter.transform.lossyScale.y * shape.y;
            // Tall things stay out of a narrow corridor straight ahead, so the wash leads the eye to the mountains.
            if (!rock && height > 0.8f && at.y > 0f && distance < 20f && Mathf.Abs(Mathf.Atan2(at.x, at.y)) < 10f * Mathf.Deg2Rad)
                return;
            // The new trees spread wider than they are tall.
            var spread = filter.sharedMesh.bounds.extents;
            var reach = Mathf.Max(spread.x, spread.z) * filter.transform.lossyScale.x * Mathf.Max(shape.x, shape.z);
            if (!rock && height > 1.5f && suns.Any(sun => ShadesSlab(at, height, reach, sun)))
                return;
            // The Joshua trees scattered over the plain frame the mountains instead of standing in front of them.
            if (species == "joshua_plain" && at.y > 0f && Mathf.Abs(Mathf.Atan2(at.x, at.y)) < (distance < 70f ? 14.5f : 7f) * Mathf.Deg2Rad)
                return;
            // Behind the rocks only their crowns would show, as if they grew out of the boulders.
            if (Behind is "wall" or "hill" && species == "joshua_plain" && at.y < 0f && distance < 70f && Mathf.Abs(Mathf.Atan2(at.x, -at.y)) < 28f * Mathf.Deg2Rad)
                return;
            var foot = new Vector3(at.x, GroundAt(land, at.x, at.y) - sink * height - sinkMetres, at.y);
            // The last detail level is one card, which faces the standing spot, or two crossed ones, both seen at 45 degrees:
            // a card seen edge-on is a smear.
            var facing = Mathf.Atan2(at.x, at.y) * Mathf.Rad2Deg;
            if (low && lod == lodEnds.Length - 1)
                yaw = facing;
            else if (!rock && lod > 0 && filter.sharedMesh.vertexCount <= 8)
                yaw = facing + 45f + 90f * random.Next(4);
            var turn = Quaternion.Euler(R(-tilt, tilt), yaw, R(-tilt, tilt));
            var place = Matrix4x4.TRS(foot, turn, shape) * filter.transform.localToWorldMatrix;
            // No stone reaches onto the teleport floor.
            if (rock && distance < 9f && filter.sharedMesh.vertices.Any(v => new Vector2(place.MultiplyPoint3x4(v).x, place.MultiplyPoint3x4(v).z).magnitude < k_FlatRadius + 0.02f))
                return;
            // Plants keep their foot (naseberry, 2026-12-21: those near the standing spot come back to life as a whole).
            (rock ? stones : plants)[Quarter(at)].AddTextured(filter.sharedMesh, place, keepColours: !rock, foot: rock ? (Vector2?)null : at);
            var size = Vector3.Scale(filter.sharedMesh.bounds.size, filter.transform.lossyScale) * scale;
            if (!rock && !low)
                shade[Quarter(at)].AddTextured(filter.sharedMesh, place);
            else if (low && distance < k_BakedSize * 0.55f)
                shade[Quarter(at)].AddTextured(cushion, Matrix4x4.TRS(foot, turn, new Vector3(size.x * 0.8f, height * 0.9f, size.x * 0.8f)));
            counts[species] = counts.TryGetValue(species, out var n) ? n + 1 : 1;
            var radius = 0.25f * (Mathf.Abs(size.x) + Mathf.Abs(size.z));
            if (rock && distance < k_ReliefRadius && radius > 0.07f && radius < 0.5f)
                nearStones.Add(new Vector3(at.x, at.y, radius));
        }

        foreach (var p in placements)
        {
            var rule = bySpecies[p.species];
            var pick = Pick(rule.weights, picks);
            var scale = rule.scaleMins.Length == rule.assets.Length ? R(rule.scaleMins[pick], rule.scaleMaxs[pick]) : p.scale;
            Place(rule.species, rule.assets[pick], rule.lodEnds, rule.cull, p.position, p.yaw, scale, p.sink, rule.sinkMetres, rule.tiltMax, rule.rock, rule.low);
        }

        var trees = avoid.Count;
        avoid = avoid.Take(trees - plan.@fixed.Length).ToList();
        foreach (var f in plan.@fixed)
            Place(f.species, f.asset, f.lodEnds, f.cull, new Vector2(f.x, f.z), f.yaw, f.scale, 0f, f.species.StartsWith("joshua_") ? 0.15f : 0.02f, 0f, false);

        // Cobbles along the wash banks (blender-environment): scale is the stone's width in metres.
        var cobbles = bySpecies["cobbles"];
        for (var i = 0; i < plan.washCobbles.Length; i++)
        {
            var c = plan.washCobbles[i];
            var asset = cobbles.assets[i % cobbles.assets.Length];
            var size = Lod(asset, 0).sharedMesh.bounds.size;
            var width = Mathf.Max(size.x, size.z) * Lod(asset, 0).transform.lossyScale.x;
            Place("wash cobbles", asset, cobbles.lodEnds, cobbles.cull, new Vector2(c.x, c.z), c.yaw, c.scale / Mathf.Max(0.01f, width), R(0.2f, 0.4f), 0f, cobbles.tiltMax, true);
        }

        return string.Join(", ", counts.OrderByDescending(c => c.Value).Select(c => $"{c.Value} {c.Key}"));
    }

    /// <summary>
    /// Loose sand on the flat ground, drawn with the ground's own shader so it runs on without a seam: a low bank round the
    /// slab's foot, and a small drift behind each stone near the visitor (<paramref name="stones"/>: x, z, radius). Only to
    /// look at: no collider, so the teleport floor stays flat.
    /// </summary>
    static void AddSand(Pile ring, Collider land, IReadOnlyList<Vector3> stones)
    {
        Mesh Patch(int across, int along, System.Func<float, float, (Vector2 at, float height)> shape, bool closed)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (var j = 0; j <= along; j++)
            {
                for (var i = 0; i <= across; i++)
                {
                    var (at, height) = shape(i / (float)across, closed && j == along ? 0f : j / (float)along);
                    verts.Add(new Vector3(at.x, GroundAt(land, at.x, at.y) + height, at.y));
                    if (i < across && j < along)
                    {
                        var a = j * (across + 1) + i;
                        tris.AddRange(new[] { a, a + across + 1, a + 1, a + 1, a + across + 1, a + across + 2 });
                    }
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            // Flat again towards the edge: with a low sun, a slope would stand out from the flat ground like a plate.
            float Depth(Vector3 v) => Mathf.Clamp01((v.y - GroundAt(land, v.x, v.z)) / 0.05f);
            mesh.SetNormals(mesh.normals.Select((n, i) => Vector3.Lerp(Vector3.up, n, 0.3f * Depth(verts[i])).normalized).ToList());
            // The same soil as around it, so it does not stand out as a pale band.
            mesh.SetColors(verts.Select(v => new Color(0f, 0f, 0.08f * Depth(v), 1f)).ToList());
            mesh.SetTangents(verts.Select(_ => new Vector4(1f, 0f, 0f, 1f)).ToList());
            return mesh;
        }

        // The skirt: from inside the stone outwards, 4 to 8 cm high where it meets the stone, running out over 22 to 42 cm
        // (22 to 28 cm on the visitor's side), uneven all the way.
        ring.AddTextured(Patch(k_SkirtOut, k_SkirtRound, (outward, around) =>
        {
            var a = 2f * Mathf.PI * around;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            float Noise(float size, float shift) => Mathf.PerlinNoise(c * size + shift, s * size + shift);
            var wide = Mathf.Lerp(0.22f, s < 0f ? Mathf.Lerp(0.42f, 0.28f, -s) : 0.42f, Noise(1.9f, 9f));
            var high = Mathf.Lerp(0.07f, 0.15f, Mathf.Clamp01(0.7f * Noise(2.6f, 3f) + 0.3f * Noise(7f, 23f)));
            var away = new Vector2(c, s * 1.6f).normalized;
            var at = SlabEdge(a, k_SlabFoot, SlabSide(0.05f)) + away * ((wide + 0.09f) * outward - 0.09f);
            var fall = 1f - outward;
            var ripple = 0.012f * (Mathf.PerlinNoise(at.x * 9f + 40f, at.y * 9f + 40f) - 0.5f) * 4f * outward * fall;
            return (at, high * Mathf.Pow(fall, 2.2f) + ripple - 0.006f * outward);
        }, true), Matrix4x4.identity, true);

        // The wind comes from the left front: a tail of sand on the far side of each stone, up its flank.
        var wind = new Vector2(0.86f, -0.5f);
        var aside = new Vector2(wind.y, -wind.x);
        foreach (var stone in stones)
        {
            var r = stone.z;
            ring.AddTextured(Patch(6, 7, (u, v) =>
            {
                var side = 2f * u - 1f;
                var width = r * Mathf.Lerp(1.5f, 0.35f, v * v);
                var at = new Vector2(stone.x, stone.y) + wind * (r * Mathf.Lerp(-0.9f, 3.6f, v)) + aside * (side * width);
                var top = Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.6f)) * (1f - side * side);
                return (at, 0.62f * r * top - 0.005f);
            }, false), Matrix4x4.identity, true);
        }
    }

    /// <summary>
    /// Evens out the baked light of the sand skirt, whose points begin at <paramref name="start"/>: a shadow's edge between
    /// its points would otherwise show as a row of teeth. Then darkens it where it touches the stone, as every contact is.
    /// </summary>
    static void SmoothSkirtLight(Mesh sand, int start)
    {
        var light = new List<Vector4>();
        sand.GetUVs(2, light);
        for (var pass = 0; pass < 3; pass++)
        {
            var before = light.ToArray();
            for (var j = 0; j <= k_SkirtRound; j++)
            {
                for (var i = 0; i <= k_SkirtOut; i++)
                {
                    var sum = Vector4.zero;
                    for (var dj = -2; dj <= 2; dj++)
                        for (var di = -1; di <= 1; di++)
                            sum += before[start + (j + dj + k_SkirtRound) % k_SkirtRound * (k_SkirtOut + 1) + Mathf.Clamp(i + di, 0, k_SkirtOut)];
                    light[start + j * (k_SkirtOut + 1) + i] = sum / 15f;
                }
            }
        }

        for (var n = 0; n < (k_SkirtRound + 1) * (k_SkirtOut + 1); n++)
        {
            // Metres from the stone, for a skirt of middling width.
            var away = 0.4f * (n % (k_SkirtOut + 1)) / k_SkirtOut - 0.09f;
            light[start + n] *= Mathf.Lerp(0.4f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.02f, 0.1f, away)));
        }

        sand.SetUVs(2, light);
    }

    static int Pick(float[] weights, System.Random random)
    {
        var total = weights.Sum();
        var roll = (float)random.NextDouble() * total;
        for (var i = 0; i < weights.Length; i++)
        {
            roll -= weights[i];
            if (roll <= 0f)
                return i;
        }

        return weights.Length - 1;
    }

    /// <summary>The ground's material: four grounds from one texture, light from the baked texture or from UV3.</summary>
    static Material TerrainMaterial(string name, Texture2D bakedLight)
    {
        var m = new Material(Shader.Find("Perfume/Terrain"));
        // Four unrelated grounds share the channels, so this one is packed finer than the other textures.
        m.SetTexture("_DetailMap", MojaveTexture("T_Mojave_GroundDetail", colour: false, size: 2048, format: TextureImporterFormat.ASTC_5x5, aniso: 4));
        m.SetTexture("_MacroMap", MojaveTexture("T_Mojave_GroundMacro", colour: false));
        // Mojave tan: the kit's photos are redder. The stony soil is a little darker and warmer than the sand, so it does
        // not turn to asphalt grey under the blue and purple light of dawn and sunset.
        m.SetColor("_SandColor", new Color(0.604f, 0.528f, 0.434f));
        m.SetColor("_StonyColor", new Color(0.585f, 0.495f, 0.4f));
        m.SetColor("_CrustColor", new Color(0.635f, 0.565f, 0.465f));
        m.SetColor("_WashColor", new Color(0.682f, 0.622f, 0.532f));
        m.SetColor("_ScrubColor", new Color(0.7f, 0.73f, 0.66f, 0.8f));
        m.SetFloat("_Group", GroupWorld);
        if (bakedLight != null)
        {
            m.SetTexture("_LightMap", bakedLight);
            m.SetVector("_LightArea", new Vector4(s_BakedCentre.x, s_BakedCentre.y, k_BakedSize, 0f));
            m.SetFloat("_BakedTexture", 1f);
            m.EnableKeyword("_BAKED_TEXTURE");
        }

        return SaveAsset(m, $"{k_Materials}/{name}.mat");
    }

    /// <summary>The ranges' baked texture, sharp on slopes seen side-on (anisotropic filtering 8).</summary>
    static Texture2D RangesTexture()
    {
        var texture = MojaveTexture("T_Mojave_Ranges", size: 2048);
        var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
        if (importer.anisoLevel != 8)
        {
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(texture));
    }

    /// <summary>Plants: one cut-out atlas, sway from vertex colour R, baked light from UV3.</summary>
    static Material FloraMaterial()
    {
        var m = new Material(Shader.Find("Perfume/Vegetation"));
        m.SetTexture("_BaseMap", MojaveTexture("T_Flora_Albedo", size: 2048, cutOut: true, aniso: 2));
        m.SetFloat("_Group", GroupWorld);
        m.SetFloat("_BakedUV3", 1f);
        m.EnableKeyword("_BAKED_UV3");
        m.SetFloat("_AlphaToMask", 1f);
        m.SetFloat("_Cull", 0f);
        return SaveAsset(m, $"{k_Materials}/M_Mojave_Flora.mat");
    }
}
