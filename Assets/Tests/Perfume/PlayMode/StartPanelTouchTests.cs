using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>The start panel used as a participant uses it: every key, OK and YES touched with the tip of an index finger.</summary>
    public class StartPanelTouchTests : PerfumeRoomFixture
    {
        protected override int WorldCode => 0;

        [TearDown]
        public void FreeFrameRate() => Application.targetFrameRate = -1;

        /// <summary>
        /// The finger goes back only 3 cm between two buttons, as people type. T12: each key lies after the one before;
        /// T10 and T11: before it, and the same one twice.
        /// </summary>
        [UnityTest]
        public IEnumerator TypingTheId_OkAndYes_StartTheVisit([Values] HandSide side, [Values(72, 30)] int perSecond, [Values("T12", "T10", "T11")] string id)
        {
            Application.targetFrameRate = perSecond;
            // One world, as in a real build; with several the panel refuses to start.
            foreach (var world in m_Visit.Registry.worlds)
                world.inBuild = world.code == 2;
            var panel = Object.FindFirstObjectByType<ParticipantIdPanel>();
            var tip = OnRigHand(side, m_HandB).GetComponentInChildren<XRPokeInteractor>(true).transform;
            foreach (var driver in tip.GetComponents<Behaviour>().Where(b => b.GetType().Name == "TrackedPoseDriver"))
                driver.enabled = false;

            IEnumerator Touch(Button button)
            {
                var into = button.transform.forward;
                var rect = (RectTransform)button.transform;
                var middle = rect.TransformPoint(rect.rect.center);
                IEnumerator Move(float from, float to, float seconds)
                {
                    for (var t = 0f; t < 1f;)
                    {
                        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / seconds);
                        tip.SetPositionAndRotation(middle - into * Mathf.Lerp(from, to, t), Quaternion.LookRotation(into));
                        yield return null;
                    }
                }

                yield return Move(0.03f, -0.003f, 0.25f);
                yield return Wait(0.1f);
                yield return Move(-0.003f, 0.03f, 0.15f);
            }

            for (var i = 0; i < id.Length; i++)
            {
                yield return Touch(panel.GetComponentsInChildren<Button>(true).Single(b => b.name == $"Key {id[i]}"));
                Assert.AreEqual(id.Substring(0, i + 1), panel.Typed, "each key counts, once");
            }

            yield return Touch(panel.OkButton);
            Assert.IsTrue(panel.Checking, "OK shows the ID once more");
            yield return Touch(panel.StartButton);
            Assert.IsTrue(m_Visit.Running, "YES starts the visit");
        }
    }
}
