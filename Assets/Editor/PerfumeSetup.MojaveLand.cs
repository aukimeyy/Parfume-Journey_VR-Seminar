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
        public bool rock;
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

    // Beyond this the picture ring covers everything (it fades in between 90 and 130 m).
    const float k_LandReach = 135f;

    /// <summary>The ground near the standing spot (0–60 m) and the ring beyond it, as far as it is seen.</summary>
    static (Mesh near, Mesh ring) MojaveLand()
    {
        var ground = $"{k_Land}/MojaveGround.fbx";
        var near = WorldMesh(ground, "Ground_Near", "Mojave_GroundNear", s_LandTurn, true);
        return (near, Trim(WorldMesh(ground, "Ground_Ring", "Mojave_GroundRing", s_LandTurn, true), k_LandReach));
    }

    /// <summary>The mesh without the triangles that lie wholly further than <paramref name="reach"/> metres from the standing spot.</summary>
    static Mesh Trim(Mesh mesh, float reach)
    {
        var near = mesh.vertices.Select(v => new Vector2(v.x, v.z).magnitude < reach).ToArray();
        var all = mesh.triangles;
        var kept = Enumerable.Range(0, all.Length / 3).Where(t => near[all[3 * t]] || near[all[3 * t + 1]] || near[all[3 * t + 2]])
            .SelectMany(t => new[] { all[3 * t], all[3 * t + 1], all[3 * t + 2] }).ToArray();
        var used = kept.Distinct().OrderBy(i => i).ToArray();
        var place = new Dictionary<int, int>();
        for (var i = 0; i < used.Length; i++)
            place[used[i]] = i;
        T[] Pick<T>(T[] values) => values.Length == mesh.vertexCount ? used.Select(i => values[i]).ToArray() : System.Array.Empty<T>();
        return new Mesh
        {
            name = mesh.name, indexFormat = mesh.indexFormat, vertices = Pick(mesh.vertices), normals = Pick(mesh.normals), tangents = Pick(mesh.tangents),
            uv = Pick(mesh.uv), colors = Pick(mesh.colors), triangles = kept.Select(i => place[i]).ToArray(),
        };
    }

    // ------------------------------------------------------------------ The picture ring

    static readonly string[] s_RingTones = { "Dawn", "Midday", "Sunset" };

    /// <summary>
    /// The ring everything beyond 130 m is drawn on: 128 columns over 360 degrees, elevation -3 to 18 degrees from the standing
    /// spot. Below the horizon it lies just above the plain, so it moves like ground when the visitor walks; from the horizon
    /// up it stands 600 m away. UV0: the whole picture. UV1.x: 0 left half, 1 right half.
    /// </summary>
    static Mesh RingMesh()
    {
        const int columns = 128;
        const float eye = 1.6f, far = 600f;
        var rows = new[] { -3f, -1.6f, -1.2f, -1f, -0.85f, -0.7f, -0.55f, -0.4f, -0.28f, -0.18f, 0f, 2f, 6f, 11f, 18f };
        var points = new List<Vector3>();
        var uv = new List<Vector2>();
        var side = new List<Vector2>();
        var triangles = new List<int>();
        for (var half = 0; half < 2; half++)
            for (var c = 0; c <= columns / 2; c++)
            {
                var u = 0.5f * half + (float)c / columns;
                var yaw = (u - 0.5f) * 2f * Mathf.PI;
                for (var r = 0; r < rows.Length; r++)
                {
                    var up = Mathf.Tan(rows[r] * Mathf.Deg2Rad);
                    var away = up < 0f ? Mathf.Min(far, 0.93f * eye / -up) : far;
                    points.Add(new Vector3(Mathf.Sin(yaw) * away, eye + up * away, Mathf.Cos(yaw) * away));
                    uv.Add(new Vector2(u, (rows[r] + 3f) / 21f));
                    side.Add(new Vector2(half, 0f));
                    if (c == 0 || r == 0)
                        continue;
                    var i = points.Count - 1;
                    triangles.AddRange(new[] { i - rows.Length - 1, i - 1, i, i - rows.Length - 1, i, i - rows.Length });
                }
            }

        var mesh = new Mesh { name = "Mojave_DistanceRing" };
        mesh.SetVertices(points);
        mesh.SetUVs(0, uv);
        mesh.SetUVs(1, side);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>The ring's pictures (4096 x 1024 a half, an approved exception to the 2K rule), and the sun each was made for, from the profile.</summary>
    static Material RingMaterial()
    {
        var material = new Material(Shader.Find("Perfume/DistanceRing"));
        var layers = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(MojaveProfilePath).worldLayers;
        var strength = Vector4.zero;
        for (var tone = 0; tone < 3; tone++)
        {
            foreach (var side in new[] { "Left", "Right" })
                material.SetTexture($"_{s_RingTones[tone]}{side}", MojaveTexture($"T_Ring_{s_RingTones[tone]}_{side[0]}", size: 4096, clamp: true, aniso: 2));
            material.SetColor($"_SunRef{s_RingTones[tone]}", layers[tone].sunColor);
            strength[tone] = layers[tone].sunIntensity;
        }

        material.SetVector("_HasTone", new Vector4(1f, 1f, 1f, 0f));
        material.SetVector("_SunRefIntensity", strength);
        return SaveAsset(material, $"{k_Materials}/M_Mojave_DistanceRing.mat");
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
            return Mathf.Abs(angle) < 28f && Mathf.PerlinNoise(at.x * 0.45f + 31f, at.y * 0.45f + 17f) < 0.62f;
        return at.magnitude < 45f && Mathf.Abs(angle - 5f * Mathf.Sin(at.magnitude * 0.16f)) < 6f;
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

    /// <summary>
    /// Writes down where the visitor walks on sand (0) and where on gravel (1), in half-metre cells over the teleport floor:
    /// the same reading of the macro map as in Perfume/Terrain, without its fine grain.
    /// </summary>
    static void MapGroundKinds(WorldSounds sounds)
    {
        const int side = 28;
        const float cell = 0.5f;
        var macro = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        macro.LoadImage(File.ReadAllBytes($"{k_Textures}/Mojave/T_Mojave_GroundMacro.png"));
        macro.wrapMode = TextureWrapMode.Repeat;
        var serialized = new SerializedObject(sounds);
        var kinds = serialized.FindProperty("m_Ground");
        kinds.arraySize = side * side;
        var gravel = 0;
        for (var i = 0; i < side * side; i++)
        {
            float x = (i % side + 0.5f - side / 2) * cell, z = (i / side + 0.5f - side / 2) * cell;
            var here = macro.GetPixelBilinear(x / 256f + 0.5f, z / 256f + 0.5f);
            var fine = macro.GetPixelBilinear(z / 19.7f, x / 19.7f);
            var edge = ((fine.r - 0.5f) * 2f + fine.g - 0.5f) * 2.5f;
            var stony = here.b * 1.6f + edge - 0.25f - Mathf.Clamp01(here.a * 1.8f + edge - 0.6f);
            kinds.GetArrayElementAtIndex(i).intValue = stony > 0.5f && WashDistance(x, z) > 2f ? 1 : 0;
            gravel += kinds.GetArrayElementAtIndex(i).intValue;
        }

        serialized.FindProperty("m_Cell").floatValue = cell;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Object.DestroyImmediate(macro);
        Note("Mojave footsteps", "set", $"{100 * gravel / (side * side)} % gravel, the rest sand");
    }

    static int Quarter(Vector2 at) => (Mathf.RoundToInt(Mathf.Atan2(at.x, at.y) / (0.5f * Mathf.PI)) + 4) % 4;

    // Two scanned stones that turn their open or unlit side to the standing spot (review of 23 Dec): direction in degrees, metres from and to.
    static readonly (float yaw, float near, float far)[] s_BadStones = { (17.2f, 7.5f, 14f), (-86.7f, 6f, 9.5f) };

    /// <summary>
    /// Places the plants and stones from the flora rules on <paramref name="land"/>: plants into <paramref name="plants"/>,
    /// stones into <paramref name="stones"/>, one pile per quarter. Keeps clear of <paramref name="avoid"/> (the granite).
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

        float Width(string asset)
        {
            var filter = Lod(asset, 0);
            var size = Vector3.Scale(filter.sharedMesh.bounds.size, filter.transform.lossyScale);
            return Mathf.Max(0.01f, Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.z)));
        }

        void Place(string species, string asset, float[] lodEnds, float cull, Vector2 at, float yaw, float scale, float sink, float sinkMetres, float tilt, bool rock, bool low = false)
        {
            // Every plant has its own dice, so one plant more or less never changes the others.
            random = new System.Random(Mathf.RoundToInt(at.x * 100f) * 7919 + Mathf.RoundToInt(at.y * 100f));
            var distance = at.magnitude;
            // Small things gather at the foot of the boulders; larger ones keep clear of them.
            var extra = species.StartsWith("tall_") || species.StartsWith("more_");
            var tuft = species.StartsWith("floor_tufts");
            if ((low || extra) && !tuft && distance >= k_FlatRadius && KeepsWashOpen(at))
                return;
            // The first shrubs stand in bays and points, not in a ring round the floor.
            if (low && !tuft && Mathf.PerlinNoise(at.x * 0.55f + 71f, at.y * 0.55f + 13f) < 0.55f - 0.2f * (distance - k_FlatRadius))
                return;
            // Clearings a few metres wide further out, but not on the banks of the wash, where the most grows.
            if ((low && !tuft || extra) && distance < 45f && WashDistance(at.x, at.y) > 5f && Mathf.PerlinNoise(at.x * 0.19f + 5f, at.y * 0.19f + 47f) < 0.3f)
                return;
            var room = low || species.StartsWith("plain_") || species == "dead_branches" ? 0.6f : extra ? 0.8f : 1f;
            if (distance > Mathf.Min(cull, k_LandReach) || avoid.Any(a => (a.at - at).magnitude < a.radius * room))
                return;
            if (rock && s_BadStones.Any(b => distance > b.near && distance < b.far && Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(at.x, at.y) * Mathf.Rad2Deg, b.yaw)) < 1.5f))
                return;
            var lod = 0;
            while (lod < lodEnds.Length - 1 && distance > lodEnds[lod])
                lod++;
            var filter = Lod(asset, lod);
            // Low shrubs grow wide or tall, so no two mounds look alike.
            var shape = low ? new Vector3(R(0.8f, 1.25f), R(0.75f, 1.5f), R(0.8f, 1.25f)) * scale : Vector3.one * scale;
            // Tufts from flat mats to thin upright ones.
            if (tuft)
                shape = new Vector3(R(0.7f, 1.9f), R(0.45f, 1.4f), R(0.7f, 1.9f)) * scale;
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
            // Budget: far off, where a tree is a speck, every other one is enough.
            if (species == "joshua_plain" && distance > 110f && random.Next(2) == 0)
                return;
            // Over the last 30 m fewer and smaller plants, so none of them ends in a line where the distance picture takes over.
            if (!rock)
            {
                var left = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(102f, 134f, distance));
                if (new System.Random(Mathf.RoundToInt(at.x * 100f) * 104729 + Mathf.RoundToInt(at.y * 100f) * 31).NextDouble() > left)
                    return;
                shape *= Mathf.Lerp(0.7f, 1f, left);
                height *= Mathf.Lerp(0.7f, 1f, left);
                // A plant that is only a card or two goes deeper into the ground, which hides the picture's straight lower edge.
                if (filter.sharedMesh.vertexCount <= 8 || low && lod == lodEnds.Length - 1)
                    sink += 0.06f;
            }

            // The low, wide Joshua tree has hardly any trunk to sink.
            if (asset == "JoshuaTree_G")
                sinkMetres = 0f;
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
            // No stone reaches onto the teleport floor but loose pebbles and broken twigs, which are flat and only to look at.
            if (species == "floor_litter" && filter.sharedMesh.vertices.Any(v => place.MultiplyPoint3x4(v).y > 0.033f))
                return;
            if (rock && !species.StartsWith("floor_") && distance < 9f && filter.sharedMesh.vertices.Any(v => new Vector2(place.MultiplyPoint3x4(v).x, place.MultiplyPoint3x4(v).z).magnitude < k_FlatRadius + 0.02f))
                return;
            // Plants keep their foot (naseberry, 2026-12-21: those near the standing spot come back to life as a whole).
            // Pebbles and cobbles get one light each: half sunk, their corners would bake almost black.
            if (species.EndsWith("bbles"))
                stones[Quarter(at)].AddPebble(filter.sharedMesh, place);
            else
                (rock ? stones : plants)[Quarter(at)].AddTextured(filter.sharedMesh, place, keepColours: !rock, foot: rock ? (Vector2?)null : at);
            var size = Vector3.Scale(filter.sharedMesh.bounds.size, filter.transform.lossyScale) * scale;
            if (!rock && !low)
                shade[Quarter(at)].AddTextured(filter.sharedMesh, place);
            else if (low && distance < k_BakedSize * 0.55f)
                shade[Quarter(at)].AddTextured(cushion, Matrix4x4.TRS(foot, turn, new Vector3(size.x * 0.8f, height * 0.9f, size.x * 0.8f)));
            counts[species] = counts.TryGetValue(species, out var n) ? n + 1 : 1;
            var radius = 0.25f * (Mathf.Abs(size.x) + Mathf.Abs(size.z));
            if (rock && !species.StartsWith("floor_") && distance < k_ReliefRadius && radius > 0.07f && radius < 0.5f)
                nearStones.Add(new Vector3(at.x, at.y, radius));
        }

        foreach (var p in placements)
        {
            var rule = bySpecies[p.species];
            var pick = Pick(rule.weights, picks);
            var scale = rule.scaleMins.Length == rule.assets.Length ? R(rule.scaleMins[pick], rule.scaleMaxs[pick]) : p.scale;
            // The pebbles' scale is their width in metres.
            if (rule.species == "floor_pebbles")
                scale /= Width(rule.assets[pick]);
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
            var asset = cobbles.assets[Pick(cobbles.weights, picks)];
            Place("wash cobbles", asset, cobbles.lodEnds, cobbles.cull, new Vector2(c.x, c.z), c.yaw, c.scale / Width(asset), R(0.2f, 0.4f), 0f, cobbles.tiltMax, true);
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
        m.SetColor("_StonyColor", new Color(0.57f, 0.492f, 0.41f));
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
        // The scrub's colour in the distance picture.
        m.SetColor("_FarTint", new Color(0.5f, 0.44f, 0.31f));
        m.SetVector("_FarBlend", new Vector4(70f, 130f, 0.45f, 0f));
        return SaveAsset(m, $"{k_Materials}/M_Mojave_Flora.mat");
    }
}
