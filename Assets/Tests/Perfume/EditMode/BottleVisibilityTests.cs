using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Perfume.Tests
{
    /// <summary>
    /// The glass must stay visible from every side, whatever is behind it. Draws the real bottle from 48 angles. Since
    /// Phase 4 the glass is clear (spec E), so its inside may look like a plain pale background, as real clear glass does;
    /// what must never happen is the glass vanishing (the Phase 2 bug). So: at most 75 % of the whole glass may look like
    /// the background from any of the 48 views, and in the side views (pitch -15 to 40, the bottle seen against something
    /// behind it) its outline must stand out: at most 25 % of the edge band like the background. From straight above or
    /// below, clear glass over a white surface is close to white, as it really is; the black cap and the label mark the
    /// bottle there. Set PERFUME_REVIEW_DIR to keep the pictures.
    /// </summary>
    public class BottleVisibilityTests
    {
        const int k_Size = 256;
        const float k_Same = 10f / 255f;
        const float k_MaxLost = 0.75f;
        const float k_MaxEdgeLost = 0.25f;
        const int k_EdgeBand = 3;

        Camera m_Camera;
        RenderTexture m_Target;

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);
            RenderSettings.fog = false;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(35f, 150f, 0f);
            m_Camera = new GameObject("Camera").AddComponent<Camera>();
            m_Camera.clearFlags = CameraClearFlags.SolidColor;
            m_Camera.nearClipPlane = 0.01f;
            m_Camera.fieldOfView = 20f;
            m_Target = new RenderTexture(k_Size, k_Size, 24) { antiAliasing = 4 };
            m_Camera.targetTexture = m_Target;
        }

        [TearDown]
        public void TearDown()
        {
            m_Camera.targetTexture = null;
            m_Target.Release();
            Object.DestroyImmediate(m_Target);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [TestCase("Dawn sky", 0.96f, 0.80f, 0.72f)]
        [TestCase("Desert ground", 0.53f, 0.47f, 0.44f)]
        [TestCase("Midday sky", 0.35f, 0.50f, 0.75f)]
        [TestCase("Showroom wall", 0.92f, 0.90f, 0.87f)]
        [TestCase("Dark rock", 0.12f, 0.11f, 0.12f)]
        public void Glass_StaysVisibleFromEverySide(string background, float r, float g, float b)
        {
            var backdrop = new Color(r, g, b);
            m_Camera.backgroundColor = backdrop;
            var bottle = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Perfume/Prefabs/MojaveGhost_Bottle.prefab"));
            var parts = bottle.GetComponentsInChildren<MeshRenderer>(true);
            var glass = parts.First(p => p.name == "GlassBody");
            var liquid = parts.First(p => p.name == "Liquid");
            var glassMaterial = glass.sharedMaterial;
            var marker = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            marker.SetColor("_BaseColor", r > 0.5f && b > 0.5f ? Color.green : Color.magenta);
            var centre = glass.bounds.center + Vector3.up * 0.012f;
            var views = new List<string>();
            var sheet = new Texture2D(k_Size * 8, k_Size * 6, TextureFormat.RGB24, false);
            var index = 0;
            foreach (var pitch in new[] { -50f, -15f, 0f, 15f, 40f, 70f })
            {
                for (var yaw = 0f; yaw < 360f; yaw += 45f, index++)
                {
                    var forward = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
                    m_Camera.transform.SetPositionAndRotation(centre - forward * 0.4f, Quaternion.LookRotation(forward));

                    foreach (var p in parts)
                        p.enabled = false;
                    var empty = Shot();
                    glass.enabled = true;
                    glass.sharedMaterial = marker;
                    var silhouette = Shot();
                    foreach (var p in parts)
                        p.enabled = p != glass && p != liquid;
                    var solids = Shot();
                    foreach (var p in parts)
                        p.enabled = true;
                    glass.sharedMaterial = glassMaterial;
                    var full = Shot();

                    // Only where nothing but glass and liquid is in front of the background.
                    var clear = Enumerable.Range(0, full.Length).Where(i => Difference(silhouette[i], empty[i]) > 0.2f && Difference(solids[i], empty[i]) < 0.004f).ToList();
                    Assert.Greater(clear.Count, 1000, $"yaw {yaw}, pitch {pitch}: no glass found");
                    var lost = clear.Count(i => Difference(full[i], empty[i]) < k_Same) / (float)clear.Count;
                    // The edge band: glass pixels within a few pixels of where the glass ends.
                    bool Inside(int x, int y) => x >= 0 && y >= 0 && x < k_Size && y < k_Size && Difference(silhouette[y * k_Size + x], empty[y * k_Size + x]) > 0.2f;
                    var edge = clear.Where(i =>
                    {
                        int x = i % k_Size, y = i / k_Size;
                        return !Inside(x + k_EdgeBand, y) || !Inside(x - k_EdgeBand, y) || !Inside(x, y + k_EdgeBand) || !Inside(x, y - k_EdgeBand);
                    }).ToList();
                    var edgeLost = edge.Count == 0 ? 0f : edge.Count(i => Difference(full[i], empty[i]) < k_Same) / (float)edge.Count;
                    var side = pitch >= -15f && pitch <= 40f;
                    if (lost > k_MaxLost || (side && edgeLost > k_MaxEdgeLost))
                        views.Add($"yaw {yaw}, pitch {pitch}: {lost:P0} of the glass, {edgeLost:P0} of its outline");
                    sheet.SetPixels(index % 8 * k_Size, (5 - index / 8) * k_Size, k_Size, k_Size, full);
                }
            }

            var folder = System.Environment.GetEnvironmentVariable("PERFUME_REVIEW_DIR");
            if (!string.IsNullOrEmpty(folder))
                File.WriteAllBytes(Path.Combine(folder, $"bottle_{background.Replace(' ', '_').ToLowerInvariant()}.jpg"), sheet.EncodeToJPG(88));
            Object.DestroyImmediate(sheet);
            Object.DestroyImmediate(marker);
            Assert.IsEmpty(views, $"{background}: the glass (over {k_MaxLost:P0}) or, from the side, its outline (over {k_MaxEdgeLost:P0}) cannot be told from the background at {string.Join("; ", views)}");
        }

        Color[] Shot()
        {
            m_Camera.Render();
            RenderTexture.active = m_Target;
            var texture = new Texture2D(k_Size, k_Size, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, k_Size, k_Size), 0, 0);
            RenderTexture.active = null;
            var pixels = texture.GetPixels();
            Object.DestroyImmediate(texture);
            return pixels;
        }

        static float Difference(Color a, Color b) => Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b));
    }
}
