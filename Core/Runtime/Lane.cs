using System;
using System.Collections.Generic;

namespace RoboDefenders.Core
{
    /// <summary>The path enemies follow: neighbouring cells from the spawn to the goal, none of them twice.</summary>
    public sealed class Lane
    {
        private readonly List<Cell> cells = new List<Cell>();
        private readonly HashSet<Cell> set = new HashSet<Cell>();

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

        public bool Contains(Cell c) => set.Contains(c);

        /// <summary>
        /// How many steps an enemy on this lane cell still has to walk to the goal, along the lane:
        /// 0 on the goal, one more for each cell before it. Throws ArgumentException for a cell off the lane.
        /// Spec: Specs/lane-distance.md.
        /// </summary>
        public int StepsToGoal(Cell c) => throw new NotImplementedException();

        /// <summary>The direction from one cell to another in the same row or column.</summary>
        public static Direction Towards(Cell from, Cell to)
        {
            if (from == to || (from.X != to.X && from.Y != to.Y)) throw new ArgumentException($"no straight line from {from} to {to}");
            if (from.X == to.X) return to.Y > from.Y ? Direction.Up : Direction.Down;
            return to.X > from.X ? Direction.Right : Direction.Left;
        }

        private void Add(Cell c)
        {
            if (!set.Add(c)) throw new ArgumentException($"the lane visits {c} twice");
            cells.Add(c);
        }
    }
}
