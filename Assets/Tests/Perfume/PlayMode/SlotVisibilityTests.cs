using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace Perfume.Tests
{
    /// <summary>Phase 4 F: a bottle slot shows only when its world is in the build, so no placeholder reaches a participant.</summary>
    public class SlotVisibilityTests : PerfumeRoomFixture
    {
        protected override int WorldCode => 0;

        static Showroom Room() => Object.FindFirstObjectByType<Showroom>();

        [UnityTest]
        public IEnumerator OnlyBuiltWorlds_HaveASlot()
        {
            foreach (var world in m_Visit.Registry.worlds)
                world.inBuild = world.code == 2;
            yield return StartVisit(2);

            var room = Room();
            Assert.AreEqual(4, room.Slots.Length, "four slots are built into the room");
            Assert.AreEqual(1, room.Slots.Count(s => s.IsShown), "only Mojave Ghost's slot shows");
            Assert.AreEqual("Mojave Ghost", room.Slots.Single(s => s.IsShown).Profile.displayName);
            Assert.AreEqual(1, room.Bottles.Length, "the session sees only the shown bottle");
            Assert.AreEqual(1, Bottles().Length, "no hidden bottle is active");
            var texts = Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Select(t => t.text).ToArray();
            Assert.IsFalse(texts.Any(t => t.Contains("Empty slot") || t.Contains("YOUR NAME")), "no placeholder card is visible");
            Assert.AreSame(room.Bottles[0], m_Session.Assigned);
            Assert.AreEqual(-0.14f, m_Session.Assigned.transform.position.x, 0.01f, "the lone bottle stands in the middle of the table");
        }

        [UnityTest]
        public IEnumerator EveryBuiltWorld_KeepsItsSlot()
        {
            yield return StartVisit(2);
            Assert.AreEqual(4, Room().Slots.Count(s => s.IsShown), "all four worlds ticked: four slots");
            Assert.AreEqual(4, Room().Bottles.Length);
        }
    }
}
