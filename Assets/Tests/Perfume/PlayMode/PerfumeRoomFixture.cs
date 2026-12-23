using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Loads the real Core scene and starts a visit to the Mojave Ghost world, so the showroom is there when a
    /// test begins. "Grab" is a select through the scene's Interaction Manager with a stand-in direct
    /// interactor, which raises the same events as a hand or controller grab; the menu's buttons are pressed
    /// through their onClick, the same call a ray or poke click ends in. Every world is switched on here,
    /// whatever the registry's "In Build" ticks say, and the session files go to a temporary folder.
    /// </summary>
    public abstract class PerfumeRoomFixture
    {
        protected const string ScenePath = Showroom.ScenePath;
        protected const string TemplateWorld = "Assets/Scenes/Worlds/PerfumeWorld_Template.unity";
        protected static readonly int Reveal = Shader.PropertyToID("_PerfumeReveal");

        protected SessionManager m_Visit;
        protected SessionLogger m_Log;
        protected PerfumeSession m_Session;
        protected PerfumeWorldManager m_Worlds;
        protected PerfumeMenu m_Menu;
        protected PerfumeBottle m_Bottle;
        protected XRInteractionManager m_Manager;
        protected XRDirectInteractor m_HandA, m_HandB;

        /// <summary>The world code the visit starts with; 0 stops at the start panel.</summary>
        protected virtual int WorldCode => 2;

        /// <summary>Leaving the world ends a visit and opens the survey. Handling tests go in and out many times, so it is off for them.</summary>
        protected virtual bool LeavingEndsTheVisit => false;

        protected static string LogFolder => Path.Combine(Application.temporaryCachePath, "PerfumeTestLogs");

        [UnitySetUp]
        public IEnumerator Load()
        {
            Time.timeScale = 1f;
            SessionLogger.Folder = LogFolder;
            if (Directory.Exists(LogFolder))
                Directory.Delete(LogFolder, true);
            yield return LoadCore();
            if (WorldCode > 0)
                yield return StartVisit(WorldCode);
        }

        protected IEnumerator LoadCore()
        {
            if (m_Worlds != null)
                yield return m_Worlds.Loader.DropPreload();
            yield return WorldLoader.Begin(SessionManager.ScenePath, LoadSceneMode.Single);
            yield return null;
            FindCore();
        }

        protected void FindCore()
        {
            m_Visit = Object.FindFirstObjectByType<SessionManager>();
            m_Log = Object.FindFirstObjectByType<SessionLogger>();
            m_Session = Object.FindFirstObjectByType<PerfumeSession>();
            m_Worlds = Object.FindFirstObjectByType<PerfumeWorldManager>();
            m_Menu = Object.FindFirstObjectByType<PerfumeMenu>();
            m_Manager = Object.FindFirstObjectByType<XRInteractionManager>();
            Assert.IsNotNull(m_Visit, "SessionManager missing");
            Assert.IsNotNull(m_Log, "SessionLogger missing");
            Assert.IsNotNull(m_Session, "PerfumeSession missing");
            Assert.IsNotNull(m_Worlds, "PerfumeWorldManager missing");
            Assert.IsNotNull(m_Menu, "PerfumeMenu missing");
            m_Visit.Registry = Object.Instantiate(m_Visit.Registry);
            foreach (var world in m_Visit.Registry.worlds)
                world.inBuild = true;
            m_HandA = StandIn("Test Hand A", new Vector3(0.12f, 1.3f, 0.3f));
            m_HandB = StandIn("Test Hand B", new Vector3(-0.3f, 1.4f, 0.2f));
        }

        protected IEnumerator StartVisit(int code)
        {
            Assert.IsTrue(m_Visit.Begin("T01", code, out var message), $"the visit did not start: {message}");
            m_Visit.enabled = LeavingEndsTheVisit;
            yield return WaitForShowroom();
        }

        protected IEnumerator WaitForShowroom()
        {
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.Entrance, 20f, "the showroom");
            m_Bottle = m_Session.Assigned;
            Assert.IsNotNull(m_Bottle, "no bottle leads to the assigned world");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.timeScale = 1f;
            if (m_Worlds != null)
                yield return m_Worlds.Loader.DropPreload();
            if (m_Log != null)
                m_Log.Close("test");
            SessionLogger.Folder = null;
            yield return null;
        }

        protected static Renderer TableTop()
        {
            var top = GameObject.Find("Perfume Table/Top");
            return top != null ? top.GetComponent<Renderer>() : null;
        }

        /// <summary>The showroom scene still exists. Unity reports isLoaded = false some frames before its objects are gone.</summary>
        protected static bool ShowroomLoaded() => SceneManager.GetSceneByPath(ScenePath).IsValid();

        protected static PerfumeBottle[] Bottles() => Object.FindObjectsByType<PerfumeBottle>(FindObjectsSortMode.None).OrderBy(b => b.transform.position.x).ToArray();

        protected static PerfumeBottle BottleNamed(string displayName) => Bottles().FirstOrDefault(b => b.Profile != null && b.Profile.displayName == displayName);

        /// <summary>The loaded world's ingredient of this name (its first piece, if it has several).</summary>
        protected static BaseIngredient Ingredient(string name)
        {
            var ingredient = Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).FirstOrDefault(i => i.IngredientName == name);
            Assert.IsNotNull(ingredient, $"the world has no {name}");
            return ingredient;
        }

        /// <summary>After a return: every hand was emptied, the cap is on, and the bottle floats to its riser by itself.</summary>
        protected IEnumerator WaitForBottleHome()
        {
            yield return WaitFor(() => m_Bottle.IsHome, 5f, "the bottle floats back to its riser");
            yield return WaitFor(() => m_Session.Active == null, 1f, "nothing active");
            Assert.IsFalse(m_Bottle.IsHeld, "not in a hand");
            Assert.IsTrue(m_Bottle.Cap.IsOn, "with its cap on");
        }

        protected static XRDirectInteractor StandIn(string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.AddComponent<SphereCollider>().isTrigger = true;
            return go.AddComponent<XRDirectInteractor>();
        }

        /// <summary>Which hand of the rig in Core a test uses.</summary>
        public enum HandSide { Left, Right }

        protected static HandSide OtherSide(HandSide side) => side == HandSide.Left ? HandSide.Right : HandSide.Left;

        /// <summary>
        /// Puts a stand-in interactor on the rig's own left or right hand, so what it holds finds that hand's
        /// <see cref="TrackedHand"/>. The hand is switched on and counts as tracked until the test says otherwise: with no
        /// headset, XR Hands would report it as lost one frame later.
        /// </summary>
        protected static TrackedHand OnRigHand(HandSide side, XRDirectInteractor standIn)
        {
            var modality = Object.FindFirstObjectByType<XRInputModalityManager>(FindObjectsInactive.Include);
            Assert.IsNotNull(modality, "the rig has no input modality manager");
            var root = side == HandSide.Left ? modality.leftHand : modality.rightHand;
            root.SetActive(true);
            foreach (var events in root.GetComponentsInChildren<XRHandTrackingEvents>(true))
                events.enabled = false;
            var hand = root.GetComponent<TrackedHand>();
            Assert.IsNotNull(hand, $"the rig's {side} hand has no TrackedHand");
            hand.OnTrackingChanged(true);
            standIn.transform.SetParent(root.transform, true);
            return hand;
        }

        /// <summary>Takes the cap off and parks it 20 cm beside the bottle, where it neither falls nor floats back: for tests of the spray.</summary>
        protected void ParkCap()
        {
            m_Bottle.Cap.TakeOff(new Vector3(-0.2f, 0.05f, 0f));
            m_Bottle.Cap.GetComponent<Rigidbody>().isKinematic = true;
        }

        protected static XRGrabInteractable Grab(PerfumeBottle bottle) => bottle.GetComponent<XRGrabInteractable>();

        protected IEnumerator Hold()
        {
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandA, Grab(m_Bottle));
            yield return null;
            Assert.IsTrue(m_Bottle.IsHeld);
        }

        protected XRGrabInteractable CapGrab => m_Bottle.Cap.GetComponent<XRGrabInteractable>();

        /// <summary>With the bottle in hand A, takes the cap off with hand B and carries it to <paramref name="at"/>; hand B keeps it.</summary>
        protected IEnumerator TakeCapOff(Vector3 at)
        {
            yield return WaitFor(() => CapGrab.enabled, 1f, "the cap can be taken while the bottle is held");
            m_HandB.transform.position = m_Bottle.Cap.Seat.position + Vector3.up * 0.01f;
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, CapGrab);
            yield return null;
            Assert.IsFalse(m_Bottle.Cap.IsOn, "the cap came off");
            m_HandB.transform.position = at;
            yield return WaitFor(() => Vector3.Distance(m_Bottle.Cap.transform.position, at) < 0.01f, 1f, "the cap follows hand B");
        }

        /// <summary>Picks the bottle up, waits for the prompt, presses Enter and waits until only the world is there.</summary>
        protected IEnumerator HoldAndEnter()
        {
            yield return Hold();
            yield return WaitFor(() => m_Menu.PromptShown, 1f, "the Enter prompt shows while holding");
            m_Menu.EnterButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.InWorld && !ShowroomLoaded(), 20f, "in the world, showroom gone");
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
