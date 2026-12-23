using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Perfume.Tests
{
    /// <summary>The floor and wall around the start panel: there while an ID is typed, gone before the boutique shows.</summary>
    public class StartRoomTests : PerfumeRoomFixture
    {
        protected override int WorldCode => 0;

        [UnityTest]
        public IEnumerator TheStartPanelStandsInARoom_WhichIsGoneBeforeTheBoutiqueShows()
        {
            var room = Object.FindFirstObjectByType<StartRoom>();
            Assert.IsNotNull(room, "Core has a start room");
            Assert.IsTrue(room.Shown, "it is there at the start panel");
            Assert.IsNull(RenderSettings.skybox, "Core still holds no sky of its own");
            var dissolve = Shader.PropertyToID("_PerfumeDissolve");
            var shownUntil = 0f;
            Assert.IsTrue(m_Visit.Begin("T01", 2, out var message), message);
            yield return WaitFor(() =>
            {
                if (room.Shown)
                    shownUntil = Time.time;
                // x: how far the boutique is dissolved; below 1 it begins to show.
                Assert.IsTrue(!room.Shown || Shader.GetGlobalVector(dissolve).x > 0.52f, "the start room is still there behind the boutique");
                return m_Worlds.Current == PerfumeWorldManager.State.Entrance;
            }, 20f, "the showroom");
            Assert.Greater(shownUntil, 0f, "it faded, it did not vanish at once");
            Assert.IsFalse(room.Shown);
        }
    }
}
