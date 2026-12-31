using UnityEngine;

namespace UniversalVarietyStore.Wasteland
{
    public sealed class WireLink
    {
        private const float Bevel = .09f;
        internal static readonly Color32 ValidColor = new(141, 248, 187, 255);
        internal static readonly Color32 InvalidColor = new(255, 121, 107, 255);

        public GridEntity From { get; }
        public GridEntity To { get; }
        public LineRenderer Line { get; }

        internal WireLink(GridEntity from, GridEntity to, LineRenderer line)
        {
            From = from;
            To = to;
            Line = line;
        }

        public void SetVisible(bool visible) => Line.enabled = visible;

        internal static void DrawOrthogonalCurve(LineRenderer line, WastelandGridBoard board,
            GridEntity source, GridEntity target, Vector3 pointer, bool valid)
        {
            var from = source.Cell;
            var start = board.CellCenter(from);
            var end = target ? board.CellCenter(target.Cell) : pointer;
            line.startColor = line.endColor = valid ? ValidColor : InvalidColor;
            bool straight = start.x == end.x || start.y == end.y;
            if (straight && target && Blockers(board, from, target.Cell) > 0)
            {
                var side = from.y == target.Cell.y ? Vector2Int.up : Vector2Int.right;
                if (LaneCost(side) > LaneCost(-side)) side = -side;
                var offset = new Vector3(side.x, side.y) * (.58f * WastelandGridBoard.Pitch);
                line.positionCount = 8;
                Corner(line, 1, start, start + offset, end + offset);
                Corner(line, 4, start + offset, end + offset, end);

                int LaneCost(Vector2Int shift)
                {
                    var a = from + shift;
                    var b = target.Cell + shift;
                    if (!WastelandGridBoard.Inside(a.x, a.y)) return int.MaxValue;
                    return Blockers(board, a, b) + (board.Occupant(a) ? 1 : 0) + (board.Occupant(b) ? 1 : 0);
                }
            }
            else if (straight) line.positionCount = 2;
            else
            {
                bool horizontalFirst = !target ||
                    BendCost(new Vector2Int(target.Cell.x, from.y)) <= BendCost(new Vector2Int(from.x, target.Cell.y));
                var bend = horizontalFirst ? new Vector3(end.x, start.y) : new Vector3(start.x, end.y);
                line.positionCount = 5;
                Corner(line, 1, start, bend, end);

                int BendCost(Vector2Int bendCell) => (board.Occupant(bendCell) ? 1 : 0)
                    + Blockers(board, from, bendCell) + Blockers(board, bendCell, target.Cell);
            }
            int last = line.positionCount - 1;
            Vector3 firstBend = last == 1 ? end : line.GetPosition(1);
            Vector3 lastBend = last == 1 ? start : line.GetPosition(last - 1);
            line.SetPosition(0, Inset(start, firstBend));
            line.SetPosition(last, target ? Inset(end, lastBend) : end);
        }

        private static Vector3 Inset(Vector3 point, Vector3 adjacent) =>
            Vector3.Distance(point, adjacent) > .85f ? Vector3.MoveTowards(point, adjacent, .72f) : point;

        // 仅统计正交段内部的占用格，端点由调用方单独判断。
        private static int Blockers(WastelandGridBoard board, Vector2Int a, Vector2Int b)
        {
            var step = new Vector2Int(System.Math.Sign(b.x - a.x), System.Math.Sign(b.y - a.y));
            int count = 0;
            for (var cell = a + step; cell != b; cell += step)
                if (board.Occupant(cell)) count++;
            return count;
        }

        private static void Corner(LineRenderer line, int index, Vector3 before, Vector3 bend, Vector3 after)
        {
            var entry = Vector3.MoveTowards(bend, before, Mathf.Min(Bevel, (before - bend).magnitude * .5f));
            var exit = Vector3.MoveTowards(bend, after, Mathf.Min(Bevel, (after - bend).magnitude * .5f));
            line.SetPosition(index, entry);
            line.SetPosition(index + 1, (entry + 2 * bend + exit) * .25f);
            line.SetPosition(index + 2, exit);
        }

        // 直接复用渲染折线的采样点，剪线热区与可见曲线一致。
        public float DistanceTo(Vector2 point)
        {
            float nearest = float.PositiveInfinity;
            Vector2 start = Line.GetPosition(0);
            for (int i = 1; i < Line.positionCount; i++)
            {
                Vector2 end = Line.GetPosition(i);
                Vector2 edge = end - start;
                float t = edge.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(point - start, edge) / edge.sqrMagnitude) : 0;
                nearest = Mathf.Min(nearest, (point - start - t * edge).sqrMagnitude);
                start = end;
            }
            return Mathf.Sqrt(nearest);
        }
    }
}
