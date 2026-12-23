using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>Phase 6.3: an ingredient takes its baked shadow with it when it is lifted from the tray, and brings it back.</summary>
    public class TrayShadeTests : PerfumeRoomFixture
    {
        static Color32[] Light(MeshFilter tray) => tray.sharedMesh.colors32;

        [UnityTest]
        public IEnumerator TheShadowLeavesWithTheItem_AndComesBack([Values(0, 1, 2)] int tone, [Values] HandSide side)
        {
            OnRigHand(side, m_HandB);
            yield return HoldAndEnter();
            yield return Let(m_HandA, Grab(m_Bottle));
            m_Session.ChooseLayer(tone);
            yield return Wait(0.5f);
            var tray = m_Worlds.Rig.SpawnGroup(tone).Find("Still Life").GetComponent<MeshFilter>();
            Assert.IsTrue(tray.sharedMesh.isReadable, "in the headset the app can only read the light of a readable mesh");
            var before = Light(tray);

            foreach (var item in Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).Where(i => i.CanTake && i.Layer == tone))
            {
                m_HandB.transform.position = item.Centre;
                m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, item.GetComponent<XRGrabInteractable>());
                m_HandB.transform.position += Vector3.up * 0.25f;
                yield return Wait(0.6f);
                var lifted = Light(tray);
                var brighter = before.Zip(lifted, (a, b) => b[tone] - a[tone]).ToArray();
                Assert.Greater(brighter.Max(), 60, $"{item.name}: its shadow is gone");
                Assert.GreaterOrEqual(brighter.Min(), 0, $"{item.name}: nothing gets darker");

                yield return Let(m_HandB, item.GetComponent<XRGrabInteractable>());
                m_HandB.transform.position = new Vector3(0f, 3f, 3f);
                yield return WaitFor(() => item.IsHome, 4f, $"{item.name} floats home");
                yield return null;
                CollectionAssert.AreEqual(before, Light(tray), $"{item.name}: the shadow is as it was");
            }
        }
    }
}
