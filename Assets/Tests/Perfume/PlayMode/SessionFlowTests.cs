using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Perfume.Tests
{
    /// <summary>
    /// A whole visit, for every world code: start panel, showroom, Enter, world, time up. Also what goes into
    /// the session file, the way back to the boutique, and starting the next visitor.
    /// </summary>
    public class SessionFlowTests : PerfumeRoomFixture
    {
        protected override int WorldCode => 0;

        /// <summary>The file's lines as (event, object, value), without the header.</summary>
        (string evt, string obj, string value)[] Rows()
        {
            using var reader = new StreamReader(new FileStream(m_Log.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
            var lines = reader.ReadToEnd().Split('\n').Where(l => l.Length > 0).ToArray();
            Assert.AreEqual("time,event,object,value", lines[0]);
            return lines.Skip(1).Select(l => l.Split(',')).Select(c => (c[1], c[2], c[3])).ToArray();
        }

        static int Count((string evt, string obj, string value)[] rows, string evt) => rows.Count(r => r.evt == evt);

        [UnityTest]
        public IEnumerator FullVisit_OneWorldAtATime_EverythingLogged([Values(1, 2, 3, 4)] int code)
        {
            Assert.AreEqual(1, SceneManager.sceneCount, "only Core at the start panel");
            yield return StartVisit(code);
            m_Visit.WorldSeconds = 4f;
            var world = m_Visit.World.scenePath;
            Assert.AreEqual(ScenePath, SceneManager.GetActiveScene().path, "the showroom's lighting settings count");
            yield return WaitFor(() => m_Worlds.Loader.IsPreloaded, 10f, "the world waits in memory during the tutorial");
            Assert.AreEqual(world, m_Worlds.Loader.HeldPath, "and it is the assigned one");
            Assert.AreEqual(0, PerfumeWorldManager.CountLoadedWorlds(), "but not shown yet");

            yield return HoldAndEnter();
            Assert.IsTrue(m_Bottle.IsHeld, "the bottle stayed in the hand");
            Assert.AreEqual(world, SceneManager.GetActiveScene().path, "the world is the active scene");
            Assert.AreEqual(2, SceneManager.sceneCount, "Core and the world, nothing else");
            Assert.AreEqual(1, PerfumeWorldManager.CountLoadedWorlds());

            yield return WaitFor(() => m_Visit.Ended, 8f, "the time runs out");
            Assert.AreEqual(1, m_Worlds.MaxWorldsLoaded, "never more than one world");
            Assert.IsTrue(Object.FindFirstObjectByType<PostSurveyPanel>().Shown, "the post-survey");
            yield return WaitFor(() => !m_Menu.TonesShown, 1f, "no tone panel any more");
            m_Session.Leave();
            m_Session.ChooseLayer(2);
            Assert.IsTrue(m_Session.Entered && m_Session.Layer == 0, "nothing leads anywhere after the end");

            Assert.AreEqual($"T01_W{code}.csv", Path.GetFileName(m_Log.FilePath));
            var rows = Rows();
            Assert.AreEqual("session_start", rows[0].evt);
            foreach (var once in new[] { "session_start", "world_start", "world_end", "grab", "enter", "survey_start" })
                Assert.AreEqual(1, Count(rows, once), once);
            Assert.Greater(Count(rows, "gaze"), 4, "gaze twice a second");
            Assert.IsTrue(rows.Where(r => r.evt == "gaze").All(r => r.value == "0" || r.value == "1"));
            Assert.AreEqual(0, m_Log.WriteErrors);
        }

        [UnityTest]
        public IEnumerator StartPanel_AsksForTheIdOnly_AndOpensTheReadyWorld()
        {
            var panel = Object.FindFirstObjectByType<ParticipantIdPanel>();
            foreach (var key in "7T0")
                panel.Type(key);
            Assert.AreEqual("T0", panel.Typed, "a letter first, then numbers");
            Assert.IsFalse(panel.OkButton.interactable, "not complete yet");
            panel.Type('1');
            panel.OkButton.onClick.Invoke();
            Assert.IsTrue(panel.Checking);
            panel.ChangeButton.onClick.Invoke();
            Assert.IsFalse(panel.Checking, "back to the keypad");
            panel.OkButton.onClick.Invoke();

            // The fixture switches all four worlds on; the panel must not guess which one is meant.
            panel.StartButton.onClick.Invoke();
            Assert.IsFalse(m_Visit.Running);
            StringAssert.StartsWith("More than one world is ready", panel.Hint);
            Assert.IsFalse(Directory.Exists(LogFolder), "nothing is written before the start");

            foreach (var world in m_Visit.Registry.worlds)
                world.inBuild = world.code == 2;
            panel.OkButton.onClick.Invoke();
            panel.StartButton.onClick.Invoke();
            Assert.IsTrue(m_Visit.Running);
            Assert.IsFalse(panel.Shown);
            yield return WaitForShowroom();
            Assert.AreEqual("T01_W2.csv", Path.GetFileName(m_Log.FilePath));
        }

        [UnityTest]
        public IEnumerator BackToTheBoutique_StopsTheClock_AndOnlyLeadsBackToTheSameWorld()
        {
            yield return StartVisit(2);
            m_Visit.WorldSeconds = 1000f;
            yield return HoldAndEnter();
            yield return Wait(1f);
            m_Menu.LeaveButton.onClick.Invoke();
            yield return WaitForShowroom();
            var stopped = m_Visit.WorldTime;
            Assert.Greater(stopped, 0.9f);
            yield return Wait(1.5f);
            Assert.AreEqual(stopped, m_Visit.WorldTime, "the time in the world stands still in the boutique");
            Assert.AreEqual(3, Bottles().Count(b => b.DisplayOnly), "the other bottles still lead nowhere");
            yield return WaitFor(() => m_Worlds.Loader.IsPreloaded, 10f, "the same world waits again");

            yield return WaitFor(() => m_Menu.PromptShown, 1f, "still in hand, so the prompt is back");
            m_Menu.EnterButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.InWorld, 10f, "in the world again");
            yield return Wait(0.5f);
            Assert.Greater(m_Visit.WorldTime, stopped, "and the time goes on");
            var rows = Rows();
            Assert.AreEqual(1, Count(rows, "world_start"), "one start");
            Assert.AreEqual(2, Count(rows, "enter"));
            Assert.AreEqual(1, Count(rows, "leave"));
            Assert.AreEqual(0, Count(rows, "world_end"));
        }

        [UnityTest]
        public IEnumerator BackInTheBoutique_TheBottleFindsItsRiser()
        {
            yield return StartVisit(2);
            for (var round = 0; round < 3; round++)
            {
                yield return HoldAndEnter();
                yield return Let(m_HandA, Grab(m_Bottle));
                yield return WaitFor(() => m_Bottle.IsAway, 4f, "on the rock");
                m_Menu.LeaveButton.onClick.Invoke();
                yield return WaitForShowroom();
                yield return WaitFor(() => m_Bottle.IsHome, 5f, $"home on the new riser, round {round + 1}");
                yield return WaitFor(() => m_Session.Active == null, 1f, "nothing active");
                Assert.AreEqual(4, Bottles().Length, "no second copy of the bottle");
            }
        }

        [UnityTest]
        public IEnumerator Gaze_IsOneWhenTheHeadPointsAtTheBottle()
        {
            yield return StartVisit(2);
            var head = Camera.main.transform;
            head.position = new Vector3(m_Bottle.transform.position.x, 1.5f, 0.2f);
            head.LookAt(m_Bottle.transform.position + Vector3.up * 0.05f);
            yield return Wait(1.2f);
            Assert.AreEqual(("gaze", "Mojave Ghost", "1"), Rows().Last(r => r.evt == "gaze"));
            head.rotation = Quaternion.LookRotation(Vector3.back);
            yield return Wait(1.2f);
            Assert.AreEqual("0", Rows().Last(r => r.evt == "gaze").value);
        }

        [UnityTest]
        public IEnumerator Finish_ClosesTheFile_AndTheNextVisitGetsItsOwn()
        {
            yield return StartVisit(2);
            m_Visit.WorldSeconds = 0.5f;
            yield return HoldAndEnter();
            yield return WaitFor(() => m_Visit.Ended, 4f, "the time runs out");
            m_Log.WriteKeyMoment("test strip");
            m_Log.WriteAnswer("Q1", "5");
            var first = m_Log.FilePath;
            var old = m_Visit;
            Object.FindFirstObjectByType<PostSurveyPanel>().FinishButton.onClick.Invoke();
            yield return WaitFor(() => old == null, 10f, "Core starts again");
            yield return null;
            var lines = File.ReadAllLines(first);
            StringAssert.Contains(",key_moment,test strip,", lines[lines.Length - 3]);
            StringAssert.Contains(",answer,Q1,5", lines[lines.Length - 2]);
            StringAssert.EndsWith(",session_end,,finished", lines[lines.Length - 1]);

            FindCore();
            Assert.IsTrue(Object.FindFirstObjectByType<ParticipantIdPanel>().Shown, "the start panel for the next visitor");
            Assert.AreEqual(1, SceneManager.sceneCount, "only Core again");
            yield return StartVisit(2);
            Assert.AreEqual("T01_W2_2.csv", Path.GetFileName(m_Log.FilePath), "the first file is kept");
        }

        [UnityTest]
        public IEnumerator PlayInTheShowroomAlone_OpensCore()
        {
            yield return WorldLoader.Begin(ScenePath, LoadSceneMode.Single);
            yield return WaitFor(() => SceneManager.GetActiveScene().path == SessionManager.ScenePath, 5f, "Core opened instead");
            yield return null;
            FindCore();
            Assert.IsFalse(m_Visit.Running);
        }
    }
}
