using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Essence.Tests
{
    /// <summary>The study files must be well-formed, consent-gated and free of identifying content.</summary>
    public class StudyDataTests
    {
        string m_Directory;

        [SetUp]
        public void CreateFolder()
        {
            m_Directory = Path.Combine(Path.GetTempPath(), "EssenceStudyTests_" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void DeleteFolder()
        {
            if (Directory.Exists(m_Directory))
                Directory.Delete(m_Directory, true);
        }

        [Test]
        public void Logger_WritesNothingBeforeConsent()
        {
            var logger = new InteractionEventLogger(m_Directory);
            logger.Log("state_changed", "Welcome");
            logger.Log("bottle_grabbed");
            Assert.IsFalse(logger.Enabled);
            Assert.IsFalse(Directory.Exists(m_Directory), "No folder or file may exist before Begin().");
        }

        [Test]
        public void Logger_WritesOneJsonObjectPerLine_AndStopsAfterEnd()
        {
            var logger = new InteractionEventLogger(m_Directory);
            logger.Begin("S000000-TEST", DateTime.UtcNow);
            logger.Log("note_selected", "bergamot", "Creating");
            logger.Log("free_text", "a \"quoted\" value, with comma\nand newline");
            logger.End();
            logger.Log("after_end");

            var lines = File.ReadAllLines(logger.FilePath);
            Assert.AreEqual(2, lines.Length);
            Assert.AreEqual(2, logger.EventCount);
            foreach (var line in lines)
            {
                StringAssert.StartsWith("{\"session_id\":\"S000000-TEST\"", line);
                StringAssert.EndsWith("}", line);
                foreach (var key in new[] { "\"t_utc\":", "\"t_s\":", "\"event\":", "\"detail\":", "\"state\":" })
                    StringAssert.Contains(key, line);
            }

            StringAssert.Contains("\\\"quoted\\\"", lines[1]);
            StringAssert.Contains("\\n", lines[1]);
        }

        [Test]
        public void Summary_RowMatchesHeader_AndEscapesCommas()
        {
            var summary = new SessionSummary { session_id = "S1", perfume_name = "Golden, Grove", condition = "NeutralPresentation", duration_s = 12.345f, bottle_grabs = 3 };
            Assert.IsTrue(SessionSummaryExporter.Append(m_Directory, summary, out var path, out var error), error);
            Assert.IsTrue(SessionSummaryExporter.Append(m_Directory, new SessionSummary { session_id = "S2" }, out _, out _));

            var lines = File.ReadAllLines(path);
            Assert.AreEqual(3, lines.Length);
            Assert.AreEqual(SessionSummaryExporter.Header, lines[0]);
            StringAssert.Contains("\"Golden, Grove\"", lines[1]);
            StringAssert.Contains("12.35", lines[1]);
            Assert.AreEqual(SessionSummaryExporter.Columns.Length, lines[2].Split(',').Length);
            CollectionAssert.AreEquivalent(new[] { "S1", "S2" }, SessionSummaryExporter.ExistingSessionIds(m_Directory));
        }

        [Test]
        public void Summary_HasNoIdentifyingColumns()
        {
            var forbidden = new[] { "name", "email", "age", "gender", "address", "device", "ip", "position", "voice" };
            foreach (var column in SessionSummaryExporter.Columns)
            {
                var words = column.Split('_');
                foreach (var word in forbidden)
                    Assert.IsFalse(words.Contains(word) && column != "perfume_name", $"Column '{column}' looks identifying.");
            }
        }

        [Test]
        public void Summary_OlderHeaderIsNotOverwritten()
        {
            Directory.CreateDirectory(m_Directory);
            var legacy = Path.Combine(m_Directory, SessionSummaryExporter.FileName);
            File.WriteAllText(legacy, "old_header\nold_row\n");
            Assert.IsTrue(SessionSummaryExporter.Append(m_Directory, new SessionSummary { session_id = "S3" }, out var path, out _));
            Assert.AreNotEqual(legacy, path);
            Assert.AreEqual("old_header\nold_row\n", File.ReadAllText(legacy));
        }

        [Test]
        public void Conditions_AlternateAcrossRestarts()
        {
            var first = new ExperimentConditionController(m_Directory);
            Assert.AreEqual(StudyCondition.NeutralPresentation, first.Peek(ConditionAssignment.Alternate));
            Assert.AreEqual(StudyCondition.NeutralPresentation, first.Peek(ConditionAssignment.Alternate), "Peek must not advance.");
            first.Commit();

            var afterRestart = new ExperimentConditionController(m_Directory);
            Assert.AreEqual(StudyCondition.ImmersiveStorytelling, afterRestart.Peek(ConditionAssignment.Alternate));
            afterRestart.Commit();
            Assert.AreEqual(StudyCondition.NeutralPresentation, afterRestart.Peek(ConditionAssignment.Alternate));
            Assert.AreEqual(2, afterRestart.AssignedCount);
        }

        [Test]
        public void Conditions_FixedModesIgnoreTheCount()
        {
            var controller = new ExperimentConditionController(m_Directory);
            controller.Commit();
            Assert.AreEqual(StudyCondition.NeutralPresentation, controller.Peek(ConditionAssignment.AlwaysNeutral));
            Assert.AreEqual(StudyCondition.ImmersiveStorytelling, controller.Peek(ConditionAssignment.AlwaysImmersive));
        }
    }
}
