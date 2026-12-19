using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Perfume.Tests
{
    /// <summary>
    /// The post-survey panel in a real visit: it opens when the time in the world is up, hides the bottle, has no
    /// default answer, keeps Next locked until every row of a table is answered, and writes every answer to the visit's file.
    /// </summary>
    public class PostSurveyTests : PerfumeRoomFixture
    {
        PostSurveyPanel m_Survey;

        [UnitySetUp]
        public IEnumerator FindSurvey()
        {
            m_Survey = Object.FindFirstObjectByType<PostSurveyPanel>(FindObjectsInactive.Include);
            Assert.IsNotNull(m_Survey, "no post-survey panel in Core: run '6a Build Core'");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TimeUp_OpensTheSurvey_HidesTheBottle_BackToTheBoutiqueDoesNot()
        {
            m_Visit.WorldSeconds = 1000f;
            Assert.IsFalse(m_Survey.Shown, "hidden in the boutique");
            yield return HoldAndEnter();
            m_Menu.LeaveButton.onClick.Invoke();
            yield return WaitForShowroom();
            yield return Wait(0.5f);
            Assert.IsFalse(m_Survey.Shown, "a look back at the boutique is not the end");

            yield return WaitFor(() => m_Menu.PromptShown, 1f, "still in hand, so the prompt is back");
            m_Menu.EnterButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.InWorld, 10f, "in the world again");
            m_Visit.WorldSeconds = 0f;
            yield return WaitFor(() => m_Survey.Shown, 2f, "the survey opens when the time is up");
            Assert.AreEqual(PostSurveyPanel.Step.Intro, m_Survey.Current);
            Assert.IsFalse(m_Bottle.IsShown, "the bottle is out of the way");
        }

        [UnityTest]
        public IEnumerator EveryTable_NoDefault_NextLockedUntilAllRowsAnswered_AnswersWrittenToCsv()
        {
            yield return StartQuestions();
            Assert.IsFalse(m_Survey.CanGoBack, "no Back on the first table");

            for (var p = 0; p < PostSurveyItems.Pages.Count; p++)
            {
                var (first, count) = PostSurveyItems.Pages[p];
                Assert.AreEqual(p, m_Survey.Page);
                // Last row first: the order of answering must not matter.
                for (var r = count - 1; r >= 0; r--)
                {
                    var item = PostSurveyItems.All[first + r];
                    Assert.AreEqual(-1, m_Survey.ChoiceOf(first + r), $"{item.Code}: no answer selected when it appears");
                    Assert.IsFalse(m_Survey.CanGoOn, $"{item.Code}: Next locked while it is open");
                    m_Survey.Next();
                    Assert.AreEqual(p, m_Survey.Page, $"{item.Code}: cannot be skipped");
                    // Another click changes the answer.
                    Press($"Row {r + 1} Option 1");
                    Press($"Row {r + 1} Option {item.Options.Length}");
                }

                yield return null;
                Assert.AreEqual(p, m_Survey.Page, "stays until Next");
                Press("Next Button");
                yield return null;
            }

            Assert.AreEqual(PostSurveyPanel.Step.Done, m_Survey.Current);
            var lines = Log();
            var answers = lines.Where(l => l[1] == "answer").ToList();
            Assert.AreEqual(PostSurveyItems.All.Count, answers.Count, "one CSV line per question");
            foreach (var item in PostSurveyItems.All)
            {
                var line = answers.Single(l => l[2] == item.Code);
                Assert.AreEqual("T01_W2.csv", Path.GetFileName(m_Log.FilePath), "the participant's file");
                Assert.AreEqual(item.Value(item.Options.Length - 1).ToString(), line[3], $"{item.Code}: value");
            }

            Assert.AreEqual(1, lines.Count(l => l[1] == "survey_start"));
            Assert.AreEqual(1, lines.Count(l => l[1] == "survey_end"));
        }

        [UnityTest]
        public IEnumerator Back_ShowsEarlierAnswers_OnlyTheCorrectionAddsALine()
        {
            yield return StartQuestions();
            for (var r = 1; r <= 3; r++)
                Press($"Row {r} Option 2");
            Press("Next Button");
            Assert.AreEqual(1, m_Survey.Page);
            Assert.IsTrue(m_Survey.CanGoBack);
            Press("Back Button");
            Assert.AreEqual(0, m_Survey.Page);
            for (var i = 0; i < 3; i++)
                Assert.AreEqual(1, m_Survey.ChoiceOf(i), "earlier answer lit");
            Press("Row 2 Option 6");
            Press("Next Button");
            Assert.AreEqual(1, m_Survey.Page);
            Assert.IsFalse(m_Survey.CanGoOn, "the next table is still blank");

            var lines = Log().Where(l => l[1] == "answer").Select(l => $"{l[2]}={l[3]}").ToArray();
            CollectionAssert.AreEqual(new[] { "pi_1=2", "pi_2=2", "pi_3=2", "pi_2=6" }, lines, "the correction is the last line");
        }

        IEnumerator StartQuestions()
        {
            m_Survey.Open();
            yield return null;
            Press("Start Button");
            yield return null;
            Assert.AreEqual(PostSurveyPanel.Step.Asking, m_Survey.Current);
        }

        string[][] Log() => ReadShared(m_Log.FilePath).Select(l => l.Split(',')).ToArray();

        void Press(string buttonName)
        {
            var button = m_Survey.GetComponentsInChildren<Button>(true).Single(b => b.name == buttonName);
            Assert.IsTrue(button.gameObject.activeInHierarchy && button.interactable, $"{buttonName} can be pressed");
            button.onClick.Invoke();
        }

        /// <summary>Reads the CSV while the log still has it open for writing.</summary>
        static string[] ReadShared(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd().Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 0).ToArray();
        }
    }
}
