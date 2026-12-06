using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Shared helpers for the perfume builders: meshes, materials, textures, assets, fields.</summary>
public static partial class PerfumeSetup
{
    // ------------------------------------------------------------------ Mesh kit

    /// <summary>
    /// Revolves a (radius, height) profile around Y. Faceted gives flat faces (split vertices); the
    /// winding is flipped automatically so normals point the requested way.
    /// </summary>
    static Mesh Lathe(string name, Vector2[] profile, int segments, bool faceted, bool outward, bool? facesUp = null, float rotationDegrees = 0f)
    {
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        var lengths = new float[profile.Length];
        for (var i = 1; i < profile.Length; i++)
            lengths[i] = lengths[i - 1] + Vector2.Distance(profile[i], profile[i - 1]);
        var total = Mathf.Max(1e-5f, lengths[profile.Length - 1]);
        var offset = rotationDegrees * Mathf.Deg2Rad;

        Vector3 Point(int i, int j)
        {
            var angle = offset + Mathf.PI * 2f * j / segments;
            return new Vector3(Mathf.Cos(angle) * profile[i].x, profile[i].y, Mathf.Sin(angle) * profile[i].x);
        }

        if (faceted)
        {
            for (var j = 0; j < segments; j++)
            {
                for (var i = 0; i < profile.Length - 1; i++)
                {
                    var b = vertices.Count;
                    vertices.Add(Point(i, j)); vertices.Add(Point(i, j + 1)); vertices.Add(Point(i + 1, j + 1)); vertices.Add(Point(i + 1, j));
                    float u0 = (float)j / segments, u1 = (float)(j + 1) / segments, v0 = lengths[i] / total, v1 = lengths[i + 1] / total;
                    uvs.Add(new Vector2(u0, v0)); uvs.Add(new Vector2(u1, v0)); uvs.Add(new Vector2(u1, v1)); uvs.Add(new Vector2(u0, v1));
                    triangles.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
                }
            }
        }
        else
        {
            for (var j = 0; j <= segments; j++)
            {
                for (var i = 0; i < profile.Length; i++)
                {
                    vertices.Add(Point(i, j));
                    uvs.Add(new Vector2((float)j / segments, lengths[i] / total));
                }
            }

            var rows = profile.Length;
            for (var j = 0; j < segments; j++)
            {
                for (var i = 0; i < rows - 1; i++)
                {
                    int a = j * rows + i, b = (j + 1) * rows + i;
                    triangles.AddRange(new[] { a, b + 1, b, a, a + 1, b + 1 });
                }
            }
        }

        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();

        // Orientation check: compare the summed normal with the wanted direction, flip if needed.
        var normals = mesh.normals;
        var verts = mesh.vertices;
        var score = 0f;
        for (var k = 0; k < verts.Length; k++)
        {
            if (facesUp.HasValue)
                score += normals[k].y * (facesUp.Value ? 1f : -1f);
            else
            {
                var radial = new Vector3(verts[k].x, 0f, verts[k].z);
                score += Vector3.Dot(normals[k], radial) * (outward ? 1f : -1f);
            }
        }

        if (score < 0f)
        {
            for (var t = 0; t < triangles.Count; t += 3)
                (triangles[t + 1], triangles[t + 2]) = (triangles[t + 2], triangles[t + 1]);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
        }

        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    static Mesh SaveMesh(Mesh mesh) => SaveAsset(mesh, $"{k_Meshes}/{mesh.name}.asset");

    static GameObject Part(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition, bool isStatic = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        if (isStatic)
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        return go;
    }

    // ------------------------------------------------------------------ Materials and textures

    static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int s_BaseMap = Shader.PropertyToID("_BaseMap");

    static Material LitMaterial(string name, Color color, float metallic, float smoothness, bool emission = false)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor(s_BaseColor, color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        if (emission)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }

        material.enableInstancing = false;
        return SaveAsset(material, $"{k_Materials}/{name}.mat");
    }

    /// <summary>Unlit, additive, no soft particles (they would need the depth texture).</summary>
    static Material ParticleMaterial(string name, Texture texture)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        material.SetColor(s_BaseColor, Color.white);
        material.SetTexture(s_BaseMap, texture);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 2f);
        material.SetFloat("_SoftParticlesEnabled", 0f);
        BaseShaderGUI.SetupMaterialBlendMode(material);
        material.DisableKeyword("_SOFTPARTICLES_ON");
        material.SetShaderPassEnabled("ShadowCaster", false);
        return SaveAsset(material, $"{k_Materials}/{name}.mat");
    }

    static Texture2D SoftDot() => SaveTexture("T_SoftDot", 64, (u, v) =>
    {
        var d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
        return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 2f));
    });

    static Texture2D Petal() => SaveTexture("T_Petal", 64, (u, v) =>
    {
        // A soft teardrop: wide and round at the bottom, pointed at the top.
        var y = v;
        var halfWidth = 0.42f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(y * 0.95f + 0.02f)), 0.7f) * (1f - 0.35f * y);
        var x = Mathf.Abs(u - 0.5f);
        var edge = Mathf.Clamp01((halfWidth - x) / 0.06f);
        var vein = 1f - 0.25f * Mathf.Exp(-x * x / 0.0006f);
        return new Color(vein, vein, vein, edge * Mathf.SmoothStep(0f, 0.12f, y));
    });

    static Texture2D SaveTexture(string name, int size, System.Func<float, float, Color> pixel, bool repeat = false)
    {
        EnsureFolder(k_Textures);
        var path = $"{k_Textures}/{name}.png";
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
                texture.SetPixel(x, y, pixel((x + 0.5f) / size, (y + 0.5f) / size));
        }

        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.alphaIsTransparency = true;
        importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.anisoLevel = repeat ? 4 : 1;
        importer.maxTextureSize = size;
        importer.mipmapEnabled = true;
        var android = importer.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.maxTextureSize = size;
        android.format = TextureImporterFormat.ASTC_6x6;
        importer.SetPlatformTextureSettings(android);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Gradient FadeInOut(float fadeIn, float fadeOutStart)
    {
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeIn), new GradientAlphaKey(1f, fadeOutStart), new GradientAlphaKey(0f, 1f) });
        return gradient;
    }

    /// <summary>Creates the asset, or overwrites an existing one in place so its GUID and references survive.</summary>
    static T SaveAsset<T>(T asset, string path) where T : Object
    {
        EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        if (existing is Mesh existingMesh)
            existingMesh.Clear();
        EditorUtility.CopySerialized(asset, existing);
        existing.name = Path.GetFileNameWithoutExtension(path);
        Object.DestroyImmediate(asset);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    /// <summary>Assigns a serialized field (object, object array, number, bool, colour) by name.</summary>
    static void Set(Object target, string field, object value)
    {
        var serialized = new SerializedObject(target);
        var property = serialized.FindProperty(field);
        if (property == null)
            throw new System.InvalidOperationException($"{target.GetType().Name} has no serialized field '{field}'.");

        switch (value)
        {
            case null: property.objectReferenceValue = null; break;
            case Object reference: property.objectReferenceValue = reference; break;
            case IEnumerable<Object> references:
                var list = references.ToList();
                property.arraySize = list.Count;
                for (var i = 0; i < list.Count; i++)
                    property.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
                break;
            case float number: property.floatValue = number; break;
            case int whole: property.intValue = whole; break;
            case bool flag: property.boolValue = flag; break;
            case string text: property.stringValue = text; break;
            case Color color: property.colorValue = color; break;
            default: throw new System.InvalidOperationException($"Unsupported value type {value.GetType().Name} for '{field}'.");
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ Perfume shaders

    public const int GroupEntrance = 0, GroupWorld = 1, GroupTop = 2, GroupHeart = 3, GroupBase = 4, GroupNever = 9;

    /// <summary>A Perfume/Dissolve Lit material (simple lit, dissolves with its group).</summary>
    static Material DissolveMaterial(string name, Color color, float smoothness, int group, Color? emission = null, Texture map = null,
        float specular = 0.25f, bool twoSided = false, float reflectivity = 0f, Vector2? tiling = null, float cutoff = 0f, bool backPlain = false)
    {
        var material = new Material(Shader.Find("Perfume/Dissolve Lit"));
        material.SetColor(s_BaseColor, color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Specular", specular);
        material.SetColor("_EmissionColor", emission ?? Color.black);
        material.SetFloat("_Group", group);
        material.SetFloat("_Cull", twoSided ? 0f : 2f);
        material.SetFloat("_Cutoff", cutoff);
        material.SetFloat("_BackPlain", backPlain ? 1f : 0f);
        if (map != null)
        {
            material.SetTexture(s_BaseMap, map);
            material.SetTextureScale(s_BaseMap, tiling ?? Vector2.one);
        }

        if (reflectivity > 0f)
        {
            material.SetTexture("_ReflCube", ReflectionCube());
            material.SetFloat("_Reflectivity", reflectivity);
        }

        material.enableInstancing = true;
        return SaveAsset(material, $"{k_Materials}/{name}.mat");
    }

    /// <summary>A Perfume/Petal material (translucent, two-sided; optional bloom from UV2/UV3 centres).</summary>
    static Material PetalMaterial(string name, Color color, int group, Texture map = null, float translucency = 0.6f, bool bloom = false, int queueOffset = 0)
    {
        var material = new Material(Shader.Find("Perfume/Petal"));
        material.SetColor(s_BaseColor, color);
        material.SetFloat("_Translucency", translucency);
        material.SetFloat("_Group", group);
        material.SetFloat("_UseBloom", bloom ? 1f : 0f);
        if (map != null)
            material.SetTexture(s_BaseMap, map);
        material.renderQueue = 3000 + queueOffset;
        material.enableInstancing = true;
        return SaveAsset(material, $"{k_Materials}/{name}.mat");
    }

    /// <summary>The same material with another dissolve group (world spawn groups reuse the world looks).</summary>
    static Material WithGroup(Material source, int group)
    {
        if (Mathf.Approximately(source.GetFloat("_Group"), group))
            return source;
        var copy = new Material(source);
        copy.SetFloat("_Group", group);
        return SaveAsset(copy, $"{k_Materials}/{source.name}_G{group}.mat");
    }

    /// <summary>
    /// A small soft "studio" cubemap: a warm overhead softbox, a cool side window and a pale floor. The
    /// glass, cap and metal reflect it instead of a realtime probe.
    /// </summary>
    static Cubemap ReflectionCube()
    {
        const string path = Root + "/Textures/C_Studio.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
        if (existing != null)
            return existing;
        const int size = 64;
        var cube = new Cubemap(size, TextureFormat.RGBA32, false) { name = "C_Studio" };
        foreach (CubemapFace face in System.Enum.GetValues(typeof(CubemapFace)))
        {
            if (face == CubemapFace.Unknown)
                continue;
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var d = CubeDirection(face, (x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    var c = Color.Lerp(new Color(0.55f, 0.53f, 0.5f), new Color(0.82f, 0.82f, 0.8f), Mathf.Clamp01(d.y * 0.5f + 0.5f));
                    c += new Color(1f, 0.96f, 0.9f) * Mathf.Pow(Mathf.Clamp01(Vector3.Dot(d, new Vector3(0.2f, 0.95f, -0.2f).normalized)), 40f) * 1.6f;
                    c += new Color(0.85f, 0.9f, 1f) * Mathf.Pow(Mathf.Clamp01(Vector3.Dot(d, new Vector3(-0.9f, 0.3f, -0.3f).normalized)), 18f) * 0.9f;
                    pixels[y * size + x] = c;
                }
            }

            cube.SetPixels(pixels, face);
        }

        cube.Apply();
        EnsureFolder(Root + "/Textures");
        AssetDatabase.CreateAsset(cube, path);
        return cube;
    }

    static Vector3 CubeDirection(CubemapFace face, float u, float v)
    {
        switch (face)
        {
            case CubemapFace.PositiveX: return new Vector3(1f, -v, -u).normalized;
            case CubemapFace.NegativeX: return new Vector3(-1f, -v, u).normalized;
            case CubemapFace.PositiveY: return new Vector3(u, 1f, v).normalized;
            case CubemapFace.NegativeY: return new Vector3(u, -1f, -v).normalized;
            case CubemapFace.PositiveZ: return new Vector3(u, -v, 1f).normalized;
            default: return new Vector3(-u, -v, -1f).normalized;
        }
    }

    // ------------------------------------------------------------------ More meshes

    /// <summary>A rounded boulder: a sphere pushed out by layered noise, optionally with a flat top.</summary>
    static Mesh Blob(string name, Vector3 size, int seed, float roughness = 0.18f, float flatTop = -1f)
    {
        var mesh = new Mesh { name = name };
        const int lon = 14, lat = 9;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        var offset = new Vector3(seed * 13.1f, seed * 7.3f, seed * 3.7f);
        for (var i = 0; i <= lat; i++)
        {
            var v = (float)i / lat;
            var phi = Mathf.PI * v;
            for (var j = 0; j <= lon; j++)
            {
                var u = (float)j / lon;
                var theta = 2f * Mathf.PI * u;
                var d = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), -Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                var n = Mathf.PerlinNoise(d.x * 1.7f + offset.x, d.z * 1.7f + offset.y) * 0.7f + Mathf.PerlinNoise(d.y * 3.1f + offset.z, d.x * 3.1f) * 0.3f;
                var p = Vector3.Scale(d * (1f + (n - 0.5f) * 2f * roughness), size * 0.5f);
                p.y += size.y * 0.5f;
                if (flatTop > 0f && p.y > flatTop)
                    p.y = flatTop;
                if (p.y < 0f)
                    p.y *= 0.2f;
                verts.Add(p);
                uvs.Add(new Vector2(u * 2f, v));
            }
        }

        for (var i = 0; i < lat; i++)
        {
            for (var j = 0; j < lon; j++)
            {
                int a = i * (lon + 1) + j, b = a + lon + 1;
                tris.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        }

        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        if (mesh.normals.Length > 0 && Vector3.Dot(mesh.normals[lon + 3], verts[lon + 3] - new Vector3(0f, size.y * 0.5f, 0f)) < 0f)
        {
            for (var t = 0; t < tris.Count; t += 3)
                (tris[t + 1], tris[t + 2]) = (tris[t + 2], tris[t + 1]);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
        }

        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>A flat quad lying on the ground (XZ), UV 0..1, for blob shadows.</summary>
    static Mesh GroundQuad()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>($"{k_Meshes}/GroundQuad.asset");
        if (existing != null)
            return existing;
        var mesh = new Mesh { name = "GroundQuad" };
        mesh.SetVertices(new List<Vector3> { new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f) });
        mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
        mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return SaveMesh(mesh);
    }

    /// <summary>
    /// Combines the given renderers into one mesh per material (world space), so a field of plants costs
    /// one draw per material. Optionally stores each source's head centre in UV2 (x, z) and UV3 (y).
    /// </summary>
    static Mesh CombineByMaterial(string name, IList<MeshRenderer> renderers, Transform space, out Material[] materials, System.Func<MeshRenderer, Vector3?> bloomCentre = null)
    {
        var byMaterial = new Dictionary<Material, List<CombineInstance>>();
        var centres = new Dictionary<Material, List<(Mesh mesh, Vector3 centre)>>();
        var toLocal = space.worldToLocalMatrix;
        foreach (var r in renderers)
        {
            var filter = r.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
                continue;
            var mats = r.sharedMaterials;
            for (var sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
            {
                var mat = mats[Mathf.Min(sub, mats.Length - 1)];
                if (!byMaterial.TryGetValue(mat, out var list))
                {
                    list = new List<CombineInstance>();
                    byMaterial[mat] = list;
                    centres[mat] = new List<(Mesh, Vector3)>();
                }

                var part = new Mesh();
                var source = filter.sharedMesh;
                part.SetVertices(source.vertices);
                part.SetNormals(source.normals);
                part.SetUVs(0, source.uv);
                part.SetTriangles(source.GetTriangles(sub), 0);
                var matrix = toLocal * r.transform.localToWorldMatrix;
                var centre = bloomCentre?.Invoke(r);
                if (centre.HasValue)
                {
                    var c = toLocal.MultiplyPoint3x4(centre.Value);
                    var count = part.vertexCount;
                    var uv2 = new List<Vector2>(count);
                    var uv3 = new List<Vector2>(count);
                    for (var k = 0; k < count; k++)
                    {
                        uv2.Add(new Vector2(c.x, c.z));
                        uv3.Add(new Vector2(c.y, 0f));
                    }

                    part.SetUVs(1, uv2);
                    part.SetUVs(2, uv3);
                }

                list.Add(new CombineInstance { mesh = part, transform = matrix });
            }
        }

        var subMeshes = new List<CombineInstance>();
        var matList = new List<Material>();
        foreach (var kv in byMaterial)
        {
            var merged = new Mesh { indexFormat = IndexFormat.UInt32 };
            merged.CombineMeshes(kv.Value.ToArray(), true, true);
            subMeshes.Add(new CombineInstance { mesh = merged, transform = Matrix4x4.identity });
            matList.Add(kv.Key);
        }

        var result = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        result.CombineMeshes(subMeshes.ToArray(), false, false);
        result.RecalculateBounds();
        materials = matList.ToArray();
        return result;
    }
}
