using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Base notes step 2, inside the Mojave world at sunset: a closed hand picks up the cedar, a pinch does not; let go,
    /// it floats back to its place; the visit records it once however often it is picked up, and the session file
    /// has a grab line for every pick-up. The stand-in hand is the one of <see cref="ClosedHandGripTests"/>.
    /// </summary>
    public class CedarGrabTests : PerfumeRoomFixture
    {
        XRDirectInteractor m_Hand;
        HandGripInput m_Input;
        BaseIngredient m_Cedar;
        Vector3 m_Home;

        [UnitySetUp]
        public IEnumerator EnterAtSunset()
        {
            yield return HoldAndEnter();
            m_Session.ChooseLayer(2);
            yield return Wait(0.2f);
            m_Cedar = Ingredient("Cedar");
            m_Home = m_Cedar.transform.position;

            var go = new GameObject("Test Tracked Hand Interactor");
            go.SetActive(false);
            go.transform.position = new Vector3(0f, 3f, 3f);
            go.AddComponent<SphereCollider>().isTrigger = true;
            go.GetComponent<SphereCollider>().radius = 0.03f;
            m_Hand = go.AddComponent<XRDirectInteractor>();
            // Finds things as the real hands do, by a query (XRI allows it only without a Rigidbody): the ingredients' boxes touch nothing.
            m_Hand.improveAccuracyWithSphereCollider = true;
            m_Input = go.AddComponent<HandGripInput>();
            m_Input.Wire(m_Hand, null, null);
            m_Input.Pinch.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            m_Hand.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ObjectReference;
            m_Hand.selectInput.SetObjectReference(m_Input);
            go.SetActive(true);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator DropHand()
        {
            if (m_Hand != null)
                Object.Destroy(m_Hand.gameObject);
            yield return null;
        }

        IEnumerator HandAtTheCedar()
        {
            m_Hand.transform.position = m_Cedar.GetComponent<Collider>().bounds.center;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return null;
        }

        void Fist() => m_Input.SetCurl(1f, 1f, 1f, 1f);
        void Open() => m_Input.SetCurl(0f, 0f, 0f, 0f);

        int CedarGrabLines()
        {
            using var reader = new StreamReader(new FileStream(m_Log.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
            return reader.ReadToEnd().Split('\n').Count(l => l.Contains(",grab,Cedar,"));
        }

        [UnityTest]
        public IEnumerator Pinch_DoesNotPickUpTheCedar()
        {
            yield return HandAtTheCedar();
            m_Input.Pinch.manualPerformed = true;
            yield return Wait(0.3f);
            Assert.IsFalse(m_Cedar.IsHeld, "a pinch picked up the cedar");
            Assert.IsEmpty(m_Session.PickedIngredients, "nothing recorded");
            Assert.AreEqual(0, CedarGrabLines());
        }

        [UnityTest]
        public IEnumerator Fist_PicksItUp_ItFollowsTheHand_LetGoItFloatsHome_OneRecordForTwoPickUps()
        {
            yield return HandAtTheCedar();
            Fist();
            yield return WaitFor(() => m_Cedar.IsHeld, 1f, "a fist picks up the cedar");
            Assert.IsTrue(m_Hand.IsSelecting(m_Cedar.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>()));
            CollectionAssert.AreEqual(new[] { "Cedar" }, m_Session.PickedIngredients.ToArray(), "the visit records the cedar");

            // XRI eases a new grab onto the hand (about 0.15 s); then it follows the hand's moves one to one.
            yield return Wait(0.3f);
            var before = m_Cedar.transform.position;
            var move = new Vector3(-0.1f, 0.25f, -0.1f);
            m_Hand.transform.position += move;
            yield return WaitFor(() => Vector3.Distance(m_Cedar.transform.position, before + move) < 0.005f, 1f, "it follows the hand");

            Open();
            yield return WaitFor(() => !m_Cedar.IsHeld, 1f, "an open hand lets go");
            Assert.Greater(Vector3.Distance(m_Cedar.transform.position, m_Home), 0.2f, "it waits a moment where the hand let go");
            yield return WaitFor(() => m_Cedar.IsHome, 3f, "it floats back to its place on the still life");
            Assert.Less(Vector3.Distance(m_Cedar.transform.position, m_Home), 1e-4f);
            Assert.AreSame(m_Session.Worlds.Rig.SpawnGroup(2), m_Cedar.transform.parent, "back in Spawn Base");

            yield return HandAtTheCedar();
            Fist();
            yield return WaitFor(() => m_Cedar.IsHeld, 1f, "picked up a second time");
            Assert.AreEqual(1, m_Session.PickedIngredients.Count, "a second pick-up adds no second record");
            Open();
            yield return null;
            Assert.AreEqual(2, CedarGrabLines(), "the session file has a grab,Cedar line for each pick-up");
        }

        /// <summary>Quest test of 26 Dec: pointing at a button while holding an item dropped it, and the free finger pressed.</summary>
        [UnityTest]
        public IEnumerator PointingWithTheIndex_KeepsTheCedar_OpeningTheOtherFingersDropsIt()
        {
            yield return HandAtTheCedar();
            m_Input.SetCurl(0.05f, 1f, 1f, 1f);
            yield return Wait(0.2f);
            Assert.IsFalse(m_Cedar.IsHeld, "a pointing hand takes nothing");
            Fist();
            yield return WaitFor(() => m_Cedar.IsHeld, 1f, "a fist picks up the cedar");
            m_Input.SetCurl(0.05f, 0.9f, 0.9f, 0.9f);
            yield return Wait(0.3f);
            Assert.IsTrue(m_Cedar.IsHeld, "a straight index dropped the cedar");
            m_Input.SetCurl(0.05f, 0.3f, 0.3f, 0.3f);
            yield return WaitFor(() => !m_Cedar.IsHeld, 1f, "the other fingers open and it is let go");
        }

        [UnityTest]
        public IEnumerator OutsideTheBaseTone_ItCannotBeTaken_AndAToneChangeWhileHeldSendsItHome()
        {
            // Dawn: the cedar is hidden with its tone, so a fist at its place takes nothing.
            m_Session.ChooseLayer(0);
            yield return Wait(0.2f);
            yield return HandAtTheCedar();
            Fist();
            yield return Wait(0.3f);
            Assert.IsFalse(m_Cedar.IsHeld, "taken while it is not shown");
            Open();
            m_Hand.transform.position = new Vector3(0f, 3f, 3f);
            yield return Wait(0.2f);

            m_Session.ChooseLayer(2);
            yield return Wait(0.2f);
            yield return HandAtTheCedar();
            Fist();
            yield return WaitFor(() => m_Cedar.IsHeld, 1f, "a fist picks up the cedar at sunset");
            m_Session.ChooseLayer(1);
            yield return WaitFor(() => !m_Cedar.IsHeld, 1f, "the hand lets go when its tone ends");
            yield return WaitFor(() => m_Cedar.IsHome, 3f, "and it floats home");
        }
    }
}
