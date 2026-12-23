using NUnit.Framework;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>Phase 6.1: the aim card steps aside when it would cover the strip, and never jumps from side to side.</summary>
    public class CardClearanceTests
    {
        static readonly Vector2 HalfSize = new Vector2(0.08f, 0.028f);
        static readonly Vector3 Head = new Vector3(0f, 1.6f, 0f);
        static readonly Pose Board = IngredientCard.Place(new Vector3(0f, 1.1f, 0.5f), Head, 0.14f, 0.03f);

        /// <summary>The point behind the board that the eyes see at this place on it.</summary>
        static Vector3 Behind(float x, float y) => Head + (Board.position + Board.right * x + Board.up * y - Head) * 1.3f;

        /// <summary>The move for an upright strip seen <paramref name="x"/> beside and <paramref name="y"/> above the board's middle.</summary>
        static float Move(float x, float y, ref int side) => CardClearance.Sideways(Board, HalfSize, Head, Behind(x, y - 0.04f), Behind(x, y + 0.04f), ref side);

        static float Move(float x, float y)
        {
            var side = 0;
            return Move(x, y, ref side);
        }

        [Test]
        public void StraightBehind_GoesLeft_UntilTheStripIsFreeByTwoCentimetres()
        {
            Assert.AreEqual(-0.105f, Move(0f, 0f), 0.0005f, "half the board, the margin and half the strip");
            Assert.AreEqual(-0.1f, Move(0.005f, 0f), 0.0005f);
            Assert.AreEqual(-0.11f, Move(-0.005f, 0f), 0.0005f, "still straight behind");
        }

        [Test]
        public void GoesToTheSideAwayFromTheStrip_NoFurtherThanNeeded()
        {
            Assert.AreEqual(-0.055f, Move(0.05f, 0f), 0.0005f, "strip on the right: left");
            Assert.AreEqual(0.055f, Move(-0.05f, 0f), 0.0005f, "strip on the left: right");
        }

        [Test]
        public void NothingToCover_StaysAboveTheBottle()
        {
            Assert.AreEqual(0f, Move(0.12f, 0f), "beside it");
            Assert.AreEqual(0f, Move(-0.12f, 0f), "beside it");
            Assert.AreEqual(0f, Move(0f, 0.1f), "above it");
            Assert.AreEqual(0f, Move(0f, -0.1f), "below it");
        }

        [Test]
        public void AShakingHand_NeverMakesItJump()
        {
            var side = 0;
            Move(0f, 0f, ref side);
            for (var i = 0; i < 40; i++)
                Assert.Less(Move(i % 2 == 0 ? 0.025f : -0.025f, 0f, ref side), -0.07f, "stays on the left");
            Assert.Greater(Move(-0.05f, 0f, ref side), 0f, "well past the middle it changes sides");
            for (var i = 0; i < 40; i++)
                Assert.Greater(Move(i % 2 == 0 ? 0.025f : -0.025f, 0f, ref side), 0.07f, "and stays there");

            // The strip's lower end just inside the margin above the board, then just outside it.
            side = 0;
            Move(0f, 0.086f, ref side);
            Assert.AreEqual(-1, side);
            for (var i = 0; i < 40; i++)
                Assert.Less(Move(0f, i % 2 == 0 ? 0.09f : 0.086f, ref side), -0.1f, "a strip at the edge of the margin");
            Assert.AreEqual(0f, Move(0f, 0.12f, ref side), "clear of it: back above the bottle");
        }

        [Test]
        public void NoWayOutOfTheView_AndNothingBehindTheHead()
        {
            var side = 0;
            var near = Head + (Board.position - Head).normalized * 0.12f;
            var move = CardClearance.Sideways(Board, HalfSize, Head, near - Vector3.right * 0.06f, near + Vector3.right * 0.06f, ref side);
            Assert.AreEqual(CardClearance.MaxShift, Mathf.Abs(move), 0.0001f, "a strip across the face");

            Assert.AreEqual(0f, CardClearance.Sideways(Board, HalfSize, Head, Head - Vector3.forward, Head - Vector3.forward * 1.1f, ref side));
            Assert.AreEqual(0, side);
        }

        /// <summary>The strip on its stone, the bottle in front of it: where the board ends up, for every eye height and distance.</summary>
        [Test]
        public void AtTheStone_TheBoardLeavesTheStripFree_AndStaysInView([Values(1.45f, 1.6f, 1.8f)] float eyes, [Values(0.1f, 0.14f, 0.2f)] float distance, [Values(-20f, 0f, 20f)] float turn)
        {
            var strip = new Vector3(0.3f, 1f, 0.66f);
            var a = strip - Vector3.up * 0.06f;
            var b = strip + Vector3.up * 0.06f;
            var head = new Vector3(0f, eyes, 0f);
            var ahead = Quaternion.AngleAxis(turn, Vector3.up) * new Vector3(strip.x, 0f, strip.z).normalized;
            // The nozzle sits 7.2 cm above the bottle's base and 9 mm in front of its middle.
            var bottle = strip - ahead * (distance + 0.009f) - Vector3.up * 0.072f;
            var board = IngredientCard.Place(bottle + Vector3.up * 0.06f, head, 0.14f, 0.03f);
            var side = 0;
            board.position += board.right * CardClearance.Sideways(board, HalfSize, head, a, b, ref side);

            var again = 0;
            Assert.AreEqual(0f, CardClearance.Sideways(board, HalfSize - Vector2.one * 0.001f, head, a, b, ref again), "nothing left to clear");
            foreach (var x in new[] { -HalfSize.x, HalfSize.x })
                foreach (var y in new[] { -HalfSize.y, HalfSize.y })
                    Assert.Less(Vector3.Angle(board.position + board.right * x + board.up * y - head, strip - head), 30f, "a corner of the board in view");
        }
    }
}
