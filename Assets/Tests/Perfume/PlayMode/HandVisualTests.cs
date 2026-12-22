using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

namespace Perfume.Tests
{
    /// <summary>
    /// The real tracked hands of Core, switched on without a headset. The other tests use stand-in hands, so an error of
    /// the hands themselves would not show there (any logged exception fails the test).
    /// </summary>
    public class HandVisualTests : PerfumeRoomFixture
    {
        protected override int WorldCode => 0;

        /// <summary>Switches a hand on down to its meshes, as the platform's hand visual is at runtime; nothing else in it.</summary>
        static SkinnedMeshRenderer[] Show(GameObject hand)
        {
            var skins = hand.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var skin in skins)
            {
                for (var t = skin.transform; t != hand.transform.parent; t = t.parent)
                    t.gameObject.SetActive(true);
            }

            return skins;
        }

        [UnityTest]
        public IEnumerator BothHandsOn_LogNoErrors_AndStillFadeWhileHolding()
        {
            var modality = Object.FindFirstObjectByType<XRInputModalityManager>(FindObjectsInactive.Include);
            modality.enabled = false;
            var hands = new[] { modality.leftHand, modality.rightHand };
            var skins = hands.SelectMany(Show).ToArray();
            Assert.IsNotEmpty(skins, "no hand meshes");
            yield return new WaitForSeconds(0.5f);

            foreach (var hand in hands)
                hand.GetComponent<TrackedHand>().SetHolding(true);
            yield return new WaitForSeconds(0.4f);
            foreach (var hand in hands)
            {
                var tracked = hand.GetComponent<TrackedHand>();
                Assert.Less(tracked.Opacity, 0.5f, $"'{hand.name}' does not fade");
                foreach (var skin in hand.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var block = new MaterialPropertyBlock();
                    skin.GetPropertyBlock(block);
                    Assert.AreEqual(tracked.Opacity, block.GetFloat("_Alpha"), 1e-4f, $"'{skin.name}' does not show the fade");
                }
            }
        }
    }
}
