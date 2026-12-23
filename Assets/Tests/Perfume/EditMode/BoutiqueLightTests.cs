using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>Phase 6.6: table, coasters and label plates were lit past white, so their edges disappeared into each other.</summary>
    public class BoutiqueLightTests
    {
        Renderer[] m_Room;

        [OneTimeSetUp]
        public void OpenShowroom() => m_Room = EditorSceneManager.OpenScene(Showroom.ScenePath, OpenSceneMode.Single).GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Renderer>(true)).ToArray();

        /// <summary>The light on a level surface at <paramref name="at"/> times the surface's colour, as Perfume/Dissolve Lit adds it up; on the screen, 1 is white.</summary>
        static Color Seen(Renderer surface, Vector3 at)
        {
            var light = RenderSettings.ambientLight.linear;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                var to = l.type == LightType.Directional ? -l.transform.forward : l.transform.position - at;
                var fade = l.type == LightType.Directional ? 1f : Mathf.Pow(Mathf.Clamp01(1f - Mathf.Pow(to.magnitude / l.range, 4f)), 2f) / to.sqrMagnitude;
                light += l.color.linear * (l.intensity * fade * Mathf.Max(0f, to.normalized.y));
            }

            return (light * surface.sharedMaterial.GetColor("_BaseColor").linear).gamma;
        }

        Color Top(string start)
        {
            var surface = m_Room.First(r => r.name.StartsWith(start));
            return Seen(surface, new Vector3(surface.bounds.center.x, surface.bounds.max.y, surface.bounds.center.z));
        }

        [Test]
        public void TableCoastersAndPlates_StayBelowWhite_AndDifferFromEachOther()
        {
            Color table = Top("Top"), coaster = Top("Coaster "), plate = Top("Label ");
            foreach (var (name, seen) in new[] { ("table", table), ("coaster", coaster), ("label plate", plate) })
            {
                Assert.Less(seen.maxColorComponent, 0.93f, $"{name}: {seen}");
                Assert.Greater(seen.g, 0.6f, $"{name} is still light: {seen}");
                Assert.Less(seen.r - seen.b, 0.12f, $"{name} has no yellow cast: {seen}");
            }

            Assert.Greater(Mathf.Abs(table.g - coaster.g), 0.05f, "a coaster stands out from the table");
            Assert.Greater(Mathf.Abs(table.g - plate.g), 0.04f, "a label plate stands out from the table");
        }
    }
}
