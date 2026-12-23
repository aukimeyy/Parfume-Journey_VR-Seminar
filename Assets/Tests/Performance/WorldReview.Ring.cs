#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Perfume;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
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

        /// <summary>
        /// Phase 6.4: the ingredients' tint on the mountains. Each tone's first view, then once per ingredient with its response
        /// running, and ring_tint.csv: the mountains' mean colour (sRGB, 0-255) and the sky tint of the responses so far.
        /// </summary>
        [UnityTest, Explicit("Writes pictures; run by name"), Timeout(1800000)]
        public IEnumerator Capture_RingResponses()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return StandInMojave();
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            var rig = Object.FindFirstObjectByType<WorldRig>();
            var manager = Object.FindFirstObjectByType<XRInteractionManager>();
            // Behind the visitor, so nothing in the hand stands before the mountains.
            var hand = new GameObject("Review Hand B").transform;
            hand.position = m_Camera.transform.position + new Vector3(0f, -0.4f, -0.6f);
            hand.gameObject.AddComponent<SphereCollider>().isTrigger = true;
            var interactor = hand.gameObject.AddComponent<XRDirectInteractor>();
            m_Camera.fieldOfView = 70f;
            (m_Yaw, m_Pitch) = (0f, 2f);
            var lines = new List<string> { "tone,after,red,green,blue,tint red,tint green,tint blue" };
            for (var tone = 0; tone < 3; tone++)
            {
                if (session.Layer != tone)
                    session.ChooseLayer(tone);
                yield return Seconds(4f);
                Note("nothing");
                foreach (var item in Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).Where(i => i.CanTake).OrderBy(i => i.name).ToArray())
                {
                    var grab = item.GetComponent<XRGrabInteractable>();
                    manager.SelectEnter((IXRSelectInteractor)interactor, grab);
                    yield return Seconds(8f);
                    Note(item.name);
                    manager.SelectExit((IXRSelectInteractor)interactor, grab);
                    yield return Seconds(2f);
                }
            }

            File.WriteAllLines(Path.Combine(folder, "ring_tint.csv"), lines);
            Object.Destroy(hand.gameObject);

            void Note(string after)
            {
                Capture();
                var name = new[] { "dawn", "midday", "sunset" }[session.Layer];
                File.WriteAllBytes(Path.Combine(folder, $"{name}_{after.ToLowerInvariant().Replace(' ', '_')}.jpg"), m_Frame.EncodeToJPG(90));
                // The slopes of the range ahead, between the trees.
                var slopes = m_Frame.GetPixels(500, k_Height - 396, 330, 34);
                var mean = slopes.Aggregate(Vector3.zero, (sum, c) => sum + new Vector3(c.r, c.g, c.b)) * (255f / slopes.Length);
                var tint = rig.Responses.SkyTint();
                lines.Add(FormattableString.Invariant($"{name},{after},{mean.x:0.0},{mean.y:0.0},{mean.z:0.0},{tint.r:0.000},{tint.g:0.000},{tint.b:0.000}"));
            }
        }
    }
}
#endif
