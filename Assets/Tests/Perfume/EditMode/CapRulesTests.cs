using NUnit.Framework;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>
    /// The detachable cap's rules (<see cref="CapRules"/>): a released cap snaps back only when it is near AND upright
    /// on its seat, otherwise it stays loose; let go at or above the bottle it slides off beside it; a loose cap that fell
    /// off counts as lost and floats back, one that lies safely never does, however far the bottle is.
    /// Values as built: snap 2 cm and 25 degrees, slide within 5 cm of the nozzle or 15 cm above it, fall 0.4 m below the
    /// bottle's surface, far 1.5 m (only without a surface).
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

        // ------------------------------------------------------------------ let go at the bottle: it slides off

        const float k_Radius = 0.0315f, k_Near = 0.05f, k_Above = 0.15f;
        static readonly Bounds s_Glass = new Bounds(new Vector3(0f, 0.03f, 0f), new Vector3(0.06f, 0.06f, 0.06f));
        static readonly Vector3 s_Nozzle = new Vector3(0f, 0.076f, 0f);

        static bool InTheWay(float x, float y, float z) => CapRules.InTheWay(new Vector3(x, y, z), k_Radius, s_Nozzle, s_Glass, k_Near, k_Above);

        [Test]
        public void InTheWay_AtTheNozzle_AndAboveOrInTheGlass()
        {
            Assert.IsTrue(InTheWay(0f, 0.08f, 0f), "at the nozzle");
            Assert.IsTrue(InTheWay(0.04f, 0.09f, 0f), "4 cm beside it");
            Assert.IsTrue(InTheWay(0.05f, 0.2f, 0.05f), "12 cm above, over the edge of the glass");
            Assert.IsTrue(InTheWay(0.02f, 0.03f, 0f), "in the glass");
        }

        [Test]
        public void NotInTheWay_BesideTheBottle_OrWellAboveIt()
        {
            Assert.IsFalse(InTheWay(0.07f, 0.03f, 0f), "clear beside the glass");
            Assert.IsFalse(InTheWay(0f, 0.25f, 0f), "17 cm above the nozzle");
            Assert.IsFalse(InTheWay(0f, -0.05f, 0f), "below the bottle");
            Assert.IsFalse(InTheWay(-0.3f, 0.1f, 0f), "a hand's width away");
        }

        [Test]
        public void SlideDirection_ItsOwnSide_ElseWhereItLeans_ElseTheGivenSide()
        {
            var leaning = Quaternion.Euler(60f, 0f, 0f) * Vector3.up;
            Assert.Less(Vector3.Distance(Vector3.right, CapRules.SlideDirection(new Vector3(0.01f, 0.05f, 0f), leaning, Vector3.left)), 1e-4f, "it is on the right already");
            Assert.Less(Vector3.Distance(Vector3.forward, CapRules.SlideDirection(Vector3.up * 0.05f, leaning, Vector3.left)), 1e-4f, "it leans forward");
            Assert.Less(Vector3.Distance(Vector3.left, CapRules.SlideDirection(Vector3.up * 0.05f, Vector3.up, Vector3.left)), 1e-4f, "right above and upright");
            Assert.AreEqual(1f, CapRules.SlideDirection(Vector3.zero, Vector3.up, Vector3.up).magnitude, 1e-4f, "always a level direction");
        }

        [Test]
        public void Slide_FirstClearOfTheNozzle_ThenClearOfTheGlass([Values(0f, 30f, 45f, 200f)] float yaw)
        {
            var direction = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var from = new Vector3(0.005f, 0.075f, -0.004f);
            CapRules.SlidePath(from, k_Radius, s_Nozzle, s_Glass, direction, out var lift, out var across);
            Vector3 At(float share) => CapRules.SlideAt(from, direction, lift, across, share);
            Assert.AreEqual(from, At(0f));
            for (var share = 0f; share <= 1f; share += 0.05f)
            {
                var p = At(share);
                var overIt = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(from.x, from.z)) < 1e-5f;
                Assert.IsTrue(overIt || p.y >= s_Nozzle.y + k_Radius - 1e-4f, $"at {share:0.00} it goes sideways through the nozzle");
            }

            var end = At(1f);
            Assert.IsTrue(Mathf.Abs(end.x) >= 0.03f + k_Radius || Mathf.Abs(end.z) >= 0.03f + k_Radius, $"it ends over the glass, at {end}");
            Assert.Less(new Vector2(end.x, end.z).magnitude, 0.11f, "no farther than needed");
        }

        [Test]
        public void Slide_FromBesideTheGlass_GoesStraightOut()
        {
            CapRules.SlidePath(new Vector3(0.04f, 0.03f, 0f), k_Radius, s_Nozzle, s_Glass, Vector3.right, out var lift, out var across);
            Assert.AreEqual(0f, lift, "nothing to lift over");
            Assert.AreEqual(0.03f + k_Radius + 0.005f - 0.04f, across, 1e-4f);
        }
    }
}
