using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Drives the real PerfumeRoom scene. "Grab" is a select through the scene's Interaction Manager
    /// with a stand-in direct interactor, which raises the same events as a hand or controller grab.
    /// Layer times are shortened for the test and restored afterwards.
    /// </summary>
    public class MoodRoomTests
    {
        const string k_ScenePath = "Assets/Scenes/PerfumeRoom.unity";

        MoodController m_Mood;
        PerfumeSession m_Session;
        PerfumeBottle[] m_Bottles;
        XRInteractionManager m_Manager;
        TMP_Text m_PanelTitle, m_PanelLayer;
        XRDirectInteractor m_HandA, m_HandB;
        LayerTimes[] m_SavedTimes;

        [UnitySetUp]
        public IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(k_ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("PerfumeRoom");
#endif
            yield return null;
            m_Mood = Object.FindFirstObjectByType<MoodController>();
            m_Session = Object.FindFirstObjectByType<PerfumeSession>();
            m_Bottles = Object.FindObjectsByType<PerfumeBottle>(FindObjectsSortMode.InstanceID).OrderBy(b => b.transform.position.x).ToArray();
            m_Manager = Object.FindFirstObjectByType<XRInteractionManager>();
            var panel = Object.FindFirstObjectByType<MoodInfoPanel>();
            Assert.IsNotNull(m_Mood, "MoodController missing");
            Assert.IsNotNull(m_Session, "PerfumeSession missing");
            Assert.AreEqual(3, m_Bottles.Length, "three bottles");
            Assert.IsNotNull(panel, "info panel missing");
            m_PanelTitle = panel.transform.Find("Title").GetComponent<TMP_Text>();
            m_PanelLayer = panel.transform.Find("Layer").GetComponent<TMP_Text>();

            m_SavedTimes = m_Bottles.Select(b => b.Profile.layerTimes).ToArray();
            foreach (var bottle in m_Bottles)
                bottle.Profile.layerTimes = new LayerTimes { heartAfter = 0.6f, baseAfter = 1.2f };

            m_HandA = StandIn("Test Hand A");
            m_HandB = StandIn("Test Hand B");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            for (var i = 0; m_SavedTimes != null && i < m_Bottles.Length; i++)
                m_Bottles[i].Profile.layerTimes = m_SavedTimes[i];
            yield return null;
        }

        XRDirectInteractor StandIn(string name)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(0f, 1.6f, -1.5f);
            go.AddComponent<SphereCollider>().isTrigger = true;
            return go.AddComponent<XRDirectInteractor>();
        }

        XRGrabInteractable Grab(PerfumeBottle bottle) => bottle.GetComponent<XRGrabInteractable>();

        static IEnumerator Wait(float seconds)
        {
            var end = Time.time + seconds;
            while (Time.time < end)
                yield return null;
        }

        [UnityTest]
        public IEnumerator StartsNeutral_WithIdlePanel()
        {
            Assert.AreSame(m_Mood.Neutral, m_Mood.Current);
            Assert.AreEqual("Pick up a bottle", m_PanelTitle.text);
            Assert.IsTrue(m_Bottles.All(b => Grab(b).isSelected && Grab(b).firstInteractorSelecting is XRSocketInteractor), "every bottle starts in its socket");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Holding_MovesTopHeartBase_AndReleaseReturnsToNeutral()
        {
            var bottle = m_Bottles[0];
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandA, Grab(bottle));
            yield return null;
            Assert.IsTrue(bottle.IsHeld);
            Assert.AreSame(bottle.Profile.top, m_Mood.Current, "grab starts the top notes");
            StringAssert.StartsWith("Top notes:", m_PanelLayer.text);
            Assert.AreEqual(bottle.Profile.displayName, m_PanelTitle.text);

            yield return Wait(0.8f);
            Assert.AreSame(bottle.Profile.heart, m_Mood.Current, "heart after the heart time");
            StringAssert.StartsWith("Heart notes:", m_PanelLayer.text);

            yield return Wait(0.7f);
            Assert.AreSame(bottle.Profile.@base, m_Mood.Current, "base after the base time");
            StringAssert.StartsWith("Base notes:", m_PanelLayer.text);

            m_Manager.SelectExit((IXRSelectInteractor)m_HandA, Grab(bottle));
            yield return null;
            yield return null;
            Assert.IsFalse(bottle.IsHeld);
            Assert.AreSame(m_Mood.Neutral, m_Mood.Current, "release blends back to neutral");
            Assert.AreEqual("Pick up a bottle", m_PanelTitle.text);
        }

        [UnityTest]
        public IEnumerator SecondBottle_SwitchesToItsTop_AndBackWhenReleased()
        {
            var first = m_Bottles[0];
            var second = m_Bottles[1];
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandA, Grab(first));
            yield return Wait(0.8f);
            Assert.AreSame(first.Profile.heart, m_Mood.Current);

            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, Grab(second));
            yield return null;
            Assert.AreSame(second.Profile.top, m_Mood.Current, "the newly grabbed perfume's top notes, straight from the current mood");

            m_Manager.SelectExit((IXRSelectInteractor)m_HandB, Grab(second));
            yield return null;
            yield return null;
            Assert.AreSame(first, m_Session.Active, "the bottle still in hand takes over");
            Assert.AreSame(first.Profile.top, m_Mood.Current);
        }

        [UnityTest]
        public IEnumerator HandToHand_KeepsTheLayer()
        {
            var bottle = m_Bottles[2];
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandA, Grab(bottle));
            yield return Wait(0.8f);
            Assert.AreSame(bottle.Profile.heart, m_Mood.Current);
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, Grab(bottle));
            yield return null;
            yield return null;
            Assert.IsTrue(bottle.IsHeld);
            Assert.AreSame(bottle.Profile.heart, m_Mood.Current, "passing the bottle does not restart it");
        }

        [UnityTest]
        public IEnumerator Spray_EmitsMist_WithinBudget()
        {
            var bottle = m_Bottles[1];
            var mist = bottle.GetComponentInChildren<ParticleSystem>();
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandA, Grab(bottle));
            yield return null;
            Grab(bottle).activated.Invoke(new ActivateEventArgs { interactorObject = m_HandA, interactableObject = Grab(bottle) });
            yield return null;
            Assert.Greater(mist.particleCount, 0, "mist burst");
            Assert.LessOrEqual(mist.particleCount, 150);
            yield return Wait(1.6f);
            Assert.AreEqual(0, mist.particleCount, "mist gone within 1.5 s");
        }

        [UnityTest]
        public IEnumerator Particles_StayWithinBudget_ThroughEveryLayer()
        {
            var peak = 0;
            foreach (var bottle in m_Bottles)
            {
                m_Manager.SelectEnter((IXRSelectInteractor)m_HandA, Grab(bottle));
                var end = Time.time + 1.6f;
                while (Time.time < end)
                {
                    peak = Mathf.Max(peak, Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Sum(p => p.particleCount));
                    yield return null;
                }

                m_Manager.SelectExit((IXRSelectInteractor)m_HandA, Grab(bottle));
                yield return null;
                yield return null;
            }

            Debug.Log($"[Perfume] Peak particles on screen during the test: {peak}");
            Assert.LessOrEqual(peak, 800);
        }

        /// <summary>Renders stills from the start point (neutral and each perfume's top and base) to Builds/Previews.</summary>
        [UnityTest]
        public IEnumerator CapturePreviews()
        {
            var camera = Object.FindFirstObjectByType<XROrigin>().Camera;
            Directory.CreateDirectory("Builds/Previews");
            yield return Wait(1f);
            s_ShotPosition = new Vector3(0f, 1.6f, -0.3f);
            s_ShotPitch = 18f;
            Shoot(camera, "warmup");
            File.Delete("Builds/Previews/Perfume_warmup.jpg");
            yield return Wait(0.5f);
            Shoot(camera, "0_Neutral");
            s_ShotPosition = new Vector3(0f, 1.3f, 0.35f);
            s_ShotPitch = 32f;
            Shoot(camera, "0_Bottles");
            s_ShotPosition = new Vector3(0f, 1.6f, -0.3f);
            s_ShotPitch = 18f;

            var times = new LayerTimes { heartAfter = 100f, baseAfter = 100f };
            foreach (var bottle in m_Bottles)
            {
                bottle.Profile.layerTimes = times;
                m_Manager.SelectEnter((IXRSelectInteractor)m_HandA, Grab(bottle));
                yield return Wait(3.2f);
                Shoot(camera, $"{bottle.Profile.name}_Top");
                bottle.Profile.layerTimes = new LayerTimes { heartAfter = 0f, baseAfter = 0f };
                yield return Wait(3.2f);
                Shoot(camera, $"{bottle.Profile.name}_Base");
                m_Manager.SelectExit((IXRSelectInteractor)m_HandA, Grab(bottle));
                yield return Wait(0.2f);
            }
        }

        static Vector3 s_ShotPosition = new Vector3(0f, 1.6f, -0.3f);
        static float s_ShotPitch = 18f;

        static void Shoot(Camera camera, string name)
        {
            // Without a headset the tracked pose driver does not move the camera; place it at eye height.
            // World space: without XR the rig adds the Starter Assets' default height offset.
            camera.transform.SetPositionAndRotation(s_ShotPosition, Quaternion.Euler(s_ShotPitch, 0f, 0f));
            var target = new RenderTexture(1280, 960, 24);
            var previous = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes($"Builds/Previews/Perfume_{name}.jpg", image.EncodeToJPG(85));
            RenderTexture.active = null;
            camera.targetTexture = previous;
            Object.Destroy(image);
            Object.Destroy(target);
        }
    }
}
