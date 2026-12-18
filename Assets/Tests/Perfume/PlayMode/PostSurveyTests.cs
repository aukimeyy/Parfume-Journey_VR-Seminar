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
    /// The post-survey panel in the real PerfumeRoom: it opens after leaving the world, hides the bottles, has no
    /// default answer, moves on only when a question is answered, and writes every answer to the participant's CSV.
    /// </summary>
    public class PostSurveyTests : PerfumeRoomFixture
    {
        PostSurveyPanel m_Survey;

        [UnitySetUp]
        public IEnumerator FindSurvey()
        {
            m_Survey = Object.FindFirstObjectByType<PostSurveyPanel>(FindObjectsInactive.Include);
            Assert.IsNotNull(m_Survey, "no post-survey panel in PerfumeRoom: run '6c Add Post-Survey Panel'");
            // The fixture switches the survey off for the handling tests; these tests need it.
            m_Survey.enabled = true;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Back_OpensSurveyInShowroom_HidesBottles()
        {
            Assert.IsFalse(m_Survey.Shown, "survey hidden before the world");
            yield return HoldAndEnter();
            Assert.IsFalse(m_Survey.Shown, "survey hidden inside the world");
            m_Menu.LeaveButton.onClick.Invoke();
            yield return WaitFor(() => m_Survey.Shown, m_Worlds.ExitSeconds + 3f, "survey opens after Back");
            Assert.AreEqual(PerfumeWorldManager.State.Entrance, m_Worlds.Current);
            Assert.AreEqual(PostSurveyPanel.Step.Intro, m_Survey.Current);
            foreach (var bottle in Bottles())
                Assert.IsFalse(bottle.IsShown, $"{bottle.name} hidden during the survey");
        }

        [UnityTest]
        public IEnumerator EveryQuestion_NoDefault_MovesOnOnlyWhenAnswered_AnswerWrittenToCsv()
        {
            yield return StartQuestions();
            Assert.IsFalse(m_Survey.CanGoBack, "no Back on the first question");
            yield return Wait(1f);
            Assert.AreEqual(0, m_Survey.Index, "waits for an answer");

            for (var i = 0; i < PostSurveyItems.All.Count; i++)
            {
                var item = PostSurveyItems.All[i];
                Assert.AreEqual(i, m_Survey.Index);
                Assert.AreEqual(-1, m_Survey.Choice, $"{item.Code}: no answer selected when it appears");
                Press($"Option {item.Options.Length}");
                // A double click must not change this answer or answer the next question.
                Press("Option 1");
                Assert.AreEqual(item.Options.Length - 1, m_Survey.Choice, $"{item.Code}: second click ignored");
                yield return WaitFor(() => !m_Survey.Advancing, 2f, $"{item.Code}: moves on by itself");
            }

            Assert.AreEqual(PostSurveyPanel.Step.Done, m_Survey.Current);
            var lines = Log();
            var answers = lines.Where(l => l[3] == "answer").ToList();
            Assert.AreEqual(PostSurveyItems.All.Count, answers.Count, "one CSV line per question");
            foreach (var item in PostSurveyItems.All)
            {
                var line = answers.Single(l => l[4] == item.Code);
                Assert.AreEqual("T01", line[2], $"{item.Code}: participant ID");
                Assert.AreEqual(item.Value(item.Options.Length - 1).ToString(), line[5], $"{item.Code}: value");
            }

            Assert.AreEqual(1, lines.Count(l => l[3] == "survey_start"));
            Assert.AreEqual(1, lines.Count(l => l[3] == "survey_end"));
        }

        [UnityTest]
        public IEnumerator Back_ShowsEarlierAnswer_CorrectionIsTheLastLine()
        {
            yield return StartQuestions();
            Press("Option 2");
            yield return WaitFor(() => m_Survey.Index == 1, 2f, "second question");
            Assert.IsTrue(m_Survey.CanGoBack);
            Press("Back Button");
            Assert.AreEqual(0, m_Survey.Index);
            Assert.AreEqual(1, m_Survey.Choice, "earlier answer lit");
            Press("Option 6");
            yield return WaitFor(() => m_Survey.Index == 1, 2f, "second question again");
            Assert.AreEqual(-1, m_Survey.Choice, "the next question is still blank");

            var values = Log().Where(l => l[3] == "answer" && l[4] == "pi_1").Select(l => l[5]).ToArray();
            CollectionAssert.AreEqual(new[] { "2", "6" }, values, "the correction is the last line");
        }

        IEnumerator StartQuestions()
        {
            m_Survey.Open();
            yield return null;
            Press("Start Button");
            yield return null;
            Assert.AreEqual(PostSurveyPanel.Step.Asking, m_Survey.Current);
        }

        static string[][] Log() => ReadShared(Object.FindFirstObjectByType<StudyLog>().FilePath).Select(l => l.Split(',')).ToArray();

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
