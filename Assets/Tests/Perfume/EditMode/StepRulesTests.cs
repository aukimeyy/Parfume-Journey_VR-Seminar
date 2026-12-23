using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>Phase 5.6: a step per stride walked and per teleport, none for leaning, nodding or crouching.</summary>
    public class StepRulesTests
    {
        const float k_Frame = 1f / 72f;

        StepRules m_Rules;
        Vector3 m_Head;

        [SetUp]
        public void StandStill()
        {
            m_Rules = new StepRules();
            m_Head = new Vector3(0f, 1.6f, 0f);
            Assert.AreEqual(0, Go(Vector3.zero, 1f), "standing still");
        }

        /// <summary>Moves the head at <paramref name="speed"/> for some seconds; returns the steps heard.</summary>
        int Go(Vector3 speed, float seconds)
        {
            var steps = 0;
            for (var i = 0; i < Mathf.RoundToInt(seconds / k_Frame); i++)
            {
                m_Head += speed * k_Frame;
                if (m_Rules.Move(m_Head, k_Frame))
                    steps++;
            }

            return steps;
        }

        [Test]
        public void Walking_MakesAStepPerStride()
        {
            // 5.2 m at 1.3 m/s: eight strides of 0.65 m; the last one may still be under way.
            Assert.That(Go(Vector3.forward * 1.3f, 4f), Is.InRange(7, 8));
        }

        [Test]
        public void Walking_AtAnyFrameRate_SoundsTheSame()
        {
            var rules = new StepRules();
            var steps = Enumerable.Range(0, 120).Count(i => rules.Move(new Vector3(0f, 1.6f, i * 1.3f / 30f), 1f / 30f));
            Assert.That(steps, Is.InRange(7, 8), "at 30 frames per second");
        }

        [Test]
        public void SlowStroll_StillMakesSteps() => Assert.That(Go(Vector3.right * 0.5f, 5f), Is.InRange(3, 4));

        [Test]
        public void Leaning_MakesNone()
        {
            for (var i = 0; i < 6; i++)
            {
                Assert.AreEqual(0, Go(new Vector3(0f, -0.2f, 0.5f), 0.9f), "leaning towards the bottle");
                Assert.AreEqual(0, Go(Vector3.zero, 0.6f), "looking at it");
                Assert.AreEqual(0, Go(new Vector3(0f, 0.2f, -0.5f), 0.9f), "leaning back");
                Assert.AreEqual(0, Go(Vector3.zero, 0.6f));
            }
        }

        [Test]
        public void Crouching_MakesNone()
        {
            Assert.AreEqual(0, Go(new Vector3(0.05f, -0.9f, 0.1f), 1f));
            Assert.AreEqual(0, Go(new Vector3(-0.05f, 0.9f, -0.1f), 1f));
        }

        [Test]
        public void Nodding_MakesNone()
        {
            var steps = 0;
            for (var i = 0; i < 720; i++)
                steps += m_Rules.Move(new Vector3(0.06f * Mathf.Sin(i * 0.15f), 1.6f + 0.05f * Mathf.Sin(i * 0.2f), 0.1f * Mathf.Sin(i * 0.2f)), k_Frame) ? 1 : 0;
            Assert.AreEqual(0, steps);
        }

        [Test]
        public void Teleport_MakesOne()
        {
            m_Head += new Vector3(2.5f, 0f, 1f);
            Assert.IsTrue(m_Rules.Move(m_Head, k_Frame), "landing");
            Assert.AreEqual(0, Go(Vector3.zero, 2f), "and nothing after it");
        }

        [Test]
        public void ComingBack_MakesNone()
        {
            m_Rules.Restart();
            Assert.IsFalse(m_Rules.Move(new Vector3(3f, 1.6f, 3f), k_Frame), "the headset was put on again somewhere else");
        }

        [Test]
        public void Clips_NeverRepeatAtOnce([Values(2, 3, 10)] int count)
        {
            var picker = new ClipPicker(7);
            var picks = Enumerable.Range(0, 400).Select(_ => picker.Next(count)).ToArray();
            Assert.IsFalse(picks.Skip(1).Zip(picks, (a, b) => a == b).Any(same => same), "the same clip twice in a row");
            Assert.AreEqual(count, picks.Distinct().Count(), "every clip is used");
        }

        [Test]
        public void Clips_OneOrNone()
        {
            Assert.AreEqual(0, new ClipPicker(1).Next(1));
            Assert.AreEqual(-1, new ClipPicker(1).Next(0));
        }
    }
}
