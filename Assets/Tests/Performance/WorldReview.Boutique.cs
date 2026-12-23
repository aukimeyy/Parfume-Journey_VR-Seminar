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
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Performance.Tests
{
    public partial class WorldReview
    {
        /// <summary>
        /// Phase 6.6: the boutique before and after. The table from the standing spot and from close by, the wall around the
        /// light (as seen, and with its brightness steps drawn apart), the ENTER panel with the bottle in the hand for three
        /// eye heights, and the survey. boutique.csv: how much of each picture is burnt to white.
        /// </summary>
        [UnityTest, Explicit("Writes pictures; run by name"), Timeout(1800000)]
        public IEnumerator Capture_Boutique()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return Begin();
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            Assert.IsTrue(m_Visit.Begin("T01", 2, out var message), message);
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.Entrance, "the showroom");
            yield return Seconds(1f);
            m_Frame = new Texture2D(k_Width, k_Height, TextureFormat.RGBA32, false);
            var home = m_Camera.transform.position;
            var rows = new List<string> { "picture,share at pure white,brightest 1 %,middle" };

            yield return Look("table_from_the_spot", home, new Vector3(0f, 0.95f, 0.85f), 60f);
            yield return Look("table_close", new Vector3(-0.1f, 1.35f, 0.25f), new Vector3(-0.1f, 0.92f, 0.75f), 50f);
            yield return Look("table_from_the_side", new Vector3(-0.95f, 1.35f, 0.2f), new Vector3(0f, 0.9f, 0.85f), 50f);
            yield return Look("table_card", home, new Vector3(0.19f, 1.07f, 0.95f), 30f);
            yield return Look("wall_ahead", home, new Vector3(0f, 1.9f, 3f), 70f);
            Steps("wall_ahead_steps");
            yield return Look("wall_left", home, new Vector3(-3f, 1.8f, 0.8f), 70f);
            Steps("wall_left_steps");

            foreach (var eyes in new[] { 1.45f, 1.6f, 1.8f })
            {
                // The whole visitor is that much shorter or taller, the hand with the bottle too.
                m_Feet = Vector3.up * (eyes - k_EyeHeight);
                (m_Yaw, m_Pitch) = (0f, 20f);
                yield return Seconds(0.5f);
                Grab(session.Assigned);
                yield return Seconds(1f);
                yield return Look($"enter_eyes_{eyes * 100f:0}", new Vector3(home.x, eyes, home.z), new Vector3(0f, eyes - 0.35f, 0.85f), 75f, 0.8f);
                // The panel finds its place as it appears: let it go and come back for the next eye height.
                m_Interactor.interactionManager.SelectExit((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)m_Interactor,
                    session.Assigned.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>());
                yield return Seconds(4f);
            }

            // The survey as it is after a visit: in the boutique that is loaded again, without its cards.
            m_Feet = Vector3.zero;
            Grab(session.Assigned);
            yield return Frames(10);
            session.Enter();
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.InWorld, "the world");
            yield return Seconds(1f);
            session.Leave();
            var survey = Object.FindFirstObjectByType<PostSurveyPanel>(FindObjectsInactive.Include);
            yield return WaitFor(() => survey.Shown, "the survey");
            yield return Seconds(1f);
            yield return Look("survey_intro", home, new Vector3(0f, 1.25f, 0.85f), 75f);
            survey.GetComponentsInChildren<Button>(true).Single(b => b.name == "Start Button").onClick.Invoke();
            yield return Look("survey_table", home, new Vector3(0f, 1.25f, 0.85f), 75f);
            yield return Look("survey_look_down", home, new Vector3(0.1f, 0.95f, 0.85f), 60f);
            File.WriteAllLines(Path.Combine(folder, "boutique.csv"), rows);

            IEnumerator Look(string name, Vector3 from, Vector3 to, float lens, float wait = 0.3f)
            {
                var turn = Quaternion.LookRotation(to - from).eulerAngles;
                (m_Yaw, m_Pitch) = (turn.y, Mathf.DeltaAngle(0f, turn.x));
                m_Camera.fieldOfView = lens;
                yield return Seconds(wait);
                yield return null;
                m_Camera.transform.position = from;
                Capture();
                File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), m_Frame.EncodeToJPG(94));
                m_Camera.transform.position = home;
                var light = m_Frame.GetPixels().Select(c => Mathf.Min(c.r, c.g, c.b)).OrderByDescending(v => v).ToArray();
                rows.Add(FormattableString.Invariant($"{name},{light.Count(v => v > 0.996f) / (float)light.Length:0.000},{light[light.Length / 100]:0.000},{light[light.Length / 2]:0.000}"));
            }

            // The last picture with its brightness steps 24 times as far apart, so bands that a headset shows can be seen here.
            void Steps(string name)
            {
                var steps = new Texture2D(k_Width, k_Height, TextureFormat.RGBA32, false);
                steps.SetPixels(m_Frame.GetPixels().Select(c => new Color(Mathf.Repeat(c.r * 24f, 1f), Mathf.Repeat(c.g * 24f, 1f), Mathf.Repeat(c.b * 24f, 1f))).ToArray());
                steps.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), steps.EncodeToJPG(94));
                Object.Destroy(steps);
            }
        }
    }
}
#endif
