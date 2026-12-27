using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// The detachable cap in the showroom with real physics: let go over the table it lands on the table top and
    /// stays there (no snap-back, no falling through); a pinch picks it up again from the table without holding the
    /// bottle; moving the bottle leaves it where it lies; with the cap off, a fingertip of the other hand still sprays;
    /// let go beside the table it falls to the floor and floats back onto the bottle; looking at the loose cap is not gaze
    /// at the bottle.
    /// </summary>
    public class CapPhysicsTests : PerfumeRoomFixture
    {
        PerfumeCap m_Cap;
        XRGrabInteractable m_CapGrab;

        [UnitySetUp]
        public IEnumerator FindCap()
        {
            m_Cap = m_Bottle.Cap;
            m_CapGrab = m_Cap.GetComponent<XRGrabInteractable>();
            yield return null;
        }

        /// <summary>Holds the bottle in hand A, takes the cap off with hand B and moves it to <paramref name="at"/>.</summary>
        IEnumerator CapOffTo(Vector3 at)
        {
            yield return Hold();
            yield return Wait(0.2f);
            m_HandB.transform.position = m_Cap.Seat.position + Vector3.up * 0.01f;
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, m_CapGrab);
            yield return null;
            Assert.IsFalse(m_Cap.IsOn, "the cap came off");
            // The hand carries the cap there; XRI eases a grabbed object onto the hand over about 0.15 s.
            m_HandB.transform.position = at;
            yield return WaitFor(() => Vector3.Distance(m_Cap.transform.position, at) < 0.01f, 1f, "the cap follows hand B");
        }

        /// <summary>
        /// A point on the table top, clear of bottles, risers and coasters (the first thing below it is the top), 0.2–0.6 m
        /// from where the bottle is held (hand A), so well inside the cap's 1.5 m safety distance.
        /// </summary>
        static Vector3 FreeSpotOnTheTable(Vector3 awayFrom)
        {
            var top = TableTop();
            Assert.IsNotNull(top, "no table top in the showroom");
            var topCollider = top.GetComponent<Collider>();
            var b = top.bounds;
            for (var x = 0.1f; x <= 0.9f; x += 0.1f)
            for (var z = 0.1f; z <= 0.9f; z += 0.1f)
            {
                var p = new Vector3(Mathf.Lerp(b.min.x, b.max.x, x), b.max.y + 0.3f, Mathf.Lerp(b.min.z, b.max.z, z));
                var flat = Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(awayFrom.x, 0f, awayFrom.z));
                if (flat < 0.2f || flat > 0.6f)
                    continue;
                if (!Physics.SphereCast(p, 0.03f, Vector3.down, out var hit, 1f, ~0, QueryTriggerInteraction.Ignore) || hit.collider != topCollider)
                    continue;
                return p;
            }

            Assert.Fail("no free spot on the table top");
            return Vector3.zero;
        }

        static float TableHeight() => TableTop().GetComponent<Collider>().bounds.max.y;

        IEnumerator LetGoOverTheTable(Vector3 spot)
        {
            yield return CapOffTo(spot);
            yield return Let(m_HandB, m_CapGrab);
            Assert.IsTrue(m_Cap.IsLoose, "let go, the cap is a loose physical object");
            var body = m_Cap.GetComponent<Rigidbody>();
            yield return WaitFor(() => m_Cap.transform.position.y < spot.y - 0.1f && (body.IsSleeping() || body.linearVelocity.sqrMagnitude < 1e-4f), 3f, "the cap comes down and to rest");
            yield return Wait(0.3f);
        }

        [UnityTest]
        public IEnumerator Released_OverTheTable_LandsOnIt_AndStays()
        {
            var spot = FreeSpotOnTheTable(m_HandA.transform.position);
            yield return LetGoOverTheTable(spot);

            var capCollider = m_Cap.GetComponent<Collider>();
            Assert.GreaterOrEqual(capCollider.bounds.min.y, TableHeight() - 0.005f, $"the cap passed into or through the table top (let go at {spot}, now at {m_Cap.transform.position})");
            Assert.Less(capCollider.bounds.min.y, TableHeight() + 0.02f, "the cap did not come down onto the table");
            Assert.Less(Vector2.Distance(new Vector2(spot.x, spot.z), new Vector2(m_Cap.transform.position.x, m_Cap.transform.position.z)), 0.08f, "it lands below where it was let go");

            var landed = m_Cap.transform.position;
            yield return Wait(2.5f);
            Assert.IsFalse(m_Cap.IsOn, "no snap-back");
            Assert.IsFalse(m_Cap.IsReturning, "on the table it is not lost");
            Assert.Less(Vector3.Distance(landed, m_Cap.transform.position), 0.005f, "it stays where it landed");
        }

        /// <summary>Quest test of 26 Dec: a held cap went into the table with the hand, and was hard to put down on it.</summary>
        [UnityTest]
        public IEnumerator HeldCap_StaysOnTopOfTheTable_AndLiesThereWhenLetGo()
        {
            var spot = FreeSpotOnTheTable(m_HandA.transform.position);
            yield return CapOffTo(spot);
            m_HandB.transform.position = new Vector3(spot.x, TableHeight() - 0.04f, spot.z);
            yield return Wait(0.4f);
            var box = m_Cap.GetComponent<Collider>();
            Assert.IsTrue(m_HandB.IsSelecting(m_CapGrab), "still held");
            Assert.AreEqual(TableHeight(), box.bounds.min.y, 0.004f, "on the table top, though the hand is below it");
            yield return Let(m_HandB, m_CapGrab);
            yield return Wait(0.6f);
            Assert.AreEqual(TableHeight(), box.bounds.min.y, 0.004f, "it stays there");
            Assert.Less(Vector2.Distance(new Vector2(spot.x, spot.z), new Vector2(m_Cap.transform.position.x, m_Cap.transform.position.z)), 0.03f, "where it was put down");
        }

        [UnityTest]
        public IEnumerator FromTheTable_APinchPicksItUpAgain_WithoutHoldingTheBottle_AndLetsGoAgain()
        {
            var spot = FreeSpotOnTheTable(m_HandA.transform.position);
            yield return LetGoOverTheTable(spot);
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return WaitFor(() => !m_Bottle.IsHeld, 1f, "the bottle is let go");

            m_HandB.transform.position = m_Cap.transform.position;
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, m_CapGrab);
            yield return null;
            Assert.IsTrue(m_HandB.IsSelecting(m_CapGrab), "the cap on the table can be picked up with the bottle not held");

            var to = m_HandB.transform.position + new Vector3(0f, 0.25f, -0.1f);
            m_HandB.transform.position = to;
            yield return Wait(0.2f);
            Assert.Less(Vector3.Distance(m_Cap.transform.position, to), 0.05f, "the cap follows the hand");

            yield return Let(m_HandB, m_CapGrab);
            Assert.IsTrue(m_Cap.IsLoose, "let go again, it is loose again");
            Assert.IsFalse(m_Cap.IsOn);
        }

        [UnityTest]
        public IEnumerator CapOnTheTable_StaysPut_WhenTheBottleMoves()
        {
            var spot = FreeSpotOnTheTable(m_HandA.transform.position);
            yield return LetGoOverTheTable(spot);
            var lying = m_Cap.transform.position;

            m_HandA.transform.position += new Vector3(-0.3f, 0.1f, -0.2f);
            yield return Wait(0.8f);
            Assert.IsTrue(m_Bottle.IsHeld);
            Assert.Less(Vector3.Distance(lying, m_Cap.transform.position), 0.005f, "the cap moved with the bottle");
            Assert.IsFalse(m_Cap.IsOn);
        }

        [UnityTest]
        public IEnumerator CapOff_TheOtherHandsFingertip_StillSprays()
        {
            var sprays = 0;
            void Count(string evt, PerfumeBottle bottle, int layer, float held)
            {
                if (evt == "spray")
                    sprays++;
            }

            m_Session.Logged += Count;
            try
            {
                var spot = FreeSpotOnTheTable(m_HandA.transform.position);
                yield return LetGoOverTheTable(spot);
                Assert.IsTrue(m_Bottle.IsHeld && !m_Cap.IsOn);
                yield return Wait(0.6f);

                var press = m_Bottle.GetComponentInChildren<PressToSpray>().transform;
                yield return null;
                var top = press.position + Vector3.up * 0.006f;
                var tip = new GameObject("Test Fingertip (other hand)").AddComponent<XRPokeInteractor>();
                try
                {
                    tip.transform.position = top + Vector3.up * 0.05f;
                    yield return null;
                    yield return null;
                    var from = top + Vector3.up * 0.05f;
                    var to = top - Vector3.up * 0.009f;
                    var seconds = Vector3.Distance(from, to) / 0.15f;
                    for (var t = 0f; t < seconds;)
                    {
                        t = Mathf.Min(seconds, t + Time.unscaledDeltaTime);
                        tip.transform.position = Vector3.Lerp(from, to, t / seconds);
                        yield return null;
                    }

                    yield return Wait(0.1f);
                    Assert.AreEqual(1, sprays, "a press on the nozzle with the cap off sprays once");
                }
                finally
                {
                    Object.Destroy(tip.gameObject);
                }
            }
            finally
            {
                m_Session.Logged -= Count;
            }
        }

        /// <summary>Phase 6.0: carrying the bottle away from a cap that lies safely on the table leaves it there.</summary>
        [UnityTest]
        public IEnumerator CapOnTheTable_StaysThere_WhenTheBottleIsCarriedTwoMetresAway([Values] HandSide holding)
        {
            OnRigHand(holding, m_HandA);
            OnRigHand(OtherSide(holding), m_HandB);
            var spot = FreeSpotOnTheTable(m_HandA.transform.position);
            yield return LetGoOverTheTable(spot);
            var lying = m_Cap.transform.position;

            for (var step = 0; step < 40; step++)
            {
                m_HandA.transform.position += Vector3.back * 0.05f;
                yield return Wait(0.02f);
            }

            yield return Wait(3f);
            Assert.IsTrue(m_Bottle.IsHeld);
            Assert.Greater(Vector3.Distance(m_Bottle.transform.position, lying), 1.8f, "the bottle is far from its cap");
            Assert.IsFalse(m_Cap.IsOn || m_Cap.IsReturning, "the cap flew to the bottle");
            Assert.Less(Vector3.Distance(lying, m_Cap.transform.position), 0.005f, "it waits where it lies");
        }

        /// <summary>Phase 6.0: the boutique's table goes with the boutique, so its cap falls: it never hangs in the air, and ends on the bottle or on solid ground in reach.</summary>
        [UnityTest]
        public IEnumerator CapOnTheTable_WhenTheWorldComes_IsNeverLost()
        {
            var spot = FreeSpotOnTheTable(m_HandA.transform.position);
            yield return LetGoOverTheTable(spot);
            m_Menu.EnterButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.InWorld && !ShowroomLoaded(), 20f, "in the world");
            yield return Wait(6f);
            if (m_Cap.IsOn)
                yield break;
            Assert.IsTrue(m_Cap.IsLoose && !m_Cap.IsLost, "it waits in reach");
            var lying = m_Cap.transform.position;
            yield return Wait(0.5f);
            Assert.Less(Vector3.Distance(lying, m_Cap.transform.position), 0.002f, "at rest");
            var under = Physics.RaycastAll(lying + Vector3.up * 0.05f, Vector3.down, 0.15f, ~0, QueryTriggerInteraction.Ignore);
            Assert.IsTrue(System.Array.Exists(under, h => h.collider.GetComponentInParent<PerfumeCap>() == null && h.collider.GetComponentInParent<PerfumeBottle>() == null), "it hangs in the air");
        }

        /// <summary>
        /// Phase 6.0: a cap let go at or above the nozzle, but not so that it snaps on, ends beside the bottle and never
        /// goes through the glass; the bottle does not move.
        /// </summary>
        [UnityTest]
        public IEnumerator LetGoAtTheNozzle_NotSeated_EndsBesideTheBottle([Values] HandSide holding, [Values("tipped", "upright 4 cm up", "10 cm above")] string pose)
        {
            OnRigHand(holding, m_HandA);
            OnRigHand(OtherSide(holding), m_HandB);
            yield return CapOffTo(m_Cap.Seat.position + Vector3.up * 0.1f);
            var (up, tilt) = pose == "tipped" ? (0.01f, 60f) : pose == "10 cm above" ? (0.1f, 20f) : (0.04f, 0f);
            yield return LetGoAndWatch(up, tilt);
        }

        [UnityTest]
        public IEnumerator LetGoAtTheNozzle_OfTheRestingBottle_EndsBesideIt([Values] HandSide side)
        {
            OnRigHand(side, m_HandB);
            yield return CapOffTo(m_Cap.Seat.position + new Vector3(-0.3f, 0.2f, 0f));
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return WaitFor(() => m_Bottle.IsHome, 4f, "its riser takes the bottle");
            // It still glides down onto the riser then.
            yield return Wait(1f);
            var standing = m_Bottle.transform.position;
            yield return Wait(0.5f);
            Assert.Less(Vector3.Distance(standing, m_Bottle.transform.position), 0.0005f, "the bottle stands still before the cap is let go");
            yield return LetGoAndWatch(0.02f, 50f);
        }

        /// <summary>Phase 6.3: a hand that vanishes does not drop the cap: it hangs still for 2 s, as the bottle does, and falls only then.</summary>
        [UnityTest]
        public IEnumerator HandLosesTracking_TheCapHangsTwoSeconds_ThenFalls([Values] HandSide holding)
        {
            OnRigHand(OtherSide(holding), m_HandA);
            var hand = OnRigHand(holding, m_HandB);
            var spot = FreeSpotOnTheTable(m_HandA.transform.position);
            yield return CapOffTo(spot);
            yield return Wait(0.3f);
            var where = m_Cap.transform.position;
            hand.OnTrackingChanged(false);
            yield return Let(m_HandB, m_CapGrab);
            yield return Wait(1.7f);
            Assert.Less(Vector3.Distance(where, m_Cap.transform.position), 0.002f, "it hangs where the hand was lost");
            Assert.IsFalse(m_Cap.IsOn || m_Cap.IsLoose);
            yield return WaitFor(() => m_Cap.transform.position.y < where.y - 0.1f, 1.2f, "then it falls");
        }

        [UnityTest]
        public IEnumerator HandLosesTracking_AndComesBack_TakesTheHangingCapAgain([Values] HandSide holding)
        {
            OnRigHand(OtherSide(holding), m_HandA);
            var hand = OnRigHand(holding, m_HandB);
            yield return CapOffTo(FreeSpotOnTheTable(m_HandA.transform.position));
            hand.OnTrackingChanged(false);
            yield return Let(m_HandB, m_CapGrab);
            yield return Wait(0.8f);
            hand.OnTrackingChanged(true);
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, m_CapGrab);
            yield return Wait(2f);
            Assert.IsTrue(m_HandB.IsSelecting(m_CapGrab), "it stays in the hand");
            Assert.Less(Vector3.Distance(m_Cap.transform.position, m_HandB.transform.position), 0.01f);
        }

        /// <summary>The other hand brings the bottle up, or level, into the cap that hangs there.</summary>
        [UnityTest]
        public IEnumerator BottleMovedIntoAHangingCap_PushesItAhead([Values] HandSide holding, [Values] bool fromBelow)
        {
            OnRigHand(OtherSide(holding), m_HandA);
            var hand = OnRigHand(holding, m_HandB);
            var way = fromBelow ? Vector3.up : Vector3.right;
            yield return CapOffTo(m_Cap.Seat.position + Vector3.up * 0.1f);
            var beside = Grab(m_Bottle).colliders[0].bounds.center + way * 0.13f;
            m_HandB.transform.position = beside;
            yield return WaitFor(() => Vector3.Distance(m_Cap.transform.position, beside) < 0.005f, 1f, "the cap follows hand B");
            var goal = m_HandA.transform.position + way * 0.12f;
            hand.OnTrackingChanged(false);
            yield return Watch(() => m_Manager.SelectExit((IXRSelectInteractor)m_HandB, m_CapGrab),
                t => m_HandA.transform.position = Vector3.MoveTowards(m_HandA.transform.position, goal, 0.4f * Time.deltaTime));
        }

        /// <summary>Phase 6.3: from however high it falls, it never goes through the glass.</summary>
        [UnityTest]
        public IEnumerator FallingFromHighAbove_EndsBesideTheBottle([Values] HandSide holding, [Values(0.25f, 0.6f)] float up)
        {
            OnRigHand(holding, m_HandA);
            OnRigHand(OtherSide(holding), m_HandB);
            yield return CapOffTo(m_Cap.Seat.position + Vector3.up * 0.1f);
            yield return LetGoAndWatch(up, 15f);
        }

        [UnityTest]
        public IEnumerator BottleMovedUnderAFallingCap_ItGoesAsideNotThrough([Values] HandSide holding, [Values(0.4f, 1f)] float speed)
        {
            OnRigHand(holding, m_HandA);
            OnRigHand(OtherSide(holding), m_HandB);
            // Clear of the bottle when it is let go; the bottle is under it before it has fallen the half metre.
            yield return CapOffTo(m_Cap.Seat.position + Vector3.up * 0.1f);
            var over = m_Cap.Seat.position + new Vector3(-0.1f, 0.5f, 0f);
            m_HandB.transform.position = over;
            yield return WaitFor(() => Vector3.Distance(m_Cap.transform.position, over) < 0.005f, 1f, "the cap follows hand B");
            var under = m_HandA.transform.position + Vector3.right * (over.x - m_Cap.Seat.position.x);
            yield return Watch(() => m_Manager.SelectExit((IXRSelectInteractor)m_HandB, m_CapGrab),
                t => m_HandA.transform.position = Vector3.MoveTowards(m_HandA.transform.position, under, speed * Time.deltaTime));
        }

        [UnityTest]
        public IEnumerator BottleTurnedQuicklyWhileTheCapSlides_NeverCutsIt([Values] HandSide holding, [Values(-1, 1)] int way)
        {
            OnRigHand(holding, m_HandA);
            OnRigHand(OtherSide(holding), m_HandB);
            yield return StartSliding();
            // About the level axis across the slide, so the glass swings after the cap or away from it.
            var lean = m_Cap.transform.up;
            lean.y = 0f;
            var axis = Vector3.Cross(Vector3.up, lean.normalized);
            yield return Watch(() => { }, t =>
            {
                if (t < 0.2f)
                    m_HandA.transform.Rotate(axis, way * 400f * Time.deltaTime, Space.World);
            });
        }

        /// <summary>Lets go, moves things frame by frame, and checks at the end of every frame that the cap is not in the glass.</summary>
        IEnumerator Watch(System.Action start, System.Action<float> move)
        {
            var glass = Grab(m_Bottle).colliders[0];
            var cap = m_Cap.GetComponent<Collider>();
            float Inside() => Physics.ComputePenetration(cap, m_Cap.transform.position, m_Cap.transform.rotation, glass, glass.transform.position, glass.transform.rotation, out _, out var depth) ? depth : 0f;
            var atFirst = Inside();
            var from = Time.time;
            start();
            var deepest = 0f;
            var endOfFrame = new WaitForEndOfFrame();
            while (Time.time - from < 1.2f)
            {
                move(Time.time - from);
                yield return Application.isBatchMode ? null : endOfFrame;
                deepest = Mathf.Max(deepest, Inside());
            }

            Assert.LessOrEqual(deepest, atFirst + 0.003f, "the cap went into the glass");
            Assert.IsFalse(m_Cap.IsOn, "it does not close the bottle");
        }

        /// <summary>Lets the cap go tipped at the nozzle and waits until it is sliding off.</summary>
        IEnumerator StartSliding()
        {
            yield return CapOffTo(m_Cap.Seat.position + Vector3.up * 0.1f);
            m_Cap.transform.SetPositionAndRotation(m_Cap.Seat.position + Vector3.up * 0.01f, m_Cap.Seat.rotation * Quaternion.Euler(60f, 0f, 0f));
            m_Manager.SelectExit((IXRSelectInteractor)m_HandB, m_CapGrab);
            yield return null;
            Assert.IsTrue(m_Cap.IsSliding, "it slides off");
        }

        [UnityTest]
        public IEnumerator TakenAgainWhileItSlides_ItStaysInTheHand()
        {
            yield return StartSliding();
            var at = m_Cap.Seat.position + new Vector3(-0.15f, 0.2f, 0f);
            m_HandB.transform.position = at;
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, m_CapGrab);
            yield return null;
            Assert.IsFalse(m_Cap.IsSliding, "the slide is over");
            yield return Wait(0.6f);
            Assert.IsTrue(m_HandB.IsSelecting(m_CapGrab));
            Assert.Less(Vector3.Distance(m_Cap.transform.position, at), 0.01f, "it follows the hand");
            yield return Let(m_HandB, m_CapGrab);
            Assert.IsTrue(m_Cap.IsLoose, "let go beside the bottle, it falls as always");
        }

        [UnityTest]
        public IEnumerator PutBackWhileItSlides_ItStaysOnTheBottle()
        {
            yield return StartSliding();
            m_Cap.PutBack();
            Assert.IsFalse(m_Cap.IsSliding, "the slide is over");
            yield return Wait(0.6f);
            Assert.IsTrue(m_Cap.IsOn);
            Assert.Less(Vector3.Distance(m_Cap.transform.position, m_Cap.Seat.position), 0.001f, "seated");
        }

        /// <summary>Hand B lets the cap go <paramref name="up"/> above its seat, tipped by <paramref name="tilt"/>; watched until it is clear of the glass.</summary>
        IEnumerator LetGoAndWatch(float up, float tilt)
        {
            var glass = Grab(m_Bottle).colliders[0];
            var cap = m_Cap.GetComponent<Collider>();
            float Inside() => Physics.ComputePenetration(cap, m_Cap.transform.position, m_Cap.transform.rotation, glass, glass.transform.position, glass.transform.rotation, out _, out var depth) ? depth : 0f;
            m_Cap.transform.SetPositionAndRotation(m_Cap.Seat.position + Vector3.up * up, m_Cap.Seat.rotation * Quaternion.Euler(tilt, 0f, 0f));
            Physics.SyncTransforms();
            var bottle = m_Bottle.transform.position;
            var atFirst = Inside();
            m_Manager.SelectExit((IXRSelectInteractor)m_HandB, m_CapGrab);
            for (var end = Time.time + 1f; Time.time < end;)
            {
                yield return null;
                if (m_Cap.IsOn)
                    break;
                Assert.LessOrEqual(Inside(), atFirst + 0.002f, "the cap goes through the glass");
            }

            Assert.IsFalse(m_Cap.IsOn, "it does not close the bottle");
            Assert.AreEqual(0f, Inside(), "it is clear of the glass");
            Assert.Less(m_Cap.transform.position.y, m_Cap.Seat.position.y, "it fell beside the bottle");
            Assert.Less(Vector3.Distance(bottle, m_Bottle.transform.position), 0.003f, "the bottle was pushed");
        }

        [UnityTest]
        public IEnumerator Gaze_AtTheCapLyingOnTheTable_IsNotGazeAtTheBottle()
        {
            var spot = FreeSpotOnTheTable(m_HandA.transform.position);
            yield return LetGoOverTheTable(spot);
            var head = Camera.main.transform;
            // The camera's tracked pose driver (fed by the Editor's simulated headset) would put the head back every frame.
            var drivers = head.GetComponents<Behaviour>().Where(b => b.enabled && b.GetType().Name == "TrackedPoseDriver").ToArray();
            foreach (var driver in drivers)
                driver.enabled = false;
            try
            {
                var cap = m_Cap.GetComponent<Collider>().bounds.center;
                head.position = cap + new Vector3(0f, 0.5f, -0.5f);
                head.LookAt(cap);
                Physics.SyncTransforms();
                Assert.IsTrue(Physics.Raycast(head.position, head.forward, out var hit, 10f, 1, QueryTriggerInteraction.Ignore) && hit.collider.transform.IsChildOf(m_Cap.transform),
                    $"the test ray does not reach the cap first (hits {(hit.collider != null ? hit.collider.name : "nothing")})");
                yield return Wait(1.2f);
                Assert.Less(Vector3.Distance(head.position, cap + new Vector3(0f, 0.5f, -0.5f)), 0.001f, "the head was moved during the test");

                using var reader = new StreamReader(new FileStream(m_Log.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
                var last = reader.ReadToEnd().Split('\n').Where(l => l.Length > 0).Select(l => l.Split(',')).Last(c => c[1] == "gaze");
                Assert.AreEqual("0", last[3], "looking at the loose cap is logged as looking at the bottle");
            }
            finally
            {
                foreach (var driver in drivers)
                    driver.enabled = true;
            }
        }

        [UnityTest]
        public IEnumerator DroppedBesideTheTable_FallsToTheFloor_ThenFloatsBackOntoTheBottle()
        {
            var b = TableTop().bounds;
            var beside = new Vector3(b.min.x - 0.25f, b.max.y + 0.1f, b.center.z);
            Assert.IsFalse(Physics.Raycast(beside, Vector3.down, out var hit, 2f, ~0, QueryTriggerInteraction.Ignore) && hit.point.y > 0.3f, "the test spot is not beside the table");
            yield return CapOffTo(beside);
            yield return Let(m_HandB, m_CapGrab);
            Assert.IsTrue(m_Cap.IsLoose);

            yield return WaitFor(() => m_Cap.IsLost, 2f, "below the table's surface it counts as lost");
            Assert.IsFalse(m_Cap.IsOn, "it waits before it floats back");
            yield return WaitFor(() => m_Cap.IsOn, 4f, "it floats back onto the bottle");
            Assert.Less(Vector3.Distance(m_Cap.transform.position, m_Cap.Seat.position), 0.002f, "seated");
            Assert.IsFalse(m_Cap.IsLoose);
            Assert.IsTrue(m_Cap.GetComponent<Rigidbody>().isKinematic, "kinematic again once on");
        }
    }
}
