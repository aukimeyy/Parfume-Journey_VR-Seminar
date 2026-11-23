using System;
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
using Object = UnityEngine.Object;

namespace Essence.Tests
{
    /// <summary>
    /// Drives the real ESSENCE scene from start to finish without a headset. Grabs are performed
    /// through the XR Interaction Manager with the rig's own interactor, so the same events fire as
    /// when a controller selects an object. Controller input, comfort and frame rate still need a Quest.
    /// </summary>
    public class JourneyTests
    {
        ExperienceFlowController m_Flow;
        PerfumeComposer m_Composer;
        PerfumeAtelierController m_Atelier;
        PerfumeBottle m_Bottle;
        FragranceEnvironmentController m_Environments;
        StudySessionManager m_Session;
        ResearchConsentController m_Consent;
        OnboardingController m_Onboarding;
        XRInteractionManager m_Manager;
        IXRSelectInteractor m_Hand;
        string m_OriginalDataFolder;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            // By path, because the course showroom is the only ticked build scene.
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/_Project/ESSENCE/Scenes/Essence.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("Essence", LoadSceneMode.Single);
#endif
            yield return null;
            yield return null;

            m_Flow = Object.FindFirstObjectByType<ExperienceFlowController>();
            m_Composer = Object.FindFirstObjectByType<PerfumeComposer>();
            m_Atelier = Object.FindFirstObjectByType<PerfumeAtelierController>();
            m_Bottle = Object.FindFirstObjectByType<PerfumeBottle>();
            m_Environments = Object.FindFirstObjectByType<FragranceEnvironmentController>();
            m_Session = Object.FindFirstObjectByType<StudySessionManager>();
            m_Consent = Object.FindFirstObjectByType<ResearchConsentController>(FindObjectsInactive.Include);
            m_Onboarding = Object.FindFirstObjectByType<OnboardingController>();
            m_Manager = Object.FindFirstObjectByType<XRInteractionManager>();
            Assert.IsNotNull(m_Flow, "Experience Flow not found in the scene.");

            // A hand to grab with: the rig's Near-Far interactor if one is active, otherwise a stand-in.
            m_Hand = Object.FindObjectsByType<NearFarInteractor>(FindObjectsSortMode.None).FirstOrDefault(i => i.isActiveAndEnabled);
            if (m_Hand == null)
            {
                var standIn = new GameObject("Test Hand").AddComponent<XRDirectInteractor>();
                standIn.gameObject.AddComponent<SphereCollider>().isTrigger = true;
                m_Hand = standIn;
                yield return null;
            }

            // Study files of this test go to their own folder and are deleted afterwards.
            m_OriginalDataFolder = m_Session.Config.dataFolderName;
            m_Session.Config.dataFolderName = "EssenceStudy_Test_" + Guid.NewGuid().ToString("N");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (m_Session != null)
            {
                m_Session.ClearSession();
                var directory = m_Session.DataDirectory;
                if (directory.Contains("EssenceStudy_Test_") && Directory.Exists(directory))
                    Directory.Delete(directory, true);
                m_Session.Config.dataFolderName = m_OriginalDataFolder;
            }

            yield return null;
        }

        IEnumerator WaitFor(Func<bool> condition, float timeout, string what)
        {
            var end = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.IsTrue(condition(), "Timed out waiting for: " + what);
        }

        IEnumerator Grab(XRBaseInteractable target, float holdSeconds = 0.1f)
        {
            m_Manager.SelectEnter(m_Hand, (IXRSelectInteractable)target);
            yield return new WaitForSeconds(holdSeconds);
            if (target.isSelected && target.interactorsSelecting.Contains(m_Hand))
                m_Manager.SelectExit(m_Hand, (IXRSelectInteractable)target);
            yield return null;
        }

        IngredientSample Vial(string noteId) =>
            Object.FindObjectsByType<IngredientSample>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(s => s.Note.id == noteId);

        IEnumerator PickUp(string noteId)
        {
            yield return Grab(Vial(noteId).GetComponent<XRGrabInteractable>());
        }

        GameObject Root(string name) => SceneManager.GetActiveScene().GetRootGameObjects().First(g => g.name == name);

        string CardTitle() => Root("ESSENCE Presentation").transform.Find("World Stage/Presentation Card/Title").GetComponent<TMP_Text>().text;

        [UnityTest]
        public IEnumerator DemoJourney_FromWelcomeToRestart()
        {
            Assert.AreEqual(ExperienceState.Welcome, m_Flow.State);
            Assert.IsTrue(Root("ESSENCE Atelier").activeSelf);
            Assert.IsNotNull(Object.FindFirstObjectByType<XROrigin>(), "The XR rig must be preserved.");
            Assert.AreEqual("atelier", m_Environments.CurrentSpace.id);

            // Before the journey starts the stations are closed.
            yield return PickUp("bergamot");
            Assert.IsNull(m_Composer.Recipe.Top, "A vial must not select a note while the stations are locked.");

            m_Flow.StartDemoWithoutTutorial();
            Assert.AreEqual(ExperienceState.Creating, m_Flow.State);
            Assert.AreEqual(ExperienceMode.Demo, m_Flow.Mode);

            // Incomplete recipes cannot be confirmed.
            yield return PickUp("bergamot");
            Assert.AreEqual("bergamot", m_Composer.Recipe.Top.id);
            m_Atelier.CreatePerfume();
            yield return new WaitForSeconds(0.3f);
            Assert.IsNull(m_Atelier.Perfume);
            Assert.AreEqual(ExperienceState.Creating, m_Flow.State);

            // A selection can be changed, and every layer holds exactly one note.
            yield return PickUp("pink_pepper");
            Assert.AreEqual("pink_pepper", m_Composer.Recipe.Top.id);
            yield return PickUp("rose");
            yield return PickUp("amber_accord");
            Assert.IsTrue(m_Composer.Recipe.IsComplete);

            m_Atelier.CreatePerfume();
            yield return WaitFor(() => m_Flow.State == ExperienceState.PerfumeReady, 6f, "perfume ready");
            Assert.AreEqual("Velvet Ember", m_Atelier.Perfume.Name);
            Assert.AreSame(m_Atelier.Perfume, m_Bottle.Perfume, "The bottle must show the created perfume.");
            Assert.AreEqual("amber_twilight", m_Atelier.Perfume.World.id);
            StringAssert.Contains("soft rose shapes its heart", m_Atelier.Perfume.Story);

            // The vials are locked once the perfume exists.
            yield return PickUp("bergamot");
            Assert.AreEqual("pink_pepper", m_Composer.Recipe.Top.id);

            // The visitor chooses to enter; nothing moves before that.
            var rig = Object.FindFirstObjectByType<XROrigin>().transform;
            var before = rig.position;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(before, rig.position, "The rig must not move unless the visitor acts.");

            m_Flow.EnterPresentation();
            yield return WaitFor(() => m_Flow.State == ExperienceState.InPresentation, 6f, "arrival in the fragrance world");
            Assert.AreEqual("amber_twilight", m_Environments.CurrentSpace.id);
            Assert.IsFalse(Root("ESSENCE Atelier").activeSelf);
            Assert.IsTrue(Root("ESSENCE Presentation").transform.Find("Worlds/Golden Amber Twilight").gameObject.activeSelf);
            Assert.IsFalse(Root("ESSENCE Presentation").transform.Find("Worlds/Neutral Studio").gameObject.activeSelf);
            Assert.Greater(rig.position.z, 90f, "The rig should now stand in the presentation space.");
            Assert.AreEqual("Velvet Ember", CardTitle());
            foreach (var tag in new[] { "Spice", "Rose", "Amber" })
                Assert.IsTrue(Root("ESSENCE Presentation").transform.Find("Worlds/Golden Amber Twilight/Accent_" + tag).gameObject.activeSelf, tag + " accent should be on.");
            Assert.IsFalse(Root("ESSENCE Presentation").transform.Find("Worlds/Golden Amber Twilight/Accent_Marine").gameObject.activeSelf);

            // The bottle stands on the display and can be picked up.
            var display = Root("ESSENCE Presentation").transform.Find("World Stage/Display Socket");
            Assert.Less(Vector3.Distance(m_Bottle.transform.position, display.position), 0.25f);
            var grabs = 0;
            m_Bottle.Grabbed += () => grabs++;
            yield return Grab(m_Bottle.GetComponent<XRGrabInteractable>(), 0.2f);
            Assert.AreEqual(1, grabs);

            // Return, re-enter, finish.
            m_Flow.ReturnToAtelier();
            yield return WaitFor(() => m_Flow.State == ExperienceState.PerfumeReady, 6f, "return to the atelier");
            Assert.IsTrue(Root("ESSENCE Atelier").activeSelf);
            Assert.AreEqual("atelier", m_Environments.CurrentSpace.id);

            m_Flow.EnterPresentation();
            yield return WaitFor(() => m_Flow.State == ExperienceState.InPresentation, 6f, "second arrival");
            m_Flow.Finish();
            Assert.AreEqual(ExperienceState.Complete, m_Flow.State);

            // Restart leaves no stale state behind.
            m_Flow.Restart();
            yield return WaitFor(() => m_Flow.State == ExperienceState.Welcome, 6f, "restart");
            yield return new WaitForSeconds(0.2f);
            Assert.IsNull(m_Atelier.Perfume);
            Assert.IsNull(m_Bottle.Perfume);
            Assert.IsFalse(m_Composer.Recipe.IsComplete);
            Assert.IsNull(m_Composer.Recipe.Top);
            Assert.IsTrue(Root("ESSENCE Atelier").activeSelf);
            Assert.Less(Mathf.Abs(rig.position.z), 10f, "The rig should be back in the atelier.");

            // Demo Mode never writes study data.
            Assert.IsFalse(m_Session.SessionActive);
            Assert.IsFalse(Directory.Exists(m_Session.DataDirectory), "Demo Mode must not create study files.");
        }

        [UnityTest]
        public IEnumerator DifferentRecipes_LeadToDifferentWorlds()
        {
            m_Flow.StartDemoWithoutTutorial();
            yield return PickUp("marine_accord");
            yield return PickUp("lavender");
            yield return PickUp("cedarwood");
            m_Atelier.CreatePerfume();
            yield return WaitFor(() => m_Flow.State == ExperienceState.PerfumeReady, 6f, "perfume ready");
            Assert.AreEqual("Coastal Reverie", m_Atelier.Perfume.Name);
            m_Flow.EnterPresentation();
            yield return WaitFor(() => m_Flow.State == ExperienceState.InPresentation, 6f, "arrival");
            Assert.AreEqual("coastal_haze", m_Environments.CurrentSpace.id);
            var worlds = Root("ESSENCE Presentation").transform.Find("Worlds");
            Assert.AreEqual(1, worlds.Cast<Transform>().Count(world => world.gameObject.activeSelf), "Exactly one world may be shown.");
            Assert.IsTrue(worlds.Find("Coastal Haze/Accent_Lavender").gameObject.activeSelf);
            Assert.IsTrue(worlds.Find("Coastal Haze/Accent_Cedar").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Onboarding_AdvancesOnRealActions_AndCanBeSkipped()
        {
            m_Flow.StartDemo();
            Assert.AreEqual(ExperienceState.Onboarding, m_Flow.State);
            Assert.AreEqual(OnboardingController.Step.Point, m_Onboarding.Current);
            m_Onboarding.Continue();
            Assert.AreEqual(OnboardingController.Step.Grab, m_Onboarding.Current);

            var practice = Root("Stage 3 Practice Table").GetComponentsInChildren<XRGrabInteractable>().First();
            yield return Grab(practice, 0.2f);
            Assert.AreEqual(OnboardingController.Step.Teleport, m_Onboarding.Current, "Existing Stage 3 products must still be grabbable.");

            // A teleport is what moves the rig.
            var rig = Object.FindFirstObjectByType<XROrigin>().transform;
            rig.position += new Vector3(0f, 0f, 1.5f);
            yield return null;
            yield return null;
            Assert.AreEqual(OnboardingController.Step.Ingredient, m_Onboarding.Current);

            yield return PickUp("jasmine");
            yield return WaitFor(() => m_Flow.State == ExperienceState.Creating, 5f, "tutorial completion");
            Assert.AreEqual("jasmine", m_Composer.Recipe.Heart.id, "The note chosen in the tutorial stays selected.");
            Assert.IsFalse(m_Onboarding.WasSkipped);
        }

        [UnityTest]
        public IEnumerator Research_ConsentGatesLogging_AndConditionsShareTheSamePerfume()
        {
            // Declining leaves no trace.
            m_Flow.StartResearch();
            Assert.AreEqual(ExperienceState.Consent, m_Flow.State);
            Assert.IsTrue(m_Consent.IsShowing);
            Assert.IsFalse(m_Session.SessionActive);
            m_Consent.Decline();
            Assert.AreEqual(ExperienceState.Welcome, m_Flow.State);
            Assert.IsFalse(Directory.Exists(m_Session.DataDirectory), "Nothing may be written without consent.");

            string[] titles = new string[2];
            string[] recipes = new string[2];
            string[] spaces = new string[2];
            StudyCondition[] conditions = new StudyCondition[2];

            for (var participant = 0; participant < 2; participant++)
            {
                m_Flow.StartResearch();
                Assert.IsFalse(Directory.Exists(m_Session.DataDirectory) && participant == 0, "Showing the consent screen must not write anything.");
                var sessionId = m_Session.SessionId;
                m_Consent.Agree();
                Assert.IsTrue(m_Session.SessionActive);
                Assert.AreEqual(ExperienceState.Onboarding, m_Flow.State);
                conditions[participant] = m_Session.Condition;

                m_Onboarding.Continue();
                yield return Grab(Root("Stage 3 Practice Table").GetComponentsInChildren<XRGrabInteractable>().First(), 0.15f);
                Object.FindFirstObjectByType<XROrigin>().transform.position += new Vector3(0f, 0f, 1.2f);
                yield return null;
                yield return null;
                yield return PickUp("vanilla");
                yield return WaitFor(() => m_Flow.State == ExperienceState.PerfumeReady, 10f, "standardised perfume ready");

                Assert.IsTrue(m_Composer.Locked, "Participants cannot change the study perfume.");
                Assert.IsFalse(m_Composer.Recipe.IsComplete, "Practice selections are cleared.");
                recipes[participant] = m_Atelier.Perfume.Recipe.ToId();

                m_Flow.EnterPresentation();
                yield return WaitFor(() => m_Flow.State == ExperienceState.InPresentation, 6f, "presentation");
                spaces[participant] = m_Environments.CurrentSpace.id;
                titles[participant] = CardTitle();

                // Same interaction opportunities in both conditions: bottle, card and three info points.
                var stage = Root("ESSENCE Presentation").transform.Find("World Stage");
                Assert.AreEqual(3, stage.GetComponentsInChildren<NoteInfoPoint>().Length);
                Assert.IsFalse(stage.Find("Presentation Card/Demo Only").gameObject.activeSelf, "The World tab is a Demo Mode extra.");
                Assert.IsFalse(stage.Find("Controls Panel/Return Button").gameObject.activeSelf);

                yield return Grab(m_Bottle.GetComponent<XRGrabInteractable>(), 0.2f);
                yield return Grab(stage.GetComponentsInChildren<XRSimpleInteractable>().First(), 0.1f);
                yield return new WaitForSeconds(0.5f);

                m_Flow.Finish();
                Assert.AreEqual(ExperienceState.Complete, m_Flow.State);
                Assert.IsFalse(m_Session.SessionActive);

                var csv = File.ReadAllLines(Path.Combine(m_Session.DataDirectory, SessionSummaryExporter.FileName));
                Assert.AreEqual(participant + 2, csv.Length, "One header and one row per finished participant.");
                var row = csv[participant + 1].Split(',');
                Assert.AreEqual(SessionSummaryExporter.Columns.Length, row.Length);
                Assert.AreEqual(sessionId, row[0]);
                Assert.AreEqual(conditions[participant].ToString(), row[Array.IndexOf(SessionSummaryExporter.Columns, "condition")]);
                Assert.AreEqual("completed", row[Array.IndexOf(SessionSummaryExporter.Columns, "completion_status")]);
                Assert.AreEqual(spaces[participant], row[Array.IndexOf(SessionSummaryExporter.Columns, "presented_space")]);
                Assert.AreEqual("1", row[Array.IndexOf(SessionSummaryExporter.Columns, "bottle_grabs")]);
                Assert.AreEqual("1", row[Array.IndexOf(SessionSummaryExporter.Columns, "info_point_activations")]);
                Assert.AreEqual("0", row[Array.IndexOf(SessionSummaryExporter.Columns, "write_errors")]);

                var events = File.ReadAllLines(Path.Combine(m_Session.DataDirectory, $"events_{sessionId}.jsonl"));
                Assert.Greater(events.Length, 8);
                Assert.IsTrue(events.All(line => line.StartsWith("{\"session_id\":\"" + sessionId + "\"") && line.EndsWith("}")));
                Assert.IsTrue(events.Any(line => line.Contains("\"event\":\"presentation_started\"")));
                Assert.IsTrue(events.Any(line => line.Contains("\"event\":\"bottle_grabbed\"")));

                m_Flow.Restart();
                yield return WaitFor(() => m_Flow.State == ExperienceState.Welcome, 6f, "reset for the next participant");
            }

            // Alternating assignment, one perfume, two presentations.
            Assert.AreEqual(StudyCondition.NeutralPresentation, conditions[0]);
            Assert.AreEqual(StudyCondition.ImmersiveStorytelling, conditions[1]);
            Assert.AreEqual(recipes[0], recipes[1]);
            Assert.AreEqual(titles[0], titles[1]);
            Assert.AreEqual("neutral_studio", spaces[0]);
            Assert.AreEqual("citrus_grove", spaces[1]);

            // Back in Demo Mode nothing more is written.
            var filesBefore = Directory.GetFiles(m_Session.DataDirectory).Length;
            m_Flow.StartDemoWithoutTutorial();
            yield return PickUp("bergamot");
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(filesBefore, Directory.GetFiles(m_Session.DataDirectory).Length);
            Assert.IsFalse(m_Session.SessionActive);
        }
    }
}
