using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Loads the real PerfumeRoom. "Grab" is a select through the scene's Interaction Manager with a
    /// stand-in direct interactor, which raises the same events as a hand or controller grab; the menu's
    /// buttons are pressed through their onClick, the same call a ray or poke click ends in.
    /// </summary>
    public abstract class PerfumeRoomFixture
    {
        protected const string ScenePath = "Assets/Scenes/PerfumeRoom.unity";
        protected const string TemplateWorld = "Assets/Scenes/Worlds/PerfumeWorld_Template.unity";
        protected static readonly int Reveal = Shader.PropertyToID("_PerfumeReveal");

        protected PerfumeSession m_Session;
        protected PerfumeWorldManager m_Worlds;
        protected PerfumeMenu m_Menu;
        protected PerfumeBottle m_Bottle;
        protected XRInteractionManager m_Manager;
        protected XRDirectInteractor m_HandA, m_HandB;
        protected Renderer m_TableTop;

        [UnitySetUp]
        public IEnumerator Load()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("PerfumeRoom");
#endif
            yield return null;
            // The start panel hides the bottles until a personal ID is confirmed.
            var idPanel = Object.FindFirstObjectByType<ParticipantIdPanel>();
            if (idPanel != null)
                Assert.IsTrue(idPanel.Submit("T01"), "start panel refused the test ID");
            // The post-survey opens after the first Back and hides the bottles; handling tests leave worlds
            // many times, so it stays off unless a test switches it on (PostSurveyTests).
            var survey = Object.FindFirstObjectByType<PostSurveyPanel>(FindObjectsInactive.Include);
            if (survey != null)
                survey.enabled = false;
            m_Session = Object.FindFirstObjectByType<PerfumeSession>();
            m_Worlds = Object.FindFirstObjectByType<PerfumeWorldManager>();
            m_Menu = Object.FindFirstObjectByType<PerfumeMenu>();
            m_Bottle = BottleNamed("Mojave Ghost");
            m_Manager = Object.FindFirstObjectByType<XRInteractionManager>();
            Assert.IsNotNull(m_Session, "PerfumeSession missing");
            Assert.IsNotNull(m_Worlds, "PerfumeWorldManager missing");
            Assert.IsNotNull(m_Menu, "PerfumeMenu missing");
            Assert.IsNotNull(m_Bottle, "no Mojave Ghost bottle on the table");
            m_TableTop = GameObject.Find("Perfume Table/Top").GetComponent<Renderer>();

            m_HandA = StandIn("Test Hand A", new Vector3(0.12f, 1.3f, 0.3f));
            m_HandB = StandIn("Test Hand B", new Vector3(-0.3f, 1.4f, 0.2f));
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.timeScale = 1f;
            if (m_Worlds != null)
                yield return m_Worlds.DropPreload();
            yield return null;
        }

        protected static PerfumeBottle[] Bottles() => Object.FindObjectsByType<PerfumeBottle>(FindObjectsSortMode.None).OrderBy(b => b.transform.position.x).ToArray();

        protected static PerfumeBottle BottleNamed(string displayName) => Bottles().FirstOrDefault(b => b.Profile != null && b.Profile.displayName == displayName);

        static XRDirectInteractor StandIn(string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.AddComponent<SphereCollider>().isTrigger = true;
            return go.AddComponent<XRDirectInteractor>();
        }

        protected static XRGrabInteractable Grab(PerfumeBottle bottle) => bottle.GetComponent<XRGrabInteractable>();

        protected IEnumerator Hold(PerfumeBottle bottle = null)
        {
            bottle = bottle != null ? bottle : m_Bottle;
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandA, Grab(bottle));
            yield return null;
            Assert.IsTrue(bottle.IsHeld);
        }

        /// <summary>Picks the bottle up, waits for the prompt, presses Enter and waits until the world is all around.</summary>
        protected IEnumerator HoldAndEnter(PerfumeBottle bottle = null)
        {
            yield return Hold(bottle);
            yield return WaitFor(() => m_Menu.PromptShown, 1f, "the Enter prompt shows while holding");
            m_Menu.EnterButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.InWorld, 8f, "in the world");
        }

        protected IEnumerator Let(XRDirectInteractor hand, IXRSelectInteractable what)
        {
            m_Manager.SelectExit((IXRSelectInteractor)hand, what);
            yield return null;
            yield return null;
        }

        protected static IEnumerator Wait(float seconds)
        {
            var end = Time.time + seconds;
            while (Time.time < end)
                yield return null;
        }

        protected static IEnumerator WaitFor(System.Func<bool> condition, float timeout, string what)
        {
            var end = Time.time + timeout;
            while (!condition() && Time.time < end)
                yield return null;
            Assert.IsTrue(condition(), what);
        }
    }
}
