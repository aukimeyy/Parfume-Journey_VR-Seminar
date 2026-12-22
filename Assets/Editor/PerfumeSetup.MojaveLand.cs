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
        public bool rock;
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

    /// <summary>The height of the land under (x, z), from its collider.</summary>
    static float GroundAt(Collider land, float x, float z) =>
        land.Raycast(new Ray(new Vector3(x, 300f, z), Vector3.down), out var hit, 600f) ? hit.point.y : 0f;

    /// <summary>Logs whether the wash bed lies ahead of the visitor, as it must if the land's turn is right.</summary>
    static void CheckLandTurn(Collider land)
    {
        float ahead = GroundAt(land, -1f, 10.8f), behind = GroundAt(land, 1f, -10.8f);
        var ok = ahead < behind - 0.05f;
        Note("Mojave land turn", ok ? "set" : "not available", $"ground {ahead:0.00} m at the wash ahead (-1, 10.8), {behind:0.00} m opposite (1, -10.8)");
        if (!ok)
            Debug.LogWarning("[Perfume] The wash is not lower ahead of the visitor: check the land's 180 degree turn.");
    }

    static int Quarter(Vector2 at) => (Mathf.RoundToInt(Mathf.Atan2(at.x, at.y) / (0.5f * Mathf.PI)) + 4) % 4;

    /// <summary>
    /// Places the plants and stones from the flora rules on <paramref name="land"/>: plants into <paramref name="plants"/>,
    /// stones into <paramref name="stones"/>, one pile per quarter. Keeps clear of <paramref name="avoid"/> (the rock face).
    /// </summary>
    static string ScatterFlora(Collider land, Pile[] plants, Pile[] stones, IReadOnlyList<(Vector2 at, float radius)> avoid)
    {
        var plan = JsonUtility.FromJson<FloraPlan>(File.ReadAllText($"{k_Flora}/scatter_rules.json"));
        var rules = plan.rules.Select(r => new ScatterPlanner.Rule
        {
            species = r.species, spacing = r.spacing, otherSpacing = r.otherSpacing, clusterMin = r.clusterMin, clusterMax = r.clusterMax,
            clusterRadius = r.clusterRadius, densityWash = r.densityWash, densityPlain = r.densityPlain, washBand = r.washBand,
            innerRadius = r.innerRadius, outerRadius = r.outerRadius, scaleMin = r.scaleMin, scaleMax = r.scaleMax, sinkMin = r.sinkMin, sinkMax = r.sinkMax,
        }).ToList();
        var bySpecies = plan.rules.ToDictionary(r => r.species);
        // Nothing grows inside a Joshua tree's foot (round 1 review: a cactus stood in one).
        avoid = avoid.Concat(plan.@fixed.Select(f => (new Vector2(f.x, f.z), 2f))).ToList();
        var placements = ScatterPlanner.Plan(rules, p => WashDistance(p.x, p.y), k_FlatRadius, 4242);
        var random = new System.Random(99);
        float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
        var counts = new Dictionary<string, int>();
        var meshes = new Dictionary<string, MeshFilter>();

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

        void Place(string species, string asset, float[] lodEnds, float cull, Vector2 at, float yaw, float scale, float sink, float sinkMetres, float tilt, bool rock)
        {
            var distance = at.magnitude;
            if (distance > cull || avoid.Any(a => (a.at - at).magnitude < a.radius))
                return;
            var lod = 0;
            while (lod < lodEnds.Length - 1 && distance > lodEnds[lod])
                lod++;
            var filter = Lod(asset, lod);
            var height = filter.sharedMesh.bounds.size.y * filter.transform.lossyScale.y * scale;
            // Tall things stay out of a narrow corridor straight ahead, so the wash leads the eye to the mountains.
            if (!rock && height > 0.8f && at.y > 0f && distance < 20f && Mathf.Abs(Mathf.Atan2(at.x, at.y)) < 15f * Mathf.Deg2Rad)
                return;
            var foot = new Vector3(at.x, GroundAt(land, at.x, at.y) - sink * height - sinkMetres, at.y);
            var turn = Quaternion.Euler(R(-tilt, tilt), yaw, R(-tilt, tilt));
            var place = Matrix4x4.TRS(foot, turn, Vector3.one * scale) * filter.transform.localToWorldMatrix;
            // Plants keep their foot (naseberry, 2026-12-21: those near the standing spot come back to life as a whole).
            (rock ? stones : plants)[Quarter(at)].AddTextured(filter.sharedMesh, place, keepColours: !rock, foot: rock ? (Vector2?)null : at);
            counts[species] = counts.TryGetValue(species, out var n) ? n + 1 : 1;
        }

        foreach (var p in placements)
        {
            var rule = bySpecies[p.species];
            var pick = Pick(rule.weights, random);
            var scale = rule.scaleMins.Length == rule.assets.Length ? R(rule.scaleMins[pick], rule.scaleMaxs[pick]) : p.scale;
            Place(rule.species, rule.assets[pick], rule.lodEnds, rule.cull, p.position, p.yaw, scale, p.sink, rule.sinkMetres, rule.tiltMax, rule.rock);
        }

        var trees = avoid.Count;
        avoid = avoid.Take(trees - plan.@fixed.Length).ToList();
        foreach (var f in plan.@fixed)
            Place(f.species, f.asset, f.lodEnds, f.cull, new Vector2(f.x, f.z), f.yaw, f.scale, 0f, 0.02f, 0f, false);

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

    /// <summary>The ground's material: three layers from the vertex colours, light from the baked texture or from UV3.</summary>
    static Material TerrainMaterial(string name, Texture2D bakedLight)
    {
        var m = new Material(Shader.Find("Perfume/Terrain"));
        m.SetTexture("_PavementMap", MojaveTexture("T_Mojave_Pavement", size: 2048));
        m.SetTexture("_GravelMap", MojaveTexture("T_Mojave_Gravel"));
        m.SetTexture("_SandMap", MojaveTexture("T_Mojave_Sand"));
        m.SetTexture("_MacroMap", MojaveTexture("T_Mojave_GroundMacro", colour: false));
        // Tile sizes and macro area from blender-environment's manifest.
        m.SetVector("_Tiling", new Vector4(2f, 3f, 2f, 0f));
        m.SetVector("_MacroArea", new Vector4(0f, 0f, 256f, 0f));
        // Phase 5.1: lighter, warmer ground in every tone (about 1.5x in linear light).
        m.SetColor("_BaseColor", new Color(1.21f, 1.17f, 1.12f));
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
        m.SetTexture("_BaseMap", MojaveTexture("T_Flora_Albedo", size: 2048, cutOut: true));
        m.SetFloat("_Group", GroupWorld);
        m.SetFloat("_BakedUV3", 1f);
        m.EnableKeyword("_BAKED_UV3");
        m.SetFloat("_AlphaToMask", 1f);
        m.SetFloat("_Cull", 0f);
        return SaveAsset(m, $"{k_Materials}/M_Mojave_Flora.mat");
    }
}
