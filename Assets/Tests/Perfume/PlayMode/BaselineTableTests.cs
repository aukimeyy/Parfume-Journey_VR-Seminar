using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// The group baseline: one long table with Mojave Ghost, two empty slots and Blanche (still in the empty Mojave-shaped
    /// bottle), each with its own starter world that the Enter button and the tone buttons already drive when a visit is
    /// started with its code.
    /// </summary>
    public class BaselineTableTests : PerfumeRoomFixture
    {
        static readonly string[] s_OtherSlots = { "Perfume 2", "Perfume 3", "Blanche" };

        [UnityTest]
        public IEnumerator Table_HoldsFourBottles_ThreeInTheEmptyShape()
        {
            var bottles = Bottles();
            Assert.AreEqual(4, bottles.Length, "four bottles on the table");
            Assert.AreEqual("Mojave Ghost", bottles[0].Profile.displayName, "Mojave Ghost is first, on the left");
            CollectionAssert.AreEqual(s_OtherSlots, bottles.Skip(1).Select(b => b.Profile.displayName).ToArray());
            Assert.IsTrue(bottles.All(b => b.IsHome && b.IsShown), "every bottle starts on its riser");
            Assert.GreaterOrEqual(TableTop().bounds.size.x, 3.4f, "the table is long enough for four slots");
            for (var i = 1; i < bottles.Length; i++)
                Assert.Greater(bottles[i].transform.position.x - bottles[i - 1].transform.position.x, 0.8f, "slots are spaced apart");

            foreach (var empty in bottles.Skip(1))
            {
                var parts = empty.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToArray();
                CollectionAssert.DoesNotContain(parts, "Liquid", $"{empty.Profile.displayName}: no liquid");
                CollectionAssert.DoesNotContain(parts, "Label", $"{empty.Profile.displayName}: no label");
                CollectionAssert.Contains(parts, "GlassBody", $"{empty.Profile.displayName}: the Mojave glass shape");
                Assert.IsTrue(empty.Profile.HasWorld, $"{empty.Profile.displayName} has a starter world");
                Assert.AreEqual(0, empty.Profile.ingredients.Length, "no ingredients on the table yet");
            }

            var worlds = bottles.Select(b => b.Profile.worldScenePath).ToArray();
            Assert.AreEqual(4, worlds.Distinct().Count(), "each perfume has a world scene of its own");
            CollectionAssert.DoesNotContain(worlds, TemplateWorld, "nobody edits the template itself");

            var cards = Object.FindObjectsByType<SpecCardView>(FindObjectsSortMode.None);
            Assert.AreEqual(4, cards.Length, "a spec card per slot");
            var emptyCard = cards.First(c => c.Profile.displayName == "Perfume 2");
            StringAssert.Contains("PERFUME 2", string.Join("\n", emptyCard.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text)));
            yield return null;
        }

        [UnityTest]
        public IEnumerator EmptySlot_EntersItsOwnStarterWorld_AndTonesWork()
        {
            yield return LoadCore();
            yield return StartVisit(1);
            Assert.AreEqual("Perfume 2", m_Bottle.Profile.displayName, "code 1 is slot 2 until its owner renames it");
            yield return HoldAndEnter();
            Assert.AreEqual(m_Bottle.Profile.worldScenePath, m_Worlds.LoadedWorld.path, "its own world, not the template or Mojave's");
            Assert.IsNotNull(m_Worlds.Rig, "starter world has a WorldRig");
            Assert.IsTrue(m_Menu.TonesShown);

            var sun = m_Worlds.Rig.Sun;
            yield return Wait(3f);
            var topIntensity = sun.intensity;
            m_Menu.ToneButton(2).onClick.Invoke();
            yield return Wait(3f);
            Assert.AreEqual(2, m_Session.Layer);
            Assert.AreNotEqual(topIntensity, sun.intensity, "the base tone changes the light");

            m_Manager.SelectExit((IXRSelectInteractor)m_HandA, Grab(m_Bottle));
            m_Manager.SelectEnter((IXRSelectInteractor)m_Session.WorldReturn, Grab(m_Bottle));
            yield return null;
            Assert.AreEqual(PerfumeWorldManager.State.InWorld, m_Worlds.Current, "resting the bottle keeps the world");
            m_Menu.LeaveButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.Entrance, m_Worlds.ExitSeconds + 6f, "back in the boutique");
            yield return WaitFor(() => m_Bottle.IsHome, 3f, "back on its own riser");
            Assert.IsTrue(BottleNamed("Mojave Ghost").IsShown && BottleNamed("Mojave Ghost").IsHome, "Mojave Ghost back on show");
        }

        [UnityTest]
        public IEnumerator Prompt_NamesTheHeldPerfume()
        {
            yield return LoadCore();
            yield return StartVisit(4);
            yield return Hold();
            yield return WaitFor(() => m_Menu.PromptShown, 1f, "prompt");
            var text = string.Join("\n", m_Menu.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text));
            StringAssert.Contains("PERFUME 3", text);
        }
    }
}
