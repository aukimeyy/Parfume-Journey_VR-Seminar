using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Phase 6.3: buttons are touched with the tip of an index finger, of either hand. A touch counts once, when the tip
    /// arrives, however long it stays; a second one within 0.25 s does not count; the button shows that a finger is near
    /// and that it was pressed, and clicks. Pointing from afar and pinching presses nothing. All at the Quest's 72 frames
    /// a second: what the finger's speed is measured from lasts five times as long there as in a free-running Editor.
    /// </summary>
    public class FingerTouchTests : PerfumeRoomFixture
    {
        PostSurveyPanel m_Survey;
        Transform m_Tip;

        protected override int WorldCode => 2;

        [UnitySetUp]
        public IEnumerator OpenTheQuestions()
        {
            Application.targetFrameRate = 72;
            m_Survey = Object.FindFirstObjectByType<PostSurveyPanel>(FindObjectsInactive.Include);
            m_Survey.Open();
            yield return null;
            Named("Start Button").onClick.Invoke();
            yield return null;
            Assert.AreEqual(PostSurveyPanel.Step.Asking, m_Survey.Current);
        }

        [TearDown]
        public void FreeFrameRate() => Application.targetFrameRate = -1;

        Button Named(string name) => m_Survey.GetComponentsInChildren<Button>(true).Single(b => b.name == name);

        /// <summary>The rig's own finger point on this hand, moved by the test instead of by tracking.</summary>
        void UseFinger(HandSide side)
        {
            var hand = OnRigHand(side, m_HandB);
            var poke = hand.GetComponentInChildren<XRPokeInteractor>(true);
            foreach (var driver in poke.GetComponents<Behaviour>().Where(b => b.GetType().Name == "TrackedPoseDriver"))
                driver.enabled = false;
            m_Tip = poke.transform;
        }

        static Vector3 Middle(Component button)
        {
            var rect = (RectTransform)button.transform;
            return rect.TransformPoint(rect.rect.center);
        }

        /// <summary>Moves the fingertip to this far in front of the button (negative: behind its face) at 0.2 m/s.</summary>
        IEnumerator MoveTo(Component button, float before)
        {
            var into = m_Survey.GetComponentInChildren<Canvas>().transform.forward;
            m_Tip.rotation = Quaternion.LookRotation(into);
            var to = Middle(button) - into * before;
            while (Vector3.Distance(m_Tip.position, to) > 0.0005f)
            {
                m_Tip.position = Vector3.MoveTowards(m_Tip.position, to, 0.2f * Mathf.Max(0.001f, Time.unscaledDeltaTime));
                yield return null;
            }

            // The toolkit sees the touch in one frame and reports it in the next.
            for (var i = 0; i < 3; i++)
                yield return null;
        }

        IEnumerator StartBefore(Component button)
        {
            var into = m_Survey.GetComponentInChildren<Canvas>().transform.forward;
            m_Tip.SetPositionAndRotation(Middle(button) - into * 0.15f, Quaternion.LookRotation(into));
            yield return Wait(0.35f);
        }

        [UnityTest]
        public IEnumerator ATouch_CountsOnce_WhenTheTipArrives_AndNotAgainWhileItStays([Values] HandSide side)
        {
            UseFinger(side);
            var button = Named("Row 1 Option 3");
            var clicks = 0;
            button.onClick.AddListener(() => clicks++);
            yield return StartBefore(button);
            Assert.AreEqual(0, clicks);
            yield return MoveTo(button, -0.004f);
            Assert.AreEqual(1, clicks, "the touch counts when the tip arrives");
            Assert.AreEqual(2, m_Survey.ChoiceOf(0));
            yield return Wait(0.8f);
            Assert.AreEqual(1, clicks, "not again while the finger stays");
            yield return MoveTo(button, 0.08f);
            Assert.AreEqual(1, clicks, "nor when it leaves");
        }

        /// <summary>8 mm out of the button and in again, smoothly, in a tenth of a second (a jump is no touch for XRI).</summary>
        IEnumerator Bounce(Component button)
        {
            yield return MoveTo(button, 0.008f);
            yield return MoveTo(button, -0.002f);
        }

        /// <summary>The finger rests on the button, then trembles out and in once.</summary>
        [UnityTest]
        public IEnumerator ARestingFingerThatTrembles_IsNoSecondPress([Values] HandSide side)
        {
            UseFinger(side);
            var button = Named("Row 1 Option 3");
            var clicks = 0;
            button.onClick.AddListener(() => clicks++);
            yield return StartBefore(button);
            yield return MoveTo(button, -0.002f);
            yield return Wait(0.5f);
            Assert.AreEqual(1, clicks);
            var leftAt = Time.unscaledTime;
            yield return Bounce(button);
            Assert.Less(Time.unscaledTime - leftAt, 0.2f, "the test itself was too slow");
            Assert.AreEqual(1, clicks, "a tremble is no second press");
            yield return MoveTo(button, 0.02f);
            yield return MoveTo(button, -0.002f);
            Assert.AreEqual(2, clicks, "2 cm away and back at once: a quick second touch counts");
        }

        [UnityTest]
        public IEnumerator ASecondTouch_WithinAQuarterSecond_DoesNotCount_ALaterOneDoes([Values] HandSide side)
        {
            UseFinger(side);
            var button = Named("Row 1 Option 3");
            var clicks = 0;
            button.onClick.AddListener(() => clicks++);
            yield return StartBefore(button);
            yield return MoveTo(button, -0.002f);
            Assert.AreEqual(1, clicks);
            var pressedAt = Time.unscaledTime;
            yield return Bounce(button);
            Assert.Less(Time.unscaledTime - pressedAt, 0.25f, "the test itself was too slow");
            Assert.AreEqual(1, clicks, "a bounce is no second press");
            yield return MoveTo(button, 0.05f);
            yield return Wait(0.3f);
            yield return MoveTo(button, -0.002f);
            Assert.AreEqual(2, clicks, "a new touch counts");
        }

        /// <summary>
        /// Quest test of 26 Dec: tapping every half second, the finger comes back only 8 mm, and no tap after the first
        /// counted. The way out and in takes 0.2 s here, the finger waits 0.2 s outside.
        /// </summary>
        [UnityTest]
        public IEnumerator QuickTaps_ThatComeBackOnlyALittle_AllCount([Values] HandSide side, [Values(0.007f, 0.012f)] float back)
        {
            UseFinger(side);
            var button = Named("Row 1 Option 3");
            var clicks = 0;
            button.onClick.AddListener(() => clicks++);
            yield return StartBefore(button);
            for (var tap = 1; tap <= 4; tap++)
            {
                yield return MoveTo(button, -0.004f);
                Assert.AreEqual(tap, clicks, $"tap {tap}");
                yield return Wait(0.05f);
                yield return MoveTo(button, back);
                yield return Wait(0.2f);
            }
        }

        /// <summary>Tapping bends the index, and with the other fingers bent that looks like a closed hand: it must take nothing near it.</summary>
        [UnityTest]
        public IEnumerator AHandThatBendsWhileItPresses_TakesNothing([Values] HandSide side)
        {
            UseFinger(side);
            var (hand, thing) = SomethingInReach();
            thing.gameObject.AddComponent<ClosedHandGrip>();
            var grip = hand.GetComponent<HandGripInput>();
            var button = Named("Row 1 Option 3");
            grip.SetCurl(0.2f, 0.9f, 0.9f, 0.9f);
            yield return StartBefore(button);
            yield return MoveTo(button, -0.002f);
            thing.transform.position = hand.transform.position;
            grip.SetCurl(0.6f, 0.9f, 0.9f, 0.9f);
            yield return Wait(0.2f);
            Assert.IsFalse(thing.isSelected, "at the button");
            yield return MoveTo(button, 0.4f);
            thing.transform.position = hand.transform.position;
            yield return Wait(0.2f);
            Assert.IsFalse(thing.isSelected, "nor when the finger draws back, still bent");
            grip.SetCurl(0f, 0f, 0f, 0f);
            yield return Wait(0.1f);
            grip.SetCurl(1f, 1f, 1f, 1f);
            yield return Wait(0.2f);
            var taken = thing.isSelected;
            Object.Destroy(thing.gameObject);
            Assert.IsTrue(taken, "opened and closed again, the hand takes it");
        }

        /// <summary>The fingertip at these distances (mm) in front of the button, one a frame; how often it was pressed.</summary>
        IEnumerator Frames(Button button, int presses, string why, params float[] millimetres)
        {
            var clicks = 0;
            button.onClick.AddListener(() => clicks++);
            var into = m_Survey.GetComponentInChildren<Canvas>().transform.forward;
            foreach (var before in millimetres)
            {
                m_Tip.position = Middle(button) - into * (before * 0.001f);
                yield return null;
            }

            for (var i = 0; i < 3; i++)
                yield return null;
            Assert.AreEqual(presses, clicks, why);
        }

        /// <summary>The hand was lost behind the panel and is found again in front of it: the very next touch counts.</summary>
        [UnityTest]
        public IEnumerator ATouch_RightAfterTheHandJumped_Counts([Values] HandSide side)
        {
            UseFinger(side);
            var button = Named("Row 1 Option 3");
            var into = m_Survey.GetComponentInChildren<Canvas>().transform.forward;
            m_Tip.SetPositionAndRotation(Middle(button) + into * 0.6f, Quaternion.LookRotation(into));
            yield return Wait(0.5f);
            yield return Frames(button, 1, "the touch after the jump", 30f, 26f, 22f, 18f, 14f, 10f, 6f, 2f, -2f);
        }

        /// <summary>One frame finds the fingertip in the very plane of the button, where the toolkit sees no button at all.</summary>
        [UnityTest]
        public IEnumerator ATouch_ExactlyOnTheFace_Counts([Values] HandSide side, [Values(0f, 0.005f, -0.005f)] float face)
        {
            UseFinger(side);
            var button = Named("Row 1 Option 3");
            yield return StartBefore(button);
            yield return Frames(button, 1, "the touch through the face", 40f, 34f, 28f, 22f, 16f, 10f, 5f, face, -5f, -5f);
        }

        /// <summary>The rig hand's grabbing interactor and a thing for it to take; both go with the test's scene.</summary>
        (XRBaseInteractor hand, XRGrabInteractable thing) SomethingInReach()
        {
            var hand = m_Tip.GetComponentInParent<TrackedHand>(true).GetComponentInChildren<NearFarInteractor>(true);
            var thing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            thing.transform.localScale = Vector3.one * 0.03f;
            var grab = thing.AddComponent<XRGrabInteractable>();
            thing.GetComponent<Rigidbody>().isKinematic = true;
            thing.transform.position = hand.transform.position;
            return (hand, grab);
        }

        /// <summary>A hand that holds something presses nothing, and above all not at the moment it lets go.</summary>
        [UnityTest]
        public IEnumerator AHandThatHoldsSomething_PressesNothing_NorWhenItLetsGo([Values] HandSide side)
        {
            UseFinger(side);
            var (hand, thing) = SomethingInReach();
            var button = Named("Row 1 Option 3");
            var clicks = 0;
            button.onClick.AddListener(() => clicks++);
            yield return StartBefore(button);
            m_Manager.SelectEnter((IXRSelectInteractor)hand, thing);
            yield return null;
            Assert.IsTrue(thing.isSelected, "it is in the hand");
            yield return MoveTo(button, -0.002f);
            yield return Wait(0.3f);
            Assert.AreEqual(0, clicks, "while it holds something");
            if (thing.isSelected)
                m_Manager.SelectExit((IXRSelectInteractor)hand, thing);
            yield return Wait(0.3f);
            Assert.AreEqual(0, clicks, "nor when it lets go");
            Object.Destroy(thing.gameObject);
            yield return MoveTo(button, 0.05f);
            yield return MoveTo(button, -0.002f);
            Assert.AreEqual(1, clicks, "a new touch with the empty hand counts");
        }

        /// <summary>Something to pick up lies within the hand's reach, but it holds nothing: the finger still presses.</summary>
        [UnityTest]
        public IEnumerator SomethingNearTheHand_DoesNotStopTheFinger([Values] HandSide side)
        {
            UseFinger(side);
            var (_, thing) = SomethingInReach();
            var button = Named("Row 1 Option 3");
            var clicks = 0;
            button.onClick.AddListener(() => clicks++);
            yield return StartBefore(button);
            yield return MoveTo(button, -0.002f);
            Object.Destroy(thing.gameObject);
            Assert.AreEqual(1, clicks);
        }

        [UnityTest]
        public IEnumerator TheButton_ShowsAFingerNear_AndThePress_AndClicks([Values] HandSide side)
        {
            UseFinger(side);
            var button = Named("Row 1 Option 3");
            yield return StartBefore(button);
            float Light() => button.targetGraphic.canvasRenderer.GetColor().r;
            Assert.AreEqual(1f, Light(), 0.01f, "nothing near it");
            yield return MoveTo(button, 0.008f);
            yield return Wait(0.2f);
            Assert.Less(Light(), 0.85f, "a finger is near");
            Assert.AreEqual(-1, m_Survey.ChoiceOf(0), "but has not pressed");
            var near = Light();
            yield return MoveTo(button, -0.002f);
            Assert.Less(Light(), near - 0.1f, "the press shows");
            var sound = GameObject.Find("Button Click");
            Assert.IsNotNull(sound, "Core has the buttons' click");
            Assert.IsTrue(sound.GetComponent<AudioSource>().isPlaying, "and it plays");
        }

        [UnityTest]
        public IEnumerator OnlyTheFingertip_ReachesTheButtons()
        {
            foreach (var side in new[] { HandSide.Left, HandSide.Right })
            {
                var hand = OnRigHand(side, m_HandB);
                foreach (var far in hand.GetComponentsInChildren<NearFarInteractor>(true))
                    Assert.IsFalse(far.enableUIInteraction, $"{side}: pointing and pinching presses no button");
                var pokes = hand.GetComponentsInChildren<XRPokeInteractor>(true);
                Assert.AreEqual(1, pokes.Length, $"{side}: one fingertip");
                Assert.IsTrue(pokes[0].enableUIInteraction && pokes[0].clickUIOnDown, $"{side}: it presses on contact");
                Assert.AreEqual(Vector3.zero, pokes[0].transform.localPosition, $"{side}: on the tracked tip, no offset");
                Assert.Less(Vector3.Distance(pokes[0].transform.position, pokes[0].GetAttachTransform(null).position), 0.0001f, $"{side}: and the pressing point is there too");
            }

            yield return null;
        }

        /// <summary>The tuning view for the Quest: both points and how far apart they are; off for participants.</summary>
        [UnityTest]
        public IEnumerator FingerReadout_ShowsHowFarThePressingPointIsFromTheTrackedTip([Values] HandSide side)
        {
            UseFinger(side);
            var readout = m_Tip.GetComponentInParent<TrackedHand>().GetComponentInChildren<FingerReadout>(true);
            Assert.IsNotNull(readout, "run '6a Build Core'");
            Assert.IsFalse(readout.gameObject.activeSelf, "off for participants");
            readout.gameObject.SetActive(true);
            var space = readout.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>().CameraFloorOffsetObject.transform;
            using (var joints = new HandJoints(space))
            {
                m_Tip.position = new Vector3(0.1f, 1.3f, 0.4f);
                readout.UseHand(joints.Hand(new Pose(m_Tip.position, Quaternion.identity), m_Tip.position + Vector3.up * 0.007f, true));
                Assert.AreEqual(0.007f, readout.Apart, 0.0001f);
                Assert.AreEqual("7.0 mm apart", readout.Text);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryTable_HasRoomBetweenItsButtons()
        {
            for (var page = 0; page < PostSurveyItems.Pages.Count; page++)
            {
                yield return null;
                Canvas.ForceUpdateCanvases();
                var (first, count) = PostSurveyItems.Pages[page];
                CheckTable($"table {page + 1}", count);
                for (var r = 0; r < count; r++)
                    m_Survey.Choose(r, 0);
                m_Survey.Next();
            }

            Assert.AreEqual(PostSurveyPanel.Step.Done, m_Survey.Current);
        }

        void CheckTable(string table, int count)
        {
            var board = m_Survey.GetComponentInChildren<Canvas>().transform;
            var previousRow = default(Rect);
            for (var r = 0; r < count; r++)
            {
                var buttons = m_Survey.GetComponentsInChildren<Button>().Where(b => b.name.StartsWith($"Row {r + 1} Option")).Select(b => OnBoard(board, b)).ToArray();
                for (var i = 0; i < buttons.Length; i++)
                {
                    Assert.GreaterOrEqual(buttons[i].width, 0.022f, $"{table}: width");
                    Assert.GreaterOrEqual(buttons[i].height, 0.022f, $"{table}: height");
                    if (i > 0)
                        Assert.GreaterOrEqual(buttons[i].xMin - buttons[i - 1].xMax, 0.0139f, $"{table}: gap between columns");
                }

                if (r > 0)
                    Assert.GreaterOrEqual(previousRow.yMin - buttons[0].yMax, 0.0119f, $"{table}: gap between rows");
                previousRow = buttons[0];
            }

            foreach (var heading in m_Survey.GetComponentsInChildren<TMPro.TMP_Text>().Where(t => t.name.StartsWith("Heading")))
                foreach (var word in heading.text.Split(' '))
                    Assert.LessOrEqual(heading.GetPreferredValues(word).x, heading.rectTransform.rect.width, $"{table}: '{word}' breaks in the middle");
        }

        /// <summary>The button on its board, in metres.</summary>
        static Rect OnBoard(Transform board, Button button)
        {
            var corners = new Vector3[4];
            ((RectTransform)button.transform).GetWorldCorners(corners);
            Vector2 a = board.InverseTransformPoint(corners[0]) * 0.001f, b = board.InverseTransformPoint(corners[2]) * 0.001f;
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }
    }
}
