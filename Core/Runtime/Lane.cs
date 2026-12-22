using System;
using System.Collections.Generic;

namespace RoboDefenders.Core
{
    /// <summary>The path enemies follow: neighbouring cells from the spawn to the goal, none of them twice.</summary>
    public sealed class Lane
    {
        private readonly List<Cell> cells = new List<Cell>();
        /// <summary>Each lane cell's position in <see cref="cells"/>, so membership and steps are one lookup.</summary>
        private readonly Dictionary<Cell, int> index = new Dictionary<Cell, int>();

        /// <summary>A lane through these points: the spawn, every corner, the goal. Each leg is horizontal or vertical.</summary>
        public Lane(params Cell[] points)
        {
            if (points == null || points.Length < 2) throw new ArgumentException("a lane needs a spawn and a goal");
            Add(points[0]);
            for (var i = 1; i < points.Length; i++)
            {
                var d = Towards(points[i - 1], points[i]);
                for (var c = points[i - 1]; c != points[i];)
                {
                    c = c.Step(d);
                    Add(c);
                }
            }
        }

        /// <summary>Every cell in walking order; the first is the spawn, the last the goal.</summary>
        public IReadOnlyList<Cell> Cells => cells;
        public Cell Spawn => cells[0];
        public Cell Goal => cells[cells.Count - 1];

        public bool Contains(Cell c) => index.ContainsKey(c);

        /// <summary>
        /// How many steps an enemy on this lane cell still has to walk to the goal, along the lane:
        /// 0 on the goal, one more for each cell before it. -1 for a cell off the lane (never throws).
        /// Spec: Specs/lane-distance.md.
        /// </summary>
        public int StepsToGoal(Cell c) => index.TryGetValue(c, out var i) ? cells.Count - 1 - i : -1;

        /// <summary>The direction from one cell to another in the same row or column.</summary>
        public static Direction Towards(Cell from, Cell to)
        {
            if (from == to || (from.X != to.X && from.Y != to.Y)) throw new ArgumentException($"no straight line from {from} to {to}");
            if (from.X == to.X) return to.Y > from.Y ? Direction.Up : Direction.Down;
            return to.X > from.X ? Direction.Right : Direction.Left;
        }

        private void Add(Cell c)
        {
            if (index.ContainsKey(c)) throw new ArgumentException($"the lane visits {c} twice");
            index.Add(c, cells.Count);
            cells.Add(c);
        }
    }
}
