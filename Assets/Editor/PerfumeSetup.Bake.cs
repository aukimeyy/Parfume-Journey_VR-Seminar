using System.Collections.Generic;
using System.IO;
using System.Linq;
using Perfume;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Bakes the light of a landscape for "Perfume/Desert": for each tone, how much of its sun reaches a point
/// (red dawn, green midday, blue sunset), and how open the point is to the sky (alpha). Objects keep it in their
/// vertex colours, the ground in one texture. Unity's own lightmaps hold a single time of day; this holds three
/// for the price of one texture, and the shader blends between them.
/// </summary>
public static partial class PerfumeSetup
{
    const int k_SunRays = 10, k_SkyRays = 28, k_RaysPerPoint = 3 * k_SunRays + k_SkyRays;
    const int k_PointsPerBatch = 20000;
    const float k_SunSoftness = 0.022f;
    // With a low sun, bushes 8 m away and more drew long dark lanes across the floor at the visitor's feet.
    static readonly Vector2 s_GroundShadowFade = new Vector2(3f, 11f);
    // On the ground a shadow's edge is wider: with a low sun, the slab's own lay on the floor like a grey board.
    const float k_GroundSunSoftness = 0.05f;

    static Vector3[] SunDirections(WorldLayer[] tones) =>
        tones.Select(t => Quaternion.Euler(t.sunPitch, t.sunYaw + 180f, 0f) * Vector3.back).ToArray();

    /// <summary>
    /// The light at each point, from rays against the colliders in the open scene. With <paramref name="shadowFade"/>, a
    /// shadow is full when its caster is nearer than x metres and gone beyond y.
    /// </summary>
    static Color[] BakeLight(IReadOnlyList<Vector3> points, IReadOnlyList<Vector3> normals, Vector3[] suns, float skyReach, Vector2? shadowFade = null)
    {
        Physics.SyncTransforms();
        var softness = shadowFade == null ? k_SunSoftness : k_GroundSunSoftness;
        var light = new Color[points.Count];
        var query = new QueryParameters(~0, false, QueryTriggerInteraction.Ignore, true);
        for (var start = 0; start < points.Count; start += k_PointsPerBatch)
        {
            var count = Mathf.Min(k_PointsPerBatch, points.Count - start);
            using var rays = new NativeArray<RaycastCommand>(count * k_RaysPerPoint, Allocator.TempJob);
            using var hits = new NativeArray<RaycastHit>(count * k_RaysPerPoint, Allocator.TempJob);
            var write = rays;
            for (var i = 0; i < count; i++)
            {
                var n = normals[start + i];
                var origin = points[start + i] + n * 0.015f;
                // Each point turns the pattern by its own amount, so the steps between rays become fine grain.
                var turn = Mathf.Repeat(Mathf.Sin((start + i) * 12.9898f) * 43758.547f, 1f);
                var r = i * k_RaysPerPoint;
                for (var tone = 0; tone < 3; tone++)
                {
                    for (var s = 0; s < k_SunRays; s++)
                        write[r++] = new RaycastCommand(origin, (suns[tone] + InDisc(suns[tone], s, k_SunRays, turn) * softness).normalized, query, 1200f);
                }

                for (var s = 0; s < k_SkyRays; s++)
                {
                    var across = InDisc(n, s, k_SkyRays, turn);
                    write[r++] = new RaycastCommand(origin, across + n * Mathf.Sqrt(Mathf.Max(0.01f, 1f - across.sqrMagnitude)), query, skyReach);
                }
            }

            RaycastCommand.ScheduleBatch(rays, hits, 512).Complete();
            for (var i = 0; i < count; i++)
            {
                var r = i * k_RaysPerPoint;
                var value = new Vector4();
                for (var tone = 0; tone < 3; tone++)
                {
                    for (var s = 0; s < k_SunRays; s++)
                    {
                        var hit = hits[r++];
                        var lit = hit.normal == Vector3.zero ? 1f
                            : shadowFade is { } fade ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fade.x, fade.y, hit.distance)) : 0f;
                        value[tone] += lit / k_SunRays;
                    }
                }

                for (var s = 0; s < k_SkyRays; s++, r++)
                    value.w += (hits[r].normal == Vector3.zero ? 1f : Mathf.Clamp01(hits[r].distance / skyReach) * 0.6f) / k_SkyRays;
                light[start + i] = value;
            }
        }

        return light;
    }

    /// <summary>Point <paramref name="i"/> of an even spiral in the unit disc across <paramref name="axis"/>.</summary>
    static Vector3 InDisc(Vector3 axis, int i, int count, float turn)
    {
        var side = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        var radius = Mathf.Sqrt((i + 0.5f) / count);
        var angle = (i * 0.618034f + turn) * 2f * Mathf.PI;
        return (side * Mathf.Cos(angle) + Vector3.Cross(axis, side) * Mathf.Sin(angle)) * radius;
    }

    /// <summary>Writes the baked light into the mesh's vertex colours.</summary>
    static void BakeIntoVertices(Mesh mesh, Matrix4x4 toWorld, Vector3[] suns, float skyReach, Vector2? shadowFade = null)
    {
        var points = mesh.vertices.Select(v => toWorld.MultiplyPoint3x4(v)).ToArray();
        var normals = mesh.normals.Select(n => toWorld.MultiplyVector(n).normalized).ToArray();
        mesh.colors = BakeLight(points, normals, suns, skyReach, shadowFade);
    }

    /// <summary>What lies on a tone's tray: each item's object name and the models it is made of.</summary>
    static IEnumerable<(string name, string[] models)> TrayItems(int tone)
    {
        var items = s_StillLifeItems[tone].Select(i => (i.name, new[] { i.model }));
        return tone == 1 ? items.Append(("Magnolia", new[] { k_MagnoliaStemModel, k_MagnoliaOpenModel })) : items;
    }

    /// <summary>
    /// The tray's light taken apart for <see cref="TrayShade"/>: bare, and what each item alone lets through (sun of this tone
    /// and sky, two bytes per vertex). The tray's vertex colours become all of it together, so at rest it looks as saved.
    /// </summary>
    static (byte[] bare, byte[] through) BakeTrayShade(Mesh still, int tone, Vector3[] suns, float skyReach, System.Func<Mesh, MeshCollider> blocker)
    {
        // The tray lies first in the mesh, before every item.
        var items = TrayItems(tone).Select(i => i.models.Select(m => s_StillLifeParts[m]).ToArray()).ToArray();
        var count = items.SelectMany(i => i).Min(p => p.FirstVertex);
        var trayIndices = items.SelectMany(i => i).Min(p => p.FirstIndex);
        var points = still.vertices.Take(count).ToArray();
        var normals = still.normals.Take(count).ToArray();
        var indices = still.triangles;

        Color[] LightWith(StillLifePart[] parts)
        {
            var some = Object.Instantiate(still);
            some.triangles = parts.Aggregate(indices.Take(trayIndices), (all, p) => all.Concat(indices.Skip(p.FirstIndex).Take(p.IndexCount))).ToArray();
            var own = blocker(some);
            var light = BakeLight(points, normals, suns, skyReach);
            own.enabled = false;
            return light;
        }

        byte Share(float with, float without) => without < 1f / 255f ? (byte)255 : (byte)Mathf.RoundToInt(Mathf.Clamp01(with / without) * 255f);

        var empty = LightWith(new StillLifePart[0]);
        var bare = empty.SelectMany(c => new[] { (byte)Mathf.RoundToInt(c[tone] * 255f), (byte)Mathf.RoundToInt(c.a * 255f) }).ToArray();
        var through = items.SelectMany(item => LightWith(item).Zip(empty, (with, without) => new[] { Share(with[tone], without[tone]), Share(with.a, without.a) }).SelectMany(s => s)).ToArray();

        var colours = still.colors32;
        var atRest = new float[items.Length];
        for (var v = 0; v < count; v++)
        {
            colours[v][tone] = TrayShade.Light(bare[v * 2], through, v * 2, bare.Length, atRest);
            colours[v].a = TrayShade.Light(bare[v * 2 + 1], through, v * 2 + 1, bare.Length, atRest);
        }

        still.colors32 = colours;
        return (bare, through);
    }

    /// <summary>
    /// Gives each pebble one light, taken 2 cm over its top, and turns its faces half towards the sky. Its
    /// buried corners lie in the dark, and with so few corners that made whole pebbles black.
    /// </summary>
    static void BakePebbles(Mesh mesh, IReadOnlyList<(int start, int count)> pebbles, Vector3[] suns)
    {
        var vertices = mesh.vertices;
        var over = pebbles.Select(p => Enumerable.Range(p.start, p.count).Select(i => vertices[i]).OrderByDescending(v => v.y).First() + 0.02f * Vector3.up).ToArray();
        var light = BakeLight(over, over.Select(_ => Vector3.up).ToArray(), suns, 1.5f, s_GroundShadowFade);
        var colours = mesh.colors;
        var normals = mesh.normals;
        for (var p = 0; p < pebbles.Count; p++)
        {
            for (var i = pebbles[p].start; i < pebbles[p].start + pebbles[p].count; i++)
            {
                colours[i] = light[p];
                normals[i] = (normals[i] + Vector3.up).normalized;
            }
        }

        mesh.colors = colours;
        mesh.normals = normals;
    }

    /// <summary>
    /// Writes the baked light into the mesh's third UV (a Vector4 per vertex) and keeps its vertex colours, which hold
    /// something else: the plants' sway weights, the ground's texture layers.
    /// </summary>
    static void BakeIntoUV3(Mesh mesh, Vector3[] suns, float skyReach, Vector2? shadowFade = null)
    {
        var colours = mesh.colors;
        BakeIntoVertices(mesh, Matrix4x4.identity, suns, skyReach, shadowFade);
        mesh.SetUVs(2, mesh.colors.Select(c => new Vector4(c.r, c.g, c.b, c.a)).ToList());
        mesh.colors = colours;
    }

    /// <summary>The ground's light, seen from above: <paramref name="size"/> metres square around <paramref name="centre"/>.</summary>
    static Texture2D BakeGround(string name, Collider ground, Vector2 centre, float size, int pixels, Vector3[] suns)
    {
        Physics.SyncTransforms();
        var points = new Vector3[pixels * pixels];
        var normals = new Vector3[pixels * pixels];
        for (var y = 0; y < pixels; y++)
        {
            for (var x = 0; x < pixels; x++)
            {
                var px = centre.x + ((x + 0.5f) / pixels - 0.5f) * size;
                var pz = centre.y + ((y + 0.5f) / pixels - 0.5f) * size;
                // On the triangles themselves: the exact shape of the land can lie just below them, in the dark.
                if (!ground.Raycast(new Ray(new Vector3(px, 100f, pz), Vector3.down), out var hit, 200f))
                    throw new System.InvalidOperationException($"No ground at {px}, {pz}.");
                points[y * pixels + x] = hit.point;
                normals[y * pixels + x] = hit.normal;
            }
        }

        var light = BakeLight(points, normals, suns, 6f, s_GroundShadowFade);
        var texture = new Texture2D(pixels, pixels, TextureFormat.RGBA32, false, true);
        for (var y = 0; y < pixels; y++)
        {
            for (var x = 0; x < pixels; x++)
            {
                var sum = Color.clear;
                for (var dy = -1; dy <= 1; dy++)
                {
                    for (var dx = -1; dx <= 1; dx++)
                        sum += light[Mathf.Clamp(y + dy, 0, pixels - 1) * pixels + Mathf.Clamp(x + dx, 0, pixels - 1)] / 9f;
                }

                // Open ground beyond the baked square is fully lit, so the light fades to that at the edge.
                var edge = Mathf.Max(Mathf.Abs((x + 0.5f) / pixels - 0.5f), Mathf.Abs((y + 0.5f) / pixels - 0.5f)) * 2f;
                texture.SetPixel(x, y, Color.Lerp(sum, Color.white, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 0.99f, edge))));
            }
        }

        EnsureFolder(k_Textures);
        var path = $"{k_Textures}/{name}.png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture = false;
        importer.alphaIsTransparency = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = pixels;
        var android = importer.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.maxTextureSize = pixels;
        android.format = TextureImporterFormat.ASTC_5x5;
        importer.SetPlatformTextureSettings(android);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
