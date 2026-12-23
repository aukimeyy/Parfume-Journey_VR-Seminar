#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Perfume;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Performance.Tests
{
    public partial class WorldReview
    {
        /// <summary>
        /// Drafts of the mountains (and of a sky) in the real scene, before anything in Assets is replaced: the pictures
        /// T_Ring_&lt;Tone&gt;_L/R.png and T_Sky_Mojave_&lt;Tone&gt;.png in PERFUME_RING_DIR take the place of today's for this run
        /// only. Same views as <see cref="Capture_Distance"/>.
        /// </summary>
        [UnityTest, Explicit("Writes pictures; run by name"), Timeout(1800000)]
        public IEnumerator Preview_Distance()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            var drafts = Setting("PERFUME_RING_DIR", "");
            Assert.IsTrue(Directory.Exists(drafts), "PERFUME_RING_DIR names the folder with the drafts");
            Directory.CreateDirectory(folder);
            yield return StandInMojave();
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            var sky = Object.FindFirstObjectByType<WorldRig>().transform.Find("Sky").GetComponent<Renderer>().sharedMaterial;
            var renderer = Array.Find(Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None), r => r.name == "Distance Ring");
            // A copy, so the asset stays as it is.
            var ring = renderer.sharedMaterial = new Material(renderer.sharedMaterial);
            var made = new List<Object> { ring };

            void Swap(Material material, string slot, string file, TextureWrapMode wrap)
            {
                var path = Path.Combine(drafts, file);
                if (!File.Exists(path))
                    return;
                var picture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapModeU = wrap, wrapModeV = TextureWrapMode.Clamp, anisoLevel = 2 };
                picture.LoadImage(File.ReadAllBytes(path));
                EditorUtility.CompressTexture(picture, TextureFormat.ASTC_6x6, TextureCompressionQuality.Normal);
                material.SetTexture(slot, picture);
                made.Add(picture);
            }

            m_Camera.fieldOfView = 70f;
            var cost = new List<string> { "tone,view,draw calls,triangles" };
            var tones = new[] { "Dawn", "Midday", "Sunset" };
            for (var tone = 0; tone < 3; tone++)
            {
                Swap(ring, $"_{tones[tone]}Left", $"T_Ring_{tones[tone]}_L.png", TextureWrapMode.Clamp);
                Swap(ring, $"_{tones[tone]}Right", $"T_Ring_{tones[tone]}_R.png", TextureWrapMode.Clamp);
                Swap(sky, $"_Sky{tones[tone]}", $"T_Sky_Mojave_{tones[tone]}.png", TextureWrapMode.Repeat);
                if (session.Layer != tone)
                    session.ChooseLayer(tone);
                yield return Seconds(4f);
                yield return PhotographDistance(folder, tones[tone].ToLowerInvariant(), cost);
            }

            File.WriteAllLines(Path.Combine(folder, "cost.csv"), cost);
            foreach (var thing in made)
                Object.Destroy(thing);
        }
    }
}
#endif
