using System.Collections.Generic;
using System.IO;
using System.Linq;
using Perfume;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>
/// The Mojave Ghost world: a low sandstone ledge at the edge of a dry wash that leads to dark volcanic
/// mountains, a rock face behind the visitor, and plants spaced far apart. The land, plants and stones come from
/// PerfumeSetup.MojaveLand.cs; the light is baked (PerfumeSetup.Bake.cs).
/// </summary>
public static partial class PerfumeSetup
{
    /// <summary>One rock of the rock face: where it stands, its size in metres, its turn.</summary>
    readonly struct Spot
    {
        public readonly Vector2 At;
        public readonly Vector3 Size;
        public readonly float Yaw;

        public Spot(float x, float z, Vector3 size, float yaw)
        {
            At = new Vector2(x, z);
            Size = size;
            Yaw = yaw;
        }
    }

    const float k_FlatRadius = 6.15f;
    const float k_BakedSize = 44f;
    static readonly Vector2 s_BakedCentre = new Vector2(0f, 4f);

    // The wash: past the ledge from the left, then away towards the mountains.
    static readonly Vector2[] s_WashPath =
    {
        new Vector2(-70f, -12f), new Vector2(-34f, 3f), new Vector2(-14f, 9f), new Vector2(-1f, 10.8f), new Vector2(7f, 15.5f), new Vector2(9.5f, 25f),
        new Vector2(5f, 42f), new Vector2(-4f, 74f), new Vector2(5f, 130f), new Vector2(0f, 260f), new Vector2(12f, 420f),
    };

    static List<Vector2> s_Wash;

    [MenuItem(k_Menu + "5a Build Mojave Ghost World", priority = 51)]
    public static void BuildMojaveWorld()
    {
        EnsureFolder(WorldsFolder);
        BuildWorldScene(MojaveWorldPath, MojaveProfilePath, PopulateMojave);
        Summary("Mojave Ghost world");
    }

    // ------------------------------------------------------------------ The shape of the land

    static float WashDistance(float x, float z)
    {
        if (s_Wash == null)
        {
            s_Wash = new List<Vector2>();
            for (var i = 0; i < s_WashPath.Length - 1; i++)
            {
                Vector2 a = s_WashPath[Mathf.Max(0, i - 1)], b = s_WashPath[i], c = s_WashPath[i + 1], d = s_WashPath[Mathf.Min(s_WashPath.Length - 1, i + 2)];
                for (var s = 0; s < 12; s++)
                {
                    var t = s / 12f;
                    s_Wash.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
                }
            }

            s_Wash.Add(s_WashPath[s_WashPath.Length - 1]);
        }

        var p = new Vector2(x, z);
        var best = float.MaxValue;
        for (var i = 0; i < s_Wash.Count - 1; i++)
        {
            var along = s_Wash[i + 1] - s_Wash[i];
            var t = Mathf.Clamp01(Vector2.Dot(p - s_Wash[i], along) / along.sqrMagnitude);
            best = Mathf.Min(best, (p - s_Wash[i] - along * t).sqrMagnitude);
        }

        return Mathf.Sqrt(best);
    }

    // ------------------------------------------------------------------ The rock face

    /// <summary>
    /// What stands behind the visitor, while Ughurlu chooses (Phase 5.3): "wall" (the stacked rock face, today's), "open"
    /// (no rocks), "low" (a few low granite boulders) or "hill" (a boulder hill 30 m away). PERFUME_BEHIND sets it for a preview build.
    /// </summary>
    static string Behind => System.Environment.GetEnvironmentVariable("PERFUME_BEHIND") is { Length: > 0 } choice ? choice : "wall";

    // Tools/Blender/build_mojave_granite.py gives the same places in its own frame (right of the visitor looking back, away).
    static readonly (string mesh, Vector2 at, float half)[] s_LowGranite =
    {
        ("Granite_Low_Right", new Vector2(-6.4f, -9.2f), 2.6f), ("Granite_Low_Left", new Vector2(6.8f, -10.8f), 2.4f), ("Granite_Low_Back", new Vector2(-0.6f, -16.5f), 1.8f),
    };

    static readonly (string mesh, Vector2 at, float half)[] s_HillGranite = { ("Granite_Hill", new Vector2(1f, -31f), 20f) };

    static (string mesh, Vector2 at, float half)[] Granite() => Behind switch { "low" => s_LowGranite, "hill" => s_HillGranite, _ => System.Array.Empty<(string, Vector2, float)>() };

    /// <summary>One group of granite boulders, set on the ground at its centre.</summary>
    static void AddGranite(Pile rocks, string mesh, Vector2 at, Collider land)
    {
        var file = mesh.StartsWith("Granite_Low") ? "Granite_Low" : mesh;
        var filter = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_RockModels}/{file}.fbx").GetComponentsInChildren<MeshFilter>(true).First(f => f.sharedMesh.name == mesh);
        rocks.AddTextured(filter.sharedMesh, Matrix4x4.Translate(new Vector3(at.x, GroundAt(land, at.x, at.y) - 0.05f, at.y)) * filter.transform.localToWorldMatrix);
    }

    /// <summary>Circles no plant may stand in: the rock face, or the granite (a row of circles across the hill).</summary>
    static List<(Vector2 at, float radius)> KeepClear(List<Spot> faces)
    {
        var clear = faces.Select(f => (f.At, f.Size.x * 0.6f + 1f)).ToList();
        foreach (var (_, at, half) in Granite())
            if (half < 6f)
                clear.Add((at, half));
            else
                for (var x = -half + 3f; x <= half - 3f; x += 3f)
                    clear.Add((at + new Vector2(x, -1f), 5.5f));
        return clear;
    }

    static List<Spot> MojaveLayout()
    {
        if (Behind != "wall")
            return new List<Spot>();
        var rng = new System.Random(1216);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var spots = new List<Spot>();

        // The rock face behind the visitor, 7 to 10 m away.
        foreach (var (x, z, w, h, d) in new[]
                 {
                     (-6.2f, -8.6f, 4.2f, 2.4f, 3f), (-2.8f, -9.2f, 4.6f, 3.9f, 3.4f), (1.1f, -9.6f, 4.8f, 4.7f, 3.6f), (4.9f, -9f, 4.2f, 3.3f, 3.2f),
                     (8f, -7.6f, 3.4f, 2f, 2.8f), (-0.8f, -7.9f, 2.6f, 1.5f, 1.6f), (3.2f, -7.7f, 2.2f, 1.1f, 1.5f), (-4.6f, -7.2f, 1.7f, 0.9f, 1.3f),
                 })
            spots.Add(new Spot(x, z, new Vector3(w, h, d), R(-14f, 14f)));
        return spots;
    }

    /// <summary>Many models in one mesh.</summary>
    sealed class Pile
    {
        readonly List<Vector3> m_Vertices = new List<Vector3>(), m_Normals = new List<Vector3>();
        readonly List<Vector2> m_Uvs = new List<Vector2>();
        readonly List<Vector4> m_Tangents = new List<Vector4>();
        readonly List<Color> m_Colors = new List<Color>();
        readonly List<int> m_Triangles = new List<int>();
        // Naseberry (2026-12-21): each plant's foot (x, z) for its vertices, so a shader can treat a plant as a whole.
        readonly List<(int start, int count, Vector2 foot)> m_Feet = new List<(int, int, Vector2)>();

        /// <summary>A textured model with its own UVs and tangents (for the normal map), and its vertex colours if kept.</summary>
        /// <param name="foot">The plant's foot on the ground (x, z): written to UV3 as (x, z, 1, 0) for all its vertices.</param>
        /// <summary>Plants whose foot lies within <paramref name="metres"/> of the standing spot: foot x, lowest y, foot z, height.</summary>
        public IEnumerable<Vector4> PlantsWithin(float metres)
        {
            foreach (var (start, count, foot) in m_Feet)
            {
                if (foot.magnitude > metres || count == 0)
                    continue;
                float low = float.MaxValue, high = float.MinValue;
                for (var i = start; i < start + count; i++)
                {
                    low = Mathf.Min(low, m_Vertices[i].y);
                    high = Mathf.Max(high, m_Vertices[i].y);
                }

                yield return new Vector4(foot.x, low, foot.y, high - low);
            }
        }

        public void AddTextured(Mesh shape, Matrix4x4 place, bool keepColours = false, Vector2? foot = null)
        {
            if (foot.HasValue)
                m_Feet.Add((m_Vertices.Count, shape.vertexCount, foot.Value));

            if (keepColours)
            {
                var colours = shape.colors;
                m_Colors.AddRange(colours.Length == shape.vertexCount ? colours : Enumerable.Repeat(Color.black, shape.vertexCount));
            }

            var start = m_Vertices.Count;
            var turn = place.inverse.transpose;
            var mirror = place.determinant < 0f ? -1f : 1f;
            m_Vertices.AddRange(shape.vertices.Select(v => place.MultiplyPoint3x4(v)));
            m_Normals.AddRange(shape.normals.Select(n => turn.MultiplyVector(n).normalized));
            var uv = shape.uv;
            m_Uvs.AddRange(uv.Length == shape.vertexCount ? uv : new Vector2[shape.vertexCount]);
            m_Tangents.AddRange(shape.tangents.Select(t =>
            {
                var d = place.MultiplyVector(new Vector3(t.x, t.y, t.z)).normalized;
                return new Vector4(d.x, d.y, d.z, t.w * mirror);
            }));
            m_Triangles.AddRange(shape.triangles.Select(t => t + start));
        }

        // Bark and the dead leaves of yucca and Joshua tree: columns 2 and 3 of the lowest two rows of the 8 x 8 plant
        // sheet, and column 2 of the third. The naseberry does not bring them back to life.
        static bool IsDead(Vector2 uv) => uv.x > 0.25f && uv.x < (uv.y < 0.25f ? 0.5f : 0.375f) && uv.y < 0.375f;

        public bool IsEmpty => m_Triangles.Count == 0;

        public int VertexCount => m_Vertices.Count;

        public int IndexCount => m_Triangles.Count;

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = m_Vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(m_Vertices);
            mesh.SetNormals(m_Normals);
            mesh.SetUVs(0, m_Uvs);
            if (m_Tangents.Count == m_Vertices.Count)
                mesh.SetTangents(m_Tangents);
            if (m_Colors.Count == m_Vertices.Count)
                mesh.SetColors(m_Colors);
            if (m_Feet.Count > 0)
            {
                // UV3 (TEXCOORD3): (x, z, 1, 0) at each plant's foot; the third is 0 on bark, dead leaves and where nothing was given (never tinted).
                var feet = new Vector4[m_Vertices.Count];
                foreach (var (start, count, foot) in m_Feet)
                    for (var i = start; i < start + count; i++)
                        feet[i] = new Vector4(foot.x, foot.y, IsDead(m_Uvs[i]) ? 0f : 1f, 0f);
                mesh.SetUVs(3, feet.ToList());
            }

            mesh.SetTriangles(m_Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>
    /// The Poly Haven rock face (CC0), slimmed by Tools/Blender/slim_polyhaven_rocks.py.
    /// </summary>
    sealed class Rocks
    {
        public readonly Mesh Face;

        public Rocks()
        {
            Face = AssetDatabase.LoadAllAssetsAtPath($"{k_RockModels}/namaqualand_cliff_01.fbx").OfType<Mesh>().SingleOrDefault(m => m.name.EndsWith("_LOD0"));
            if (Face == null || Face.tangents.Length != Face.vertexCount)
                throw new System.InvalidOperationException($"The rock face model in {k_RockModels} is missing or has no tangents.");
        }
    }

    const string k_RockModels = Root + "/Models/Mojave";

    // The rock face without the strips below its foot (Tools/Blender/close_rock_edges.py), which close its open edges.
    static readonly Vector3 s_RockFaceSize = new Vector3(8.27329f, 4.94819f, 4.38353f);

    static void AddRock(Pile rocks, Rocks models, Spot s, Collider land)
    {
        var ground = new Vector3(s.At.x, GroundAt(land, s.At.x, s.At.y), s.At.y) + Vector3.down * 0.1f;
        var model = s_RockFaceSize;
        var size = Vector3.Scale(s.Size, new Vector3(1f / model.x, 1f / model.y, 1f / model.z));
        rocks.AddTextured(models.Face, Matrix4x4.TRS(ground, Quaternion.Euler(0f, s.Yaw, 0f), size));
    }

    // How wide the slab stands on the ground, as a share of its widest outline.
    const float k_SlabFoot = 1.05f;
    const int k_SlabAround = 144;

    /// <summary>The slab's outline at angle <paramref name="a"/> and height <paramref name="y"/>: a rounded rectangle 1.7 m by 0.75 m with a broken edge.</summary>
    static Vector2 SlabEdge(float a, float reach, float y)
    {
        float c = Mathf.Cos(a), s = Mathf.Sin(a);
        var box = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 4f) + Mathf.Pow(Mathf.Abs(s), 4f), 0.25f);
        var edge = reach * box * (1f + 0.16f * (Mathf.PerlinNoise(c * 2.3f + 4f, s * 2.3f + y * 2.5f + 4f) - 0.5f));
        return new Vector2(c * edge * 0.85f, k_SocketBase.z + 0.06f + s * edge * 0.375f);
    }

    /// <summary>
    /// The stone slab around the glowing rock, 2.5 cm lower, so the bottle's spot stays as it is. It stands broad on the
    /// ground, and its sides are broken into beds and blocks (Phase 5.2). Only to look at: it has no collider, because a
    /// solid slab knocks the held bottle over while the visitor sprays the strip.
    /// </summary>
    static Mesh SlabMesh()
    {
        const float top = 0.935f;
        const int around = k_SlabAround;
        var edge = new[] { (1f, 0.74f), (1f, 0.88f), (0.97f, top - 0.012f), (0.93f, top) };
        var side = Enumerable.Range(0, 26).Select(i => i / 26f * 0.79f - 0.05f).Select(y => (Mathf.Lerp(k_SlabFoot, 1f, Mathf.Clamp01(y / 0.7f)), y)).ToArray();
        var rings = side.Concat(edge).ToArray();
        var verts = new List<Vector3>();
        var tris = new List<int>();
        const int steps = 7;
        for (var i = 0; i < rings.Length + steps; i++)
        {
            var (reach, y) = rings[Mathf.Min(i, rings.Length - 1)];
            // The flat top closes in on the glowing rock, so no point in the open lies inside it and bakes dark.
            var toRock = Mathf.Max(0, i - rings.Length + 1) / (float)steps;
            for (var j = 0; j <= around; j++)
            {
                var a = 2f * Mathf.PI * (j % around) / around;
                var at = SlabEdge(a, reach - SlabBreak(a, y), SlabSide(y));
                verts.Add(Vector3.Lerp(new Vector3(at.x, y, at.y), new Vector3(Mathf.Cos(a) * 0.168f, y, k_SocketBase.z + Mathf.Sin(a) * 0.14f), toRock));
            }
        }

        for (var i = 0; i < rings.Length + steps - 1; i++)
        {
            for (var j = 0; j < around; j++)
            {
                int a = i * (around + 1) + j, b = a + around + 1;
                tris.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        }

        var mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        // The stone photo is laid on by world position (_WORLDTILE), so the UVs only serve the tangents.
        mesh.SetUVs(0, verts.Select(v => new Vector2(v.x, v.z)).ToList());
        mesh.RecalculateTangents();
        return mesh;
    }

    /// <summary>
    /// The rock under the bottle as the Mojave shows it: the shape of the shared stone (<paramref name="solid"/>, which stays
    /// its collider), its top untouched, its flank weathered and running out onto the slab in a soft foot. The stone's own flank
    /// has normals that point up, which draws the photo out into streaks, and meets the slab in a hard line.
    /// </summary>
    static Mesh BottleRockMesh(MeshCollider solid)
    {
        const int around = 128, inner = 24, foot = 6;
        const float slab = 0.935f, reach = 0.06f;
        var at = solid.transform.position;
        float Height(float a, float r) =>
            solid.Raycast(new Ray(at + new Vector3(Mathf.Cos(a) * r, 2f, Mathf.Sin(a) * r), Vector3.down), out var hit, 3f) ? hit.point.y - at.y : 0f;
        var top = Height(0f, 0f);
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (var i = 0; i <= inner + foot; i++)
        {
            for (var j = 0; j < around; j++)
            {
                var a = 2f * Mathf.PI * j / around;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                var edge = 0.06f;
                while (edge < 0.4f && Height(a, edge) > slab + 0.004f)
                    edge += 0.002f;
                // Wide steps on the flat top, narrow ones on the flank.
                var r = i <= inner ? edge * (1f - Mathf.Pow(1f - i / (float)inner, 1.8f)) : edge + reach * (i - inner) / foot;
                var y = 0f;
                for (var k = -2; k <= 2; k++)
                    y += Mathf.Max(Height(a, Mathf.Max(0f, r + k * 0.004f)), slab) / 5f;
                var flank = Mathf.InverseLerp(top - 0.0015f, top - 0.008f, y);
                var rough = Mathf.PerlinNoise(c * r * 24f + 40f, s * r * 24f + 40f) - 0.5f;
                y += flank * Mathf.InverseLerp(slab, slab + 0.012f, y) * 0.012f * rough;
                // The foot sinks into the slab at an uneven distance.
                y -= 0.01f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge - 0.005f, edge + reach, r));
                verts.Add(new Vector3(c * r, Mathf.Min(y, top), s * r));
                if (i == 0)
                    continue;
                int here = i * around + j, next = i * around + (j + 1) % around;
                tris.AddRange(new[] { here - around, next - around, here, here, next - around, next });
            }
        }

        var mesh = new Mesh { name = "Mojave_BottleRock" };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        if (mesh.normals[0].y < 0f || mesh.normals[around * 4].y < 0f)
        {
            mesh.SetTriangles(tris.Select((t, i) => tris[i / 3 * 3 + 2 - i % 3]).ToList(), 0);
            mesh.RecalculateNormals();
        }

        // The middle is one point many times over. At the foot the normals turn up like the slab's, so no line of light divides them.
        mesh.SetNormals(mesh.normals.Select((n, i) => i < around ? Vector3.up : Vector3.Slerp(n, Vector3.up, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(slab + 0.007f, slab + 0.001f, verts[i].y)))).ToList());
        mesh.SetUVs(0, verts.Select(v => new Vector2(v.x, v.z)).ToList());
        mesh.RecalculateTangents();
        return mesh;
    }

    /// <summary>The height whose outline the visible side takes: the outline wanders less towards the ground, so no corner is undercut.</summary>
    static float SlabSide(float y) => y > 0.74f ? y : 0.74f - (0.74f - y) * 0.3f;

    /// <summary>How deep the slab's side is broken away, as a share of its outline: beds of uneven height, blocks and dents. None near the top.</summary>
    static float SlabBreak(float a, float y)
    {
        float c = Mathf.Cos(a), s = Mathf.Sin(a);
        float Noise(float size, float shift) => Mathf.PerlinNoise(c * size + shift, s * size + shift + y * 0.6f);
        // Three bedding planes that rise and fall a little round the stone: a narrow groove, and each bed set back by its own amount.
        var deep = 0f;
        var beds = new[] { 0.16f, 0.35f, 0.55f };
        for (var i = 0; i < beds.Length; i++)
        {
            var plane = beds[i] + 0.09f * (Noise(1.4f, 11f + 7f * i) - 0.5f);
            deep += 0.05f * Mathf.Exp(-Mathf.Pow((y - plane) / 0.018f, 2f)) * Mathf.Clamp01(3f * Noise(2.2f, 31f + 5f * i) - 0.6f);
            deep += y < plane ? 0.05f * (Noise(1.9f, 51f + 9f * i) - 0.42f) : 0f;
        }

        deep += 0.05f * (Mathf.PerlinNoise(c * 5f + 71f, s * 5f + y * 6f + 71f) - 0.5f) + 0.02f * (Mathf.PerlinNoise(c * 13f + 91f, s * 13f + y * 15f + 91f) - 0.5f);
        return deep * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.74f, 0.58f, y));
    }

    const string k_StillLife = Root + "/Models/MojaveStillLife";

    [System.Serializable]
    class StillLifeItem
    {
        public string model;
        public float[] position;
        public float[] quaternion;
        public float scale = 1f;
    }

    [System.Serializable]
    class StillLifeTones
    {
        public StillLifeItem[] dawn, midday, sunset;
    }

    [System.Serializable]
    class StillLifeLayout
    {
        public StillLifeItem tray;
        public StillLifeTones tones;
    }

    /// <summary>
    /// What lies on the slab during one tone, at real size, on a basalt tray right of the bottle (the same tray and
    /// places in every tone; layout by blender-product in stilllife_layout.json). Dawn: ambrette pods, two halved
    /// naseberries. Midday: an open magnolia, split sandalwood, violets. Sunset: vetiver roots, a cedar branch, the musk
    /// dish. The cedar's run of vertices is noted, so it can become its own object after the bake.
    /// </summary>
    static Mesh StillLifeMesh(int tone)
    {
        var layout = JsonUtility.FromJson<StillLifeLayout>(File.ReadAllText($"{k_StillLife}/stilllife_layout.json"));
        var items = new[] { layout.tones.dawn, layout.tones.midday, layout.tones.sunset }[tone];
        var pile = new Pile();
        foreach (var item in items.Prepend(layout.tray))
        {
            var place = Matrix4x4.TRS(new Vector3(item.position[0], item.position[1], item.position[2]),
                new Quaternion(item.quaternion[0], item.quaternion[1], item.quaternion[2], item.quaternion[3]), Vector3.one * item.scale);
            StillLifePart Add(string model)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_StillLife}/{model}");
                var firstVertex = pile.VertexCount;
                var firstIndex = pile.IndexCount;
                // As the model stands when dropped into a scene: with the import's own turn and scale.
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                    pile.AddTextured(filter.sharedMesh, place * filter.transform.localToWorldMatrix);
                // The cedar is cut out again after baking (base notes step 2): remember where it lies in the mesh.
                return new StillLifePart
                {
                    FirstVertex = firstVertex, VertexCount = pile.VertexCount - firstVertex,
                    FirstIndex = firstIndex, IndexCount = pile.IndexCount - firstIndex,
                    Position = place.GetPosition(), Rotation = new Quaternion(item.quaternion[0], item.quaternion[1], item.quaternion[2], item.quaternion[3]),
                    Scale = item.scale,
                };
            }

            // The magnolia (2026-12-21) goes in as its two pieces from Tools/Blender/build_magnolia_bud.py, the stem and the
            // open flower, which together are the old model: the bake sees the same shapes, and both are cut out after it.
            if (tone == 1 && item.model == k_MagnoliaModel)
            {
                s_MagnoliaStem = Add(k_MagnoliaStemModel);
                s_MagnoliaOpen = Add(k_MagnoliaOpenModel);
                continue;
            }

            var part = Add(item.model);
            if (tone == 2 && item.model == k_CedarModel)
                s_Cedar = part;
            // The naseberry halves too (2026-12-21): cut out after the bake, at dawn.
            if (tone == 0 && item.model == k_NaseberryModelA)
                s_NaseberryA = part;
            if (tone == 0 && item.model == k_NaseberryModelB)
                s_NaseberryB = part;
        }

        return pile.ToMesh($"Mojave_StillLife_{tone}");
    }

    // ------------------------------------------------------------------ Building and baking

    /// <summary>A texture made by Tools/Blender/slim_polyhaven_rocks.py, imported for the Quest.</summary>
    static Texture2D MojaveTexture(string name, bool normal = false, bool colour = true, int size = 1024, bool clamp = false, bool cutOut = false,
        TextureImporterFormat format = TextureImporterFormat.ASTC_6x6, int aniso = 1)
    {
        var path = $"{k_Textures}/Mojave/{name}.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = colour && !normal;
        importer.mipmapEnabled = true;
        importer.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        importer.maxTextureSize = size;
        importer.anisoLevel = aniso;
        // A cut-out keeps the same share of the plant in every mipmap, so far plants do not thin away.
        importer.alphaIsTransparency = cutOut;
        importer.mipMapsPreserveCoverage = cutOut;
        importer.alphaTestReferenceValue = 0.5f;
        var android = importer.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.maxTextureSize = size;
        android.format = format;
        importer.SetPlatformTextureSettings(android);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material DesertMaterial(string name, int group, Texture map, Color? emission = null, Texture normals = null)
    {
        var m = new Material(Shader.Find("Perfume/Desert"));
        m.SetTexture(s_BaseMap, map);
        if (normals != null)
        {
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_UseNormalMap", 1f);
            m.SetTexture("_BumpMap", normals);
        }

        m.SetFloat("_Group", group);
        if (emission.HasValue)
            m.SetColor("_EmissionColor", emission.Value);
        return SaveAsset(m, $"{k_Materials}/{name}.mat");
    }

    /// <summary>One tone's sky photo as a small cubemap for the bottle's reflections; the ground half is a dim warm grey.</summary>
    static Cubemap SkyCube(string tone)
    {
        const int size = 64;
        var strip = new Texture2D(2, 2);
        strip.LoadImage(File.ReadAllBytes($"{k_Textures}/Sky/T_Sky_Mojave_{tone}.png"));
        strip.wrapModeU = TextureWrapMode.Repeat;
        strip.wrapModeV = TextureWrapMode.Clamp;
        var cube = new Cubemap(size, TextureFormat.RGBA32, true) { name = $"C_Sky_{tone}" };
        foreach (var face in System.Enum.GetValues(typeof(CubemapFace)).Cast<CubemapFace>().Where(f => f != CubemapFace.Unknown))
        {
            var pixels = new Color[size * size];
            for (var i = 0; i < pixels.Length; i++)
            {
                var d = CubeDirection(face, (i % size + 0.5f) / size * 2f - 1f, (i / size + 0.5f) / size * 2f - 1f);
                // The same mapping as Perfume/Sky Photo: from 8 degrees below the horizon to straight up.
                var up = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
                var sky = strip.GetPixelBilinear(0.5f + Mathf.Atan2(d.x, d.z) / (2f * Mathf.PI), Mathf.Clamp01((up + 8f) / 98f));
                pixels[i] = Color.Lerp(new Color(0.3f, 0.27f, 0.25f), sky, Mathf.InverseLerp(-4f, 1f, up));
            }

            cube.SetPixels(pixels, face);
        }

        Object.DestroyImmediate(strip);
        cube.Apply(true);
        return SaveAsset(cube, $"{k_Textures}/C_Sky_{tone}.asset");
    }

    /// <summary>
    /// The photographed skies: klippad_sunrise_2, kloofendal_43d_clear_puresky and kloppenheim_06_puresky (Poly Haven), made by
    /// Tools/Blender/build_mojave_sky.py with each sun at its tone's yaw and height. 4096 wide is an approved exception to
    /// the 2K rule: a strip covers 360 degrees.
    /// </summary>
    static Material PhotoSky()
    {
        Texture2D Strip(string tone)
        {
            var path = $"{k_Textures}/Sky/T_Sky_Mojave_{tone}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = true;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.maxTextureSize = 4096;
            importer.npotScale = TextureImporterNPOTScale.None;
            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 4096;
            android.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        var m = new Material(Shader.Find("Perfume/Sky Photo"));
        m.SetTexture("_SkyDawn", Strip("Dawn"));
        m.SetTexture("_SkyMidday", Strip("Midday"));
        m.SetTexture("_SkySunset", Strip("Sunset"));
        m.SetFloat("_Group", GroupWorld);
        return SaveAsset(m, $"{k_Materials}/M_Sky_Mojave_Photo.mat");
    }

    static void PopulateMojave(WorldRig rig, Transform[] groups)
    {
        var root = rig.transform;
        root.Find("Sky").GetComponent<MeshRenderer>().sharedMaterial = PhotoSky();
        var suns = SunDirections(AssetDatabase.LoadAssetAtPath<PerfumeProfile>(MojaveProfilePath).worldLayers);
        var props = new GameObject("Landscape").transform;
        props.SetParent(root, false);

        // Everything blocks light while baking, with colliders that are thrown away afterwards.
        var blockers = new GameObject("Blockers (baking only)").transform;
        MeshCollider Blocker(Mesh mesh)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(blockers, false);
            var blocker = go.AddComponent<MeshCollider>();
            blocker.sharedMesh = mesh;
            return blocker;
        }

        // The land (blender-environment): near ground, outer ring, ranges. Things are placed on its collider.
        var (ground, ring, ranges) = MojaveLand();
        var land = Blocker(ground);
        var outer = Blocker(ring);
        s_OuterLand = outer;
        Physics.SyncTransforms();
        CheckLandTurn(land);

        // The granite rock face behind the visitor stays from Phase 2; plants and stones come from blender-flora.
        var rockModels = new Rocks();
        var faces = MojaveLayout();
        var faceQuarters = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        foreach (var face in faces)
            AddRock(faceQuarters[Quarter(face.At)], rockModels, face, land);
        foreach (var (mesh, at, _) in Granite())
            AddGranite(faceQuarters[Quarter(at)], mesh, at, land);
        var plantQuarters = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        var shadeQuarters = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        var stoneQuarters = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        var nearStones = new List<Vector3>();
        var flora = ScatterFlora(land, plantQuarters, shadeQuarters, stoneQuarters, KeepClear(faces), nearStones, suns);
        // The loose sand joins the outer ring: the same material, so no extra draw call.
        var skirt = ring.vertexCount;
        var sand = new Pile();
        sand.AddTextured(ring, Matrix4x4.identity, true);
        AddSand(sand, land, nearStones);
        ring = sand.ToMesh(ring.name);
        // The naseberry's motes rise among the plants within its reach; the rig picks them by the profile's radius.
        Set(rig, "m_RevivePlants", plantQuarters.SelectMany(p => p.PlantsWithin(12f)).Where(p => new Vector2(p.x, p.z).magnitude >= k_FlatRadius)
            .Select(p => new Vector4((float)System.Math.Round(p.x, 3), (float)System.Math.Round(p.y, 3), (float)System.Math.Round(p.z, 3), (float)System.Math.Round(p.w, 3)))
            .OrderBy(p => p.x * p.x + p.z * p.z).ToArray());

        var sides = new[] { "Front", "Right", "Behind", "Left" };
        var plants = Enumerable.Range(0, 4).Where(i => !plantQuarters[i].IsEmpty).Select(i => ($"Plants {sides[i]}", plantQuarters[i].ToMesh($"Mojave_Plants_{i}"))).ToList();
        var stones = Enumerable.Range(0, 4).Where(i => !stoneQuarters[i].IsEmpty).Select(i => ($"Stones {sides[i]}", stoneQuarters[i].ToMesh($"Mojave_Stones_{i}"))).ToList();
        var rockMeshes = Enumerable.Range(0, 4).Where(i => !faceQuarters[i].IsEmpty).Select(i => ($"Rock Face {sides[i]}", faceQuarters[i].ToMesh($"Mojave_Rocks_{i}"))).ToList();

        var slabMesh = SlabMesh();
        slabMesh.name = "Mojave_Slab";
        var still = Enumerable.Range(0, 3).Select(StillLifeMesh).ToArray();

        s_OuterLand = null;
        outer.enabled = false;
        foreach (var mesh in stones.Concat(rockMeshes).Select(m => m.Item2).Concat(shadeQuarters.Where(q => !q.IsEmpty).Select((q, i) => q.ToMesh($"Shade_{i}"))))
            Blocker(mesh);
        Blocker(slabMesh);
        var range = Blocker(ranges);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        BakeIntoVertices(ranges, Matrix4x4.identity, suns, 120f);
        range.enabled = false;
        // At dawn the sun has only reached the mountain tops.
        var heights = ranges.vertices;
        ranges.colors = ranges.colors.Select((c, i) => new Color(c.r * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(18f, 65f, heights[i].y)), c.g, c.b, c.a)).ToArray();
        foreach (var (_, mesh) in stones.Concat(rockMeshes))
            BakeIntoVertices(mesh, Matrix4x4.identity, suns, 1.5f);
        // Plant colours hold their sway, so their light goes into the third UV.
        foreach (var (_, mesh) in plants)
            BakeIntoUV3(mesh, suns, 1.5f);
        BakeIntoVertices(slabMesh, Matrix4x4.identity, suns, 1.5f);
        BakeIntoUV3(ring, suns, 6f, s_GroundShadowFade);
        SmoothSkirtLight(ring, skirt);
        var groundLight = BakeGround("T_Mojave_GroundLight", land, s_BakedCentre, k_BakedSize, 1024, suns);
        foreach (var mesh in still)
        {
            var own = Blocker(mesh);
            BakeIntoVertices(mesh, Matrix4x4.identity, suns, 0.15f);
            own.enabled = false;
        }

        Object.DestroyImmediate(blockers.gameObject);
        Note("Mojave light", "set", $"dawn, midday and sunset baked in {watch.Elapsed.TotalSeconds:0} s");

        ground = SaveMesh(ground);
        Part("Ground", root, ground, TerrainMaterial("M_Mojave_Ground", groundLight), Vector3.zero, isStatic: false).AddComponent<MeshCollider>().sharedMesh = ground;
        Part("Ground Ring", root, SaveMesh(ring), TerrainMaterial("M_Mojave_GroundRing", null), Vector3.zero, isStatic: false);
        Part("Ranges", props, SaveMesh(ranges), DesertMaterial("M_Mojave_Ranges", GroupWorld, RangesTexture()), Vector3.zero, isStatic: false);
        var floraMaterial = FloraMaterial();
        foreach (var (name, mesh) in plants)
            Part(name, props, SaveMesh(mesh), floraMaterial, Vector3.zero, isStatic: false);
        var stoneMaterial = DesertMaterial("M_Mojave_Stones", GroupWorld, MojaveTexture("T_FloraRocks_Albedo", size: 2048),
            normals: MojaveTexture("T_FloraRocks_Normal", normal: true, size: 2048));
        foreach (var (name, mesh) in stones)
            Part(name, props, SaveMesh(mesh), stoneMaterial, Vector3.zero, isStatic: false);
        var rockMaterial = DesertMaterial("M_Mojave_Rocks", GroupWorld, MojaveTexture("T_Mojave_Rocks_Diffuse", size: 2048, clamp: true),
            normals: MojaveTexture("T_Mojave_Rocks_Normal", normal: true, size: 2048, clamp: true));
        var slabMaterial = DesertMaterial("M_Mojave_Slab", GroupWorld, MojaveTexture("T_Mojave_Slab_Diffuse", size: 2048),
            normals: MojaveTexture("T_Mojave_Slab_Normal", normal: true, size: 2048));
        if (Behind != "wall")
        {
            // The slab's own stone photo on a larger tile, so the granite needs no texture of its own.
            rockMaterial = DesertMaterial("M_Mojave_Granite", GroupWorld, slabMaterial.GetTexture(s_BaseMap), normals: slabMaterial.GetTexture("_BumpMap"));
            rockMaterial.SetColor("_BaseColor", new Color(1.28f, 1.22f, 1.12f));
            rockMaterial.SetFloat("_WorldTile", 2.6f);
            rockMaterial.SetFloat("_BumpScale", 0.9f);
            rockMaterial.SetFloat("_UseWorldTile", 1f);
            rockMaterial.EnableKeyword("_WORLDTILE");
            EditorUtility.SetDirty(rockMaterial);
        }

        foreach (var (name, mesh) in rockMeshes)
            Part(name, props, SaveMesh(mesh), rockMaterial, Vector3.zero, isStatic: false);
        Part("Slab", props, SaveMesh(slabMesh), slabMaterial, Vector3.zero, isStatic: false);
        // The stone photo is laid on by world position, 1.3 m a tile: sharp at 35 cm, no stretched sides and no seam.
        slabMaterial.SetFloat("_WorldTile", 1.3f);
        slabMaterial.SetFloat("_BumpScale", 0.7f);
        slabMaterial.SetFloat("_UseWorldTile", 1f);
        slabMaterial.EnableKeyword("_WORLDTILE");
        EditorUtility.SetDirty(slabMaterial);
        // The return stone and the paper's stone are cut from the same sandstone as the slab (their UVs continue it).
        foreach (var stoneName in new[] { "Return Rock", "Test Paper Stone" })
        {
            var stone = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(c => c.name == stoneName);
            if (stone == null)
                continue;
            // The slab's material reads its light from the vertices: bake the sun into these two as well.
            if (stoneName == "Return Rock")
                stone.GetComponent<MeshFilter>().sharedMesh = SaveMesh(BottleRockMesh(stone.GetComponent<MeshCollider>()));
            var mesh = stone.GetComponent<MeshFilter>().sharedMesh;
            BakeIntoVertices(mesh, stone.localToWorldMatrix, suns, 1.5f);
            EditorUtility.SetDirty(mesh);
            stone.GetComponent<MeshRenderer>().sharedMaterial = slabMaterial;
        }
        Note("Mojave flora", "set", flora);

        // The still life (Phase 4, blender-product): real-scale models on a basalt tray, one shared atlas. Petals and
        // leaves are single sheets, so both sides are drawn. At sunset the musk glows softly where the mask says.
        var stillAlbedo = MojaveTexture("T_StillLife_Albedo", size: 2048);
        var stillNormal = MojaveTexture("T_StillLife_Normal", normal: true, size: 2048);
        var stillMask = MojaveTexture("T_StillLife_Mask", colour: false, size: 2048);
        for (var tone = 0; tone < 3; tone++)
        {
            var material = DesertMaterial($"M_Mojave_StillLife_{tone}", GroupOnlyTop + tone, stillAlbedo, normals: stillNormal,
                emission: tone == 2 ? new Color(1.25f, 0.68f, 0.3f) : (Color?)null);
            material.SetFloat("_Cull", 0f);
            if (tone == 2)
            {
                material.SetTexture("_EmissionMask", stillMask);
                material.SetFloat("_UseEmissionMask", 1f);
                material.EnableKeyword("_EMISSIONMASK");
            }

            EditorUtility.SetDirty(material);
            // Sunset: the cedar becomes its own object (base notes step 2), cut out after the bake so it looks the same.
            Mesh cedar = null, naseberryA = null, naseberryB = null;
            if (tone == 2)
                cedar = SplitOff(still[tone], s_Cedar, "Mojave_Cedar", out still[tone]);
            if (tone == 0)
            {
                // B lies after A in the mesh: take it out first, so A's vertex and index runs stay where they were noted.
                Debug.Assert(s_NaseberryB.FirstVertex > s_NaseberryA.FirstVertex, "naseberry half B follows half A in the dawn mesh");
                naseberryB = SplitOff(still[tone], s_NaseberryB, "Mojave_Naseberry_B", out still[tone]);
                naseberryA = SplitOff(still[tone], s_NaseberryA, "Mojave_Naseberry_A", out still[tone]);
            }

            // Midday: the magnolia becomes its own object (2026-12-21), cut out before the rest is saved.
            if (tone == 1)
                AddMagnolia(groups[tone], ref still[tone], stillAlbedo, stillNormal);

            Part("Still Life", groups[tone], SaveMesh(still[tone]), material, Vector3.zero, isStatic: false);
            if (cedar != null)
            {
                // Its own material: the sunset one lets emission through only where the musk's mask is, and the cedar's
                // hint glow (base notes step 3) needs its own. Same shader, textures and tone group, no emission of its own.
                var cedarMaterial = DesertMaterial("M_Mojave_Cedar", GroupOnlyTop + tone, stillAlbedo, normals: stillNormal);
                cedarMaterial.SetFloat("_Cull", 0f);
                EditorUtility.SetDirty(cedarMaterial);
                AddCedar(groups[tone], cedar, cedarMaterial);
            }

            if (naseberryA != null)
            {
                // Its own material for the warm gold hint glow, as the cedar's; one for both halves (each copies it at run time).
                var naseberryMaterial = DesertMaterial("M_Mojave_Naseberry", GroupOnlyTop + tone, stillAlbedo, normals: stillNormal);
                naseberryMaterial.SetFloat("_Cull", 0f);
                EditorUtility.SetDirty(naseberryMaterial);
                var halfA = AddIngredient("Naseberry A", "Naseberry", 0, s_NaseberryA, groups[tone], naseberryA, naseberryMaterial, 2).GetComponent<BaseIngredient>();
                var halfB = AddIngredient("Naseberry B", "Naseberry", 0, s_NaseberryB, groups[tone], naseberryB, naseberryMaterial, 2).GetComponent<BaseIngredient>();
                // Once both halves are picked up: a card asks the visitor to look around (once per visit).
                AddFollowUpCard("Naseberry Look Around Card", groups[tone], new[] { halfA, halfB });
            }
        }

    }
}
