using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Perfume.Tests
{
    /// <summary>
    /// The bottle in the hand hides the perfume card on the table, so a copy stands beside the ENTER prompt, on the side of
    /// the free hand: readable, clear of the prompt and of the bottle, gone with the prompt, and nothing to press.
    /// </summary>
    public class PromptCardTests : PerfumeRoomFixture
    {
        [UnityTest]
        public IEnumerator ACopyOfTheCard_StandsOnTheSideOfTheFreeHand([Values] HandSide side, [Values(1.45f, 1.6f, 1.8f)] float eyes)
        {
            var head = Camera.main.transform;
            foreach (var driver in head.GetComponents<Behaviour>().Where(b => b.GetType().Name == "TrackedPoseDriver"))
                driver.enabled = false;
            head.SetPositionAndRotation(new Vector3(m_Bottle.transform.position.x + 0.14f, eyes, 0f), Quaternion.Euler(20f, 0f, 0f));
            var onTheLeft = side == HandSide.Left;
            m_HandA.handedness = onTheLeft ? UnityEngine.XR.Interaction.Toolkit.Interactors.InteractorHandedness.Left : UnityEngine.XR.Interaction.Toolkit.Interactors.InteractorHandedness.Right;
            m_HandA.transform.position = head.position + new Vector3(onTheLeft ? -0.15f : 0.15f, -0.3f, 0.4f);
            yield return Hold();
            yield return WaitFor(() => m_Menu.PromptShown, 1f, "Enter prompt while holding");
            yield return new WaitForSeconds(0.5f);

            var prompt = (RectTransform)m_Menu.EnterButton.GetComponentInParent<Canvas>().transform;
            var copy = prompt.GetComponentInChildren<SpecCardView>();
            Assert.IsNotNull(copy, "the prompt brings the perfume card");
            Assert.AreSame(m_Bottle.Profile, copy.Profile);
            var original = Object.FindObjectsByType<SpecCardView>(FindObjectsSortMode.None).Single(c => c != copy && c.Profile == m_Bottle.Profile);
            CollectionAssert.AreEqual(Words(original), Words(copy), "the same words as on the table");
            Assert.IsTrue(copy.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget), "nothing on it can be pressed");

            // As the eyes see it: degrees to the right and up.
            var card = Seen((RectTransform)copy.transform, head);
            var panel = Seen(prompt, head);
            Assert.IsFalse(card.Overlaps(panel), $"the card {card} covers the prompt {panel}");
            Assert.AreEqual(onTheLeft, card.center.x > panel.center.x, "on the side of the free hand");
            Assert.Less(Mathf.Abs(card.center.x), 35f, "without turning the head far");
            Assert.Greater(card.width, 20f, "large enough to read, as large as on the table");
            var box = Grab(m_Bottle).colliders[0].bounds;
            for (var i = 0; i < 8; i++)
            {
                var corner = box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                Assert.IsFalse(card.Contains(Angles(corner, head)), "the held bottle hides part of it");
            }

            m_Manager.SelectExit((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)m_HandA, Grab(m_Bottle));
            yield return WaitFor(() => !m_Menu.PromptShown, 3f, "the prompt goes when the bottle is put down");
        }

        static string[] Words(SpecCardView view) => view.GetComponentsInChildren<TMP_Text>().Select(t => t.text).Where(t => t.Length > 0).ToArray();

        static Rect Seen(RectTransform rect, Transform head)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var at = corners.Select(c => Angles(c, head)).ToArray();
            return Rect.MinMaxRect(at.Min(a => a.x), at.Min(a => a.y), at.Max(a => a.x), at.Max(a => a.y));
        }

        static Vector2 Angles(Vector3 point, Transform head)
        {
            var to = point - head.position;
            return new Vector2(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg);
        }
    }
}
