using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Essence.EditorTools
{
    /// <summary>Where the ESSENCE builders read and write assets.</summary>
    static class EssencePaths
    {
        public const string Root = "Assets/_Project/ESSENCE";
        public const string Data = Root + "/ScriptableObjects";
        public const string Materials = Root + "/Materials";
        public const string Models = Root + "/Models/Generated";
        public const string Textures = Root + "/Art/Textures";
        public const string Audio = Root + "/Audio";
        public const string Scenes = Root + "/Scenes";
        public const string Scene = Scenes + "/Essence.unity";
        public const string SourceScene = "Assets/Scenes/Showroom.unity";

        public static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;

            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
        }

        /// <summary>Creates the asset, or overwrites an existing one in place so references to it survive.</summary>
        public static T SaveAsset<T>(T asset, string path) where T : Object
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }

            var name = existing.name;
            EditorUtility.CopySerialized(asset, existing);
            existing.name = name;
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(asset);
            return existing;
        }
    }

    /// <summary>Procedural meshes, so the project needs no purchased models.</summary>
    static class MeshKit
    {
        /// <summary>
        /// Revolves a profile of (radius, height) points around the Y axis. Repeat a point to get a hard edge.
        /// </summary>
        public static Mesh Lathe(string name, IList<Vector2> profile, int segments = 24, bool planarUv = false)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var ring = segments + 1;

            for (var i = 0; i < profile.Count; i++)
            {
                for (var j = 0; j <= segments; j++)
                {
                    var angle = j * Mathf.PI * 2f / segments;
                    vertices.Add(new Vector3(Mathf.Cos(angle) * profile[i].x, profile[i].y, Mathf.Sin(angle) * profile[i].x));
                    uvs.Add(planarUv
                        ? new Vector2(Mathf.Cos(angle) * profile[i].x * 0.5f + 0.5f, Mathf.Sin(angle) * profile[i].x * 0.5f + 0.5f)
                        : new Vector2((float)j / segments, (float)i / (profile.Count - 1)));
                }
            }

            for (var i = 0; i < profile.Count - 1; i++)
            {
                // A repeated profile point is a seam between two smoothing groups, not a surface.
                if (profile[i] == profile[i + 1])
                    continue;

                for (var j = 0; j < segments; j++)
                {
                    var a = i * ring + j;
                    var b = (i + 1) * ring + j;
                    triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            }

            return Finish(name, vertices, uvs, triangles);
        }

        /// <summary>A sphere roughened with noise: rocks, tree canopies, hills, flower heads.</summary>
        public static Mesh Blob(string name, int rings, int segments, float roughness, int seed)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var offset = new Vector3(seed * 12.9898f % 50f, seed * 78.233f % 50f, seed * 37.719f % 50f);

            for (var i = 0; i <= rings; i++)
            {
                var polar = Mathf.PI * i / rings;
                for (var j = 0; j <= segments; j++)
                {
                    var azimuth = Mathf.PI * 2f * (j % segments) / segments;
                    var direction = new Vector3(Mathf.Sin(polar) * Mathf.Cos(azimuth), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(azimuth));
                    var sample = direction * 1.7f + offset;
                    var noise = (Mathf.PerlinNoise(sample.x, sample.y) + Mathf.PerlinNoise(sample.y, sample.z) + Mathf.PerlinNoise(sample.z, sample.x)) / 3f;
                    vertices.Add(direction * (0.5f * (1f + (noise - 0.5f) * 2f * roughness)));
                    uvs.Add(new Vector2((float)j / segments, 1f - (float)i / rings));
                }
            }

            var ring = segments + 1;
            for (var i = 0; i < rings; i++)
            {
                for (var j = 0; j < segments; j++)
                {
                    var a = i * ring + j;
                    var b = (i + 1) * ring + j;
                    triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            }

            return Finish(name, vertices, uvs, triangles);
        }

        static Mesh Finish(string name, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return EssencePaths.SaveAsset(mesh, $"{EssencePaths.Models}/{name}.mesh");
        }

        /// <summary>
        /// Bakes every mesh under <paramref name="root"/> into one mesh with a sub-mesh per material and
        /// replaces the children with a single renderer. Keeps draw calls low on Quest.
        /// </summary>
        public static GameObject Combine(GameObject root, string meshName)
        {
            var byMaterial = new Dictionary<Material, List<CombineInstance>>();
            var toRoot = root.transform.worldToLocalMatrix;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer == null || filter.sharedMesh == null)
                    continue;

                for (var sub = 0; sub < filter.sharedMesh.subMeshCount && sub < renderer.sharedMaterials.Length; sub++)
                {
                    var material = renderer.sharedMaterials[sub];
                    if (!byMaterial.TryGetValue(material, out var list))
                        byMaterial[material] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = sub, transform = toRoot * filter.transform.localToWorldMatrix });
                }
            }

            // The index format must be chosen before combining: changing it afterwards discards the triangles.
            var vertexCount = byMaterial.Values.Sum(list => list.Sum(instance => instance.mesh.vertexCount));
            var format = vertexCount < 65000 ? IndexFormat.UInt16 : IndexFormat.UInt32;

            var parts = new List<CombineInstance>();
            var materials = new List<Material>();
            foreach (var pair in byMaterial)
            {
                var part = new Mesh { indexFormat = format };
                part.CombineMeshes(pair.Value.ToArray(), true, true);
                parts.Add(new CombineInstance { mesh = part, transform = Matrix4x4.identity });
                materials.Add(pair.Key);
            }

            var combined = new Mesh { name = meshName, indexFormat = format };
            combined.CombineMeshes(parts.ToArray(), false, false);
            combined.RecalculateBounds();
            foreach (var part in parts)
                Object.DestroyImmediate(part.mesh);
            combined = EssencePaths.SaveAsset(combined, $"{EssencePaths.Models}/{meshName}.mesh");

            for (var i = root.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            foreach (var component in root.GetComponents<Component>().Where(c => c is MeshFilter || c is MeshRenderer))
                Object.DestroyImmediate(component);

            root.AddComponent<MeshFilter>().sharedMesh = combined;
            root.AddComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
            return root;
        }
    }

    /// <summary>Small generated textures (tiles, soft dots, gradients).</summary>
    static class TextureKit
    {
        public static Texture2D Save(string name, int width, int height, System.Func<float, float, Color> pixel, bool repeat, bool alphaIsTransparency = false)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                    texture.SetPixel(x, y, pixel((x + 0.5f) / width, (y + 0.5f) / height));
            }

            texture.Apply();
            var path = $"{EssencePaths.Textures}/{name}.png";
            EssencePaths.EnsureFolder(EssencePaths.Textures);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.alphaIsTransparency = alphaIsTransparency;
            importer.maxTextureSize = Mathf.Max(width, height);
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Large stone slabs with thin joints and a little grain.</summary>
        public static Texture2D StoneTiles(string name, int tiles)
        {
            return Save(name, 512, 512, (u, v) =>
            {
                var tu = u * tiles;
                var tv = v * tiles;
                var edge = Mathf.Min(Mathf.Min(tu % 1f, 1f - tu % 1f), Mathf.Min(tv % 1f, 1f - tv % 1f));
                var joint = Mathf.SmoothStep(0.72f, 1f, Mathf.InverseLerp(0f, 0.012f, edge));
                var slab = Mathf.PerlinNoise(Mathf.Floor(tu) * 7.3f, Mathf.Floor(tv) * 3.1f) * 0.06f;
                var grain = (Mathf.PerlinNoise(u * 38f, v * 38f) - 0.5f) * 0.07f + (Mathf.PerlinNoise(u * 7f, v * 9f) - 0.5f) * 0.06f;
                var value = Mathf.Clamp01((0.9f + slab + grain) * joint);
                return new Color(value, value, value, 1f);
            }, true);
        }

        /// <summary>Soft mottled grain for ground, plaster and bark.</summary>
        public static Texture2D Grain(string name, float scale, float contrast)
        {
            return Save(name, 256, 256, (u, v) =>
            {
                // Sample on a torus-like pattern so the texture tiles.
                var a = Mathf.PerlinNoise(u * scale, v * scale);
                var b = Mathf.PerlinNoise((u - 1f) * scale, v * scale);
                var c = Mathf.PerlinNoise(u * scale, (v - 1f) * scale);
                var d = Mathf.PerlinNoise((u - 1f) * scale, (v - 1f) * scale);
                var noise = Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
                var value = Mathf.Clamp01(1f - contrast * 0.5f + (noise - 0.5f) * contrast * 2f);
                return new Color(value, value, value, 1f);
            }, true);
        }

        /// <summary>Round soft dot for particles and glows.</summary>
        public static Texture2D SoftDot(string name)
        {
            return Save(name, 64, 64, (u, v) =>
            {
                var distance = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                var alpha = Mathf.Pow(Mathf.Clamp01(1f - distance), 2f);
                return new Color(1f, 1f, 1f, alpha);
            }, false, true);
        }

        /// <summary>Fades out towards the top and both sides: light shafts and the portal glow.</summary>
        public static Texture2D Beam(string name)
        {
            return Save(name, 32, 128, (u, v) =>
            {
                var side = Mathf.Sin(u * Mathf.PI);
                var alpha = side * side * Mathf.Pow(1f - v, 1.5f) * Mathf.SmoothStep(0f, 0.08f, v);
                return new Color(1f, 1f, 1f, alpha);
            }, false, true);
        }
    }

    /// <summary>URP materials with consistent, mobile-friendly settings.</summary>
    static class MaterialKit
    {
        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int k_BaseMap = Shader.PropertyToID("_BaseMap");

        public static Material Lit(string name, Color color, float metallic = 0f, float smoothness = 0.3f, Texture map = null, float tiling = 1f, Color? emission = null)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor(k_BaseColor, color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (map != null)
            {
                material.SetTexture(k_BaseMap, map);
                material.SetTextureScale(k_BaseMap, Vector2.one * tiling);
            }

            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }

            if (color.a < 0.999f)
                MakeTransparent(material, false);

            material.enableInstancing = true;
            return Save(material, name);
        }

        public static Material Unlit(string name, Color color, Texture map = null, bool additive = false, bool doubleSided = false)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor(k_BaseColor, color);
            if (map != null)
                material.SetTexture(k_BaseMap, map);
            if (doubleSided)
                material.SetFloat("_Cull", (float)CullMode.Off);
            if (color.a < 0.999f || map != null || additive)
                MakeTransparent(material, additive);
            material.enableInstancing = true;
            return Save(material, name);
        }

        public static Material Particle(string name, Texture map, bool additive)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            material.SetColor(k_BaseColor, Color.white);
            material.SetTexture(k_BaseMap, map);
            MakeTransparent(material, additive);
            return Save(material, name);
        }

        public static Material Sky(string name, Color skyTint, Color ground, float atmosphere, float exposure, float sunSize)
        {
            var material = new Material(Shader.Find("Skybox/Procedural"));
            material.SetColor("_SkyTint", skyTint);
            material.SetColor("_GroundColor", ground);
            material.SetFloat("_AtmosphereThickness", atmosphere);
            material.SetFloat("_Exposure", exposure);
            material.SetFloat("_SunSize", sunSize);
            material.SetFloat("_SunSizeConvergence", 4f);
            material.SetFloat("_SunDisk", sunSize > 0f ? 1f : 0f);
            material.DisableKeyword("_SUNDISK_NONE");
            material.DisableKeyword("_SUNDISK_SIMPLE");
            material.DisableKeyword("_SUNDISK_HIGH_QUALITY");
            material.EnableKeyword(sunSize > 0f ? "_SUNDISK_SIMPLE" : "_SUNDISK_NONE");
            return Save(material, name);
        }

        static void MakeTransparent(Material material, bool additive)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            BaseShaderGUI.SetupMaterialBlendMode(material);
            material.SetShaderPassEnabled("ShadowCaster", false);
        }

        static Material Save(Material material, string name)
        {
            material.name = name;
            return EssencePaths.SaveAsset(material, $"{EssencePaths.Materials}/{name}.mat");
        }
    }
}
