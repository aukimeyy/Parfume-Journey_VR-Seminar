using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// Keeps a card from covering the test strip (Phase 6.1): seen from the eyes, board and strip never overlap, with a
    /// margin of 2 cm. The board only moves sideways, in its own plane, to the side away from the strip.
    /// </summary>
    public static class CardClearance
    {
        /// <summary>The free space between board and strip, in metres in the board's plane.</summary>
        public const float Margin = 0.02f;

        /// <summary>The furthest the board goes sideways (m), so it stays in view when the strip is held near the face.</summary>
        public const float MaxShift = 0.2f;

        // The strip is 1 cm wide.
        const float k_StripHalfWidth = 0.005f;
        // A moved board goes back only once the strip has this much more room above or below it.
        const float k_ReturnMargin = 0.02f;
        // Within this the strip counts as straight behind the board's middle: the board goes left.
        const float k_Straight = 0.01f;
        // How far the strip must pass the board's middle before a moved board changes sides.
        const float k_ChangeSides = 0.03f;
        // Nearer to the eyes than this there is nothing to project.
        const float k_MinDepth = 0.05f;

        /// <summary>
        /// How far the board moves along its own right (m; negative is left) to leave the strip free. 0 if nothing overlaps.
        /// </summary>
        /// <param name="board">Where the board wants to be; its forward points away from the head.</param>
        /// <param name="halfSize">Half the board's width and height (m).</param>
        /// <param name="head">The eyes.</param>
        /// <param name="stripA">One end of the strip.</param>
        /// <param name="stripB">The other end of the strip.</param>
        /// <param name="side">
        /// The side the board is on: -1 left, 1 right, 0 not moved. Start with 0 and pass it in again every frame: it keeps
        /// the board from jumping between the sides.
        /// </param>
        public static float Sideways(Pose board, Vector2 halfSize, Vector3 head, Vector3 stripA, Vector3 stripB, ref int side)
        {
            if (!OnBoard(board, head, stripA, out var a) || !OnBoard(board, head, stripB, out var b))
            {
                side = 0;
                return 0f;
            }

            var left = Mathf.Min(a.x, b.x) - k_StripHalfWidth - Margin;
            var right = Mathf.Max(a.x, b.x) + k_StripHalfWidth + Margin;
            var room = halfSize.y + Margin + (side != 0 ? k_ReturnMargin : 0f);
            if (left >= halfSize.x || right <= -halfSize.x || Mathf.Min(a.y, b.y) >= room || Mathf.Max(a.y, b.y) <= -room)
            {
                side = 0;
                return 0f;
            }

            var middle = (left + right) * 0.5f;
            if (side == 0)
                side = middle >= -k_Straight ? -1 : 1;
            else if (side * middle > k_ChangeSides)
                side = -side;
            return side < 0 ? Mathf.Max(left - halfSize.x, -MaxShift) : Mathf.Min(right + halfSize.x, MaxShift);
        }

        /// <summary>Where the line from the eyes to a point crosses the board's plane, from the board's middle along its right and up.</summary>
        static bool OnBoard(Pose board, Vector3 head, Vector3 point, out Vector2 at)
        {
            var normal = board.rotation * Vector3.forward;
            var ray = point - head;
            var depth = Vector3.Dot(ray, normal);
            at = default;
            if (depth < k_MinDepth)
                return false;
            var hit = head + ray * (Vector3.Dot(board.position - head, normal) / depth) - board.position;
            at = new Vector2(Vector3.Dot(hit, board.rotation * Vector3.right), Vector3.Dot(hit, board.rotation * Vector3.up));
            return true;
        }
    }
}
