#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using Perfume;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;

namespace Performance.Tests
{
    /// <summary>Stills of the Blanche world, as Capture_Bookmarks makes them of the Mojave. PERFUME_REVIEW_DIR is the folder.</summary>
    public partial class WorldReview
    {
        // name, eye position, yaw, pitch, height of the view in degrees
        static readonly (string name, Vector3 eye, float yaw, float pitch, float view)[] k_BlancheViews =
        {
            ("ahead", new Vector3(0f, 1.6f, 0f), 0f, 5f, 70f), ("left", new Vector3(0f, 1.6f, 0f), -60f, 8f, 70f), ("right", new Vector3(0f, 1.6f, 0f), 55f, 12f, 70f),
            ("behind", new Vector3(0f, 1.6f, 0f), 180f, 4f, 70f), ("table", new Vector3(0.2f, 1.45f, 0.25f), 14f, 34f, 45f), ("roses", new Vector3(-1.9f, 1.3f, 0.5f), -50f, 18f, 45f),
        };

        [UnityTest, Explicit("Writes pictures; run by name"), Timeout(1800000)]
        public IEnumerator Capture_Blanche()
        {
            const int code = 3;
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return Begin();
            m_Visit.Registry = Object.Instantiate(m_Visit.Registry);
            m_Visit.Registry.Find(code).inBuild = true;
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            Assert.IsTrue(m_Visit.Begin("T01", code, out var message), message);
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.Entrance, "the showroom");
            Assert.AreEqual("Blanche", session.Assigned.Profile.displayName, "code 3 is Blanche's bottle");
            Grab(session.Assigned);
            yield return Frames(10);
            session.Enter();
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.InWorld && SceneManager.sceneCount == 2, "the world, alone with Core");
            m_Interactor.interactionManager.SelectExit((IXRSelectInteractor)m_Interactor, session.Assigned.GetComponent<XRGrabInteractable>());
            yield return WaitFor(() => session.Assigned.IsAway, "the rock");
            m_Frame = new Texture2D(k_Width, k_Height, TextureFormat.RGBA32, false);
            for (var tone = 0; tone < 3; tone++)
            {
                session.ChooseLayer(tone);
                yield return Seconds(4f);
                foreach (var v in k_BlancheViews)
                {
                    m_Camera.fieldOfView = v.view;
                    yield return null;
                    m_Camera.transform.SetPositionAndRotation(v.eye, Quaternion.Euler(v.pitch, v.yaw, 0f));
                    Capture();
                    Shoot(folder, $"{new[] { "1_top", "2_heart", "3_base" }[tone]}_{v.name}");
                }
            }
        }
    }
}
#endif
