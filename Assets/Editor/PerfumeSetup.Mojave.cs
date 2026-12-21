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
/// mountains, a rock face behind the visitor, and plants spaced far apart. Every place is in the lists below,
/// so a better model of a plant or rock keeps its spot. The light is baked (PerfumeSetup.Bake.cs).
/// </summary>
public static partial class PerfumeSetup
{
    enum Kind { Creosote, FarCreosote, Joshua, Yucca, Cholla, Barrel, Juniper, Grass, GhostFlower, DesertLily, Verbena, Cobble, Boulder, Face }

    /// <summary>One plant or rock: where it stands, its size in metres, its turn.</summary>
    readonly struct Spot
    {
        public readonly Kind Kind;
        public readonly Vector2 At;
        public readonly Vector3 Size;
        public readonly float Yaw;

        public Spot(Kind kind, float x, float z, Vector3 size, float yaw)
        {
            Kind = kind;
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

    // Muted beige, grey-brown and dark rock; the plants are grey-green. One palette texture, one material.
    static readonly string[] s_Palette =
    {
        "#AE9C86", // 0 sandstone
        "#877B6F", // 1 grey-brown rock
        "#544842", // 2 dark volcanic rock
        "#6F7448", // 3 creosote
        "#5F6B4C", // 4 Joshua tree and yucca leaves
        "#7B6B58", // 5 bark
        "#B9B184", // 6 cholla spines
        "#7D5546", // 7 barrel cactus
        "#47573F", // 8 juniper
        "#C4AE79", // 9 dry grass
        "#EBDDB8", // 10 ghost flower
        "#F2EFE6", // 11 desert lily, magnolia
        "#B05FA8", // 12 verbena
        "#6B4C9A", // 13 violet
        "#8C5A3C", // 14 naseberry skin, cedar
        "#C98A5E", // 15 naseberry flesh, sandalwood
    };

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

    /// <summary>How much this point belongs to the wash: 1 on its sandy bed, 0 on the land around it.</summary>
    static float WashBed(float x, float z)
    {
        var wobble = (Mathf.PerlinNoise(x * 0.35f + 31f, z * 0.35f + 17f) - 0.5f) * 1.4f;
        return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.1f, 4.1f, WashDistance(x, z) + wobble));
    }

    /// <summary>The land: exactly flat where the visitor can walk or teleport, in every world.</summary>
    static float MojaveHeight(float x, float z)
    {
        var r = Mathf.Sqrt(x * x + z * z);
        if (r <= k_FlatRadius)
            return 0f;
        var rough = (Mathf.PerlinNoise(x * 0.11f + 3f, z * 0.11f + 7f) - 0.45f) * 0.9f + (Mathf.PerlinNoise(x * 0.55f + 1f, z * 0.55f + 9f) - 0.5f) * 0.14f;
        var land = rough * Mathf.InverseLerp(k_FlatRadius, 24f, r) + Mathf.Max(0f, r - 90f) * 0.018f;
        var ripples = (Mathf.PerlinNoise(x * 1.1f + 40f, z * 0.6f) - 0.5f) * 0.08f;
        return Mathf.Lerp(land, land * 0.6f - 0.75f + ripples, WashBed(x, z)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k_FlatRadius, k_FlatRadius + 0.45f, r));
    }

    /// <summary>The bare sandstone of the ledge: in front of and around the visitor, gravel creeping in from behind.</summary>
    static float LedgeStone(float x, float z)
    {
        var r = Mathf.Sqrt(x * x + z * z);
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6.9f, 6f, r + (Mathf.PerlinNoise(x * 0.5f, z * 0.5f + 60f) - 0.5f) * 3f - Mathf.Min(0f, z) * 0.45f));
    }

    /// <summary>How much of the ground is sand (x) and bare stone (y); the rest is gravel. Picks the detail photo.</summary>
    static Vector2 MojaveShares(float x, float z)
    {
        var sand = WashBed(x, z);
        return new Vector2(sand, LedgeStone(x, z) * (1f - sand));
    }

    static Color MojaveTint(float x, float z)
    {
        var r = Mathf.Sqrt(x * x + z * z);
        Color gravel = Hex("#978A7B").linear, sand = Hex("#C6B699").linear, stone = Hex("#AB9A85").linear, far = Hex("#8B7F70").linear;
        var patches = Mathf.PerlinNoise(x * 0.23f + 12f, z * 0.23f + 4f);
        var land = Color.Lerp(gravel * 0.85f, gravel * 1.12f, patches);
        land = Color.Lerp(land, stone * (0.92f + 0.16f * Mathf.PerlinNoise(x * 1.3f, z * 1.3f)), LedgeStone(x, z));
        land = Color.Lerp(land, far, Mathf.InverseLerp(25f, 90f, r));
        return Color.Lerp(land, sand, WashBed(x, z));
    }

    static Mesh MojaveGround()
    {
        const int segs = 160;
        var radii = new List<float> { 0.8f, 1.8f, 3f, 4.2f, 5.2f, 5.8f };
        for (var r = k_FlatRadius; r < 18f; r += 0.28f + 0.012f * r)
            radii.Add(r);
        for (var r = radii[radii.Count - 1] * 1.05f; r < 1000f; r *= 1.16f)
            radii.Add(r);
        return PolarMesh("Mojave_Ground", radii, segs, MojaveHeight, MojaveTint, shares: MojaveShares);
    }

    /// <summary>The ring of mountains 600 to 940 m away: tall and dark ahead, where the wash leads, low elsewhere.</summary>
    static Mesh MojaveMountains()
    {
        var radii = Enumerable.Range(0, 17).Select(i => Mathf.Lerp(590f, 940f, i / 16f)).ToList();
        float Ridge(float x, float z, float scale, float seed) => 1f - Mathf.Abs(2f * Mathf.PerlinNoise(x * scale + seed, z * scale + seed * 1.7f) - 1f);
        return PolarMesh("Mojave_Mountains", radii, 260, (x, z) =>
        {
            var r = Mathf.Sqrt(x * x + z * z);
            var ahead = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(x, z) * Mathf.Rad2Deg, -8f));
            var tall = Mathf.Lerp(150f, 52f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(22f, 75f, ahead)));
            var body = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(610f, 810f, r)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(945f, 860f, r));
            var ridges = 0.55f * Ridge(x, z, 0.0042f, 3.1f) + 0.3f * Ridge(x, z, 0.011f, 8.3f) + 0.15f * Ridge(x, z, 0.024f, 5.7f);
            // A cinder cone in front of the range on the left, as in the Mojave preserve.
            var cone = Mathf.Max(0f, 62f - Vector2.Distance(new Vector2(x, z), new Vector2(-400f, 650f)) * 0.55f);
            return Mathf.Max(r * 0.018f - 6f + tall * body * Mathf.Pow(ridges, 1.6f) * 1.2f, Mathf.Min(cone, 50f) + r * 0.018f - 8f);
        }, null, closed: false);
    }

    /// <summary>A disc (or ring) of rings and spokes around the visitor, shaped and tinted by functions of x and z.</summary>
    static Mesh PolarMesh(string name, List<float> radii, int segs, System.Func<float, float, float> height, System.Func<float, float, Color> tint, bool closed = true, System.Func<float, float, Vector2> shares = null)
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        for (var i = 0; i < radii.Count; i++)
        {
            for (var j = 0; j <= segs; j++)
            {
                var a = 2f * Mathf.PI * (j % segs) / segs;
                float x = Mathf.Sin(a) * radii[i], z = Mathf.Cos(a) * radii[i];
                verts.Add(new Vector3(x, height(x, z), z));
                uvs.Add(tint != null ? new Vector2(x, z) : PaletteUv(2));
            }
        }

        var row = segs + 1;
        for (var i = 0; i < radii.Count - 1; i++)
        {
            for (var j = 0; j < segs; j++)
            {
                int a = i * row + j, b = a + row;
                tris.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        }

        if (closed)
        {
            verts.Add(new Vector3(0f, height(0f, 0f), 0f));
            uvs.Add(Vector2.zero);
            for (var j = 0; j < segs; j++)
                tris.AddRange(new[] { verts.Count - 1, j, j + 1 });
        }

        var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        if (tint != null)
            mesh.SetColors(verts.Select(v => tint(v.x, v.z)).ToList());
        if (shares != null)
            mesh.SetUVs(1, verts.Select(v => shares(v.x, v.z)).ToList());
        mesh.RecalculateNormals();
        // The first and last spoke are the same place: give them one normal, or a seam shows.
        var normals = mesh.normals;
        for (var i = 0; i < radii.Count; i++)
            normals[i * row] = normals[i * row + segs] = (normals[i * row] + normals[i * row + segs]).normalized;
        mesh.normals = normals;
        mesh.RecalculateBounds();
        return mesh;
    }

    // ------------------------------------------------------------------ Where everything stands

    static List<Spot> MojaveLayout()
    {
        var rng = new System.Random(1216);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var spots = new List<Spot>();
        void Put(Kind kind, float x, float z, float wide, float tall, float yaw = -1f) => spots.Add(new Spot(kind, x, z, new Vector3(wide, tall, wide), yaw < 0f ? R(0f, 360f) : yaw));

        // The rock face behind the visitor, 7 to 10 m away.
        foreach (var (x, z, w, h, d) in new[]
                 {
                     (-6.2f, -8.6f, 4.2f, 2.4f, 3f), (-2.8f, -9.2f, 4.6f, 3.9f, 3.4f), (1.1f, -9.6f, 4.8f, 4.7f, 3.6f), (4.9f, -9f, 4.2f, 3.3f, 3.2f),
                     (8f, -7.6f, 3.4f, 2f, 2.8f), (-0.8f, -7.9f, 2.6f, 1.5f, 1.6f), (3.2f, -7.7f, 2.2f, 1.1f, 1.5f), (-4.6f, -7.2f, 1.7f, 0.9f, 1.3f),
                 })
            spots.Add(new Spot(Kind.Face, x, z, new Vector3(w, h, d), R(-14f, 14f)));

        // Joshua trees on the left, yuccas, cholla, barrel cacti.
        Put(Kind.Joshua, -8.6f, 6.4f, 3.2f, 4.6f, 20f);
        Put(Kind.Joshua, -17f, 15.5f, 3.6f, 5.4f, 140f);
        Put(Kind.Joshua, -25f, 5f, 3f, 4.2f, 250f);
        Put(Kind.Yucca, 6.9f, 5.3f, 1.3f, 1.9f);
        Put(Kind.Yucca, -5.2f, 15.6f, 1.2f, 1.6f);
        Put(Kind.Yucca, 14.5f, 9f, 1.5f, 2.4f);
        Put(Kind.Yucca, -10.5f, -4f, 1.2f, 1.7f);
        Put(Kind.Cholla, 8.8f, 1.2f, 0.9f, 1.1f);
        Put(Kind.Cholla, 10.4f, 2.9f, 0.8f, 0.9f);
        Put(Kind.Cholla, -7.4f, 1.6f, 0.8f, 1f);
        Put(Kind.Barrel, 5.4f, 3.4f, 0.42f, 0.5f);
        Put(Kind.Barrel, 7.4f, -3.6f, 0.45f, 0.6f);
        Put(Kind.Barrel, -5.9f, -5.4f, 0.4f, 0.45f);

        // Spring flowers on the sandy bed, where the eye lands past the ledge; a few ghost flowers by the ledge.
        foreach (var (kind, x, z, n, spread) in new[]
                 {
                     (Kind.GhostFlower, 2.6f, 10.2f, 12, 1.6f), (Kind.GhostFlower, -3.2f, 10f, 10, 1.5f), (Kind.GhostFlower, 4.4f, 5.1f, 5, 0.5f), (Kind.GhostFlower, -4.3f, 4.6f, 4, 0.5f),
                     (Kind.DesertLily, -0.6f, 11.4f, 5, 1.4f), (Kind.DesertLily, 6.4f, 14f, 4, 1.2f),
                     (Kind.Verbena, 0.9f, 12.2f, 9, 1.5f), (Kind.Verbena, -8f, 10.6f, 8, 1.6f), (Kind.Verbena, 8.4f, 18.5f, 8, 1.8f),
                 })
        {
            for (var i = 0; i < n; i++)
                Put(kind, x + R(-spread, spread), z + R(-spread, spread) * 0.6f, R(0.14f, 0.26f) * (kind == Kind.DesertLily ? 0.8f : 1f), kind == Kind.Verbena ? R(0.08f, 0.14f) : R(0.2f, 0.36f));
        }

        // Stones: cobbles along the wash and loose on the ground, a few boulders.
        for (var i = 0; i < 130; i++)
        {
            float x = R(-24f, 20f), z = R(-14f, 26f), bed = WashBed(x, z);
            if (new Vector2(x, z).magnitude < 3.2f || bed < 0.1f && rng.NextDouble() < 0.55)
                continue;
            var s = R(0.1f, 0.34f) * (bed is > 0.1f and < 0.9f ? 1.5f : 1f);
            spots.Add(new Spot(Kind.Cobble, x, z, new Vector3(s, s * R(0.4f, 0.65f), s * R(0.6f, 1f)), R(0f, 360f)));
        }

        foreach (var (x, z, s) in new[] { (-5.6f, 7f, 1.1f), (5.9f, 8.1f, 1.4f), (4.6f, 14.6f, 0.9f), (-11.6f, 12.6f, 1.6f), (12.5f, 13.5f, 2f), (-13f, -2f, 1.8f), (12f, -4.5f, 1.5f), (16f, 22f, 2.4f) })
            spots.Add(new Spot(Kind.Boulder, x, z, new Vector3(s, s * 0.62f, s * 0.8f), R(0f, 360f)));

        // Creosote everywhere, each bush keeping its distance from the next, as in the real desert.
        void Scatter(Kind kind, int count, float from, float to, float apart, System.Func<Vector3> size)
        {
            var taken = spots.Where(s => s.Kind != Kind.Cobble && s.Kind != Kind.Grass).Select(s => s.At).ToList();
            for (int tries = 0, n = 0; n < count && tries < count * 40; tries++)
            {
                float a = R(0f, 2f * Mathf.PI), r = Mathf.Lerp(from, to, Mathf.Sqrt(R(0f, 1f)));
                var p = new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r);
                if (WashBed(p.x, p.y) > 0.15f || taken.Any(t => (t - p).sqrMagnitude < apart * apart))
                    continue;
                taken.Add(p);
                spots.Add(new Spot(kind, p.x, p.y, size(), R(0f, 360f)));
                n++;
            }
        }

        Scatter(Kind.Grass, 46, 4.2f, 20f, 1.1f, () => Vector3.one * R(0.22f, 0.42f));
        Scatter(Kind.Creosote, 34, 7.5f, 38f, 3.6f, () => new Vector3(R(1.2f, 2f), R(1f, 1.7f), R(1.2f, 2f)));
        Scatter(Kind.FarCreosote, 420, 40f, 330f, 7f, () => new Vector3(R(1.6f, 2.8f), R(1.2f, 2f), R(1.6f, 2.8f)));
        Scatter(Kind.Juniper, 40, 380f, 560f, 16f, () => new Vector3(R(4f, 7f), R(4f, 6.5f), R(4f, 7f)));
        return spots;
    }

    // ------------------------------------------------------------------ Blockout shapes

    static Vector2 PaletteUv(int index) => new Vector2((index % 4 + 0.5f) / 4f, (index / 4 + 0.5f) / 4f);

    /// <summary>Many simple shapes in one mesh; each shape has one palette colour.</summary>
    sealed class Pile
    {
        readonly List<Vector3> m_Vertices = new List<Vector3>(), m_Normals = new List<Vector3>();
        readonly List<Vector2> m_Uvs = new List<Vector2>();
        readonly List<Vector4> m_Tangents = new List<Vector4>();
        readonly List<Vector2> m_Sway = new List<Vector2>();
        readonly List<Color> m_Colors = new List<Color>();
        readonly List<int> m_Triangles = new List<int>();
        // Naseberry (2026-12-21): each plant's foot (x, z) for its vertices, so a shader can treat a plant as a whole.
        readonly List<(int start, int count, Vector2 foot)> m_Feet = new List<(int, int, Vector2)>();

        public void Add(Mesh shape, Matrix4x4 place, int colour)
        {
            var start = m_Vertices.Count;
            var turn = place.inverse.transpose;
            m_Vertices.AddRange(shape.vertices.Select(v => place.MultiplyPoint3x4(v)));
            m_Normals.AddRange(shape.normals.Select(n => turn.MultiplyVector(n).normalized));
            m_Uvs.AddRange(Enumerable.Repeat(PaletteUv(colour), shape.vertexCount));
            m_Triangles.AddRange(shape.triangles.Select(t => t + start));
        }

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

        /// <summary>A photo of a plant on a card standing at <paramref name="foot"/>, turned to face the standing spot.</summary>
        public void AddCard(Vector3 foot, float width, float height, PlantCard card, bool mirror, float sway)
        {
            var start = m_Vertices.Count;
            var facing = new Vector3(-foot.x, 0f, -foot.z).normalized;
            var right = Vector3.Cross(facing, Vector3.up);
            var pivot = mirror ? 1f - card.Foot : card.Foot;
            Vector3 left = foot - right * width * pivot, across = right * width, up = Vector3.up * height;
            m_Vertices.AddRange(new[] { left, left + across, left + up, left + across + up });
            // Lit like the ground under it: the photo already holds the plant's own shading.
            m_Normals.AddRange(Enumerable.Repeat(Vector3.up, 4));
            float u0 = mirror ? card.Uv.z : card.Uv.x, u1 = mirror ? card.Uv.x : card.Uv.z;
            m_Uvs.AddRange(new[] { new Vector2(u0, card.Uv.y), new Vector2(u1, card.Uv.y), new Vector2(u0, card.Uv.w), new Vector2(u1, card.Uv.w) });
            m_Sway.AddRange(new[] { Vector2.zero, Vector2.zero, new Vector2(sway, 0f), new Vector2(sway, 0f) });
            m_Triangles.AddRange(new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3 });
        }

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
            if (m_Sway.Count == m_Vertices.Count)
                mesh.SetUVs(1, m_Sway);
            if (m_Colors.Count == m_Vertices.Count)
                mesh.SetColors(m_Colors);
            if (m_Feet.Count > 0)
            {
                // UV3 (TEXCOORD3): (x, z, 1, 0) at each plant's foot; (0, 0, 0, 0) where nothing was given (never tinted).
                var feet = new Vector4[m_Vertices.Count];
                foreach (var (start, count, foot) in m_Feet)
                    for (var i = start; i < start + count; i++)
                        feet[i] = new Vector4(foot.x, foot.y, 1f, 0f);
                mesh.SetUVs(3, feet.ToList());
            }

            mesh.SetTriangles(m_Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>A lump one metre wide and tall, standing on y = 0.</summary>
    static Mesh Lump(int around, int up, float roughness, int seed)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (var i = 0; i <= up; i++)
        {
            for (var j = 0; j <= around; j++)
            {
                float phi = Mathf.PI * i / up, theta = 2f * Mathf.PI * (j % around) / around;
                var d = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), -Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                var n = 0.65f * Mathf.PerlinNoise(d.x * 1.6f + seed * 5.3f, d.z * 1.6f + d.y + seed * 2.1f) + 0.35f * Mathf.PerlinNoise(d.x * 4.2f + seed, d.y * 4.2f + d.z * 3f + seed * 3.3f);
                var p = d * (0.5f * (1f + (n - 0.5f) * 2f * roughness));
                verts.Add(new Vector3(p.x, Mathf.Max(0f, p.y * 1.15f + 0.42f), p.z));
            }
        }

        for (var i = 0; i < up; i++)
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
        var normals = mesh.normals;
        for (var i = 0; i <= up; i++)
            normals[i * (around + 1)] = normals[i * (around + 1) + around] = (normals[i * (around + 1)] + normals[i * (around + 1) + around]).normalized;
        for (var j = 0; j <= around; j++)
        {
            normals[j] = Vector3.down;
            normals[up * (around + 1) + j] = Vector3.up;
        }

        mesh.normals = normals;
        return mesh;
    }

    static Mesh Cone(int sides, float top) => Lathe("Cone", new[] { new Vector2(0.5f, 0f), new Vector2(0.5f * top, 1f) }, sides, false, outward: true);

    sealed class Shapes
    {
        public readonly Mesh Barrel = Lump(12, 7, 0.3f, 1);
        public readonly Mesh[] Bushes = Enumerable.Range(11, 3).Select(i => Lump(10, 6, 0.4f, i)).ToArray();
        public readonly Mesh Small = Lump(6, 4, 0.2f, 21), Tiny = Lump(5, 3, 0.1f, 22), Round = Lump(16, 10, 0f, 1);
        public readonly Mesh Stem = Cone(7, 0.75f), Spike = Cone(3, 0f);
    }

    static Matrix4x4 Place(Vector3 at, Quaternion turn, Vector3 size) => Matrix4x4.TRS(at, turn, size);

    /// <summary>
    /// The Poly Haven rocks (CC0), slimmed by Tools/Blender/slim_polyhaven_rocks.py: two levels of detail each, all on
    /// one texture sheet. A rock face, a pale boulder, a dark volcanic boulder, four cobbles.
    /// </summary>
    sealed class Rocks
    {
        public readonly Mesh[] Face, Boulder, Dark;
        public readonly Mesh[][] Cobbles;

        public Rocks()
        {
            Mesh[] Load(string model, string lod) => AssetDatabase.LoadAllAssetsAtPath($"{k_RockModels}/{model}.fbx").OfType<Mesh>()
                .Where(m => m.name.EndsWith(lod)).OrderBy(m => m.name).ToArray();
            Face = Load("namaqualand_cliff_01", "_LOD0");
            Boulder = new[] { Load("namaqualand_boulder_04", "_LOD0")[0], Load("namaqualand_boulder_04", "_LOD1")[0] };
            Dark = new[] { Load("namaqualand_boulder_05", "_LOD0")[0], Load("namaqualand_boulder_05", "_LOD1")[0] };
            Cobbles = new[] { Load("namaqualand_rocks_01", "_LOD0"), Load("namaqualand_rocks_01", "_LOD1") };
            if (Face.Length != 1 || Cobbles[0].Length != 4 || Cobbles[1].Length != 4 || Face.Concat(Boulder).Concat(Dark).Any(m => m.tangents.Length != m.vertexCount))
                throw new System.InvalidOperationException($"The rock models in {k_RockModels} are missing or have no tangents.");
        }
    }

    const string k_RockModels = Root + "/Models/Mojave";

    /// <summary>Where a plant photo sits on T_Mojave_Plants (u0, v0, u1, v1), its width over height, and where across it the foot stands.</summary>
    readonly struct PlantCard
    {
        public readonly Vector4 Uv;
        public readonly float Aspect, Foot;

        public PlantCard(float u0, float v0, float u1, float v1, float aspect, float foot)
        {
            Uv = new Vector4(u0, v0, u1, v1);
            Aspect = aspect;
            Foot = foot;
        }
    }

    // From Tools/Blender/make_plant_cards.py (its plant_cards.json), cut out of National Park Service photos (public domain).
    static readonly PlantCard s_JoshuaCard = new PlantCard(0f, 0f, 0.5f, 0.8774f, 0.57f, 0.2419f);
    static readonly PlantCard s_CreosoteCard = new PlantCard(0.5225f, 0f, 0.9775f, 0.5f, 0.91f, 0.5f);
    static readonly PlantCard s_JuniperCard = new PlantCard(0.5f, 0.5f, 1f, 0.7832f, 1.766f, 0.5f);

    static bool HasCard(Kind kind) => kind is Kind.Joshua or Kind.Creosote or Kind.FarCreosote or Kind.Juniper;

    static void AddPlantCard(Pile cards, Spot s, int index)
    {
        var foot = new Vector3(s.At.x, MojaveHeight(s.At.x, s.At.y) - 0.05f, s.At.y);
        var mirror = index % 2 == 1;
        switch (s.Kind)
        {
            case Kind.Joshua:
            {
                var height = s.Size.y * 1.15f;
                cards.AddCard(foot, height * s_JoshuaCard.Aspect, height, s_JoshuaCard, mirror, 0.3f);
                break;
            }
            case Kind.Juniper:
            {
                var width = s.Size.x * 1.2f;
                cards.AddCard(foot, width, width / s_JuniperCard.Aspect, s_JuniperCard, mirror, 0f);
                break;
            }
            default:
            {
                var width = s.Size.x * 1.15f;
                cards.AddCard(foot, width, width / s_CreosoteCard.Aspect, s_CreosoteCard, mirror, s.Kind == Kind.Creosote ? 1f : 0f);
                break;
            }
        }
    }

    static void AddRock(Pile rocks, Rocks models, Spot s, int index, Collider land)
    {
        var ground = new Vector3(s.At.x, GroundAt(land, s.At.x, s.At.y), s.At.y);
        var turn = Quaternion.Euler(0f, s.Yaw, 0f);
        var near = s.At.magnitude < (s.Kind == Kind.Cobble ? 9f : 20f) ? 0 : 1;
        Mesh model;
        Vector3 size;
        switch (s.Kind)
        {
            case Kind.Face:
                model = models.Face[0];
                size = Vector3.Scale(s.Size, new Vector3(1f / model.bounds.size.x, 1f / model.bounds.size.y, 1f / model.bounds.size.z));
                ground += Vector3.down * 0.1f;
                break;
            case Kind.Boulder:
                model = (index % 3 == 0 ? models.Dark : models.Boulder)[near];
                size = Vector3.one * (s.Size.x / model.bounds.size.x) * (index % 3 == 0 ? 1.3f : 1f);
                ground += Vector3.down * (s.Size.y * 0.12f);
                break;
            default:
                model = models.Cobbles[near][index % 4];
                size = Vector3.one * (s.Size.x / model.bounds.size.x);
                ground += Vector3.down * (s.Size.y * 0.2f);
                break;
        }

        rocks.AddTextured(model, Place(ground, turn, size));
    }

    static void AddSpot(Pile pile, Shapes shapes, Spot s, int index)
    {
        var rng = new System.Random(index * 7919 + 11);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var ground = new Vector3(s.At.x, MojaveHeight(s.At.x, s.At.y), s.At.y);
        var turn = Quaternion.Euler(0f, s.Yaw, 0f);
        var one = Vector3.one;
        void Rosette(Vector3 centre, float reach, int spikes)
        {
            for (var i = 0; i < spikes; i++)
                pile.Add(shapes.Spike, Place(centre, Quaternion.Euler(R(-75f, 95f), i * 360f / spikes * 2.4f, 0f), new Vector3(reach * 0.13f, reach, reach * 0.05f)), 4);
        }

        switch (s.Kind)
        {
            case Kind.Creosote:
                pile.Add(shapes.Bushes[index % shapes.Bushes.Length], Place(ground, turn, s.Size), 3);
                break;
            case Kind.FarCreosote:
                pile.Add(shapes.Tiny, Place(ground, turn, s.Size), 3);
                break;
            case Kind.Juniper:
                pile.Add(shapes.Tiny, Place(ground, turn, s.Size), 8);
                break;
            case Kind.Joshua:
            {
                var trunk = s.Size.y * 0.5f;
                pile.Add(shapes.Stem, Place(ground + Vector3.down * 0.05f, turn * Quaternion.Euler(4f, 0f, 0f), new Vector3(0.42f, trunk + 0.1f, 0.42f)), 5);
                var fork = ground + turn * Quaternion.Euler(4f, 0f, 0f) * Vector3.up * trunk * 0.97f;
                for (var i = 0; i < 5; i++)
                {
                    var arm = turn * Quaternion.Euler(0f, i * 72f + R(-15f, 15f), 0f) * Quaternion.Euler(i == 0 ? 8f : R(34f, 58f), 0f, 0f);
                    var length = s.Size.y * R(0.26f, 0.4f);
                    pile.Add(shapes.Stem, Place(fork - arm * Vector3.up * 0.08f, arm, new Vector3(0.28f, length, 0.28f)), 5);
                    Rosette(fork + arm * Vector3.up * length, 0.5f, 22);
                }

                break;
            }
            case Kind.Yucca:
                pile.Add(shapes.Stem, Place(ground, turn, new Vector3(0.26f, s.Size.y * 0.55f, 0.26f)), 5);
                Rosette(ground + Vector3.up * s.Size.y * 0.55f, s.Size.x * 0.6f, 30);
                break;
            case Kind.Cholla:
                pile.Add(shapes.Stem, Place(ground, turn, new Vector3(0.16f, s.Size.y * 0.5f, 0.16f)), 5);
                for (var i = 0; i < 9; i++)
                {
                    var arm = turn * Quaternion.Euler(0f, i * 40f, 0f) * Quaternion.Euler(R(15f, 60f), 0f, 0f);
                    pile.Add(shapes.Small, Place(ground + Vector3.up * s.Size.y * R(0.3f, 0.5f), arm, new Vector3(0.13f, s.Size.y * R(0.4f, 0.55f), 0.13f)), 6);
                }

                break;
            case Kind.Barrel:
                pile.Add(shapes.Barrel, Place(ground, turn, s.Size), 7);
                break;
            case Kind.Grass:
                for (var i = 0; i < 12; i++)
                    pile.Add(shapes.Spike, Place(ground, turn * Quaternion.Euler(0f, i * 30f, 0f) * Quaternion.Euler(R(6f, 34f), 0f, 0f), new Vector3(0.03f, s.Size.y * R(0.7f, 1.1f), 0.012f)), 9);
                break;
            case Kind.Verbena:
                pile.Add(shapes.Small, Place(ground, turn, s.Size), 12);
                break;
            default:
                pile.Add(shapes.Tiny, Place(ground, turn, new Vector3(s.Size.x, s.Size.y * 0.5f, s.Size.z)), 4);
                for (var i = 0; i < 3; i++)
                    pile.Add(shapes.Tiny, Place(ground + turn * Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(s.Size.x * 0.22f, s.Size.y * R(0.45f, 0.7f), 0f), turn, one * 0.055f), s.Kind == Kind.DesertLily ? 11 : 10);
                break;
        }
    }

    /// <summary>The stone slab around the glowing rock, 2.5 cm lower, so the bottle's spot stays as it is.</summary>
    static Mesh SlabMesh()
    {
        const float top = 0.935f;
        const int around = 72;
        var rings = new[] { (0.82f, 0f), (0.88f, 0.16f), (0.85f, 0.2f), (0.95f, 0.4f), (0.96f, 0.6f), (0.91f, 0.64f), (1f, 0.74f), (1f, 0.88f), (0.97f, top - 0.012f), (0.93f, top) };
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
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                // A rounded rectangle 1.7 m by 0.75 m with a broken edge.
                var box = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 4f) + Mathf.Pow(Mathf.Abs(s), 4f), 0.25f);
                var edge = reach * box * (1f + 0.16f * (Mathf.PerlinNoise(c * 2.3f + 4f, s * 2.3f + y * 2.5f + 4f) - 0.5f));
                var outer = new Vector3(c * edge * 0.85f, y, k_SocketBase.z + 0.06f + s * edge * 0.375f);
                verts.Add(Vector3.Lerp(outer, new Vector3(c * 0.168f, y, k_SocketBase.z + s * 0.14f), toRock));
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
        // The stone photo from above on the top, from the side on the edges (about 0.9 m per tile).
        var normals = mesh.normals;
        mesh.SetUVs(0, verts.Select((v, i) =>
        {
            var up = Mathf.Clamp01(normals[i].y);
            return new Vector2(v.x + v.z * Mathf.Abs(normals[i].x), Mathf.Lerp(v.y, v.z, up)) / 0.9f;
        }).ToList());
        mesh.RecalculateTangents();
        return mesh;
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
    static Texture2D MojaveTexture(string name, bool normal = false, bool colour = true, int size = 1024, bool clamp = false, bool cutOut = false)
    {
        var path = $"{k_Textures}/Mojave/{name}.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = colour && !normal;
        importer.mipmapEnabled = true;
        importer.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        importer.maxTextureSize = size;
        // A cut-out keeps the same share of the plant in every mipmap, so far plants do not thin away.
        importer.alphaIsTransparency = cutOut;
        importer.mipMapsPreserveCoverage = cutOut;
        importer.alphaTestReferenceValue = 0.5f;
        var android = importer.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.maxTextureSize = size;
        android.format = TextureImporterFormat.ASTC_6x6;
        importer.SetPlatformTextureSettings(android);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material DesertMaterial(string name, int group, Texture map, Texture groundLight = null, Color? emission = null, Texture normals = null, Texture detail = null)
    {
        var m = new Material(Shader.Find("Perfume/Desert"));
        m.SetTexture(s_BaseMap, map);
        if (normals != null)
        {
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_UseNormalMap", 1f);
            m.SetTexture("_BumpMap", normals);
        }

        if (detail != null)
            m.SetTexture("_DetailMap", detail);
        m.SetFloat("_Group", group);
        if (groundLight != null)
        {
            m.EnableKeyword("_GROUND");
            m.SetFloat("_Ground", 1f);
            m.SetTexture("_LightMap", groundLight);
            m.SetVector("_LightArea", new Vector4(s_BakedCentre.x, s_BakedCentre.y, k_BakedSize, 0f));
        }

        if (emission.HasValue)
            m.SetColor("_EmissionColor", emission.Value);
        return SaveAsset(m, $"{k_Materials}/{name}.mat");
    }

    /// <summary>The photographed skies, made by Tools/Blender/build_mojave_sky.py from Poly Haven's klippad_sunrise_1, goegap, rogland_sunset.</summary>
    const float k_MiddaySkyTurn = 42f;

    /// <summary>One tone's sky photo as a small cubemap for the bottle's reflections; the ground half is a dim warm grey.</summary>
    static Cubemap SkyCube(string tone, float turn)
    {
        const int size = 64;
        var strip = new Texture2D(2, 2);
        strip.LoadImage(File.ReadAllBytes($"{k_Textures}/Sky/T_Sky_Mojave_{tone}.jpg"));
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
                var sky = strip.GetPixelBilinear(0.5f + Mathf.Atan2(d.x, d.z) / (2f * Mathf.PI) - turn / 360f, Mathf.Clamp01((up + 8f) / 98f));
                pixels[i] = Color.Lerp(new Color(0.3f, 0.27f, 0.25f), sky, Mathf.InverseLerp(-4f, 1f, up));
            }

            cube.SetPixels(pixels, face);
        }

        Object.DestroyImmediate(strip);
        cube.Apply(true);
        return SaveAsset(cube, $"{k_Textures}/C_Sky_{tone}.asset");
    }

    static Material PhotoSky()
    {
        Texture2D Strip(string tone)
        {
            var path = $"{k_Textures}/Sky/T_Sky_Mojave_{tone}.jpg";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = true;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.npotScale = TextureImporterNPOTScale.None;
            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 2048;
            android.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        var m = new Material(Shader.Find("Perfume/Sky Photo"));
        m.SetTexture("_SkyDawn", Strip("Dawn"));
        m.SetTexture("_SkyMidday", Strip("Midday"));
        m.SetTexture("_SkySunset", Strip("Sunset"));
        m.SetVector("_Exposure", new Vector4(1f, 0.86f, 0.92f, 0f));
        // The midday photo was aligned to a sun at yaw 200; the look target moved that sun to 242.
        m.SetVector("_Turn", new Vector4(0f, k_MiddaySkyTurn, 0f, 0f));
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
        Physics.SyncTransforms();
        CheckLandTurn(land);

        // The granite rock face behind the visitor stays from Phase 2; plants and stones come from blender-flora.
        var rockModels = new Rocks();
        var faces = MojaveLayout().Where(s => s.Kind == Kind.Face).ToList();
        var faceQuarters = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        for (var i = 0; i < faces.Count; i++)
            AddRock(faceQuarters[Quarter(faces[i].At)], rockModels, faces[i], i, land);
        var plantQuarters = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        var stoneQuarters = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        var flora = ScatterFlora(land, plantQuarters, stoneQuarters, faces.Select(f => (f.At, f.Size.x * 0.6f + 1f)).ToList());
        // The naseberry's motes rise among the plants within its reach; the rig picks them by the profile's radius.
        Set(rig, "m_RevivePlants", plantQuarters.SelectMany(p => p.PlantsWithin(12f))
            .Select(p => new Vector4((float)System.Math.Round(p.x, 3), (float)System.Math.Round(p.y, 3), (float)System.Math.Round(p.z, 3), (float)System.Math.Round(p.w, 3)))
            .OrderBy(p => p.x * p.x + p.z * p.z).ToArray());

        var sides = new[] { "Front", "Right", "Behind", "Left" };
        var plants = Enumerable.Range(0, 4).Where(i => !plantQuarters[i].IsEmpty).Select(i => ($"Plants {sides[i]}", plantQuarters[i].ToMesh($"Mojave_Plants_{i}"))).ToList();
        var stones = Enumerable.Range(0, 4).Where(i => !stoneQuarters[i].IsEmpty).Select(i => ($"Stones {sides[i]}", stoneQuarters[i].ToMesh($"Mojave_Stones_{i}"))).ToList();
        var rockMeshes = Enumerable.Range(0, 4).Where(i => !faceQuarters[i].IsEmpty).Select(i => ($"Rock Face {sides[i]}", faceQuarters[i].ToMesh($"Mojave_Rocks_{i}"))).ToList();

        var slabMesh = SlabMesh();
        slabMesh.name = "Mojave_Slab";
        var still = Enumerable.Range(0, 3).Select(StillLifeMesh).ToArray();

        foreach (var (_, mesh) in plants.Concat(stones).Concat(rockMeshes))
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
        BakeIntoUV3(ring, suns, 6f);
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
        foreach (var (name, mesh) in rockMeshes)
            Part(name, props, SaveMesh(mesh), rockMaterial, Vector3.zero, isStatic: false);
        var slabMaterial = DesertMaterial("M_Mojave_Slab", GroupWorld, MojaveTexture("T_Mojave_Slab_Diffuse"), normals: MojaveTexture("T_Mojave_Slab_Normal", normal: true));
        Part("Slab", props, SaveMesh(slabMesh), slabMaterial, Vector3.zero, isStatic: false).AddComponent<MeshCollider>().sharedMesh = slabMesh;
        // The stone photo is laid on by world position, 40 cm a tile: sharp at 35 cm, no stretched sides and no seam.
        slabMaterial.SetFloat("_WorldTile", 0.4f);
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
