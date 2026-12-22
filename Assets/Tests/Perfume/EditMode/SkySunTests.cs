using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>
    /// Phase 5.1: the sun painted in each Mojave sky stands where the tone's light comes from. The baked shadows use the
    /// same tone values, so sky, light and shadows agree.
    /// </summary>
    public class SkySunTests
    {
        const string k_Profile = "Assets/Perfume/Profiles/MojaveGhost.asset";
        // Bright clouds round the sunset sun pull its brightest spot up by about 3.5 degrees.
        const float k_Tolerance = 5f;

        [TestCase(0, "Dawn")]
        [TestCase(1, "Midday")]
        [TestCase(2, "Sunset")]
        public void TheSkysSun_StandsWhereTheLightComesFrom(int index, string tone)
        {
            var strip = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(strip.LoadImage(File.ReadAllBytes($"Assets/Perfume/Textures/Sky/T_Sky_Mojave_{tone}.png")));
                Assert.AreEqual(4096, strip.width, "sharp enough for a full turn");

                var pixels = strip.GetPixels32();
                int Brightness(int i) => 2 * pixels[i].r + 7 * pixels[i].g + pixels[i].b;
                var limit = Enumerable.Range(0, pixels.Length).Max(Brightness) * 0.98f;
                var sum = Vector3.zero;
                for (var i = 0; i < pixels.Length; i++)
                    if (Brightness(i) >= limit)
                        sum += Direction((i % strip.width + 0.5f) / strip.width, (i / strip.width + 0.5f) / strip.height);

                var light = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(k_Profile).World(index);
                var toSun = Quaternion.Euler(light.sunPitch, light.sunYaw + 180f, 0f) * Vector3.back;
                Assert.Less(Vector3.Angle(sum, toSun), k_Tolerance, "degrees between the sky's sun and the light");
            }
            finally
            {
                Object.DestroyImmediate(strip);
            }
        }

        /// <summary>The mapping of Perfume/Sky Photo: a full turn wide, from 8 degrees below the horizon to straight up.</summary>
        static Vector3 Direction(float u, float v)
        {
            var yaw = (u - 0.5f) * 2f * Mathf.PI;
            var up = (v * 98f - 8f) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(up) * Mathf.Sin(yaw), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Cos(yaw));
        }
    }
}
