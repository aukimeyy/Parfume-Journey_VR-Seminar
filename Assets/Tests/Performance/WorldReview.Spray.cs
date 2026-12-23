#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using Perfume;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Performance.Tests
{
    public partial class WorldReview
    {
        static readonly float[] k_PuffTimes = { 0.03f, 0.1f, 0.25f, 0.5f, 1f };

        /// <summary>
        /// One puff per tone from the held bottle, at five moments, from the visitor's eyes and from the side: a still of
        /// each, and one sheet per tone (eyes above, side below, time from left to right). It only calls the bottle's own
        /// spray, so it shows whatever mist the prefab has: run it before and after a change, with two PERFUME_REVIEW_DIRs.
        /// </summary>
        [UnityTest, Explicit("Writes pictures; run by name"), Timeout(1800000)]
        public IEnumerator Capture_Spray()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return Begin();
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            Assert.IsTrue(m_Visit.Begin("T01", 2, out var message), message);
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.Entrance, "the showroom");
            var bottle = session.Assigned;
            Grab(bottle);
            yield return Frames(10);
            session.Enter();
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.InWorld && SceneManager.sceneCount == 2, "the world, alone with Core");
            bottle.Cap.TakeOff(Vector3.down * 0.6f);
            bottle.Cap.GetComponent<Rigidbody>().isKinematic = true;
            var nozzle = bottle.GetComponentInChildren<ParticleSystem>().transform;
            m_Frame = new Texture2D(k_Width, k_Height, TextureFormat.RGBA32, false);
            var sheet = new Texture2D(k_PuffTimes.Length * k_Width / 2, k_Height, TextureFormat.RGBA32, false);
            var view = m_Camera.fieldOfView;

            for (var tone = 0; tone < 3; tone++)
            {
                session.ChooseLayer(tone);
                yield return Seconds(4f);
                Time.captureFramerate = 100;
                yield return Seconds(0.1f);
                Assert.IsTrue(bottle.Spray(), "a puff");
                var start = Time.time;
                for (var shot = 0; shot < k_PuffTimes.Length; shot++)
                {
                    while (Time.time - start < k_PuffTimes[shot] - 0.005f)
                    {
                        Aim();
                        yield return null;
                    }

                    var target = nozzle.position + nozzle.forward * 0.12f;
                    var eyes = m_Camera.transform.position;
                    foreach (var (name, row, from, angle) in new[] { ("eyes", 1, eyes, 50f), ("side", 0, target + nozzle.right * 0.5f, 45f) })
                    {
                        m_Camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(target - from));
                        m_Camera.fieldOfView = angle;
                        Capture();
                        Shoot(folder, $"spray_{k_ToneFiles[tone]}_{name}_{Mathf.RoundToInt(k_PuffTimes[shot] * 100f):000}");
                        Blit(m_Frame, sheet, shot * k_Width / 2, row * k_Height / 2);
                    }

                    m_Camera.fieldOfView = view;
                    Aim();
                }

                Time.captureFramerate = 0;
                File.WriteAllBytes(Path.Combine(folder, $"spray_{k_ToneFiles[tone]}.jpg"), sheet.EncodeToJPG(90));
            }

            Object.Destroy(sheet);
        }
    }
}
#endif
