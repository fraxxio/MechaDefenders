using System;

namespace RoboDefenders.Core
{
    /// <summary>A square of the level grid. X grows to the right (world +X), Y away from the camera (world +Z).</summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }

        public Cell Step(Direction d) => d switch
        {
            Direction.Up => new Cell(X, Y + 1),
            Direction.Right => new Cell(X + 1, Y),
            Direction.Down => new Cell(X, Y - 1),
            Direction.Left => new Cell(X - 1, Y),
            _ => throw new ArgumentOutOfRangeException(nameof(d), d, null),
        };

        /// <summary>
        /// How many steps apart this cell and <paramref name="other"/> are. One step goes one cell left, right,
        /// up or down, never diagonally; nothing on the grid blocks a step. This is the distance towers will use
        /// for their range. See Specs/cell-distance.md.
        /// </summary>
        /// <remarks>
        /// Columns crossed plus rows crossed. Never throws: the sum is taken in <c>long</c>, so a distance above
        /// <see cref="int.MaxValue"/> (outside the spec's supported range) wraps instead of failing.
        /// </remarks>
        public int DistanceTo(Cell other)
        {
            long dx = (long)other.X - X;
            long dy = (long)other.Y - Y;
            return unchecked((int)((dx < 0 ? -dx : dx) + (dy < 0 ? -dy : dy)));
        }

        public bool Equals(Cell o) => X == o.X && Y == o.Y;
        public override bool Equals(object obj) => obj is Cell o && Equals(o);
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => $"{X},{Y}";
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
    }

    /// <summary>Clockwise from Up, so a value times 90 is the turn in degrees.</summary>
    public enum Direction
    {
        Up,
        Right,
        Down,
        Left,
    }
}
