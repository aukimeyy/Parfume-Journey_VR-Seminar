using NUnit.Framework;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>
    /// Phase 6.1 and 6.3: a card finds a free place beside or above the strip, the bottle and everything else near, as
    /// close as possible to where it wants to be, and never jumps from side to side.
    /// </summary>
    public class CardClearanceTests
    {
        static readonly Vector2 HalfSize = new Vector2(0.1f, 0.03f);
        static readonly Vector3 Head = new Vector3(0f, 1.6f, 0f);
        static readonly Pose Board = WorldCard.Place(new Vector3(0f, 1.1f, 0.5f), Head, 0.14f, 0.03f);

        /// <summary>The point behind the board that the eyes see at this place on it.</summary>
        static Vector3 Behind(float x, float y, float depth = 1.3f) => Head + (Board.position + Board.right * x + Board.up * y - Head) * depth;

        /// <summary>A flat box behind the board that the eyes see round (x, y) of it, this wide and high there.</summary>
        static void Add(CardClearance clearance, int slot, float x, float y, float width, float height, float price = CardClearance.Never, float depth = 1.3f) =>
            clearance.Add(slot, Matrix4x4.TRS(Behind(x, y, depth), Board.rotation, Vector3.one * depth), new Bounds(Vector3.zero, new Vector3(width, height, 0f)), price);

        /// <summary>The move for an upright strip (1 x 8 cm as seen on the board).</summary>
        static Vector2 Move(CardClearance clearance, float x, float y)
        {
            clearance.Begin(Board, HalfSize, Head);
            Add(clearance, 0, x, y, 0.01f, 0.08f);
            return clearance.Solve();
        }

        static Vector2 Move(float x, float y) => Move(new CardClearance(3), x, y);

        [Test]
        public void GoesUp_OverSomethingThatEndsLowOnTheBoard()
        {
            Assert.AreEqual(0.01f, Move(0f, -0.08f).y, 0.0005f, "it ends 1 cm below the board: 1 cm more room");
            Assert.AreEqual(0f, Move(0f, -0.08f).x, 0.0005f);
        }

        [Test]
        public void GoesToTheSideAwayFromTheStrip_NoFurtherThanNeeded()
        {
            Assert.AreEqual(-0.055f, Move(0.07f, 0f).x, 0.0005f, "strip on the right: left");
            Assert.AreEqual(0.055f, Move(-0.07f, 0f).x, 0.0005f, "strip on the left: right");
        }

        [Test]
        public void NothingToCover_StaysWhereItIs()
        {
            foreach (var (x, y) in new[] { (0.13f, 0f), (-0.13f, 0f), (0f, 0.095f), (0f, -0.095f) })
                Assert.AreEqual(Vector2.zero, Move(x, y), $"{x} {y}");
        }

        [Test]
        public void AShakingHand_NeverMakesItJump()
        {
            var clearance = new CardClearance(1);
            Move(clearance, 0.02f, 0.02f);
            var before = Move(clearance, 0.02f, 0.02f);
            Assert.Less(before.x, -0.09f, "left of it");
            for (var i = 0; i < 40; i++)
                Assert.Less(Move(clearance, i % 2 == 0 ? 0.025f : -0.025f, 0.02f).x, -0.05f, "stays on the left");
            Assert.Greater(Move(clearance, -0.06f, 0.02f).x, 0f, "well past the middle it changes sides");
            for (var i = 0; i < 40; i++)
                Assert.Greater(Move(clearance, i % 2 == 0 ? 0.025f : -0.025f, 0.02f).x, 0.05f, "and stays there");

            // The strip's lower end just inside the margin above the board, then just outside it.
            clearance.Forget();
            Move(clearance, 0f, 0.088f);
            for (var i = 0; i < 40; i++)
                Assert.Less(Move(clearance, 0f, i % 2 == 0 ? 0.092f : 0.088f).x, -0.1f, "a strip at the edge of the margin");
            Assert.AreEqual(Vector2.zero, Move(clearance, 0f, 0.13f), "clear of it: back in its place");
        }

        [Test]
        public void BetweenTwoThings_ItFindsThePlaceThatIsFreeOfBoth()
        {
            var clearance = new CardClearance(2);
            clearance.Begin(Board, HalfSize, Head);
            Add(clearance, 0, 0.05f, 0f, 0.01f, 0.4f);
            Add(clearance, 1, -0.15f, 0f, 0.05f, 0.4f);
            var move = clearance.Solve();
            Assert.AreEqual(0.175f, move.x, 0.0005f, "right of the first: left of it the second is in the way");
        }

        [Test]
        public void TheTray_IsLeftFreeOnlyWhenThatIsNear()
        {
            var clearance = new CardClearance(1);
            clearance.Begin(Board, HalfSize, Head);
            Add(clearance, 0, 0.18f, 0f, 0.1f, 0.4f, price: 0.05f);
            Assert.AreEqual(0f, clearance.Solve().x, "already free");
            clearance.Forget();
            clearance.Begin(Board, HalfSize, Head);
            Add(clearance, 0, 0.14f, 0f, 0.1f, 0.4f, price: 0.05f);
            Assert.AreEqual(-0.03f, clearance.Solve().x, 0.0005f, "3 cm away");
            clearance.Forget();
            clearance.Begin(Board, HalfSize, Head);
            Add(clearance, 0, 0f, 0f, 0.3f, 0.4f, price: 0.05f);
            Assert.AreEqual(Vector2.zero, clearance.Solve(), "too far to go for the tray");
        }

        /// <summary>The strip held upright right in front of the face, as when smelling it.</summary>
        [Test]
        public void AtTheFace_TheBoardStillLeavesTheStripFree([Values(0.03f, 0.05f, 0.08f, 0.15f)] float distance, [Values(-0.02f, 0f, 0.02f)] float aside)
        {
            var clearance = new CardClearance(1);
            var strip = Matrix4x4.TRS(Head + new Vector3(aside, -0.06f, distance), Quaternion.identity, Vector3.one);
            clearance.Begin(Board, HalfSize, Head);
            clearance.Add(0, strip, new Bounds(Vector3.zero, new Vector3(0.01f, 0.12f, 0.0015f)), CardClearance.Never);
            var move = clearance.Solve();
            Assert.LessOrEqual(Mathf.Abs(move.x), CardClearance.MaxSide);

            var moved = Board;
            moved.position += Board.right * move.x + Board.up * move.y;
            clearance.Forget();
            clearance.Begin(moved, HalfSize - Vector2.one * 0.001f, Head);
            clearance.Add(0, strip, new Bounds(Vector3.zero, new Vector3(0.01f, 0.12f, 0.0015f)), CardClearance.Never);
            Assert.AreEqual(0f, clearance.Solve().magnitude, 1e-5f, "nothing left to clear");
        }

        [Test]
        public void BehindTheHead_NothingIsInTheWay()
        {
            var clearance = new CardClearance(1);
            clearance.Begin(Board, HalfSize, Head);
            clearance.Add(0, Matrix4x4.Translate(Head - Vector3.forward), new Bounds(Vector3.zero, Vector3.one * 0.1f), CardClearance.Never);
            Assert.AreEqual(Vector2.zero, clearance.Solve());
        }

        [TestCase(1, 5f, 0, 9f, true, TestName = "Turn_AnIngredient_GoesBeforeAHint")]
        [TestCase(0, 9f, 1, 5f, false, TestName = "Turn_AHint_WaitsForAnIngredient")]
        [TestCase(1, 9f, 1, 5f, true, TestName = "Turn_TheLastPickedUp_GoesFirst")]
        [TestCase(1, 5f, 1, 9f, false, TestName = "Turn_TheEarlierOne_Waits")]
        public void WhoGoesFirst(int rank, float since, int otherRank, float otherSince, bool expected) =>
            Assert.AreEqual(expected, WorldCard.GoesFirst(rank, since, otherRank, otherSince));
    }
}
