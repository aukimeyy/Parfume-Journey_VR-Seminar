using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Base notes step 2: the cedar branch of the sunset still life becomes its own object, "Cedar", in Spawn Base. It is
/// cut out of the sunset still-life mesh after the light is baked into it, so its vertices, colours and light stay
/// exactly as they were; only the object around them is new. Built by "5a Build Mojave Ghost World".
/// </summary>
public static partial class PerfumeSetup
{
    const string k_CedarModel = "StillLife_CedarBranch.fbx";

    /// <summary>Where one still-life item sits in its tone's mesh: a run of vertices, a run of triangle indices, and its place.</summary>
    struct StillLifePart
    {
        public int FirstVertex, VertexCount, FirstIndex, IndexCount;
        public Vector3 Position;
        public Quaternion Rotation;
        public float Scale;

        public Matrix4x4 Place => Matrix4x4.TRS(Position, Rotation, Vector3.one * Scale);
    }

    static StillLifePart s_Cedar;

    /// <summary>
    /// Takes <paramref name="part"/> out of <paramref name="whole"/>: returns the part as a mesh in the item's own
    /// space (its place becomes the object's transform), and <paramref name="rest"/> as the mesh without it. Every
    /// vertex keeps all its data (normals, tangents, UVs, baked colours).
    /// </summary>
    static Mesh SplitOff(Mesh whole, StillLifePart part, string name, out Mesh rest)
    {
        Debug.Assert(whole.subMeshCount == 1, "the still life is one submesh");
        int v0 = part.FirstVertex, vn = part.VertexCount, v1 = v0 + vn;
        var indices = whole.triangles;
        var own = indices.Skip(part.FirstIndex).Take(part.IndexCount).ToArray();
        var others = indices.Take(part.FirstIndex).Concat(indices.Skip(part.FirstIndex + part.IndexCount)).ToArray();
        Debug.Assert(own.All(i => i >= v0 && i < v1) && others.All(i => i < v0 || i >= v1), "the item's triangles use only its own vertices");

        var toLocal = part.Place.inverse;
        // Normals go back with the transpose of the place (the inverse of the inverse-transpose they were turned by).
        var turnBack = part.Place.transpose;
        var piece = new Mesh { name = name };
        var restMesh = new Mesh { name = whole.name, indexFormat = whole.indexFormat };
        IEnumerable<T> Own<T>(IEnumerable<T> all) => all.Skip(v0).Take(vn);
        IEnumerable<T> Rest<T>(IEnumerable<T> all) => all.Take(v0).Concat(all.Skip(v1));

        var vertices = whole.vertices;
        piece.SetVertices(Own(vertices).Select(v => toLocal.MultiplyPoint3x4(v)).ToList());
        restMesh.SetVertices(Rest(vertices).ToList());
        var normals = whole.normals;
        if (normals.Length == vertices.Length)
        {
            piece.SetNormals(Own(normals).Select(n => turnBack.MultiplyVector(n).normalized).ToList());
            restMesh.SetNormals(Rest(normals).ToList());
        }

        var tangents = whole.tangents;
        if (tangents.Length == vertices.Length)
        {
            piece.SetTangents(Own(tangents).Select(t =>
            {
                var d = toLocal.MultiplyVector(new Vector3(t.x, t.y, t.z)).normalized;
                return new Vector4(d.x, d.y, d.z, t.w);
            }).ToList());
            restMesh.SetTangents(Rest(tangents).ToList());
        }

        var colours = whole.colors;
        if (colours.Length == vertices.Length)
        {
            piece.SetColors(Own(colours).ToList());
            restMesh.SetColors(Rest(colours).ToList());
        }

        for (var channel = 0; channel < 8; channel++)
        {
            var uvs = new List<Vector4>();
            whole.GetUVs(channel, uvs);
            if (uvs.Count != vertices.Length)
                continue;
            piece.SetUVs(channel, Own(uvs).ToList());
            restMesh.SetUVs(channel, Rest(uvs).ToList());
        }

        piece.SetTriangles(own.Select(i => i - v0).ToArray(), 0);
        restMesh.SetTriangles(others.Select(i => i >= v1 ? i - vn : i).ToArray(), 0);
        piece.RecalculateBounds();
        restMesh.RecalculateBounds();
        rest = restMesh;
        return piece;
    }

    /// <summary>The cedar as its own object in Spawn Base, at its place on the tray, drawn with the sunset still-life material.</summary>
    static GameObject AddCedar(Transform baseGroup, Mesh mesh, Material material)
    {
        var cedar = Part("Cedar", baseGroup, SaveMesh(mesh), material, Vector3.zero, isStatic: false);
        cedar.transform.localPosition = s_Cedar.Position;
        cedar.transform.localRotation = s_Cedar.Rotation;
        cedar.transform.localScale = Vector3.one * s_Cedar.Scale;
        return cedar;
    }
}
