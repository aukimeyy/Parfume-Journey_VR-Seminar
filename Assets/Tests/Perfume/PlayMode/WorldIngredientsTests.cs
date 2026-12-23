using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>Phase 6.2: every ingredient on the slab can be picked up in its tone, by either hand, and returns to its place.</summary>
    public class WorldIngredientsTests : IngredientHandFixture
    {
        static readonly string[][] s_Tones =
        {
            new[] { "Ambrette", "Naseberry A", "Naseberry B" },
            new[] { "Magnolia", "Sandalwood", "Violet" },
            new[] { "Cedar", "Musk", "Vetiver" },
        };

        static BaseIngredient Item(string name)
        {
            var item = Items().FirstOrDefault(i => i.name == name);
            Assert.IsNotNull(item, $"{name} cannot be picked up");
            return item;
        }

        IEnumerator Tone(int tone)
        {
            m_Session.ChooseLayer(tone);
            yield return Wait(0.2f);
        }

        [UnityTest]
        public IEnumerator Every_Ingredient_ComesWithEitherHand_ShowsItsCard_AndGoesHome([Values] HandSide side)
        {
            FistOn(side);
            for (var tone = 0; tone < 3; tone++)
            {
                yield return Tone(tone);
                foreach (var name in s_Tones[tone])
                {
                    var item = Item(name);
                    yield return PickUp(item);
                    Assert.AreEqual(1, Items().Count(i => i.IsHeld), "one hand holds one thing");
                    yield return WaitFor(() => CardOf(item).Showing, 6f, $"the card of {name}");
                    Assert.AreEqual(Data(item.IngredientName).cardTitle, CardOf(item).Title);
                    MoveFist(new Vector3(-0.05f, 0.25f, -0.1f));
                    yield return Wait(0.3f);
                    yield return LetGo(item);
                    Assert.IsFalse(item.IsHome, $"{name} waits a moment where the hand let go");
                    yield return WaitFor(() => item.IsHome, 3f, $"{name} floats back to its place");
                }
            }

            foreach (var name in s_Tones.SelectMany(t => t))
                Assert.AreEqual(name.StartsWith("Naseberry") ? 2 : 1, GrabLines(Item(name).IngredientName, ",world"), $"a grab line in the world for {name}");
        }

        [UnityTest]
        public IEnumerator HiddenTones_GiveNothing()
        {
            for (var tone = 0; tone < 3; tone++)
            {
                yield return Tone(tone);
                CollectionAssert.AreEqual(s_Tones[tone], Items().Where(i => i.CanTake).Select(i => i.name).ToArray(), $"what can be taken in tone {tone}");
                foreach (var item in Items())
                    Assert.IsTrue(item.GetComponents<Collider>().All(c => c.enabled == item.CanTake), $"the boxes of {item.name} in tone {tone}");
            }
        }

        [UnityTest]
        public IEnumerator ToneChange_WhileHeld_SendsItHome([Values("Ambrette", "Violet", "Musk")] string name)
        {
            var item = Item(name);
            yield return Tone(item.Layer);
            yield return PickUp(item);
            MoveFist(Vector3.up * 0.25f);
            yield return Wait(0.3f);
            m_Session.ChooseLayer((item.Layer + 1) % 3);
            yield return WaitFor(() => !item.IsHeld, 1f, "the hand lets go when its tone ends");
            yield return WaitFor(() => item.IsHome, 3f, "and it floats home");
        }

        [UnityTest]
        public IEnumerator LostTracking_ItWaitsTwoSeconds_ThenGoesHome([Values] HandSide side)
        {
            var hand = FistOn(side);
            var item = Item("Sandalwood");
            yield return Tone(1);
            yield return PickUp(item);
            MoveFist(Vector3.up * 0.25f);
            yield return Wait(0.3f);
            LoseTracking(hand);
            yield return WaitFor(() => !item.IsHeld, 1f, "the grip ends");
            var at = item.transform.position;
            yield return Wait(1.7f);
            Assert.Less(Vector3.Distance(at, item.transform.position), 0.001f, "it hangs still");
            yield return WaitFor(() => item.IsHome, 2f, "then it floats home");
        }

        [UnityTest]
        public IEnumerator TheMusk_KeepsItsWarmGlow_TheOthersHaveNone()
        {
            yield return Tone(2);
            var musk = Item("Musk");
            var vetiver = Item("Vetiver");
            Assert.IsTrue(musk.IsGlowing && vetiver.IsGlowing, "both ask to be picked up");
            Assert.Greater(musk.GlowNow.r, 1.2f, "the musk's own glow is there under the hint");
            foreach (var item in new[] { musk, vetiver })
            {
                yield return PickUp(item);
                yield return LetGo(item);
                yield return WaitFor(() => item.IsHome, 3f, "home");
                Assert.IsFalse(item.IsGlowing, "the hint is over");
                Assert.AreEqual(0, item.SoundsPlayed, "no sound");
            }

            Assert.AreEqual(new Color(1.25f, 0.68f, 0.3f), musk.GlowNow, "the musk glows as before");
            Assert.AreEqual(Color.black, vetiver.GlowNow);
            Assert.AreEqual(0, Motes, "no motes");
        }

        [UnityTest]
        public IEnumerator Boxes_NeverReachIntoANeighbour_TheBottleOrTheStrip()
        {
            yield return Let(m_HandA, Grab(m_Bottle));
            yield return WaitFor(() => m_Bottle.IsAway && m_Bottle.GetComponent<Rigidbody>().linearVelocity.sqrMagnitude < 1e-6f, 4f, "the bottle rests on the rock");
            var strip = Object.FindFirstObjectByType<TestPaper>();
            for (var tone = 0; tone < 3; tone++)
            {
                yield return Tone(tone);
                (string, Collider[])[] Things() => s_Tones[tone].Select(n => (n, Item(n).GetComponents<Collider>()))
                    .Append(("the bottle", m_Bottle.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).ToArray()))
                    .Append(("the strip", strip.GetComponents<Collider>())).ToArray();
                AssertApart(Things());
                if (tone != 1)
                    continue;
                Item("Magnolia").GetComponent<IngredientBloom>().Scrub(1f);
                AssertApart(Things());
            }
        }

        [UnityTest]
        public IEnumerator AnIngredient_NeverPushesTheBottleOrTheCap()
        {
            var item = Item("Ambrette");
            yield return TakeCapOff(m_HandB.transform.position);
            var cap = m_Bottle.Cap.transform;
            yield return PickUp(item);
            yield return Wait(0.5f);
            foreach (var (what, name) in new[] { (m_Bottle.transform, "bottle"), (cap, "cap") })
            {
                var at = what.position;
                var from = item.transform.position;
                var way = what.GetComponentInChildren<Renderer>().bounds.center - item.GetComponentInChildren<Renderer>().bounds.center;
                for (var i = 1; i <= 30; i++)
                {
                    MoveFist(way / 15f);
                    yield return new WaitForFixedUpdate();
                    Assert.Less(Vector3.Distance(at, what.position), 0.005f, $"the {name} is pushed away");
                }

                MoveFist(from - item.transform.position);
                yield return Wait(0.2f);
            }
        }

        [UnityTest]
        public IEnumerator TheHandTakesTheNearestSurface_NotTheNearestCentre([Values] HandSide side)
        {
            var hand = RigHand(side);
            var reach = ((UnityEngine.XR.Interaction.Toolkit.Interactors.Casters.SphereInteractionCaster)hand.nearInteractionCaster).castRadius;
            // The spot inside one item where the middle of a neighbour within reach is nearer by most: the two rules disagree there.
            (int tone, BaseIngredient item, Vector3 at, float by) spot = default;
            for (var tone = 0; tone < 3; tone++)
            {
                yield return Tone(tone);
                var items = Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).Where(i => !i.InBoutique && i.isActiveAndEnabled && i.CanTake).ToArray();
                foreach (var item in items)
                    foreach (var box in item.GetComponents<BoxCollider>())
                    {
                        var at = item.transform.TransformPoint(box.center);
                        var others = items.Where(o => o != item && Surface(o, at) < reach * 0.9f).ToArray();
                        if (others.Length == 0 || others.Any(o => Surface(o, at) < 0.003f))
                            continue;
                        var by = Middle(item, hand, at) - others.Min(o => Middle(o, hand, at));
                        if (by > spot.by)
                            spot = (tone, item, at, by);
                    }
            }

            Assert.Greater(spot.by, 0.005f, "a spot where the nearest middle belongs to a neighbour");
            yield return Tone(spot.tone);
            var targets = new System.Collections.Generic.List<IXRInteractable>();
            for (var i = 0; i < 4; i++)
            {
                PutHand(hand, spot.at);
                yield return new WaitForFixedUpdate();
                yield return null;
            }

            hand.GetValidTargets(targets);
            // XRI lists only the one near thing the hand would take.
            Assert.IsNotEmpty(targets, "the hand reaches something");
            Assert.AreSame(spot.item.GetComponent<XRGrabInteractable>(), targets[0],
                $"inside '{spot.item.name}', {spot.by * 1000f:F0} mm nearer to a neighbour's middle, the hand would take '{((Component)targets[0]).name}'");
        }

        static float Surface(BaseIngredient item, Vector3 from) =>
            item.GetComponents<BoxCollider>().Min(b => Vector3.Distance(b.ClosestPoint(from), from));

        static float Middle(BaseIngredient item, NearFarInteractor hand, Vector3 from) =>
            Vector3.Distance(item.GetComponent<XRGrabInteractable>().GetAttachTransform(hand).position, from);

        [UnityTest]
        public IEnumerator AtEveryGrabBox_TheRealHandTakesThatItem([Values] HandSide side)
        {
            var hand = RigHand(side);
            var targets = new System.Collections.Generic.List<IXRInteractable>();
            var wrong = new System.Collections.Generic.List<string>();
            var tried = 0;
            for (var tone = 0; tone < 3; tone++)
            {
                yield return Tone(tone);
                foreach (var item in Items().Where(i => !i.InBoutique && i.CanTake).ToArray())
                    foreach (var box in item.GetComponents<BoxCollider>())
                    {
                        for (var i = 0; i < 3; i++)
                        {
                            PutHand(hand, item.transform.TransformPoint(box.center));
                            yield return new WaitForFixedUpdate();
                            yield return null;
                        }

                        tried++;
                        hand.GetValidTargets(targets);
                        var got = targets.Count > 0 ? ((Component)targets[0]).name : "nothing";
                        if (got != item.name)
                            wrong.Add($"{got} instead of {item.name}");
                    }
            }

            Assert.Greater(tried, 30, "boxes tried");
            Assert.IsEmpty(wrong, $"{wrong.Count} of {tried}: {string.Join(", ", wrong)}");
        }

        static NearFarInteractor RigHand(HandSide side)
        {
            var modality = Object.FindFirstObjectByType<UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager>(FindObjectsInactive.Include);
            var root = side == HandSide.Left ? modality.leftHand : modality.rightHand;
            root.SetActive(true);
            var hand = root.GetComponentInChildren<NearFarInteractor>(true);
            root.GetComponentInChildren<GripAnchor>(true).enabled = false;
            hand.enableFarCasting = false;
            return hand;
        }

        static void PutHand(NearFarInteractor hand, Vector3 at)
        {
            hand.nearInteractionCaster.castOrigin.position = at;
            hand.transform.parent.GetComponentInChildren<GripAnchor>(true).transform.position = at;
        }
    }
}
