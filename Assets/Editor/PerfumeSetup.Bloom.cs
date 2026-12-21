using System.Collections.Generic;
using System.Linq;
using Perfume;
using UnityEditor;
using UnityEngine;

// The pieces of a flower that opens petal by petal (IngredientBloom, PetalSplit; first used for the midday magnolia,
// 2026-12-21). Nothing here is the magnolia's own: give it the open and closed meshes of the flower and the models of its
// pieces, each with its origin at the point it turns about.
public static partial class PerfumeSetup
{
    /// <summary>One piece to build: its model, and the share of the bloom over which it opens.</summary>
    struct BloomPieceSpec
    {
        public string Model;
        public string Name;
        public float Start;
        public float Window;

        public BloomPieceSpec(string model, string name, float start, float window)
        {
            Model = model;
            Name = name;
            Start = start;
            Window = window;
        }
    }

    /// <summary>
    /// Builds the pieces of <paramref name="bloom"/>'s flower under a new child "Petals" of <paramref name="flower"/> (off
    /// until the bloom). Each piece is the part of <paramref name="open"/> (the open flower in the object's space, with its
    /// baked colours) that its model covers, so the pieces together are the open flower exactly; the model's origin is
    /// where the piece turns. Its closed pose is fitted from <paramref name="closed"/> (the bud: the same vertices, each
    /// piece moved as one, turned and sized). Returns a line for the log; stops the builder if the pieces do not fit.
    /// </summary>
    static string AddBloomPieces(GameObject flower, IngredientBloom bloom, Mesh open, Mesh closed, Material material,
                                 string folder, string meshPrefix, IList<BloomPieceSpec> specs)
    {
        var openPoints = open.vertices;
        var closedPoints = closed.vertices;
        Debug.Assert(closedPoints.Length == openPoints.Length, "the closed flower has the open flower's vertices");

        // Find each model vertex among the open flower's: a grid of 0.1 mm cells.
        const float cell = 0.0001f;
        var grid = new Dictionary<Vector3Int, List<int>>();
        Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.y / cell), Mathf.FloorToInt(p.z / cell));
        for (var i = 0; i < openPoints.Length; i++)
        {
            var k = Key(openPoints[i]);
            if (!grid.TryGetValue(k, out var list))
                grid[k] = list = new List<int>();
            list.Add(i);
        }

        var owner = new int[openPoints.Length];
        for (var i = 0; i < owner.Length; i++)
            owner[i] = -1;
        var pivots = new Vector3[specs.Count];
        for (var s = 0; s < specs.Count; s++)
        {
            var filter = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{specs[s].Model}").GetComponentsInChildren<MeshFilter>(true).Single();
            var toItem = filter.transform.localToWorldMatrix;
            pivots[s] = Round(toItem.MultiplyPoint3x4(Vector3.zero));
            foreach (var v in filter.sharedMesh.vertices)
            {
                var p = toItem.MultiplyPoint3x4(v);
                var c = Key(p);
                var found = false;
                for (var x = -1; x <= 1; x++)
                for (var y = -1; y <= 1; y++)
                for (var z = -1; z <= 1; z++)
                {
                    if (!grid.TryGetValue(c + new Vector3Int(x, y, z), out var near))
                        continue;
                    foreach (var i in near)
                    {
                        if ((openPoints[i] - p).sqrMagnitude > 0.00005f * 0.00005f)
                            continue;
                        found = true;
                        if (owner[i] >= 0 && owner[i] != s)
                            throw new System.InvalidOperationException($"bloom pieces: a vertex of {specs[s].Model} is also in {specs[owner[i]].Model}");
                        owner[i] = s;
                    }
                }
                if (!found)
                    throw new System.InvalidOperationException($"bloom pieces: a vertex of {specs[s].Model} is not in the open flower");
            }
        }
        if (owner.Any(o => o < 0))
            throw new System.InvalidOperationException($"bloom pieces: {owner.Count(o => o < 0)} vertices of the open flower are in no piece");

        var root = new GameObject("Petals");
        root.transform.SetParent(flower.transform, false);
        var triangles = open.triangles;
        var normals = open.normals;
        var tangents = open.tangents;
        var colors = open.colors;
        var uvs = Enumerable.Range(0, 4).Select(ch =>
        {
            var channel = new List<Vector4>();
            open.GetUVs(ch, channel);
            return channel;
        }).ToArray();
        var pieces = new IngredientBloom.Piece[specs.Count];
        var worst = 0f;
        var log = new List<string>();
        for (var s = 0; s < specs.Count; s++)
        {
            // The piece's vertices, in the open flower's order; its triangles, those whose three corners are all its own.
            var own = Enumerable.Range(0, openPoints.Length).Where(i => owner[i] == s).ToArray();
            var map = new Dictionary<int, int>();
            for (var k = 0; k < own.Length; k++)
                map[own[k]] = k;
            var tris = new List<int>();
            for (var t = 0; t < triangles.Length; t += 3)
            {
                if (owner[triangles[t]] != s)
                    continue;
                Debug.Assert(owner[triangles[t + 1]] == s && owner[triangles[t + 2]] == s, "a triangle across two bloom pieces");
                tris.Add(map[triangles[t]]);
                tris.Add(map[triangles[t + 1]]);
                tris.Add(map[triangles[t + 2]]);
            }

            var mesh = new Mesh { name = $"{meshPrefix}_{specs[s].Name.Replace(' ', '_')}" };
            mesh.SetVertices(own.Select(i => openPoints[i]).ToList());
            if (normals.Length > 0)
                mesh.SetNormals(own.Select(i => normals[i]).ToList());
            if (tangents.Length > 0)
                mesh.SetTangents(own.Select(i => tangents[i]).ToList());
            if (colors.Length > 0)
                mesh.SetColors(own.Select(i => colors[i]).ToList());
            for (var ch = 0; ch < uvs.Length; ch++)
                if (uvs[ch].Count == openPoints.Length)
                    mesh.SetUVs(ch, own.Select(i => uvs[ch][i]).ToList());
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            // The closed pose: the turn and size that take three far-apart points of the open piece onto the closed one.
            var pivot = pivots[s];
            var a = own.OrderBy(i => (openPoints[i] - pivot).sqrMagnitude).First();
            var b = own.OrderByDescending(i => (openPoints[i] - openPoints[a]).sqrMagnitude).First();
            var line = (openPoints[b] - openPoints[a]).normalized;
            var c = own.OrderByDescending(i => Vector3.Cross(openPoints[i] - openPoints[a], line).sqrMagnitude).First();
            var scale = (closedPoints[b] - closedPoints[a]).magnitude / Mathf.Max(1e-6f, (openPoints[b] - openPoints[a]).magnitude);
            var turn = Frame(closedPoints[a], closedPoints[b], closedPoints[c]) * Quaternion.Inverse(Frame(openPoints[a], openPoints[b], openPoints[c]));
            var shift = closedPoints[a] - turn * (openPoints[a] * scale);
            var fit = own.Max(i => (turn * (openPoints[i] * scale) + shift - closedPoints[i]).magnitude);
            worst = Mathf.Max(worst, fit);
            if (fit > 0.0005f)
                throw new System.InvalidOperationException($"bloom pieces: {specs[s].Model} does not close as one piece ({fit * 1000f:F2} mm off)");
            if (Quaternion.Angle(turn, Quaternion.identity) < 0.05f && Mathf.Abs(scale - 1f) < 0.0005f)
            {
                turn = Quaternion.identity;
                scale = 1f;
            }

            var part = Part(specs[s].Name, root.transform, SaveMesh(mesh), material, Vector3.zero, isStatic: false);
            pieces[s] = new IngredientBloom.Piece
            {
                transform = part.transform,
                pivot = pivot,
                closedPivot = Round(turn * (pivot * scale) + shift),
                closedRotation = Round(turn),
                closedScale = (float)System.Math.Round(scale, 4),
                start = specs[s].Start,
                window = specs[s].Window,
            };
            log.Add($"{specs[s].Name} {own.Length} v, {tris.Count / 3} tris, turn {Quaternion.Angle(turn, Quaternion.identity):F0} deg, size {scale:F2}");
        }
        root.SetActive(false);

        var so = new SerializedObject(bloom);
        so.FindProperty("m_PieceRoot").objectReferenceValue = root.transform;
        var array = so.FindProperty("m_Pieces");
        array.arraySize = pieces.Length;
        for (var s = 0; s < pieces.Length; s++)
        {
            var e = array.GetArrayElementAtIndex(s);
            e.FindPropertyRelative("transform").objectReferenceValue = pieces[s].transform;
            e.FindPropertyRelative("pivot").vector3Value = pieces[s].pivot;
            e.FindPropertyRelative("closedPivot").vector3Value = pieces[s].closedPivot;
            e.FindPropertyRelative("closedRotation").quaternionValue = pieces[s].closedRotation;
            e.FindPropertyRelative("closedScale").floatValue = pieces[s].closedScale;
            e.FindPropertyRelative("start").floatValue = pieces[s].start;
            e.FindPropertyRelative("window").floatValue = pieces[s].window;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return $"{pieces.Length} pieces, closed fit within {worst * 1000f:F3} mm: {string.Join("; ", log)}";
    }

    // ------------------------------------------------------------------ Bloom scrub (Play mode, for Editor stills)

    const string k_BloomScrub = k_Menu + "Debug/Bloom Scrub ";

    [MenuItem(k_BloomScrub + "Closed", priority = 200)] static void BloomScrubClosed() => BloomScrub(-1f);
    [MenuItem(k_BloomScrub + "0%", priority = 201)] static void BloomScrub0() => BloomScrub(0f);
    [MenuItem(k_BloomScrub + "25%", priority = 202)] static void BloomScrub25() => BloomScrub(0.25f);
    [MenuItem(k_BloomScrub + "50%", priority = 203)] static void BloomScrub50() => BloomScrub(0.5f);
    [MenuItem(k_BloomScrub + "75%", priority = 204)] static void BloomScrub75() => BloomScrub(0.75f);
    [MenuItem(k_BloomScrub + "100%", priority = 205)] static void BloomScrub100() => BloomScrub(1f);
    [MenuItem(k_BloomScrub + "Resume (time runs again)", priority = 220)] static void BloomScrubResume() => Time.timeScale = 1f;

    [MenuItem(k_BloomScrub + "Closed", true)] [MenuItem(k_BloomScrub + "0%", true)] [MenuItem(k_BloomScrub + "25%", true)]
    [MenuItem(k_BloomScrub + "50%", true)] [MenuItem(k_BloomScrub + "75%", true)] [MenuItem(k_BloomScrub + "100%", true)]
    [MenuItem(k_BloomScrub + "Resume (time runs again)", true)]
    static bool BloomScrubValid() => EditorApplication.isPlaying;

    /// <summary>
    /// Play mode only: stops time and shows every flower that opens (IngredientBloom) at <paramref name="progress"/>
    /// (-1 the closed bud), without sound, record, card or effects, for a still at each stage. "Resume" lets time run again
    /// (the bloom then goes on from there).
    /// </summary>
    static void BloomScrub(float progress)
    {
        Time.timeScale = 0f;
        var blooms = Object.FindObjectsByType<IngredientBloom>(FindObjectsSortMode.None);
        foreach (var bloom in blooms)
            bloom.Scrub(progress);
        Debug.Log($"[Bloom scrub] {blooms.Length} flower(s) at {(progress < 0f ? "closed" : $"{progress:P0}")} ({string.Join(", ", blooms.Select(b => b.Mode))}); time stopped");
    }

    /// <summary>A turn that faces along a to b, with c on its up side.</summary>
    static Quaternion Frame(Vector3 a, Vector3 b, Vector3 c)
    {
        var forward = (b - a).normalized;
        var up = Vector3.ProjectOnPlane(c - a, forward).normalized;
        return Quaternion.LookRotation(forward, up);
    }

    // Rounded, so a second run of the builder writes the same numbers into the scene.
    static Vector3 Round(Vector3 v) => new Vector3((float)System.Math.Round(v.x, 5), (float)System.Math.Round(v.y, 5), (float)System.Math.Round(v.z, 5));

    static Quaternion Round(Quaternion q) =>
        new Quaternion((float)System.Math.Round(q.x, 5), (float)System.Math.Round(q.y, 5), (float)System.Math.Round(q.z, 5), (float)System.Math.Round(q.w, 5)).normalized;
}
