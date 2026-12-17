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
    /// The post-survey panel in the real PerfumeRoom: it opens after Back, hides the bottles, has no default
    /// answer, keeps Next locked until an answer is chosen, and writes every answer to the participant's CSV.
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
        public IEnumerator EveryQuestion_NoDefault_NextLocked_AnswerWrittenToCsv()
        {
            m_Survey.Open();
            yield return null;
            Press("Start Button");
            yield return null;
            Assert.AreEqual(PostSurveyPanel.Step.Asking, m_Survey.Current);

            for (var i = 0; i < PostSurveyItems.All.Count; i++)
            {
                var item = PostSurveyItems.All[i];
                Assert.AreEqual(i, m_Survey.Index);
                Assert.AreEqual(-1, m_Survey.Choice, $"{item.Code}: no answer selected when it appears");
                Assert.IsFalse(m_Survey.CanGoOn, $"{item.Code}: Next locked without an answer");
                m_Survey.Next();
                Assert.AreEqual(i, m_Survey.Index, $"{item.Code}: Next without an answer does nothing");

                // Choose one answer, change the mind, then go on with the last answer button.
                m_Survey.Choose(0);
                m_Survey.Choose(item.Options.Length - 1);
                Assert.IsTrue(m_Survey.CanGoOn, $"{item.Code}: Next unlocks once an answer is chosen");
                Press("Next Button");
                yield return null;
            }

            Assert.AreEqual(PostSurveyPanel.Step.Done, m_Survey.Current);

            var log = Object.FindFirstObjectByType<StudyLog>();
            var lines = ReadShared(log.FilePath);
            var answers = lines.Where(l => l.Split(',')[3] == "answer").ToList();
            Assert.AreEqual(PostSurveyItems.All.Count, answers.Count, "one CSV line per question");
            foreach (var item in PostSurveyItems.All)
            {
                var line = answers.Single(l => l.Split(',')[4] == item.Code).Split(',');
                Assert.AreEqual("T01", line[2], $"{item.Code}: participant ID");
                Assert.AreEqual(item.Value(item.Options.Length - 1).ToString(), line[5], $"{item.Code}: value");
            }

            Assert.AreEqual(1, lines.Count(l => l.Split(',')[3] == "survey_start"));
            Assert.AreEqual(1, lines.Count(l => l.Split(',')[3] == "survey_end"));
        }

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
