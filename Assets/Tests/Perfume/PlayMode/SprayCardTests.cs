using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Minimal spray fix (2026-12-21), in the Mojave world with the bottle in hand A: a strip at the bottle's aim point
    /// is hit, one in the mist's path far beyond is not; the spray card shows while the strip is in hand B, hides on the
    /// spray and on letting go, and shows again when both are taken again.
    /// </summary>
    public class SprayCardTests : PerfumeRoomFixture
    {
        TestPaper m_Paper;
        SprayHintCard m_Card;

        XRGrabInteractable PaperGrab() => m_Paper.GetComponent<XRGrabInteractable>();

        [UnitySetUp]
        public IEnumerator EnterTheWorld()
        {
            yield return HoldAndEnter();
            m_Paper = Object.FindFirstObjectByType<TestPaper>();
            m_Card = Object.FindFirstObjectByType<SprayHintCard>();
            Assert.IsNotNull(m_Paper);
            Assert.IsNotNull(m_Card, "the world has the spray card");
        }

        IEnumerator TakePaper()
        {
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, PaperGrab());
            yield return Wait(0.3f);
        }

        IEnumerator PaperAt(Vector3 at)
        {
            m_HandB.transform.position += at - m_Paper.transform.position;
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Strip_AtTheAimPoint_IsHit_FarAlongTheMist_IsNot()
        {
            yield return TakePaper();
            var nozzle = m_Bottle.GetComponentInChildren<ParticleSystem>().transform;
            yield return PaperAt(nozzle.position + nozzle.forward * 0.32f);
            Assert.IsTrue(m_Bottle.Spray());
            yield return null;
            Assert.IsFalse(m_Paper.IsSprayed, "far beyond the aim point");

            yield return Wait(0.7f);
            yield return PaperAt(m_Bottle.StripAim.position);
            Assert.IsTrue(m_Bottle.Spray());
            yield return null;
            Assert.IsTrue(m_Paper.IsSprayed, "at the aim point");
        }

        [UnityTest]
        public IEnumerator Card_ShowsWithBothHeld_HidesOnSprayAndLettingGo()
        {
            yield return null;
            Assert.IsFalse(m_Card.Showing, "only the bottle in hand");

            yield return TakePaper();
            yield return Wait(0.3f);
            Assert.IsTrue(m_Card.Showing, "bottle in one hand, strip in the other");
            Assert.Greater(m_Card.Alpha, 0.9f);
            Assert.AreEqual("Press the top with your thumb to spray on the strip.", m_Card.Text);
            var toCard = m_Card.transform.position - m_Bottle.transform.position;
            Assert.Greater(toCard.y, 0.1f, "above the bottle");
            Assert.Less(new Vector2(toCard.x, toCard.z).magnitude, 0.1f, "beside it");

            yield return PaperAt(m_Bottle.StripAim.position);
            Assert.IsTrue(m_Bottle.Spray());
            yield return null;
            Assert.IsFalse(m_Card.Showing, "hidden after the spray");
            yield return Wait(0.5f);
            Assert.IsFalse(m_Card.Showing, "and stays hidden while both are still held");
            Assert.IsFalse(m_Card.GetComponent<Canvas>().enabled, "not drawn");

            yield return Let(m_HandB, PaperGrab());
            yield return null;
            Assert.IsFalse(m_Card.Showing, "strip let go");
            yield return TakePaper();
            yield return null;
            Assert.IsTrue(m_Card.Showing, "taken again: shows again");

            yield return Let(m_HandA, Grab(m_Bottle));
            yield return null;
            Assert.IsFalse(m_Card.Showing, "bottle let go");
        }
    }
}
