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
            Assert.IsTrue(other.HomeSocket.CanSelect((IXRSelectInteractable)Grab(other)) || other.IsHome, "slot 2's riser takes its own bottle");

            // Both in hand, Mojave Ghost set down exactly on slot 2's empty riser and let go.
            yield return Hold();
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, Grab(other));
            yield return null;
            Assert.IsTrue(other.IsHeld);
            m_Bottle.transform.position = other.HomeSocket.attachTransform.position - (m_Bottle.transform.rotation * m_Bottle.AttachOffset);
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return Wait(0.3f);
            Assert.IsFalse(other.HomeSocket.hasSelection, "the empty riser did not take the wrong bottle");

            yield return WaitFor(() => m_Bottle.IsHome, 4f, "Mojave Ghost floats to its own riser");
            yield return Let(m_HandB, Grab(other));
            yield return WaitFor(() => other.IsHome, 4f, "slot 2 floats back to its riser");
            yield return WaitFor(() => m_Session.Active == null, 1f, "nothing active once both are home");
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

            var end = Time.time + 12f;
            while (m_Worlds.Current != PerfumeWorldManager.State.Entrance && m_Worlds.Current != PerfumeWorldManager.State.InWorld && Time.time < end)
            {
                peak = Mathf.Max(peak, PerfumeWorldManager.CountLoadedWorlds());
                yield return null;
            }

            Assert.LessOrEqual(peak, 1, "never two worlds at once");
            Assert.AreEqual(m_Session.Entered, m_Worlds.Current == PerfumeWorldManager.State.InWorld, "session and world manager agree");

            if (m_Session.Entered)
                m_Menu.LeaveButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.Entrance, m_Worlds.ExitSeconds + 6f, "back in the entrance");
            yield return WaitFor(() => PerfumeWorldManager.CountLoadedWorlds() == 0, 3f, "world unloaded");
            Assert.IsTrue(m_Bottle.IsHeld, "still in hand after the spam");
            Assert.IsTrue(Bottles().All(b => b.IsShown), "every bottle visible again");
        }

        [UnityTest]
        public IEnumerator BackWhileTheBottleFloatsToTheRock_EndsOnTheTable()
        {
            yield return HoldAndEnter();
            yield return Let(m_HandA, Grab(m_Bottle));
            Assert.IsTrue(m_Bottle.IsReturning);
            m_Menu.LeaveButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.Entrance, m_Worlds.ExitSeconds + 3f, "back in the entrance");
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
        public IEnumerator TwoBottlesHeld_TheActiveOneIsTheLastPickedUp()
        {
            var other = Bottles()[2];
            yield return Hold();
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, Grab(other));
            yield return null;
            Assert.AreEqual(other, m_Session.Active, "the bottle picked up last is the active one");

            yield return Let(m_HandB, Grab(other));
            yield return Wait(0.2f);
            Assert.AreEqual(m_Bottle, m_Session.Active, "letting it go hands over to the bottle still in hand");
            yield return WaitFor(() => other.IsHome, 4f, "the dropped bottle reaches its riser");
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, Grab(other));
            yield return null;
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return Wait(0.2f);
            Assert.AreEqual(other, m_Session.Active, "and back again");
            m_Menu.EnterButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.InWorld, 8f, "enters slot 3's world");
            Assert.AreEqual(other.Profile, m_Worlds.ActiveProfile);
            yield return WaitFor(() => m_Bottle.IsHome, 4f, "the dropped bottle still reached its riser");
            Assert.IsFalse(m_Bottle.IsShown, "and is hidden while the world shows");

            m_Menu.LeaveButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.Entrance, m_Worlds.ExitSeconds + 3f, "back");
            Assert.IsTrue(m_Bottle.IsShown && m_Bottle.IsHome);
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
            yield return WaitFor(() => cap.IsOn, 4f, "the cap floats back onto it");
            Assert.Less(Vector3.Distance(cap.transform.position, cap.Seat.position), 0.005f, "seated");
        }

        [UnityTest]
        public IEnumerator OtherBottles_CannotBeTakenInsideAWorld()
        {
            yield return HoldAndEnter();
            foreach (var other in Bottles().Where(b => b != m_Bottle))
            {
                Assert.IsFalse(other.IsShown, $"{other.Profile.displayName} hidden");
                Assert.IsTrue(other.GetComponentsInChildren<Collider>().All(c => !c.enabled), $"{other.Profile.displayName} cannot be touched");
            }

            m_Session.OnGrabbed(Bottles()[3]);
            Assert.AreEqual(m_Bottle, m_Session.Active, "a stray grab event does not switch the perfume");
        }
    }
}
