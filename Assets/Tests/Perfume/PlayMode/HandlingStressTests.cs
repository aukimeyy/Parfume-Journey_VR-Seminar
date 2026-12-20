using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Tries to break the bottle handling: wrong risers, throws through the floor, button spam during
    /// transitions, Back while the bottle is still floating, two hands, the cap left behind.
    /// Each test ends by checking that the room settles: bottles home, no world left loaded.
    /// </summary>
    public class HandlingStressTests : PerfumeRoomFixture
    {
        [UnityTest]
        public IEnumerator WrongRiser_TakesOnlyItsOwnBottle()
        {
            var other = Bottles()[1];
            Assert.IsFalse(other.HomeSocket.CanSelect((IXRSelectInteractable)Grab(m_Bottle)), "slot 2's riser refuses Mojave Ghost");

            yield return Hold();
            m_Bottle.transform.position = other.HomeSocket.attachTransform.position - (m_Bottle.transform.rotation * m_Bottle.AttachOffset);
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return Wait(0.3f);
            Assert.IsTrue(other.IsHome, "slot 2's bottle kept its riser");

            yield return WaitFor(() => m_Bottle.IsHome, 4f, "Mojave Ghost floats to its own riser");
            yield return WaitFor(() => m_Session.Active == null, 1f, "nothing active once it is home");
        }

        [UnityTest]
        public IEnumerator DisplayBottles_NoHandCanTakeThem()
        {
            foreach (var other in Bottles().Where(b => b != m_Bottle))
            {
                Assert.IsTrue(other.DisplayOnly && other.IsHome, $"{other.Profile.displayName} stands on its riser, for display");
                Assert.IsFalse(m_Manager.IsSelectPossible(m_HandA, Grab(other)), $"{other.Profile.displayName} cannot be picked up");
                Assert.IsFalse(m_Manager.IsHoverPossible(m_HandA, Grab(other)), $"{other.Profile.displayName} does not glow under a hand");
            }

            Assert.IsTrue(m_Manager.IsSelectPossible(m_HandA, Grab(m_Bottle)), "the visit's own bottle can be picked up");
            m_Session.OnGrabbed(Bottles()[3]);
            Assert.IsNull(m_Session.Active, "a stray grab event does not start anything");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ThrownThroughTheFloor_StillComesHome()
        {
            yield return Hold();
            yield return Let(m_HandA, Grab(m_Bottle));
            m_Bottle.transform.position = new Vector3(3f, -6f, -4f);
            yield return WaitFor(() => m_Bottle.IsHome, 4f, "back on its riser from below the floor");
            Assert.IsNull(m_Session.Active);
        }

        [UnityTest]
        public IEnumerator EnterAndBackSpam_NeverTwoWorlds_Settles()
        {
            yield return Hold();
            yield return WaitFor(() => m_Menu.PromptShown, 1f, "Enter prompt");
            var peak = 0;
            for (var i = 0; i < 40; i++)
            {
                if (i % 2 == 0)
                    m_Menu.EnterButton.onClick.Invoke();
                else
                    m_Menu.LeaveButton.onClick.Invoke();
                m_Menu.ToneButton(i % 3).onClick.Invoke();
                peak = Mathf.Max(peak, PerfumeWorldManager.CountLoadedWorlds());
                yield return null;
            }

            var end = Time.time + 20f;
            while (Time.time < end && !Settled())
            {
                peak = Mathf.Max(peak, PerfumeWorldManager.CountLoadedWorlds());
                yield return null;
            }

            Assert.IsTrue(Settled(), "session and world manager agree");
            Assert.LessOrEqual(peak, 1, "never two worlds at once");

            if (m_Session.Entered)
                m_Menu.LeaveButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.Entrance, m_Worlds.ExitSeconds + 10f, "back in the entrance");
            yield return WaitFor(() => PerfumeWorldManager.CountLoadedWorlds() == 0, 3f, "world unloaded");
            Assert.IsTrue(m_Bottle.IsHeld, "still in hand after the spam");
            Assert.IsTrue(Bottles().Length == 4 && Bottles().All(b => b.IsShown), "every bottle visible again, each once");
        }

        bool Settled() => m_Session.Entered ? m_Worlds.Current == PerfumeWorldManager.State.InWorld && !ShowroomLoaded() : m_Worlds.Current == PerfumeWorldManager.State.Entrance;

        [UnityTest]
        public IEnumerator BackWhileTheBottleFloatsToTheRock_EndsOnTheTable()
        {
            yield return HoldAndEnter();
            yield return Let(m_HandA, Grab(m_Bottle));
            Assert.IsTrue(m_Bottle.IsReturning);
            m_Menu.LeaveButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.Entrance, m_Worlds.ExitSeconds + 6f, "back in the entrance");
            yield return WaitFor(() => m_Bottle.IsHome, 5f, "the bottle ends on its riser, not on the rock");
            yield return WaitFor(() => m_Session.Active == null, 1f, "nothing active");
            Assert.AreEqual(0, PerfumeWorldManager.CountLoadedWorlds());
            Assert.IsFalse(m_Session.WorldReturn.socketActive, "the rock socket is off in the boutique");
        }

        [UnityTest]
        public IEnumerator DropDuringTheDissolve_RestsOnTheRock()
        {
            yield return Hold();
            yield return WaitFor(() => m_Menu.PromptShown, 1f, "Enter prompt");
            m_Menu.EnterButton.onClick.Invoke();
            yield return null;
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.InWorld, 8f, "the world still opens");
            yield return WaitFor(() => m_Bottle.IsAway, 4f, "the bottle rests on the rock");
            Assert.IsTrue(m_Session.Entered);

            m_Menu.LeaveButton.onClick.Invoke();
            yield return WaitFor(() => m_Bottle.IsHome, m_Worlds.ExitSeconds + 5f, "back on the table after Back");
        }

        [UnityTest]
        public IEnumerator HandToHandPass_IsOneHold()
        {
            var releases = 0;
            m_Session.Logged += (e, b, l, s) => { if (e == "release") releases++; };
            yield return Hold();
            // The bottle takes one hand at a time: the second hand's grab lets go of the first.
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, Grab(m_Bottle));
            yield return null;
            Assert.IsFalse(m_HandA.hasSelection, "the first hand let go");
            yield return Wait(1.5f);
            Assert.IsTrue(m_Bottle.IsHeld, "still held by the other hand");
            Assert.IsFalse(m_Bottle.IsReturning, "no return started");
            Assert.AreEqual(0, releases, "a pass is not a release");
            Assert.IsTrue(m_Menu.PromptShown, "the prompt stays");
        }

        [UnityTest]
        public IEnumerator CapLeftInTheAir_ComesBackToTheBottleOnItsRiser()
        {
            var cap = m_Bottle.Cap;
            var capGrab = cap.GetComponent<XRGrabInteractable>();
            yield return Hold();
            yield return null;
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, capGrab);
            yield return null;
            Assert.IsFalse(cap.IsOn, "cap off in the other hand");

            yield return Let(m_HandA, Grab(m_Bottle));
            cap.transform.position += new Vector3(0.6f, 0.3f, -0.4f);
            yield return Let(m_HandB, capGrab);
            yield return WaitFor(() => m_Bottle.IsHome, 4f, "the bottle floats home without its cap");
            Assert.IsTrue(cap.IsLoose, "let go in the air, the cap falls");
            yield return WaitFor(() => cap.IsOn, 4f, "it falls off the table, so it floats back onto the bottle (safety return)");
            Assert.Less(Vector3.Distance(cap.transform.position, cap.Seat.position), 0.005f, "seated");
        }

        [UnityTest]
        public IEnumerator CapInTheOtherHand_SurvivesTheSceneChange()
        {
            var cap = m_Bottle.Cap;
            var capGrab = cap.GetComponent<XRGrabInteractable>();
            yield return Hold();
            yield return null;
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, capGrab);
            yield return null;
            m_Menu.EnterButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.InWorld && !ShowroomLoaded(), 10f, "in the world, showroom gone");
            Assert.IsTrue(cap != null && !cap.IsOn, "the cap is still there, in the other hand");
            yield return Let(m_HandB, capGrab);
            Assert.IsTrue(cap.IsLoose, "let go, it falls in the world");
            yield return WaitFor(() => cap.IsOn, 5f, "on the ground below the rock it counts as lost and floats back onto the bottle");
        }
    }
}
