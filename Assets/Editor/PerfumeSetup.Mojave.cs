using System.Collections.Generic;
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
        readonly List<int> m_Triangles = new List<int>();

        public void Add(Mesh shape, Matrix4x4 place, int colour)
        {
            var start = m_Vertices.Count;
            var turn = place.inverse.transpose;
            m_Vertices.AddRange(shape.vertices.Select(v => place.MultiplyPoint3x4(v)));
            m_Normals.AddRange(shape.normals.Select(n => turn.MultiplyVector(n).normalized));
            m_Uvs.AddRange(Enumerable.Repeat(PaletteUv(colour), shape.vertexCount));
            m_Triangles.AddRange(shape.triangles.Select(t => t + start));
        }

        /// <summary>One submesh of a model, in one palette colour.</summary>
        public void AddPart(Mesh shape, int sub, Matrix4x4 place, int colour)
        {
            var triangles = shape.GetTriangles(sub);
            var vertices = shape.vertices;
            var normals = shape.normals;
            var turn = place.inverse.transpose;
            var index = new Dictionary<int, int>();
            foreach (var v in triangles.Distinct())
            {
                index[v] = m_Vertices.Count;
                m_Vertices.Add(place.MultiplyPoint3x4(vertices[v]));
                m_Normals.Add(turn.MultiplyVector(normals[v]).normalized);
                m_Uvs.Add(PaletteUv(colour));
            }

            m_Triangles.AddRange(triangles.Select(t => index[t]));
        }

        /// <summary>A textured model with its own UVs and tangents (for the normal map).</summary>
        public void AddTextured(Mesh shape, Matrix4x4 place)
        {
            var start = m_Vertices.Count;
            var turn = place.inverse.transpose;
            var mirror = place.determinant < 0f ? -1f : 1f;
            m_Vertices.AddRange(shape.vertices.Select(v => place.MultiplyPoint3x4(v)));
            m_Normals.AddRange(shape.normals.Select(n => turn.MultiplyVector(n).normalized));
            m_Uvs.AddRange(shape.uv);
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

    static void AddRock(Pile rocks, Rocks models, Spot s, int index)
    {
        var ground = new Vector3(s.At.x, MojaveHeight(s.At.x, s.At.y), s.At.y);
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

    // The still life's colours: one per material slot of the ingredient models (4 x 4 palette).
    static readonly string[] s_StillPalette =
    {
        "#7A6248", "#5B4A36", "#7A5A3C", "#A8642C", // ambrette pod, stem and scar, naseberry skin, naseberry flesh
        "#E8D2A8", "#121110", "#F3EEE4", "#E2B9B9", // naseberry centre, seed, magnolia petal, magnolia blush
        "#55613F", "#B8925A", "#6B4C9A", "#6E4B34", // leaf, cone and stamen, violet petal, bark
        "#C49A6C", "#B98A5E", "#9C8460", "#DCE6EE", // cut wood, sandalwood, vetiver root, dew
    };

    static int StillColour(string slot) => slot switch
    {
        "Ambrette_Pod" => 0,
        "Ambrette_Stem" or "Nesberry_Scar" => 1,
        "Nesberry_Skin" => 2,
        "Nesberry_Flesh" => 3,
        "Nesberry_Centre" => 4,
        "Nesberry_Seed" => 5,
        "Magnolia_Petal" => 6,
        "Magnolia_Blush" => 7,
        "Magnolia_Leaf" or "Violet_Leaf" or "Violet_Stem" => 8,
        "Magnolia_Cone" or "Magnolia_Stamen" or "Violet_Throat" or "Violet_Thread" => 9,
        "Violet_Petal" => 10,
        "Magnolia_Branch" or "Cedar_Bark" => 11,
        "Cedar_End" or "Cedar_Side" or "Sandal_End" => 12,
        "Sandal_Wood" => 13,
        _ => throw new System.ArgumentException($"No still-life colour for the material slot '{slot}'."),
    };

    /// <summary>An ingredient model (or one part of it), each material slot in its palette colour.</summary>
    static void AddModel(Pile pile, string path, Matrix4x4 place, string part = null)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (part != null && filter.name != part)
                continue;
            var slots = filter.GetComponent<MeshRenderer>().sharedMaterials;
            // As the model stands when dropped into a scene: with the import's own turn and scale.
            var model = filter.transform.localToWorldMatrix;
            for (var sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                pile.AddPart(filter.sharedMesh, sub, place * model, StillColour(slots[sub].name.Split('.')[0]));
            var size = Vector3.Scale(filter.sharedMesh.bounds.size, filter.transform.lossyScale);
            Debug.Log($"[Perfume] still life {System.IO.Path.GetFileNameWithoutExtension(path)}/{filter.name}: {size.x:0.000} x {size.y:0.000} x {size.z:0.000} m before scaling");
        }
    }

    /// <summary>
    /// What lies on the slab during one tone, at real size: the notes of the perfume at that time of day.
    /// Dawn: ambrette pods, two halved naseberries, dew. Midday: an open magnolia, a piece of sandalwood, violets.
    /// Sunset: a cedar branch and wood, vetiver roots (the glowing musk dish is added on its own).
    /// </summary>
    static void AddStillLife(Pile pile, Shapes shapes, int tone)
    {
        var rng = new System.Random(77 + tone);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        // On the slab, left and right of the bottle, in easy view and clear of the line from eye to bottle.
        Vector3 At(float x, float z, float lift = 0f) => new Vector3(x, 0.937f + lift, k_SocketBase.z + z);
        Matrix4x4 Put(Vector3 at, float yaw, float scale, float roll = 0f, float pitch = 0f) => Matrix4x4.TRS(at, Quaternion.Euler(pitch, yaw, roll), Vector3.one * scale);
        var ingredients = k_ModelIngredients;
        switch (tone)
        {
            case 0:
                AddModel(pile, $"{k_ModelWorld}/World_AmbrettePods.fbx", Put(At(-0.55f, -0.06f, 0.04f), 12f, 0.62f, -90f));
                AddModel(pile, $"{ingredients}/Ingredient_Nesberry.fbx", Put(At(0.27f, -0.02f), -20f, 1f), "Nesberry_Half");
                AddModel(pile, $"{ingredients}/Ingredient_Nesberry.fbx", Put(At(0.4f, -0.09f), 145f, 0.95f), "Nesberry_Half");
                AddModel(pile, $"{ingredients}/Ingredient_Nesberry.fbx", Put(At(0.48f, 0.06f), 60f, 1f), "Nesberry_Whole");
                for (var i = 0; i < 14; i++)
                {
                    var size = R(0.005f, 0.011f);
                    // The right-hand berries stay behind the test paper's rest (x 0.3, z -0.19).
                    pile.Add(shapes.Round, Place(At(i < 7 ? R(-0.5f, -0.2f) : R(0.2f, 0.52f), i < 7 ? R(-0.16f, 0.12f) : R(-0.1f, 0.12f), -0.001f), Quaternion.identity, new Vector3(size, size * 0.55f, size)), 15);
                }

                break;
            case 1:
                AddModel(pile, $"{ingredients}/Ingredient_Magnolia.fbx", Put(At(-0.38f, -0.06f), 30f, 1.3f));
                AddModel(pile, $"{k_ModelWorld}/World_SandalwoodLog.fbx", Put(At(0.33f, 0.07f), -12f, 0.25f));
                AddModel(pile, $"{k_ModelWorld}/World_VioletCluster.fbx", Put(At(0.43f, -0.11f), 70f, 1.2f));
                AddModel(pile, $"{k_ModelWorld}/World_VioletCluster.fbx", Put(At(-0.2f, 0.1f), -40f, 1f));
                break;
            default:
                AddModel(pile, $"{ingredients}/Ingredient_Cedar.fbx", Put(At(-0.3f, 0.08f), 25f, 1f));
                // A cedar branch: a twig with small sprays of scale leaves.
                pile.Add(shapes.Stem, Place(At(-0.56f, -0.1f, 0.012f), Quaternion.Euler(0f, -14f, -90f), new Vector3(0.016f, 0.3f, 0.016f)), 11);
                for (var i = 0; i < 26; i++)
                {
                    var along = R(0.02f, 0.29f);
                    var side = (i % 2 == 0 ? 1f : -1f) * R(0.012f, 0.04f);
                    pile.Add(shapes.Small, Place(At(-0.56f + along * Mathf.Cos(14f * Mathf.Deg2Rad), -0.1f + along * Mathf.Sin(14f * Mathf.Deg2Rad) + side, 0.008f), Quaternion.Euler(R(-10f, 10f), R(0f, 360f), 0f), new Vector3(R(0.03f, 0.05f), 0.01f, R(0.008f, 0.014f))), 8);
                }
                // Vetiver roots: a loose bundle of thin, pale roots.
                for (var i = 0; i < 18; i++)
                    pile.Add(shapes.Stem, Place(At(0.43f + R(-0.02f, 0.02f), -0.08f + R(-0.025f, 0.025f), 0.006f), Quaternion.Euler(R(-12f, 12f), R(-25f, 25f), 90f + R(-8f, 8f)), new Vector3(0.0045f, R(0.13f, 0.2f), 0.0045f)), 14);
                break;
        }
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
        m.SetVector("_Exposure", new Vector4(1f, 1f, 1f, 0f));
        m.SetFloat("_Group", GroupWorld);
        return SaveAsset(m, $"{k_Materials}/M_Sky_Mojave_Photo.mat");
    }

    static void PopulateMojave(WorldRig rig, Transform[] groups)
    {
        var root = rig.transform;
        root.Find("Sky").GetComponent<MeshRenderer>().sharedMaterial = PhotoSky();
        var suns = SunDirections(AssetDatabase.LoadAssetAtPath<PerfumeProfile>(MojaveProfilePath).worldLayers);
        var palette = SaveTexture("T_Mojave_Palette", 64, (u, v) => Hex(s_Palette[(int)(v * 4f) * 4 + (int)(u * 4f)]));
        var stillPalette = SaveTexture("T_Mojave_StillPalette", 64, (u, v) => Hex(s_StillPalette[(int)(v * 4f) * 4 + (int)(u * 4f)]));
        var props = new GameObject("Landscape").transform;
        props.SetParent(root, false);

        // The plants and rocks in four quarters, so only what lies ahead of the visitor is drawn.
        var shapes = new Shapes();
        var rockModels = new Rocks();
        var layout = MojaveLayout();
        var quarters = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        var rockQuarters = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        var cardQuarters = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        // The plants shown as photo cards still cast their shadows while baking, through their simple shapes.
        var shadowShapes = new Pile();
        for (var i = 0; i < layout.Count; i++)
        {
            var quarter = (Mathf.RoundToInt(Mathf.Atan2(layout[i].At.x, layout[i].At.y) / (0.5f * Mathf.PI)) + 4) % 4;
            if (layout[i].Kind is Kind.Face or Kind.Boulder or Kind.Cobble)
                AddRock(rockQuarters[quarter], rockModels, layout[i], i);
            else if (HasCard(layout[i].Kind))
            {
                AddPlantCard(cardQuarters[quarter], layout[i], i);
                AddSpot(shadowShapes, shapes, layout[i], i);
            }
            else
                AddSpot(quarters[quarter], shapes, layout[i], i);
        }

        var meshes = new List<(string name, Mesh mesh)>();
        var rockMeshes = new List<(string name, Mesh mesh)>();
        var cardMeshes = new List<(string name, Mesh mesh)>();
        for (var i = 0; i < 4; i++)
        {
            var side = new[] { "Front", "Right", "Behind", "Left" }[i];
            meshes.Add(($"Plants {side}", quarters[i].ToMesh($"Mojave_Landscape_{i}")));
            rockMeshes.Add(($"Rocks {side}", rockQuarters[i].ToMesh($"Mojave_Rocks_{i}")));
            if (!cardQuarters[i].IsEmpty)
                cardMeshes.Add(($"Plant Photos {side}", cardQuarters[i].ToMesh($"Mojave_PlantCards_{i}")));
        }

        var slabMesh = SlabMesh();
        slabMesh.name = "Mojave_Slab";
        var mountains = MojaveMountains();
        var ground = MojaveGround();
        var still = Enumerable.Range(0, 3).Select(tone =>
        {
            var pile = new Pile();
            AddStillLife(pile, shapes, tone);
            return pile.ToMesh($"Mojave_StillLife_{tone}");
        }).ToArray();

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

        foreach (var (_, mesh) in meshes.Concat(rockMeshes))
            Blocker(mesh);
        Blocker(slabMesh);
        Blocker(shadowShapes.ToMesh("Mojave_PlantShadows"));
        var land = Blocker(ground);
        var range = Blocker(mountains);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        BakeIntoVertices(mountains, Matrix4x4.identity, suns, 120f);
        range.enabled = false;
        // At dawn the sun has only reached the mountain tops.
        var heights = mountains.vertices;
        mountains.colors = mountains.colors.Select((c, i) => new Color(c.r * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(38f, 80f, heights[i].y)), c.g, c.b, c.a)).ToArray();
        foreach (var (_, mesh) in meshes.Concat(rockMeshes))
            BakeIntoVertices(mesh, Matrix4x4.identity, suns, 1.5f);
        BakeIntoVertices(slabMesh, Matrix4x4.identity, suns, 1.5f);
        foreach (var (_, mesh) in cardMeshes)
            mesh.colors = Enumerable.Repeat(new Color(1f, 1f, 1f, 0.9f), mesh.vertexCount).ToArray();
        var groundLight = BakeGround("T_Mojave_GroundLight", land, s_BakedCentre, k_BakedSize, 1024, suns);
        foreach (var mesh in still)
        {
            var own = Blocker(mesh);
            BakeIntoVertices(mesh, Matrix4x4.identity, suns, 0.15f);
            own.enabled = false;
        }

        Object.DestroyImmediate(blockers.gameObject);
        Note("Mojave light", "set", $"dawn, midday and sunset baked in {watch.Elapsed.TotalSeconds:0} s");

        var world = DesertMaterial("M_Mojave_Landscape", GroupWorld, palette);
        ground = SaveMesh(ground);
        var floor = Part("Ground", root, ground, DesertMaterial("M_Mojave_Ground", GroupWorld, null, groundLight, detail: MojaveTexture("T_Mojave_GroundDetail", colour: false)), Vector3.zero, isStatic: false);
        floor.AddComponent<MeshCollider>().sharedMesh = ground;
        Part("Mountains", props, SaveMesh(mountains), world, Vector3.zero, isStatic: false);
        foreach (var (name, mesh) in meshes)
            Part(name, props, SaveMesh(mesh), world, Vector3.zero, isStatic: false);
        var rockMaterial = DesertMaterial("M_Mojave_Rocks", GroupWorld, MojaveTexture("T_Mojave_Rocks_Diffuse", size: 2048, clamp: true),
            normals: MojaveTexture("T_Mojave_Rocks_Normal", normal: true, size: 2048, clamp: true));
        foreach (var (name, mesh) in rockMeshes)
            Part(name, props, SaveMesh(mesh), rockMaterial, Vector3.zero, isStatic: false);
        var plantMaterial = DesertMaterial("M_Mojave_PlantPhotos", GroupWorld, MojaveTexture("T_Mojave_Plants", size: 2048, clamp: true, cutOut: true));
        plantMaterial.EnableKeyword("_ALPHATEST");
        plantMaterial.SetFloat("_AlphaTest", 1f);
        plantMaterial.SetFloat("_AlphaToMask", 1f);
        plantMaterial.SetFloat("_Cull", 0f);
        plantMaterial.EnableKeyword("_WIND");
        plantMaterial.SetFloat("_UseWind", 1f);
        EditorUtility.SetDirty(plantMaterial);
        foreach (var (name, mesh) in cardMeshes)
            Part(name, props, SaveMesh(mesh), plantMaterial, Vector3.zero, isStatic: false);
        var slabMaterial = DesertMaterial("M_Mojave_Slab", GroupWorld, MojaveTexture("T_Mojave_Slab_Diffuse"), normals: MojaveTexture("T_Mojave_Slab_Normal", normal: true));
        Part("Slab", props, SaveMesh(slabMesh), slabMaterial, Vector3.zero, isStatic: false).AddComponent<MeshCollider>().sharedMesh = slabMesh;

        for (var tone = 0; tone < 3; tone++)
        {
            // Petals and leaves are single sheets: draw both sides.
            var material = DesertMaterial($"M_Mojave_StillLife_{tone}", GroupOnlyTop + tone, stillPalette);
            material.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(material);
            Part("Still Life", groups[tone], SaveMesh(still[tone]), material, Vector3.zero, isStatic: false);
        }

        // Musk: a small dish with a warm glow, at sunset only.
        var glow = DesertMaterial("M_Mojave_DishGlow", GroupOnlyTop + 2, palette, emission: new Color(1.5f, 0.75f, 0.25f));
        var dish = new Pile();
        dish.Add(Lathe("Dish", new[] { new Vector2(0f, 0.006f), new Vector2(0.032f, 0.008f), new Vector2(0.045f, 0.028f) }, 24, false, outward: false, facesUp: true), Matrix4x4.Translate(new Vector3(0.27f, 0.937f, k_SocketBase.z - 0.02f)), 11);
        var dishMesh = dish.ToMesh("Mojave_Dish");
        dishMesh.colors = Enumerable.Repeat(Color.white, dishMesh.vertexCount).ToArray();
        Part("Musk Dish", groups[2], SaveMesh(dishMesh), glow, Vector3.zero, isStatic: false);

        Note("Mojave world", "set", $"{layout.Count} places: " + string.Join(", ", layout.GroupBy(s => s.Kind).Select(g => $"{g.Count()} {g.Key}")));
    }
}
