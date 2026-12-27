using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Perfume.Tests
{
    /// <summary>
    /// Phase 6.1: the index finger of the hand that holds the bottle presses the nozzle. On the rig's own left and right
    /// hand in Core, with stand-in joint data (palm, index tip and curl, the call the headset's joints end in); how real
    /// fingers move only a Quest shows.
    /// </summary>
    public class OneHandPressTests : PerfumeRoomFixture
    {
        int m_Sprays;
        OneHandPress m_Press;
        TrackedHand m_Hand;
        Transform m_Palm;
        Vector3 m_Finger;
        float m_Curl;
        bool m_Seen;

        void Count(string evt, PerfumeBottle bottle, int layer, float held)
        {
            if (evt == "spray")
                m_Sprays++;
        }

        [UnitySetUp]
        public IEnumerator CountSprays()
        {
            m_Sprays = 0;
            m_Session.Logged += Count;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator StopCounting()
        {
            m_Session.Logged -= Count;
            yield return null;
        }

        /// <summary>
        /// The hand holds the bottle in the air (cap off unless said), the index tip 4 mm above the nozzle. The palm hangs on
        /// the stand-in hand, the fingertip on the palm: they move as one unless the finger moves.
        /// </summary>
        IEnumerator HoldWithAFinger(HandSide side, bool capOff = true)
        {
            m_Hand = OnRigHand(side, m_HandA);
            m_Press = m_Hand.GetComponentInChildren<OneHandPress>(true);
            Assert.IsNotNull(m_Press, "the rig's hand has a one-hand press");
            if (capOff)
                ParkCap();
            m_HandA.transform.position = m_Bottle.transform.position + Vector3.up * 0.03f;
            yield return Hold();
            m_HandA.transform.position += Vector3.up * 0.25f;
            yield return Wait(0.7f);
            m_Palm = new GameObject("Test Palm").transform;
            m_Palm.SetParent(m_HandA.transform, false);
            m_Palm.position = m_Bottle.transform.position + new Vector3(side == HandSide.Left ? -0.05f : 0.05f, 0.04f, 0f);
            m_Finger = m_Palm.InverseTransformPoint(m_Bottle.NozzleTop + Vector3.up * 0.004f);
            m_Curl = 0.2f;
            m_Seen = true;
        }

        void Show()
        {
            if (m_Seen)
                m_Press.SetFinger(m_Palm.TransformPoint(m_Finger), new Pose(m_Palm.position, m_Palm.rotation), m_Curl);
            else
                m_Press.LoseFinger();
        }

        IEnumerator Go(float down, float bend, float seconds)
        {
            var from = m_Finger;
            var curl = m_Curl;
            for (var t = 0f; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / seconds);
                m_Finger = from + Vector3.down * down * t;
                m_Curl = curl + bend * t;
                Show();
                yield return null;
            }
        }

        IEnumerator Rest(float seconds) => Go(0f, 0f, seconds);

        Transform Nozzle() => m_Bottle.transform.GetComponentsInChildren<Transform>().First(t => t.name == "Sprayer");

        [UnityTest]
        public IEnumerator PressDown_SpraysOnce_TheNozzleFollows_AndAgainAfterComingBack([Values] HandSide side)
        {
            yield return HoldWithAFinger(side);
            var rest = Nozzle().localPosition.y;
            yield return Rest(0.3f);
            Assert.AreEqual(OneHandPress.Wait.Press, m_Press.WaitsFor);
            Assert.AreEqual(rest, Nozzle().localPosition.y, 1e-4f, "up while the finger only lies there");
            yield return Go(0.012f, 0f, 0.2f);
            Assert.AreEqual(1, m_Sprays, "one press, one puff");
            Assert.AreEqual(SprayMethod.OneHand, m_Bottle.LastSprayMethod);
            using (var reader = new StreamReader(new FileStream(m_Log.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)))
                StringAssert.EndsWith(",one_hand", reader.ReadToEnd().Split('\n').Single(l => l.Contains(",spray,")).TrimEnd());
            Assert.AreEqual(rest - 0.004f, Nozzle().localPosition.y, 5e-4f, "the nozzle is down 4 mm under the finger");
            yield return Rest(0.8f);
            Assert.AreEqual(1, m_Sprays, "a finger that stays down does not spray again");
            yield return Go(-0.012f, 0f, 0.2f);
            yield return null;
            Assert.AreEqual(rest, Nozzle().localPosition.y, 5e-4f, "and up again with it");
            yield return Rest(0.2f);
            yield return Go(0.012f, 0f, 0.2f);
            Assert.AreEqual(2, m_Sprays);
        }

        [UnityTest]
        public IEnumerator BendingTheFinger_Sprays([Values] HandSide side)
        {
            yield return HoldWithAFinger(side);
            yield return Rest(0.3f);
            yield return Go(0.002f, 0.16f, 0.2f);
            Assert.AreEqual(1, m_Sprays);
        }

        /// <summary>The whole hand moves, tilts and shakes as fast as a visitor who aims; the finger lies still on the nozzle.</summary>
        [UnityTest]
        public IEnumerator MovingTiltingShakingTheHand_NeverSprays([Values] HandSide side)
        {
            yield return HoldWithAFinger(side);
            yield return Rest(0.3f);
            var start = m_HandA.transform.position;
            for (var t = 0f; t < 4f; t += Time.deltaTime)
            {
                // Up and down 8 cm once a second, a tilt of 35 degrees, then a 4 Hz shake of 1.5 cm on top.
                var shake = t > 2f ? Mathf.Sin(t * 8f * Mathf.PI) * 0.015f : 0f;
                m_HandA.transform.position = start + new Vector3(Mathf.Sin(t * 5f) * 0.05f, Mathf.Sin(t * 2f * Mathf.PI) * 0.08f + shake, 0f);
                m_HandA.transform.rotation = Quaternion.Euler(Mathf.Sin(t * 6f) * 35f, 0f, Mathf.Sin(t * 4f) * 25f);
                Show();
                yield return null;
            }

            Assert.AreEqual(0, m_Press.Presses, "no movement of the hand is a press");
            Assert.AreEqual(0, m_Sprays);

            m_HandA.transform.SetPositionAndRotation(start, Quaternion.identity);
            yield return Rest(0.6f);
            yield return Go(0.012f, 0f, 0.2f);
            Assert.AreEqual(1, m_Sprays, "and a real press still works after it");
        }

        [UnityTest]
        public IEnumerator LostIndex_NeverSprays_AndStartsAgain([Values] HandSide side)
        {
            yield return HoldWithAFinger(side);
            yield return Rest(0.3f);
            yield return Go(0.006f, 0f, 0.08f);
            m_Seen = false;
            yield return Go(0.006f, 0.3f, 0.15f);
            Assert.AreEqual(OneHandPress.Wait.TrackedIndex, m_Press.WaitsFor);
            m_Seen = true;
            yield return Rest(0.4f);
            Assert.AreEqual(0, m_Sprays, "the finger came back lower and more bent: no press");
            yield return Go(-0.012f, -0.3f, 0.2f);
            yield return Rest(0.3f);
            yield return Go(0.012f, 0f, 0.2f);
            Assert.AreEqual(1, m_Sprays, "a whole press after it counts");
        }

        /// <summary>No new joint data at all (the headset off, the hand out of view) is a lost finger too.</summary>
        [UnityTest]
        public IEnumerator NoFingerData_IsALostFinger()
        {
            yield return HoldWithAFinger(HandSide.Right);
            yield return Rest(0.3f);
            yield return Wait(0.2f);
            Assert.AreEqual(OneHandPress.Wait.TrackedIndex, m_Press.WaitsFor);
        }

        [UnityTest]
        public IEnumerator CapOn_DoesNothing([Values] HandSide side)
        {
            yield return HoldWithAFinger(side, capOff: false);
            yield return Rest(0.3f);
            yield return Go(0.012f, 0.2f, 0.2f);
            yield return Rest(0.2f);
            Assert.AreEqual(OneHandPress.Wait.CapOff, m_Press.WaitsFor);
            Assert.AreEqual(0, m_Sprays);
        }

        [UnityTest]
        public IEnumerator FingerRoundTheGlass_IsNotInTheBox()
        {
            yield return HoldWithAFinger(HandSide.Right);
            m_Finger = m_Palm.InverseTransformPoint(m_Bottle.transform.position + new Vector3(0f, 0.05f, -0.035f));
            yield return Rest(0.3f);
            yield return Go(0.012f, 0.2f, 0.2f);
            Assert.AreEqual(OneHandPress.Wait.IndexInBox, m_Press.WaitsFor);
            Assert.AreEqual(0, m_Sprays);
        }

        /// <summary>
        /// The bottle settles with the index knuckle above the glass, so an index that stays bent round it is above the glass too:
        /// closing the hand harder must not spray.
        /// </summary>
        [UnityTest]
        public IEnumerator SqueezingTheBottle_NeverSprays([Values] HandSide side)
        {
            yield return HoldWithAFinger(side);
            m_Finger = m_Palm.InverseTransformPoint(m_Bottle.transform.position + new Vector3(0f, 0.066f, -0.03f));
            m_Curl = 0.6f;
            yield return Rest(0.4f);
            yield return Go(0.002f, 0.25f, 0.2f);
            yield return Rest(0.2f);
            Assert.AreEqual(OneHandPress.Wait.IndexOnTop, m_Press.WaitsFor);
            Assert.AreEqual(0, m_Press.Presses);
        }

        /// <summary>
        /// Quest test of 26 Dec: many visitors' fingers lay a little lower than the nozzle's top, but over it. A finger there
        /// can only lie on it, so it sprays, and it may go on down below the box while it presses.
        /// </summary>
        [UnityTest]
        public IEnumerator LowFinger_CloseToTheNozzle_Sprays([Values] HandSide side, [Values(0.061f, 0.065f)] float height)
        {
            yield return HoldWithAFinger(side);
            m_Finger = m_Palm.InverseTransformPoint(m_Bottle.transform.position + new Vector3(0f, height, -0.015f));
            yield return Rest(0.3f);
            Assert.AreEqual(OneHandPress.Wait.Press, m_Press.WaitsFor);
            yield return Go(0.012f, 0f, 0.2f);
            Assert.AreEqual(1, m_Sprays);
        }

        /// <summary>A finger that waits in the air sprays when it reaches the nozzle, not on the way.</summary>
        [UnityTest]
        public IEnumerator FingerAboveTheNozzle_SpraysOnlyWhenItArrives()
        {
            yield return HoldWithAFinger(HandSide.Right);
            m_Finger = m_Palm.InverseTransformPoint(m_Bottle.NozzleTop + Vector3.up * 0.05f);
            yield return Rest(0.3f);
            yield return Go(0.015f, 0f, 0.15f);
            Assert.AreEqual(0, m_Sprays, "still 35 mm above the nozzle");
            yield return Go(0.032f, 0f, 0.15f);
            Assert.AreEqual(1, m_Sprays);
        }

        /// <summary>The whole way from the headset's joints: a seen fingertip sprays, one that is only worked out does not.</summary>
        [UnityTest]
        public IEnumerator HeadsetJoints_SprayOnlyWithASeenFingertip([Values] HandSide side, [Values] bool seen)
        {
            yield return HoldWithAFinger(side);
            using (var joints = new HandJoints(m_Hand.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>().CameraFloorOffsetObject.transform))
            {
                for (var t = 0f; t < 0.7f; t += Time.deltaTime)
                {
                    var down = Mathf.Clamp01((t - 0.35f) / 0.2f) * 0.012f;
                    m_Press.UseHand(joints.Hand(new Pose(m_Palm.position, m_Palm.rotation), m_Palm.TransformPoint(m_Finger + Vector3.down * down), seen));
                    yield return null;
                }
            }

            Assert.AreEqual(seen ? 1 : 0, m_Sprays);
            if (!seen)
                Assert.AreEqual(OneHandPress.Wait.TrackedIndex, m_Press.WaitsFor);
        }

        /// <summary>Ten times taken and put down with the index sweeping over the nozzle: no puff.</summary>
        [UnityTest]
        public IEnumerator TenPickUpsAndPutDowns_NeverSpray([Values] HandSide side)
        {
            yield return HoldWithAFinger(side);
            for (var i = 0; i < 10; i++)
            {
                yield return Let(m_HandA, Grab(m_Bottle));
                yield return Go(-0.03f, -0.1f, 0.1f);
                m_Manager.SelectEnter((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)m_HandA, Grab(m_Bottle));
                // The finger comes down onto the nozzle while the hand closes.
                yield return Go(0.03f, 0.1f, 0.25f);
                yield return Rest(0.6f);
            }

            Assert.AreEqual(0, m_Press.Presses, "not even one that the pause after picking up refused");
            Assert.AreEqual(0, m_Sprays);
        }

        /// <summary>The tuning aid writes its own file, one row per press at least, and nothing into the session file.</summary>
        [UnityTest]
        public IEnumerator Readout_ShowsAndRecordsAPress()
        {
            var readout = UnityEngine.Object.FindFirstObjectByType<OneHandReadout>(FindObjectsInactive.Include);
            Assert.IsNotNull(readout, "Core has the readout");
            Assert.IsFalse(readout.gameObject.activeSelf, "off for participants");
            readout.gameObject.SetActive(true);
            yield return HoldWithAFinger(HandSide.Left);
            yield return Rest(0.3f);
            yield return Go(0.012f, 0f, 0.2f);
            yield return Go(-0.012f, 0f, 0.1f);
            yield return Go(0.012f, 0f, 0.12f);
            yield return Rest(0.1f);
            Assert.IsTrue(readout.GetComponent<Canvas>().enabled, "shown while the bottle is held");
            readout.gameObject.SetActive(false);

            var rows = File.ReadAllLines(readout.FilePath);
            Assert.AreEqual(OneHandReadout.Header, rows[0]);
            var width = rows[0].Split(',').Length;
            var cells = rows.Skip(1).Select(r => r.Split(',')).ToArray();
            Assert.IsTrue(cells.All(c => c.Length == width), "every row has all columns");
            Assert.IsTrue(cells.All(c => c[1] == "L"));
            Assert.IsTrue(cells.Any(c => c[8] == nameof(OneHandPress.Wait.Press)), "it was ready");
            var last = cells.Last();
            Assert.AreEqual("2", last[9], "two presses");
            Assert.AreEqual("1", last[10], "one sprayed");
            Assert.AreEqual(nameof(SprayRefusal.Cooldown), last[11], "and it says why the second did not");
            StringAssert.DoesNotContain("press_test", Path.GetFileName(m_Log.FilePath));
        }
    }
}
