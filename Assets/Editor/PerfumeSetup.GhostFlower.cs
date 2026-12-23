using System.Collections.Generic;
using System.Linq;
using Perfume;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Phase 5.5: the ghost flower, which gave the perfume its name. A few small clumps beside the slab and in the sand ahead
/// of it. Only to look at: no collider, no card, nothing is logged. The models come from Tools/Blender/build_ghost_flower.py.
/// </summary>
public static partial class PerfumeSetup
{
    const string k_GhostFlowers = Root + "/Models/GhostFlower";
    // The second detail level: up close it looks the same as the first, with a quarter of its triangles.
    const int k_GhostDetail = 1;

    // Middle (x, z), reach in metres, and the models from the middle outwards. The view of the slab, the tone panel on the
    // left and the test paper stay free; the clumps ahead start where the slab no longer hides the ground.
    static readonly (Vector2 at, float reach, string models)[] s_GhostClumps =
    {
        (new Vector2(1.78f, 1.4f), 0.2f, "ABAC"), (new Vector2(1.95f, 2.05f), 0.24f, "BAC"), (new Vector2(-2.15f, 1.15f), 0.22f, "ABC"),
        (new Vector2(0.62f, 3.3f), 0.22f, "AABAB"), (new Vector2(-0.7f, 3.65f), 0.2f, "ABAB"), (new Vector2(1.55f, 4.25f), 0.22f, "AABB"),
        (new Vector2(-0.1f, 5.1f), 0.2f, "ABA"),
    };

    /// <summary>One plant with both states of its flowers; vertex alpha says which petals show when (Perfume/GhostFlower).</summary>
    static Mesh GhostFlowerMesh(char model, int lod)
    {
        Mesh State(string state, float alpha, bool petalsOnly)
        {
            var name = $"GhostFlower_{model}_{state}";
            var filter = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_GhostFlowers}/{name}.fbx").GetComponentsInChildren<MeshFilter>(true).First(f => f.name == $"{name}_LOD{lod}");
            var mesh = Object.Instantiate(filter.sharedMesh);
            var place = filter.transform.localToWorldMatrix;
            mesh.vertices = mesh.vertices.Select(place.MultiplyPoint3x4).ToArray();
            mesh.normals = mesh.normals.Select(n => place.MultiplyVector(n).normalized).ToArray();
            var petal = mesh.colors.Select(c => c.g > 0.5f).ToArray();
            mesh.colors = mesh.colors.Select((c, i) => new Color(c.r, c.g, c.b, petal[i] ? alpha : 1f)).ToArray();
            if (petalsOnly)
            {
                var all = mesh.triangles;
                mesh.triangles = Enumerable.Range(0, all.Length / 3).Where(t => petal[all[3 * t]]).SelectMany(t => new[] { all[3 * t], all[3 * t + 1], all[3 * t + 2] }).ToArray();
            }

            return mesh;
        }

        var plant = new Pile();
        plant.AddTextured(State("Open", 0.75f, false), Matrix4x4.identity, keepColours: true);
        plant.AddTextured(State("Half", 0.25f, true), Matrix4x4.identity, keepColours: true);
        return plant.ToMesh($"GhostFlower_{model}_{lod}");
    }

    /// <summary>All ghost flowers in one mesh, and a soft shade on the ground under each.</summary>
    static (Mesh mesh, List<(int start, int count)> plants) GhostFlowers(Collider land, Pile[] shade)
    {
        var models = new Dictionary<char, Mesh>();
        var random = new System.Random(55);
        float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
        var pile = new Pile();
        var plants = new List<(int, int)>();
        var cushion = CushionMesh();
        foreach (var (at, reach, kinds) in s_GhostClumps)
        {
            var turn = R(0f, 360f);
            for (var i = 0; i < kinds.Length; i++)
            {
                var angle = (turn + i * 360f / Mathf.Max(1, kinds.Length - 1) + R(-25f, 25f)) * Mathf.Deg2Rad;
                var spot = at + (i == 0 ? 0f : reach * R(0.7f, 1.05f)) * new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                if (!models.TryGetValue(kinds[i], out var mesh))
                    models[kinds[i]] = mesh = GhostFlowerMesh(kinds[i], k_GhostDetail);
                var foot = new Vector3(spot.x, GroundAt(land, spot.x, spot.y) - 0.004f, spot.y);
                var scale = R(0.95f, 1.22f);
                // The model's fullest side is its +Z: most flowers look towards the standing spot.
                var facing = Mathf.Atan2(-spot.x, -spot.y) * Mathf.Rad2Deg;
                plants.Add((pile.VertexCount, mesh.vertexCount));
                pile.AddTextured(mesh, Matrix4x4.TRS(foot, Quaternion.Euler(R(-5f, 5f), facing + R(-50f, 50f), R(-5f, 5f)), Vector3.one * scale), keepColours: true);
                var size = mesh.bounds.size * scale;
                // Low and wide: a taller shade falls beside the stems, and the plant seems to float.
                shade[Quarter(spot)].AddTextured(cushion, Matrix4x4.TRS(foot, Quaternion.identity, new Vector3(size.x * 0.85f, size.y * 0.3f, size.z * 0.85f)));
            }
        }

        return (pile.ToMesh("Mojave_GhostFlowers"), plants);
    }

    /// <summary>Each plant stands in the sun or in the shade as a whole, with less sky towards its foot.</summary>
    static void BakeGhostFlowers(Mesh mesh, List<(int start, int count)> plants, Vector3[] suns)
    {
        var vertices = mesh.vertices;
        var tops = plants.Select(p => Enumerable.Range(p.start, p.count).Select(i => vertices[i]).OrderByDescending(v => v.y).First()).ToArray();
        var light = BakeLight(tops.Select(t => t + 0.05f * Vector3.up).ToArray(), tops.Select(_ => Vector3.up).ToArray(), suns, 1.5f);
        var baked = new Vector4[vertices.Length];
        for (var p = 0; p < plants.Count; p++)
        {
            var foot = Enumerable.Range(plants[p].start, plants[p].count).Min(i => vertices[i].y);
            for (var i = plants[p].start; i < plants[p].start + plants[p].count; i++)
            {
                var up = Mathf.InverseLerp(foot, tops[p].y, vertices[i].y);
                baked[i] = new Vector4(light[p].r, light[p].g, light[p].b, light[p].a * Mathf.Lerp(0.55f, 1f, up));
            }
        }

        mesh.SetUVs(2, baked);
    }

    static Material GhostFlowerMaterial()
    {
        var m = new Material(Shader.Find("Perfume/GhostFlower"));
        m.SetTexture("_BaseMap", MojaveTexture("T_GhostFlower_Albedo", cutOut: true, aniso: 2));
        // Warm cream, so that sunset turns the petals apricot and not lemon.
        m.SetColor(s_BaseColor, new Color(1f, 0.97f, 0.93f));
        m.SetFloat("_Group", GroupWorld);
        return SaveAsset(m, $"{k_Materials}/M_Mojave_GhostFlower.mat");
    }
}
