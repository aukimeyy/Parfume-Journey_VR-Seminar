#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Perfume;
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
        /// Phase 6.5: the same views before and after. In each tone the slab from behind and from the sides, the middle distance
        /// through a long lens and a Joshua trunk; the magnolia's bud at its faintest and brightest glow, and open; the
        /// plants before and after the naseberry. white.csv: how bright the magnolia's petals are (share of white).
        /// PERFUME_FAULTS picks the parts (land, magnolia, naseberry), so a run need not make them all.
        /// </summary>
        [UnityTest, Explicit("Writes pictures; run by name"), Timeout(1800000)]
        public IEnumerator Capture_Faults()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return StandInMojave();
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            var manager = Object.FindFirstObjectByType<XRInteractionManager>();
            var home = m_Camera.transform.position;
            var hand = new GameObject("Review Hand B").transform;
            hand.position = home + new Vector3(0f, -0.4f, -0.6f);
            hand.gameObject.AddComponent<SphereCollider>().isTrigger = true;
            var interactor = hand.gameObject.AddComponent<XRDirectInteractor>();
            var white = new List<string> { "picture,brightest 0.5 %,share over 0.95" };
            var parts = Setting("PERFUME_FAULTS", "land magnolia naseberry");
            for (var tone = 0; tone < 3 && parts.Contains("land"); tone++)
            {
                if (session.Layer != tone)
                    session.ChooseLayer(tone);
                yield return Seconds(4f);
                var name = new[] { "dawn", "midday", "sunset" }[tone];
                foreach (var (view, from, to, lens) in new[]
                {
                    ("slab_behind", new Vector3(0.3f, 1.6f, 2.9f), new Vector3(0f, 0.5f, 0.95f), 50f),
                    ("slab_behind_low", new Vector3(-0.9f, 1.2f, 2.4f), new Vector3(0f, 0.55f, 0.95f), 50f),
                    ("slab_left", new Vector3(-2.2f, 1.6f, 0.7f), new Vector3(0f, 0.5f, 0.9f), 50f),
                    ("slab_right", new Vector3(2.3f, 1.6f, 0.9f), new Vector3(0f, 0.5f, 0.9f), 50f),
                    ("slab_ahead", home, new Vector3(0f, 0.8f, 0.85f), 70f),
                })
                    yield return Look(name + "_" + view, from, to, lens);
                foreach (var (view, yaw) in new[] { ("far_ahead", 5f), ("far_left", -55f), ("far_right", 60f), ("far_behind", 175f) })
                    yield return Look(name + "_" + view, home, home + Quaternion.Euler(2.5f, yaw, 0f) * Vector3.forward, 22f);
                yield return Look(name + "_joshua", home, home + Quaternion.Euler(2f, 22.5f, 0f) * Vector3.forward, 20f);
            }

            if (parts.Contains("magnolia"))
            {
                session.ChooseLayer(1);
                yield return Seconds(4f);
                var magnolia = Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).Single(i => i.IngredientName == "Magnolia");
                var flower = magnolia.transform.Find("Bud").GetComponent<Renderer>().bounds.center;
                foreach (var (glow, lit) in new[] { ("faint", false), ("bright", true) })
                {
                    yield return Look("magnolia_bud_" + glow, home, flower, 12f, () => lit ? magnolia.GlowStrength > 0.97f : magnolia.GlowStrength < 0.28f);
                    White("magnolia_bud_" + glow);
                }

                yield return Look("magnolia_bud_from_the_spot", home, flower, 60f, () => magnolia.GlowStrength > 0.97f);
                // How the petals come out of the bud: the bloom held at a share of its time, then shut again.
                var bloom = magnolia.GetComponent<IngredientBloom>();
                foreach (var share in new[] { 0.08f, 0.2f, 0.4f, 0.7f })
                    yield return Look($"magnolia_opening_{share * 100f:0}", home, flower, 14f, () =>
                    {
                        bloom.Scrub(share);
                        return true;
                    });
                bloom.Scrub(-1f);
                yield return PickUp(magnolia, 7f);
                yield return Look("magnolia_open", home, magnolia.transform.Find("Open Flower").GetComponent<Renderer>().bounds.center, 14f);
                White("magnolia_open");
                File.WriteAllLines(Path.Combine(folder, "white.csv"), white);
                yield return Look("magnolia_open_from_the_spot", home, flower, 60f);
            }

            if (parts.Contains("naseberry"))
            {
                session.ChooseLayer(0);
                yield return Seconds(4f);
                var plants = new[] { ("ahead", 0f, 14f), ("left", -50f, 14f), ("right", 50f, 14f) };
                foreach (var (view, yaw, pitch) in plants)
                    yield return Look("naseberry_before_" + view, home, home + Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward, 60f);
                foreach (var half in Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).Where(i => i.IngredientName == "Naseberry"))
                    yield return PickUp(half, 3f);
                yield return Seconds(8f);
                foreach (var (view, yaw, pitch) in plants)
                    yield return Look("naseberry_picked_" + view, home, home + Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward, 60f);
            }

            Object.Destroy(hand.gameObject);

            IEnumerator PickUp(BaseIngredient item, float seconds)
            {
                var grab = item.GetComponent<XRGrabInteractable>();
                manager.SelectEnter((IXRSelectInteractor)interactor, grab);
                yield return Seconds(seconds);
                manager.SelectExit((IXRSelectInteractor)interactor, grab);
                for (var waited = 0f; !item.IsHome && waited < 10f; waited += Time.deltaTime)
                    yield return null;
                Assert.IsTrue(item.IsHome, $"{item.name} back in its place");
            }

            IEnumerator Look(string name, Vector3 from, Vector3 to, float lens, Func<bool> when = null)
            {
                var turn = Quaternion.LookRotation(to - from).eulerAngles;
                (m_Yaw, m_Pitch) = (turn.y, Mathf.DeltaAngle(0f, turn.x));
                m_Camera.fieldOfView = lens;
                yield return Seconds(0.3f);
                for (var waited = 0f; when != null && !when() && waited < 10f; waited += Time.deltaTime)
                    yield return null;
                for (var i = 0; i < 2; i++)
                {
                    m_Camera.transform.position = from;
                    yield return null;
                }

                m_Camera.transform.position = from;
                Capture();
                File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), m_Frame.EncodeToJPG(92));
                m_Camera.transform.position = home;
            }

            void White(string name)
            {
                // The middle of the picture holds the flower and leaves only.
                var light = m_Frame.GetPixels(k_Width / 4, k_Height / 4, k_Width / 2, k_Height / 2).Select(c => Mathf.Min(c.r, c.g, c.b)).OrderByDescending(v => v).ToArray();
                white.Add(FormattableString.Invariant($"{name},{light[light.Length / 200]:0.000},{light.Count(v => v > 0.95f) / (float)light.Length:0.000}"));
            }
        }
    }
}
#endif
