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
/// mountains, granite boulders behind the visitor, and plants spaced far apart. The land, plants and stones come from
/// PerfumeSetup.MojaveLand.cs; the light is baked (PerfumeSetup.Bake.cs).
/// </summary>
public static partial class PerfumeSetup
{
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

    // ------------------------------------------------------------------ The boulders behind the visitor

    // Low granite boulders (Phase 5.3, chosen by Ughurlu instead of a stacked rock wall): where each group stands, and how
    // far it reaches. Tools/Blender/build_mojave_granite.py gives the same places in its own frame.
    static readonly (string mesh, Vector2 at, float reach)[] s_Granite =
    {
        ("Granite_Low_Right", new Vector2(-6.4f, -9.2f), 2.6f), ("Granite_Low_Back", new Vector2(-0.6f, -16.5f), 1.8f),
    };

    /// <summary>One group of granite boulders, set on the ground at its centre.</summary>
    static void AddGranite(Pile rocks, string mesh, Vector2 at, Collider land)
    {
        var filter = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/Mojave/Granite_Low.fbx").GetComponentsInChildren<MeshFilter>(true).First(f => f.sharedMesh.name == mesh);
        rocks.AddTextured(filter.sharedMesh, Matrix4x4.Translate(new Vector3(at.x, GroundAt(land, at.x, at.y) - 0.05f, at.y)) * filter.transform.localToWorldMatrix);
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
        // Pebbles: too small for light of their own, each takes one value (BakePebbles).
        public readonly List<(int start, int count)> pebbles = new List<(int, int)>();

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

        public void AddPebble(Mesh shape, Matrix4x4 place)
        {
            pebbles.Add((m_Vertices.Count, shape.vertexCount));
            AddTextured(shape, place);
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

    // How wide the slab stands on the ground, as a share of its widest outline.
    const float k_SlabFoot = 1.05f;
    const int k_SlabAround = 192;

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
    /// ground, and its sides are broken into beds and blocks (Phase 5.2; ledges at the ends and behind, Phase 6.5). Only to look at: a
    /// solid slab knocks the held bottle over while the visitor sprays the strip. <see cref="AddStoneSolid"/> makes it solid for the rest.
    /// </summary>
    static Mesh SlabMesh()
    {
        const float top = 0.935f;
        const int around = k_SlabAround;
        var edge = Enumerable.Range(0, 12).Select(i => (1f, 0.74f + 0.014f * i)).Append((0.97f, top - 0.012f)).Append((0.93f, top));
        // Close enough together for the ledges to have edges.
        var side = Enumerable.Range(0, 52).Select(i => i / 52f * 0.79f - 0.05f).Select(y => (Mathf.Lerp(k_SlabFoot, 1f, Mathf.Clamp01(y / 0.7f)), y)).ToArray();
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
        // The foot runs on smoothly where it goes into the sand: blocks of its own there stood out like loose flaps.
        deep *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.74f, 0.58f, y));
        // The side towards the visitor keeps its soft shape; round the ends and behind it breaks into ledges.
        deep = Mathf.Lerp(deep, SlabLedges(a, y), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.6f, -0.2f, s)));
        return deep * Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.2f, y)));
    }

    /// <summary>
    /// Broken sandstone (Phase 6.5), as a share of the outline: beds of uneven height, each split into blocks that have
    /// broken off to their own depth, up to 15 cm, with a groove along each bed. The top 1 cm stays whole.
    /// </summary>
    static float SlabLedges(float a, float y)
    {
        float c = Mathf.Cos(a), s = Mathf.Sin(a), around = Mathf.Repeat(a / (2f * Mathf.PI), 1f);
        float Dice(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f + 4.1f) * 43758.5453f, 1f);
        var beds = new[] { 0.1f, 0.21f, 0.35f, 0.46f, 0.6f, 0.7f, 0.81f };
        var groove = 0f;
        var metres = Depth(0);
        for (var i = 0; i < beds.Length; i++)
        {
            var plane = beds[i] + 0.05f * (Mathf.PerlinNoise(c * 1.6f + 13f + 7f * i, s * 1.6f + 13f) - 0.5f) + 0.015f * (Mathf.PerlinNoise(c * 9f + 5f * i, s * 9f + 40f) - 0.5f);
            // One bed runs into the next over 9 cm, and one block into the next over half its width: a sudden step
            // between two neighbouring points tore into dark slots.
            metres = Mathf.Lerp(metres, Depth(i + 1), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(plane - 0.045f, plane + 0.045f, y)));
            groove = Mathf.Max(groove, Mathf.Exp(-Mathf.Pow((y - plane) / 0.012f, 2f)));
        }

        // Blocks 25 to 50 cm wide, their joints out of line from bed to bed.
        float Depth(int bed)
        {
            var blocks = 10 + Mathf.FloorToInt(8f * Dice(bed + 60f));
            var at = around * blocks + Dice(bed + 20f) + 0.35f * (Mathf.PerlinNoise(c * 3f + 60f, s * 3f + bed) - 0.5f);
            float Broken(int block) => Mathf.Pow(Dice(bed * 31f + (block % blocks + blocks) % blocks), 1.4f);
            var block = Mathf.FloorToInt(at);
            return 0.145f * Mathf.Lerp(Broken(block), Broken(block + 1), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, at - block)));
        }

        metres += 0.012f * groove + 0.022f * (Mathf.PerlinNoise(c * 7f + 71f, s * 7f + y * 7f + 71f) - 0.3f) + 0.012f * (Mathf.PerlinNoise(c * 19f + 91f, s * 19f + y * 19f + 91f) - 0.5f);
        // Under the rim the ledges are shallower, so the top never hangs far over.
        metres *= Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(0.7f, 0.86f, y)) * Mathf.InverseLerp(0.925f, 0.9f, y);
        // The lowest bed runs into the sand without gaps.
        metres *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.17f, y));
        return metres / new Vector2(c * 0.85f, s * 0.375f).magnitude;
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

    static readonly Color s_MuskGlow = new Color(1.25f, 0.68f, 0.3f);

    /// <summary>
    /// What lies on the slab during one tone, at real size, on a basalt tray right of the bottle (the same tray and
    /// places in every tone; layout by blender-product in stilllife_layout.json). Dawn: ambrette pods, two halved
    /// naseberries. Midday: an open magnolia, split sandalwood, violets. Sunset: vetiver roots, a cedar branch, the musk
    /// dish. Each item's run of vertices is noted, so it can become its own object after the bake.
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
            void Add(string model)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_StillLife}/{model}");
                var firstVertex = pile.VertexCount;
                var firstIndex = pile.IndexCount;
                // As the model stands when dropped into a scene: with the import's own turn and scale.
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                    pile.AddTextured(filter.sharedMesh, place * filter.transform.localToWorldMatrix);
                // The ingredients are cut out again after baking: remember where each lies in the mesh.
                s_StillLifeParts[model] = new StillLifePart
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
                Add(k_MagnoliaStemModel);
                Add(k_MagnoliaOpenModel);
                continue;
            }

            Add(item.model);
        }

        return pile.ToMesh($"Mojave_StillLife_{tone}");
    }

    // ------------------------------------------------------------------ Building and baking

    /// <summary>A texture made by Tools/Blender/slim_polyhaven_rocks.py, imported for the Quest.</summary>
    static Texture2D MojaveTexture(string name, bool normal = false, bool colour = true, int size = 1024, bool clamp = false, bool cutOut = false,
        TextureImporterFormat format = TextureImporterFormat.ASTC_6x6, int aniso = 1) =>
        WorldTexture($"{k_Textures}/Mojave/{name}.png", normal, colour, size, clamp, cutOut, format, aniso);

    /// <summary>A world's picture with the import settings the Quest needs; the picture must have an alpha channel if <paramref name="cutOut"/>.</summary>
    static Texture2D WorldTexture(string path, bool normal = false, bool colour = true, int size = 1024, bool clamp = false, bool cutOut = false,
        TextureImporterFormat format = TextureImporterFormat.ASTC_6x6, int aniso = 1)
    {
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

    /// <summary>Phase 6.7: makes the slab and the tray of a built Mojave world solid for the cap and for held things.</summary>
    [MenuItem(k_Menu + "5g Solid Stone for Cap and Items (Mojave Ghost)", priority = 58)]
    public static void MakeStoneSolid()
    {
        var scene = OpenScene(MojaveWorldPath);
        AddStoneSolid(Object.FindFirstObjectByType<WorldRig>().transform.Find("Landscape"));
        SaveScene(scene);
        Summary("Solid stone");
    }

    /// <summary>
    /// The shape of the slab and the tray that the cap lands on and held things stay on top of (<see cref="StaysOnTop"/>).
    /// It pushes nothing else, least of all the held bottle, and gaze does not see it. Safe to run again.
    /// </summary>
    static void AddStoneSolid(Transform props)
    {
        const string name = "Stone Solid";
        if (props.Find(name) is Transform old)
            Object.DestroyImmediate(old.gameObject);
        var solid = new GameObject(name) { layer = StaysOnTop.SolidLayer };
        solid.transform.SetParent(props, false);

        const int around = 48;
        var points = new List<Vector3>();
        var tris = new List<int>();
        for (var i = 0; i < around; i++)
        {
            var at = SlabEdge(2f * Mathf.PI * i / around, 0.97f, 0.935f);
            points.Add(new Vector3(at.x, 0.935f, at.y));
            points.Add(new Vector3(at.x, 0.4f, at.y));
            int a = i * 2, b = (i + 1) % around * 2;
            tris.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 });
            if (i > 1)
                tris.AddRange(new[] { 0, a, a - 2, 1, a - 1, a + 1 });
        }

        var mesh = new Mesh { name = "Mojave_Slab_Solid" };
        mesh.SetVertices(points);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        var slab = solid.AddComponent<MeshCollider>();
        slab.convex = true;
        slab.sharedMesh = SaveMesh(mesh);

        var layout = JsonUtility.FromJson<StillLifeLayout>(File.ReadAllText($"{k_StillLife}/stilllife_layout.json"));
        var place = new Vector3(layout.tray.position[0], layout.tray.position[1], layout.tray.position[2]);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_StillLife}/{layout.tray.model}").GetComponentInChildren<MeshRenderer>(true).bounds;
        var tray = solid.AddComponent<BoxCollider>();
        tray.center = place + model.center;
        tray.size = model.size;
        foreach (var part in new Collider[] { slab, tray })
            part.excludeLayers = ~0;
        Note("Solid stone", "set", $"slab top 0.935 m, tray {tray.size.x * 100f:0} x {tray.size.z * 100f:0} cm, top {tray.bounds.max.y:0.000} m; only the cap and held things meet it");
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

        // The land (blender-environment): near ground and outer ring; beyond 130 m the picture ring takes over. Things are placed on its collider.
        var (ground, ring) = MojaveLand();
        var land = Blocker(ground);
        var outer = Blocker(ring);
        s_OuterLand = outer;
        Physics.SyncTransforms();
        CheckLandTurn(land);

        MapGroundKinds(rig.GetComponentInChildren<WorldSounds>());
        var graniteQuarters = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        foreach (var (mesh, at, _) in s_Granite)
            AddGranite(graniteQuarters[Quarter(at)], mesh, at, land);
        var plantQuarters = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        var shadeQuarters = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        var stoneQuarters = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        var nearStones = new List<Vector3>();
        var flora = ScatterFlora(land, plantQuarters, shadeQuarters, stoneQuarters, s_Granite.Select(g => (g.at, g.reach)).Append((new Vector2(0.53f, 2.92f), 0.5f)).Concat(s_GhostClumps.Select(c => (c.at, c.reach + 0.35f))).ToList(), nearStones, suns);
        var (ghostFlowers, ghostPlants) = GhostFlowers(land, shadeQuarters);
        // The loose sand joins the outer ring: the same material, so no extra draw call.
        var skirt = ring.vertexCount;
        var sand = new Pile();
        sand.AddTextured(ring, Matrix4x4.identity, true);
        AddSand(sand, land, nearStones);
        ring = sand.ToMesh(ring.name);
        // The naseberry's motes rise among the nearest plants, where they can be seen.
        Set(rig, "m_RevivePlants", plantQuarters.SelectMany(p => p.PlantsWithin(7.8f)).Where(p => new Vector2(p.x, p.z).magnitude >= k_FlatRadius)
            .Select(p => new Vector4((float)System.Math.Round(p.x, 3), (float)System.Math.Round(p.y, 3), (float)System.Math.Round(p.z, 3), (float)System.Math.Round(p.w, 3)))
            .OrderBy(p => p.x * p.x + p.z * p.z).ToArray());

        var sides = new[] { "Front", "Right", "Behind", "Left" };
        var plants = Enumerable.Range(0, 4).Where(i => !plantQuarters[i].IsEmpty).Select(i => ($"Plants {sides[i]}", plantQuarters[i].ToMesh($"Mojave_Plants_{i}"))).ToList();
        var stones = Enumerable.Range(0, 4).Where(i => !stoneQuarters[i].IsEmpty).Select(i => ($"Stones {sides[i]}", stoneQuarters[i].ToMesh($"Mojave_Stones_{i}"))).ToList();
        var graniteMeshes = Enumerable.Range(0, 4).Where(i => !graniteQuarters[i].IsEmpty).Select(i => ($"Granite {sides[i]}", graniteQuarters[i].ToMesh($"Mojave_Granite_{i}"))).ToList();

        var slabMesh = SlabMesh();
        slabMesh.name = "Mojave_Slab";
        var still = Enumerable.Range(0, 3).Select(StillLifeMesh).ToArray();

        s_OuterLand = null;
        outer.enabled = false;
        foreach (var mesh in stones.Concat(graniteMeshes).Select(m => m.Item2).Concat(shadeQuarters.Where(q => !q.IsEmpty).Select((q, i) => q.ToMesh($"Shade_{i}"))))
            Blocker(mesh);
        Blocker(slabMesh);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        foreach (var (_, mesh) in stones)
            BakeIntoVertices(mesh, Matrix4x4.identity, suns, 1.5f);
        foreach (var (mesh, pile) in stones.Select(s => s.Item2).Zip(stoneQuarters.Where(q => !q.IsEmpty), (m, q) => (m, q)))
            BakePebbles(mesh, pile.pebbles, suns);
        foreach (var (_, mesh) in graniteMeshes)
            BakeIntoVertices(mesh, Matrix4x4.identity, suns, 1.5f);
        // Plant colours hold their sway, so their light goes into the third UV.
        foreach (var (_, mesh) in plants)
            BakeIntoUV3(mesh, suns, 1.5f);
        BakeGhostFlowers(ghostFlowers, ghostPlants, suns);
        BakeIntoVertices(slabMesh, Matrix4x4.identity, suns, 1.5f);
        BakeIntoUV3(ring, suns, 6f, s_GroundShadowFade);
        SmoothSkirtLight(ring, skirt);
        var groundLight = BakeGround("T_Mojave_GroundLight", land, s_BakedCentre, k_BakedSize, 1024, suns);
        var trayShades = new (byte[] bare, byte[] through)[3];
        for (var tone = 0; tone < 3; tone++)
        {
            var own = Blocker(still[tone]);
            BakeIntoVertices(still[tone], Matrix4x4.identity, suns, 0.15f);
            own.enabled = false;
            trayShades[tone] = BakeTrayShade(still[tone], tone, suns, 0.15f, Blocker);
        }

        Object.DestroyImmediate(blockers.gameObject);
        Note("Mojave light", "set", $"dawn, midday and sunset baked in {watch.Elapsed.TotalSeconds:0} s");

        ground = SaveMesh(ground);
        Part("Ground", root, ground, TerrainMaterial("M_Mojave_Ground", groundLight), Vector3.zero, isStatic: false).AddComponent<MeshCollider>().sharedMesh = ground;
        Part("Ground Ring", root, SaveMesh(ring), TerrainMaterial("M_Mojave_GroundRing", null), Vector3.zero, isStatic: false);
        Part("Distance Ring", props, SaveMesh(RingMesh()), RingMaterial(), Vector3.zero, isStatic: false);
        var floraMaterial = FloraMaterial();
        foreach (var (name, mesh) in plants)
            Part(name, props, SaveMesh(mesh), floraMaterial, Vector3.zero, isStatic: false);
        Part("Ghost Flowers", props, SaveMesh(ghostFlowers), GhostFlowerMaterial(), Vector3.zero, isStatic: false);
        Note("Mojave ghost flowers", "set", $"{ghostPlants.Count} plants in {s_GhostClumps.Length} clumps");
        var stoneMaterial = DesertMaterial("M_Mojave_Stones", GroupWorld, MojaveTexture("T_FloraRocks_Albedo", size: 2048),
            normals: MojaveTexture("T_FloraRocks_Normal", normal: true, size: 2048));
        // Slightly dusted with sand: grey stones look black on the warm, bright ground.
        stoneMaterial.SetColor("_BaseColor", new Color(0.94f, 0.88f, 0.8f));
        foreach (var (name, mesh) in stones)
            Part(name, props, SaveMesh(mesh), stoneMaterial, Vector3.zero, isStatic: false);
        var slabMaterial = DesertMaterial("M_Mojave_Slab", GroupWorld, MojaveTexture("T_Mojave_Slab_Diffuse", size: 2048),
            normals: MojaveTexture("T_Mojave_Slab_Normal", normal: true, size: 2048));
        // Weathered granite of its own (Poly Haven, rock_boulder_dry), tinted towards the tan of the Mojave's.
        var graniteMaterial = DesertMaterial("M_Mojave_Granite", GroupWorld, MojaveTexture("T_Mojave_Granite_Diffuse", size: 1024),
            normals: MojaveTexture("T_Mojave_Granite_Normal", normal: true, size: 1024));
        graniteMaterial.SetColor("_BaseColor", new Color(1.1f, 1.05f, 0.95f));
        graniteMaterial.SetFloat("_WorldTile", 1.9f);
        graniteMaterial.SetFloat("_BumpScale", 1f);
        graniteMaterial.SetFloat("_UseWorldTile", 1f);
        graniteMaterial.EnableKeyword("_WORLDTILE");
        EditorUtility.SetDirty(graniteMaterial);
        foreach (var (name, mesh) in graniteMeshes)
            Part(name, props, SaveMesh(mesh), graniteMaterial, Vector3.zero, isStatic: false);
        Part("Slab", props, SaveMesh(slabMesh), slabMaterial, Vector3.zero, isStatic: false);
        AddStoneSolid(props);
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
                emission: tone == 2 ? s_MuskGlow : (Color?)null);
            material.SetFloat("_Cull", 0f);
            if (tone == 2)
            {
                material.SetTexture("_EmissionMask", stillMask);
                material.SetFloat("_UseEmissionMask", 1f);
                material.EnableKeyword("_EMISSIONMASK");
            }

            EditorUtility.SetDirty(material);
            // Every ingredient becomes its own object, cut out after the bake so it looks the same; the tray stays.
            var items = s_StillLifeItems[tone].Select(i => (i.model, i.name)).ToList();
            if (tone == 1)
                items.AddRange(new[] { (k_MagnoliaStemModel, "Magnolia Stem"), (k_MagnoliaOpenModel, "Magnolia Open") });
            var pieces = CutOut(ref still[tone], items);
            if (tone == 1)
                AddMagnolia(groups[tone], pieces[k_MagnoliaStemModel], pieces[k_MagnoliaOpenModel], stillAlbedo, stillNormal);

            var tray = Part("Still Life", groups[tone], SaveMesh(still[tone]), material, Vector3.zero, isStatic: false);
            var halves = new List<BaseIngredient>();
            foreach (var (model, name, ingredient, parts) in s_StillLifeItems[tone])
            {
                // Its own material for its hint glow (each object copies it at run time): the still life's shader, textures
                // and tone group, and no emission of its own, except the musk's warm glow through its mask.
                var own = DesertMaterial($"M_Mojave_{ingredient}", GroupOnlyTop + tone, stillAlbedo, normals: stillNormal,
                    emission: model == k_MuskModel ? s_MuskGlow : (Color?)null);
                own.SetFloat("_Cull", 0f);
                if (model == k_MuskModel)
                {
                    own.SetTexture("_EmissionMask", stillMask);
                    own.SetFloat("_UseEmissionMask", 1f);
                    own.EnableKeyword("_EMISSIONMASK");
                }

                EditorUtility.SetDirty(own);
                var item = AddIngredient(name, ingredient, tone, s_StillLifeParts[model], groups[tone], pieces[model], own, parts);
                if (parts > 1)
                    halves.Add(item.GetComponent<BaseIngredient>());
            }

            var shade = tray.AddComponent<TrayShade>();
            Set(shade, "m_Tone", tone);
            Set(shade, "m_Items", TrayItems(tone).Select(i => (Object)groups[tone].Find(i.name).GetComponent<BaseIngredient>()));
            Set(shade, "m_Bare", trayShades[tone].bare);
            Set(shade, "m_Through", trayShades[tone].through);

            // Side by side on the tray: no grab box reaches into a neighbour's.
            FitGroupBoxes(groups[tone]);

            // Once both naseberry halves are picked up: a card asks the visitor to look around (once per visit).
            if (halves.Count > 0)
                AddFollowUpCard("Naseberry Look Around Card", groups[tone], halves.ToArray());
        }

    }
}
