using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// In the Mojave world with a stand-in tracked hand that can close to a fist (the one of <see cref="CedarGrabTests"/>),
    /// so a test picks an ingredient up from the still life the way a visitor does.
    /// </summary>
    public abstract class IngredientHandFixture : PerfumeRoomFixture
    {
        static readonly Vector3 s_Away = new Vector3(0f, 3f, 3f);

        XRDirectInteractor m_Fist;
        HandGripInput m_Input;

        /// <summary>False: the test stays in the boutique, with nothing in its hands.</summary>
        protected virtual bool EntersTheWorld => true;

        protected WorldRig Rig => m_Session.Worlds.Rig;

        [UnitySetUp]
        public IEnumerator EnterWithAFist()
        {
            if (EntersTheWorld)
                yield return HoldAndEnter();
            var go = new GameObject("Test Tracked Hand Interactor");
            go.SetActive(false);
            go.transform.position = s_Away;
            // It outlives the boutique, whose scene is the active one before ENTER.
            Object.DontDestroyOnLoad(go);
            go.AddComponent<SphereCollider>().isTrigger = true;
            go.GetComponent<SphereCollider>().radius = 0.03f;
            m_Fist = go.AddComponent<XRDirectInteractor>();
            // Finds things as the real hands do, by a query (XRI allows it only without a Rigidbody): the ingredients' boxes touch nothing.
            m_Fist.improveAccuracyWithSphereCollider = true;
            m_Input = go.AddComponent<HandGripInput>();
            m_Input.Wire(m_Fist, null, null);
            m_Input.Pinch.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            m_Fist.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ObjectReference;
            m_Fist.selectInput.SetObjectReference(m_Input);
            go.SetActive(true);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator DropFist()
        {
            if (m_Fist != null)
                Object.Destroy(m_Fist.gameObject);
            yield return null;
        }

        /// <summary>The fist is the rig's own left or right hand from here on.</summary>
        protected TrackedHand FistOn(HandSide side) => OnRigHand(side, m_Fist);

        /// <summary>Tracking of <paramref name="hand"/> is lost while it holds something: the grip ends, as on the headset.</summary>
        protected void LoseTracking(TrackedHand hand)
        {
            hand.OnTrackingChanged(false);
            m_Input.SetCurl(0f, 0f, 0f, 0f);
        }

        /// <summary>Moves the fist by <paramref name="by"/>, with whatever it holds.</summary>
        protected void MoveFist(Vector3 by) => m_Fist.transform.position += by;

        protected IEnumerator PickUp(BaseIngredient what)
        {
            m_Fist.transform.position = what.GetComponent<Collider>().bounds.center;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;
            m_Input.SetCurl(1f, 1f, 1f, 1f);
            yield return WaitFor(() => what.IsHeld, 1f, $"a fist picks up {what.name}");
        }

        /// <summary>Opens the hand and takes it away; the ingredient then floats home by itself.</summary>
        protected IEnumerator LetGo(BaseIngredient what)
        {
            m_Input.SetCurl(0f, 0f, 0f, 0f);
            yield return WaitFor(() => !what.IsHeld, 1f, $"an open hand lets go of {what.name}");
            m_Fist.transform.position = s_Away;
        }

        protected static IngredientCard CardOf(BaseIngredient ingredient) =>
            Object.FindObjectsByType<IngredientCard>(FindObjectsSortMode.None).Single(c => c.Ingredient == ingredient && c.Kind == IngredientCard.CardKind.WhileHeld);

        protected IngredientResponse Data(string ingredient)
        {
            var data = m_Session.Worlds.ActiveProfile.Response(ingredient);
            Assert.IsNotNull(data, $"the profile has a response for {ingredient}");
            return data;
        }

        protected int Motes => Rig.GetComponentsInChildren<ParticleSystem>().First(p => p.name == "Ingredient Motes").particleCount;

        protected int GrabLines(string ingredient, string detail = "")
        {
            using var reader = new StreamReader(new FileStream(m_Log.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
            return reader.ReadToEnd().Split('\n').Count(l => l.Contains($",grab,{ingredient},") && l.TrimEnd().EndsWith(detail));
        }

        /// <summary>Every ingredient there is now, in the boutique or in the world, by the name of its object.</summary>
        protected static BaseIngredient[] Items() =>
            Object.FindObjectsByType<BaseIngredient>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(i => i.name).ToArray();

        /// <summary>No two of <paramref name="things"/> have boxes that reach into each other.</summary>
        protected static void AssertApart(params (string name, Collider[] boxes)[] things)
        {
            Physics.SyncTransforms();
            for (var i = 0; i < things.Length; i++)
            {
                Assert.IsNotEmpty(things[i].boxes, $"{things[i].name} has boxes");
                for (var j = i + 1; j < things.Length; j++)
                {
                    var deepest = things[i].boxes.SelectMany(a => things[j].boxes.Select(b => Depth(a, b))).Max();
                    Assert.Less(deepest, 0.0002f, $"{things[i].name} and {things[j].name} overlap by {deepest * 1000f:F1} mm");
                }
            }
        }

        static float Depth(Collider a, Collider b) =>
            Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out _, out var depth) ? depth : 0f;
    }
}
