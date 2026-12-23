using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// The cedar card in the Mojave world at sunset, with the stand-in hand of <see cref="CedarGrabTests"/>: a closed hand
    /// shows it, letting go hides it, every pick-up shows it again, a pinch never; it follows the branch facing the head;
    /// the cedar's response and glow are the same as without it.
    /// </summary>
    public class CedarCardTests : PerfumeRoomFixture
    {
        XRDirectInteractor m_Hand;
        HandGripInput m_Input;
        BaseIngredient m_Cedar;
        IngredientCard m_Card;
        IngredientResponse m_Data;

        [UnitySetUp]
        public IEnumerator EnterAtSunset()
        {
            yield return HoldAndEnter();
            m_Session.ChooseLayer(2);
            m_Cedar = Ingredient("Cedar");
            m_Card = Object.FindObjectsByType<IngredientCard>(FindObjectsSortMode.None).FirstOrDefault(c => c.Ingredient == m_Cedar);
            Assert.IsNotNull(m_Card, "the world has the cedar card");
            m_Data = m_Session.Worlds.ActiveProfile.Response("Cedar");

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
            yield return Wait(4f);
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
        }

        IEnumerator PickUp()
        {
            yield return HandAtTheCedar();
            m_Input.SetCurl(1f, 1f, 1f, 1f);
            yield return WaitFor(() => m_Cedar.IsHeld, 1f, "a fist picks up the cedar");
        }

        IEnumerator LetGo()
        {
            m_Input.SetCurl(0f, 0f, 0f, 0f);
            yield return WaitFor(() => !m_Cedar.IsHeld, 1f, "an open hand lets go");
        }

        void AssertHidden(string when)
        {
            Assert.IsFalse(m_Card.Showing, when);
            Assert.AreEqual(0f, m_Card.Alpha, when);
            Assert.IsFalse(m_Card.GetComponent<Canvas>().enabled, $"{when}: not drawn");
        }

        [UnityTest]
        public IEnumerator Fist_ShowsTheCard_LetGo_HidesIt_EveryPickUpShowsItAgain()
        {
            AssertHidden("resting, before any pick-up");
            for (var round = 1; round <= 2; round++)
            {
                yield return PickUp();
                yield return null;
                Assert.IsTrue(m_Card.Showing, $"pick-up {round}: the card shows");
                yield return WaitFor(() => m_Card.Alpha >= 1f, 0.5f, $"pick-up {round}: it fades in within about 0.25 s");
                Assert.AreEqual("CEDARWOOD", m_Card.Title);
                Assert.AreEqual(m_Data.cardSubtitle, m_Card.Subtitle);
                Assert.AreEqual(m_Data.cardBody, m_Card.Body);

                yield return LetGo();
                yield return WaitFor(() => m_Card.Alpha <= 0f, 0.5f, $"after pick-up {round}: it fades out within about 0.25 s");
                AssertHidden($"after pick-up {round}");
                m_Hand.transform.position = new Vector3(0f, 3f, 3f);
                yield return WaitFor(() => m_Cedar.IsHome, 3f, "the cedar floats home");
                AssertHidden("resting again");
            }
        }

        [UnityTest]
        public IEnumerator Pinch_DoesNotShowTheCard()
        {
            yield return HandAtTheCedar();
            m_Input.Pinch.manualPerformed = true;
            yield return Wait(0.5f);
            Assert.IsFalse(m_Cedar.IsHeld);
            AssertHidden("a pinch");
        }

        [UnityTest]
        public IEnumerator HeldCard_FollowsTheBranch_FacingTheHead()
        {
            yield return PickUp();
            yield return Wait(0.6f);
            var head = Camera.main.transform.position;
            var centre = m_Cedar.Centre;
            AssertNear(centre, head, "near the branch");
            Assert.Greater(Vector3.Dot(m_Card.transform.forward, (m_Card.transform.position - head).normalized), 0.999f, "facing the head");

            m_Hand.transform.position += new Vector3(-0.2f, 0.15f, -0.1f);
            yield return Wait(0.6f);
            centre = m_Cedar.Centre;
            AssertNear(centre, Camera.main.transform.position, "it has followed the branch");
            Assert.Greater(Vector3.Dot(m_Card.transform.forward, (m_Card.transform.position - Camera.main.transform.position).normalized), 0.999f, "still facing the head");
            Assert.AreEqual(0f, m_Card.transform.right.y, 1e-3f, "upright");
            yield return LetGo();
        }

        /// <summary>Above the middle of the branch, and all of it in view while one looks at the branch.</summary>
        void AssertNear(Vector3 centre, Vector3 head, string what)
        {
            Assert.Greater(m_Card.transform.position.y, centre.y + 0.1f, what);
            var corners = new Vector3[4];
            ((RectTransform)m_Card.transform).GetWorldCorners(corners);
            foreach (var corner in corners)
                Assert.Less(Vector3.Angle(corner - head, centre - head), 40f, what);
        }

        [UnityTest]
        public IEnumerator Card_ChangesNeitherTheResponseNorTheGlow()
        {
            Assert.IsTrue(m_Cedar.IsGlowing, "the hint glow, before the pick-up");
            var sunset = m_Session.Worlds.ActiveProfile.World(2);
            yield return PickUp();
            // The card decides in LateUpdate, after the grab of this frame.
            yield return null;
            Assert.IsTrue(m_Card.Showing);
            Assert.IsFalse(m_Cedar.IsGlowing, "the glow ends at the pick-up, as without the card");
            yield return Wait(2.5f);
            var sun = m_Session.Worlds.Rig.Sun.color;
            var want = sunset.sunColor * m_Data.sunTint;
            Assert.AreEqual(want.r, sun.r, 0.01f);
            Assert.AreEqual(want.g, sun.g, 0.01f);
            Assert.AreEqual(want.b, sun.b, 0.01f);
            Assert.AreEqual(sunset.fogEnd * m_Data.fogDistance, RenderSettings.fogEndDistance, 1f);
            Assert.AreEqual(1, m_Cedar.SoundsPlayed, "one sound");
            yield return LetGo();
            m_Hand.transform.position = new Vector3(0f, 3f, 3f);
            yield return WaitFor(() => m_Cedar.IsHome, 3f, "home");
            yield return PickUp();
            yield return Wait(0.5f);
            Assert.IsTrue(m_Card.Showing, "the card again");
            Assert.AreEqual(1, m_Cedar.SoundsPlayed, "but no second sound");
            Assert.IsFalse(m_Cedar.IsGlowing, "and no glow");
            yield return LetGo();
        }
    }
}
