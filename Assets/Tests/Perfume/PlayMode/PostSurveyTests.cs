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
    /// The post-survey panel in a real visit: it opens back in the boutique, hides the bottle, has no
    /// default answer, keeps Next locked until every row of a table is answered, and writes every answer to the visit's file.
    /// </summary>
    public class PostSurveyTests : PerfumeRoomFixture
    {
        protected override bool LeavingEndsTheVisit => true;

        PostSurveyPanel m_Survey;

        [UnitySetUp]
        public IEnumerator FindSurvey()
        {
            m_Survey = Object.FindFirstObjectByType<PostSurveyPanel>(FindObjectsInactive.Include);
            Assert.IsNotNull(m_Survey, "no post-survey panel in Core: run '6a Build Core'");
            yield return null;
        }

        [UnityTest]
        public IEnumerator BackToTheBoutique_EndsTheVisit_AndOpensTheSurveyThere([Values(true, false)] bool holding)
        {
            m_Visit.WorldSeconds = 1000f;
            yield return HoldAndEnter();
            yield return Wait(1f);
            Assert.IsFalse(m_Survey.Shown, "hidden in the world");
            if (!holding)
            {
                yield return Let(m_HandA, Grab(m_Bottle));
                yield return WaitFor(() => m_Bottle.IsAway, 4f, "on the rock");
            }

            m_Menu.LeaveButton.onClick.Invoke();
            while (m_Worlds.Current != PerfumeWorldManager.State.Entrance)
            {
                Assert.IsFalse(m_Survey.Shown, "not during the way back");
                yield return null;
            }

            yield return WaitFor(() => m_Survey.Shown, 1f, "the survey opens in the boutique");
            Assert.AreEqual(PostSurveyPanel.Step.Intro, m_Survey.Current);
            Assert.IsFalse(m_Bottle.IsShown, "the bottle is out of the way");
            foreach (var card in Object.FindObjectsByType<SpecCardView>(FindObjectsSortMode.None))
                Assert.AreEqual(0f, card.GetComponentInParent<Canvas>().GetComponent<CanvasGroup>().alpha, "no card asks to pick it up");
            yield return Wait(2f);
            Assert.IsFalse(m_Bottle.IsShown, "and stays away");
            Assert.IsFalse(m_Menu.PromptShown, "no way back in, even with the bottle still in the hand");
            var end = Log().Single(l => l[1] == "world_end");
            Assert.That(float.Parse(end[3], System.Globalization.CultureInfo.InvariantCulture), Is.InRange(0.9f, 8f), "the time in the world, not the full four minutes");
        }

        /// <summary>Phase 6.6: the card was gone, but its wooden stand stayed behind the panel like a blank board.</summary>
        [UnityTest]
        public IEnumerator TheSurvey_HasNoEmptyStandRiserOrLabelPlateBehindIt()
        {
            m_Visit.WorldSeconds = 1000f;
            string[] Seen() => Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .Where(r => r.enabled && (r.name.StartsWith("Card ") || r.name.StartsWith("Riser ") || r.name.StartsWith("Label "))).Select(r => r.name).ToArray();
            CollectionAssert.IsSupersetOf(Seen(), new[] { "Card Stand", "Card Foot", "Riser Mojave Ghost", "Label Magnolia" }, "before the visit all are there");
            yield return HoldAndEnter();
            m_Menu.LeaveButton.onClick.Invoke();
            yield return WaitFor(() => m_Survey.Shown, 20f, "the survey opens in the boutique");
            CollectionAssert.IsEmpty(Seen(), "nothing empty is left standing");
            Assert.IsTrue(Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).Any(i => i.InBoutique), "the ingredients still lie there");
        }

        [UnityTest]
        public IEnumerator TimeUp_EmptiesTheHands_PutsTheCapOn_BeforeTheSurvey()
        {
            m_Visit.WorldSeconds = 3f;
            yield return HoldAndEnter();
            yield return TakeCapOff(m_HandB.transform.position);
            yield return WaitFor(() => m_Visit.Ended, 5f, "the time runs out");
            Assert.IsFalse(m_HandA.hasSelection || m_HandB.hasSelection, "both hands are empty");
            Assert.IsTrue(m_Bottle.Cap.IsOn, "the cap is back on the bottle");
            yield return WaitFor(() => m_Survey.Shown, 20f, "the survey opens in the boutique");
            Assert.IsFalse(m_Bottle.IsHeld);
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
