#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Perfume;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Performance.Tests
{
    public partial class WorldReview
    {
        static readonly (string name, Vector2 at)[] k_StripPlaces =
        {
            ("before", new Vector2(0.3f, 0.66f)),
            ("A_between_bottle_and_tray", new Vector2(0.15f, 0.62f)), // chosen
            ("B_left_of_the_bottle", new Vector2(-0.2f, 0.62f)),
            ("C_right_of_the_tray", new Vector2(0.56f, 0.64f)),
        };

        /// <summary>
        /// Phase 6.3: the smell strip on its stone at each candidate place, from the standing spot, in every tone: a still
        /// of each, one sheet (places from left to right, tones from top to bottom) and strip_places.csv, how many degrees
        /// lie between the strip and the nearest thing on the slab for three eye heights (negative: one covers the other).
        /// </summary>
        [UnityTest, Explicit("Writes pictures; run by name"), Timeout(1800000)]
        public IEnumerator Capture_StripPlaces()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return StandInMojave();
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            var paper = Object.FindFirstObjectByType<TestPaper>().transform;
            var parts = new[] { paper, paper.parent.Find("Test Paper Rest"), paper.parent.Find("Test Paper Stone") };
            var from = parts.Select(p => p.position).ToArray();
            var origin = new Vector2(paper.position.x, paper.position.z);
            var turns = parts.Select(p => p.rotation).ToArray();
            var sheet = new Texture2D(k_StripPlaces.Length * k_Width / 2, 3 * k_Height / 2, TextureFormat.RGBA32, false);
            var rows = new List<string> { "place,tone,eye_m,nearest,gap_deg,reach_right_m,reach_left_m" };
            var view = m_Camera.fieldOfView;
            m_Camera.fieldOfView = 60f;
            for (var tone = 0; tone < 3; tone++)
            {
                session.ChooseLayer(tone);
                yield return Seconds(4f);
                for (var place = 0; place < k_StripPlaces.Length; place++)
                {
                    var (name, at) = k_StripPlaces[place];
                    // It faces the standing spot, as the builder sets it.
                    var turn = Quaternion.AngleAxis((Mathf.Atan2(at.x, at.y) - Mathf.Atan2(origin.x, origin.y)) * Mathf.Rad2Deg, Vector3.up);
                    for (var i = 0; i < parts.Length; i++)
                        parts[i].SetPositionAndRotation(from[i] + new Vector3(at.x - origin.x, 0f, at.y - origin.y), turn * turns[i]);
                    m_Camera.transform.SetPositionAndRotation(Vector3.up * k_EyeHeight, Quaternion.Euler(36f, 10f, 0f));
                    yield return null;
                    Capture();
                    Shoot(folder, $"strip_{name}_{k_ToneFiles[tone]}");
                    Blit(m_Frame, sheet, place * k_Width / 2, (2 - tone) * k_Height / 2);
                    foreach (var height in new[] { 1.45f, 1.6f, 1.8f })
                    {
                        var (nearest, gap) = NearestToTheStrip(paper, session, tone, Vector3.up * height);
                        var middle = paper.position;
                        rows.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4:0.0},{5:0.00},{6:0.00}", name, tone, height, nearest, gap,
                            Vector3.Distance(middle, new Vector3(0.18f, height - 0.22f, 0f)), Vector3.Distance(middle, new Vector3(-0.18f, height - 0.22f, 0f))));
                    }
                }
            }

            m_Camera.fieldOfView = view;
            File.WriteAllBytes(Path.Combine(folder, "strip_places.jpg"), sheet.EncodeToJPG(90));
            File.WriteAllLines(Path.Combine(folder, "strip_places.csv"), rows);
            Object.Destroy(sheet);
        }

        /// <summary>Seen from the eyes, the free angle between the strip and the nearest ingredient, tray, bottle or tone panel.</summary>
        static (string, float) NearestToTheStrip(Transform paper, PerfumeSession session, int tone, Vector3 eyes)
        {
            var strip = Seen(Corners(paper.GetComponentInChildren<Renderer>()), eyes);
            var others = Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).Where(i => !i.InBoutique && i.Layer == tone)
                .Select(i => (i.name, Seen(i.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).SelectMany(Corners), eyes))).ToList();
            others.Add(("Bottle", Seen(session.Assigned.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).SelectMany(Corners), eyes)));
            var tray = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name == "Still Life" && r.sharedMaterial.name.EndsWith($"_{tone}")).ToArray();
            Assert.AreEqual(1, tray.Length, "the tone's tray");
            others.Add(("Tray", Seen(Corners(tray[0]), eyes)));
            var panel = GameObject.Find("Tone Panel");
            if (panel != null)
            {
                var corners = new Vector3[4];
                ((RectTransform)panel.transform).GetWorldCorners(corners);
                others.Add(("Tone panel", Seen(corners, eyes)));
            }

            return others.Select(o => (o.Item1, Gap(strip, o.Item2))).OrderBy(o => o.Item2).First();
        }

        static IEnumerable<Vector3> Corners(Renderer renderer)
        {
            var box = renderer.localBounds;
            for (var i = 0; i < 8; i++)
                yield return renderer.transform.TransformPoint(box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
        }

        /// <summary>The box round some points in degrees from the eyes: across and up.</summary>
        static Rect Seen(IEnumerable<Vector3> points, Vector3 eyes)
        {
            var angles = points.Select(p => p - eyes).Select(d => new Vector2(Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude)) * Mathf.Rad2Deg).ToArray();
            return Rect.MinMaxRect(angles.Min(a => a.x), angles.Min(a => a.y), angles.Max(a => a.x), angles.Max(a => a.y));
        }

        static float Gap(Rect a, Rect b) => Mathf.Max(Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax), Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
    }
}
#endif
