using NUnit.Framework;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>
    /// The detachable cap's rules (<see cref="CapRules"/>): a released cap snaps back only when it is near AND upright
    /// on its seat, otherwise it stays loose; a loose cap that fell off counts as lost and floats back, one that lies
    /// safely never does, however far the bottle is.
    /// Values as built: snap 2 cm and 25 degrees, fall 0.4 m below the bottle's surface, far 1.5 m (only without a surface).
    /// </summary>
    public class CapRulesTests
    {
        const float k_Snap = 0.02f, k_Angle = 25f, k_Fall = 0.4f, k_Far = 1.5f;
        static readonly Vector3 s_Seat = new Vector3(0.1f, 1.0f, 0.3f);
        static readonly Quaternion s_SeatRot = Quaternion.Euler(0f, 180f, 0f);

        static bool Snaps(Vector3 offset, Quaternion turn) =>
            CapRules.CanSnap(s_Seat + offset, s_SeatRot * turn, s_Seat, s_SeatRot, k_Snap, k_Angle);

        // ------------------------------------------------------------------ release: no snap-back

        [Test]
        public void Release_AwayFromTheSeat_DoesNotSnapBack()
        {
            Assert.IsFalse(Snaps(new Vector3(0.05f, 0f, 0f), Quaternion.identity), "5 cm beside the seat");
            Assert.IsFalse(Snaps(new Vector3(-0.3f, 0.1f, 0f), Quaternion.identity), "a hand's width away");
            Assert.IsFalse(Snaps(Vector3.up * 0.021f, Quaternion.identity), "just past 2 cm");
        }

        [Test]
        public void Release_OnTheSeatAndUpright_Snaps()
        {
            Assert.IsTrue(Snaps(Vector3.zero, Quaternion.identity));
            Assert.IsTrue(Snaps(Vector3.up * 0.015f, Quaternion.identity), "1.5 cm above the seat");
        }

        // ------------------------------------------------------------------ reattach: distance AND alignment

        [Test]
        public void Reattach_NeedsAlignment_NotJustDistance()
        {
            Assert.IsFalse(Snaps(Vector3.up * 0.01f, Quaternion.Euler(40f, 0f, 0f)), "near but tipped 40 degrees");
            Assert.IsFalse(Snaps(Vector3.zero, Quaternion.Euler(0f, 0f, 180f)), "on the seat but upside down");
            Assert.IsTrue(Snaps(Vector3.up * 0.01f, Quaternion.Euler(20f, 0f, 0f)), "tipped 20 degrees is close enough");
        }

        [Test]
        public void Reattach_NeedsDistance_NotJustAlignment()
        {
            Assert.IsFalse(Snaps(new Vector3(0f, 0.1f, 0f), Quaternion.identity), "upright but 10 cm above");
        }

        [Test]
        public void Reattach_IgnoresTurningAboutTheCapsOwnAxis()
        {
            Assert.IsTrue(Snaps(Vector3.zero, Quaternion.Euler(0f, 137f, 0f)), "the cap is round");
        }

        // ------------------------------------------------------------------ fall-off safety return

        const float k_Surface = 0.9f;

        static bool Lost(Vector3 cap, float surface = k_Surface) => CapRules.IsLost(cap, s_Seat, surface, k_Fall, k_Far);

        [Test]
        public void FallOff_BelowTheSurface_IsLost()
        {
            Assert.IsTrue(Lost(new Vector3(0.4f, 0.0f, 0.3f)), "on the floor below the table");
            Assert.IsTrue(Lost(new Vector3(0.1f, 0.49f, 0.3f)), "just past 0.4 m below the surface");
        }

        [Test]
        public void OnTheTable_IsNotLost()
        {
            Assert.IsFalse(Lost(new Vector3(0.4f, k_Surface + 0.01f, 0.3f)), "lying on the table");
            Assert.IsFalse(Lost(new Vector3(0.4f, k_Surface - 0.3f, 0.3f)), "a little lower (a step, the rock's foot)");
        }

        [Test]
        public void FarFromTheBottle_ButOnASurface_IsNotLost()
        {
            Assert.IsFalse(Lost(s_Seat + new Vector3(1.6f, 0f, 0f)), "1.6 m away at the same height");
            Assert.IsFalse(Lost(s_Seat + new Vector3(4f, 0f, 0f)), "4 m away");
            Assert.IsTrue(Lost(s_Seat + new Vector3(4f, -0.6f, 0f)), "far away and fallen");
        }

        [Test]
        public void WithoutASurface_OnlyTheDistanceCounts()
        {
            Assert.IsFalse(Lost(s_Seat + Vector3.down * 1f, float.NaN), "1 m down, no surface known");
            Assert.IsTrue(Lost(s_Seat + Vector3.down * 2f, float.NaN), "2 m down is past the distance limit");
        }
    }
}
