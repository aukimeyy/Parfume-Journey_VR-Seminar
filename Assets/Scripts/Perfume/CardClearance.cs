using UnityEngine;

namespace Perfume
{
    /// <summary>
    /// Finds a card a free place (Phase 6.1 for the strip, Phase 6.3 for everything near): seen from the eyes, the board
    /// covers neither the test strip nor the bottle, the tone panel or a held ingredient, with 2 cm between them, and
    /// stays off the tray where that costs little. The board only moves in its own plane, sideways or up, as little as
    /// possible, and keeps its side while the hands tremble. Each thing has its own slot, the same in every frame.
    /// </summary>
    public class CardClearance
    {
        /// <summary>The free space between the board and a thing, in metres in the board's plane.</summary>
        public const float Margin = 0.02f;
        /// <summary>The furthest the board goes sideways (m).</summary>
        public const float MaxSide = 0.32f;
        /// <summary>The furthest the board goes up (m).</summary>
        public const float MaxUp = 0.24f;
        /// <summary>The price of covering a thing that must stay free; a price is in metres of way.</summary>
        public const float Never = 10f;

        // High up the board leaves the view of someone who looks at the thing: a way up counts this much more.
        const float k_Up = 1.6f;
        // A board that stands somewhere goes elsewhere only if that is this much (m) shorter...
        const float k_Switch = 0.07f;
        // ...and leaves this much more room.
        const float k_ExtraRoom = 0.02f;
        // Nearer to the eyes than this a point counts as this near.
        const float k_MinDepth = 0.02f;

        struct Thing
        {
            public Vector2 Min, Max;
            public float Price;
        }

        readonly Thing[] m_Things;
        // The slots in use this frame: a world has a slot for each of its 60 or so grab boxes, but only a few are held.
        readonly int[] m_Used;
        int m_UsedCount;
        Pose m_Board;
        Vector2 m_Half;
        Vector3 m_Eyes;
        // Sideways: 0 stays, 2k + 1 left of thing k, 2k + 2 right of it. Up: 0 stays, k + 1 above thing k. -1: nowhere yet.
        int m_Side = -1;
        int m_Up = -1;

        public CardClearance(int slots)
        {
            m_Things = new Thing[slots];
            m_Used = new int[slots];
        }

        /// <summary>The card was hidden: the next place is chosen afresh.</summary>
        public void Forget() => m_Side = m_Up = -1;

        /// <summary>Starts a new frame with nothing in the way.</summary>
        /// <param name="board">Where the board wants to be; its forward points away from the eyes.</param>
        /// <param name="halfSize">Half the board's width and height (m).</param>
        /// <param name="eyes">The eyes.</param>
        public void Begin(Pose board, Vector2 halfSize, Vector3 eyes)
        {
            m_Board = board;
            m_Half = halfSize;
            m_Eyes = eyes;
            m_UsedCount = 0;
        }

        /// <summary>A box in the way, given in the space of <paramref name="toWorld"/>.</summary>
        public void Add(int slot, Matrix4x4 toWorld, Bounds box, float price)
        {
            var min = Vector2.positiveInfinity;
            var max = Vector2.negativeInfinity;
            var normal = m_Board.rotation * Vector3.forward;
            var right = m_Board.rotation * Vector3.right;
            var up = m_Board.rotation * Vector3.up;
            var plane = Vector3.Dot(m_Board.position - m_Eyes, normal);
            var inFront = false;
            for (var i = 0; i < 8; i++)
            {
                var corner = box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                var ray = toWorld.MultiplyPoint3x4(corner) - m_Eyes;
                var depth = Vector3.Dot(ray, normal);
                inFront |= depth > 0f;
                // Where the line from the eyes to the corner crosses the board's plane, from the board's middle.
                var hit = m_Eyes + (ray + normal * (Mathf.Max(depth, k_MinDepth) - depth)) * (plane / Mathf.Max(depth, k_MinDepth)) - m_Board.position;
                var at = new Vector2(Vector3.Dot(hit, right), Vector3.Dot(hit, up));
                min = Vector2.Min(min, at);
                max = Vector2.Max(max, at);
            }

            if (!inFront)
                return;
            m_Things[slot] = new Thing { Min = min, Max = max, Price = price };
            m_Used[m_UsedCount++] = slot;
        }

        /// <summary>How far the board moves along its own right (x) and up (y), in metres.</summary>
        public Vector2 Solve()
        {
            var best = Vector2.zero;
            var least = float.PositiveInfinity;
            var (side, up) = (0, 0);
            for (var i = 0; i <= m_UsedCount * 2; i++)
            {
                var beside = i == 0 ? -1 : m_Used[(i - 1) / 2];
                var right = i % 2 == 0;
                var s = i == 0 ? 0 : beside * 2 + (right ? 2 : 1);
                var x = i == 0 ? 0f : right ? m_Things[beside].Max.x + Margin + m_Half.x : m_Things[beside].Min.x - Margin - m_Half.x;
                if (Mathf.Abs(x) > MaxSide)
                    continue;
                for (var j = 0; j <= m_UsedCount; j++)
                {
                    var above = j == 0 ? -1 : m_Used[j - 1];
                    var y = j == 0 ? 0f : m_Things[above].Max.y + Margin + m_Half.y;
                    if (y < 0f || y > MaxUp)
                        continue;
                    var stays = s == m_Side && above + 1 == m_Up;
                    var margin = stays || m_Side < 0 ? Margin : Margin + k_ExtraRoom;
                    var cost = Mathf.Abs(x) + y * k_Up + Covered(new Vector2(x, y), beside, above, margin) - (stays ? k_Switch : 0f);
                    if (cost < least)
                        (least, best, side, up) = (cost, new Vector2(x, y), s, above + 1);
                }
            }

            (m_Side, m_Up) = (side, up);
            return best;
        }

        /// <summary>The price of all that a board there would cover; the things it stands beside or above are clear already.</summary>
        float Covered(Vector2 at, int beside, int above, float margin)
        {
            var price = 0f;
            for (var used = 0; used < m_UsedCount; used++)
            {
                var i = m_Used[used];
                ref readonly var thing = ref m_Things[i];
                if (i != beside && i != above &&
                    Mathf.Abs(at.x - (thing.Min.x + thing.Max.x) * 0.5f) < m_Half.x + margin + (thing.Max.x - thing.Min.x) * 0.5f &&
                    Mathf.Abs(at.y - (thing.Min.y + thing.Max.y) * 0.5f) < m_Half.y + margin + (thing.Max.y - thing.Min.y) * 0.5f)
                    price += thing.Price;
            }

            return price;
        }
    }
}
