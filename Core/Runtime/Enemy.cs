using System;
using System.Collections.Generic;

namespace RoboDefenders.Core
{
    /// <summary>
    /// One enemy walking a lane from its spawn to its goal. Spec: Specs/enemy-walk.md.
    /// </summary>
    /// <remarks>
    /// Positions are in cells: the centre of cell x,y is at (x, y). The path runs along the centres of the
    /// lane cells; in each corner cell it follows a quarter circle of radius 0.5 instead of a sharp turn.
    /// </remarks>
    public sealed class Enemy
    {
        private const double Radius = 0.5;
        private const double ArcLength = Math.PI / 4; // a quarter circle of radius 0.5

        /// <summary>A step this close to the edge of a cell has crossed it: it absorbs the rounding of adding up steps.</summary>
        private const double Edge = 1e-9;

        private readonly List<Piece> path;
        /// <summary>Where each piece starts along the path: piece i crosses lane cell i.</summary>
        private readonly double[] starts;
        private readonly IReadOnlyList<Cell> cells;
        private readonly double length;
        /// <summary>Walked in double, so many small steps add up like one big one.</summary>
        private double walked;
        /// <summary>The piece the enemy is on; it only ever walks forwards.</summary>
        private int piece;

        /// <summary>
        /// A new enemy standing on the centre of the lane's spawn, facing along the first leg, that walks at
        /// <paramref name="speed"/> cells per second (a battle passes its <see cref="BattleSettings.EnemySpeed"/>).
        /// A null lane throws <see cref="ArgumentNullException"/>; a speed of 0 or less throws
        /// <see cref="ArgumentOutOfRangeException"/>.
        /// </summary>
        public Enemy(Lane lane, float speed) : this(lane, speed, BattleSettings.DefaultEnemyHealth)
        {
        }

        /// <summary>As <see cref="Enemy(Lane, float)"/>, coming with this much health (a battle checked it is at least 1).</summary>
        internal Enemy(Lane lane, float speed, int health)
        {
            if (lane == null) throw new ArgumentNullException(nameof(lane));
            if (!(speed > 0f) || float.IsInfinity(speed)) throw new ArgumentOutOfRangeException(nameof(speed), speed, "an enemy needs a speed above 0");
            Speed = speed;
            Health = health;
            cells = lane.Cells;
            path = BuildPath(lane);
            starts = new double[path.Count];
            for (var i = 0; i < path.Count; i++)
            {
                starts[i] = length;
                length += path[i].Length;
            }
        }

        /// <summary>How fast this enemy walks along its path, in cells per second.</summary>
        public float Speed { get; }

        /// <summary>Where the enemy is, in cells, along Core's X.</summary>
        public float X { get; private set; }

        /// <summary>Where the enemy is, in cells, along Core's Y (the world's Z).</summary>
        public float Y { get; private set; }

        /// <summary>The way the enemy faces, in degrees clockwise from Up: Up 0, Right 90, Down 180, Left 270. Always in [0, 360).</summary>
        public float Heading { get; private set; }

        /// <summary>How far the enemy has walked along its path, in cells. 0 at the spawn, <see cref="PathLength"/> at the goal.</summary>
        public float Walked => (float)walked;

        /// <summary>The length of the whole path from the spawn's centre to the goal's centre, in cells.</summary>
        public float PathLength => (float)length;

        /// <summary>
        /// The enemy's health: <see cref="BattleSettings.EnemyHealth"/> when it comes, less each hit, never below 0.
        /// At 0 it is destroyed. Spec: Specs/tower.md.
        /// </summary>
        public int Health { get; private set; }

        /// <summary>
        /// The lane cell the enemy is crossing; exactly on the edge between two cells, the one it enters. Round a
        /// corner, the corner cell for the whole quarter circle. Spec: Specs/tower.md.
        /// </summary>
        public Cell Cell => cells[piece];

        /// <summary>Takes this much health (1 or more), never below 0. True if that left it at 0.</summary>
        internal bool Hit(int damage)
        {
            Health = Math.Max(0, Health - damage);
            return Health == 0;
        }

        /// <summary>Seconds of game time until this enemy enters the next lane cell; infinity on the goal's cell.</summary>
        internal double SecondsToNextCell => piece < path.Count - 1 ? Math.Max(0.0, (starts[piece + 1] - walked) / Speed) : double.PositiveInfinity;

        /// <summary>True once the enemy stands on the centre of the goal.</summary>
        public bool ReachedGoal { get; private set; }

        /// <summary>
        /// Walks on for this many seconds of game time, at its <see cref="Speed"/>, never past the goal.
        /// Negative time throws <see cref="ArgumentOutOfRangeException"/> and changes nothing.
        /// </summary>
        public void Advance(float seconds)
        {
            if (!(seconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "time can't run backwards");
            Walk(seconds);
        }

        /// <summary>Seconds of game time until this enemy stands on the goal; 0 once it does.</summary>
        internal double SecondsToGoal => ReachedGoal ? 0.0 : (length - walked) / Speed;

        /// <summary>
        /// <see cref="Advance"/> in double, so a battle can walk an enemy exactly up to a moment it worked out
        /// (an arrival, a new enemy) without rounding it to a float. <paramref name="seconds"/> is 0 or more.
        /// </summary>
        internal void Walk(double seconds)
        {
            if (ReachedGoal || seconds <= 0.0) return;
            walked += Speed * seconds;
            // A rounding error of a millionth of a cell still counts as there.
            if (walked >= length - 1e-6)
            {
                walked = length;
                ReachedGoal = true;
            }
            Place();
        }

        /// <summary>Sets X, Y and Heading from <see cref="walked"/>.</summary>
        private void Place()
        {
            while (piece < path.Count - 1 && walked >= starts[piece + 1] - Edge) piece++;
            var start = starts[piece];
            var p = path[piece];
            var t = Math.Min(1.0, Math.Max(0.0, (walked - start) / p.Length));
            double x, y, heading;
            if (p.Turn == 0)
            {
                x = p.FromX + (p.ToX - p.FromX) * t;
                y = p.FromY + (p.ToY - p.FromY) * t;
                heading = p.Heading;
            }
            else
            {
                // Around the inner corner O: from O - out·r to O + in·r, the tangent turning from In to Out.
                var phi = t * Math.PI / 2;
                Vector(p.In, out var inX, out var inY);
                Vector(p.Out, out var outX, out var outY);
                x = p.CentreX + Radius * (-outX * Math.Cos(phi) + inX * Math.Sin(phi));
                y = p.CentreY + Radius * (-outY * Math.Cos(phi) + inY * Math.Sin(phi));
                heading = p.Heading + p.Turn * t;
            }
            X = (float)x;
            Y = (float)y;
            Heading = Normalise(heading);
        }

        private static float Normalise(double degrees)
        {
            var h = (float)(((degrees % 360) + 360) % 360);
            return h >= 360f ? 0f : h;
        }

        private static void Vector(Direction d, out double x, out double y)
        {
            x = d == Direction.Right ? 1 : d == Direction.Left ? -1 : 0;
            y = d == Direction.Up ? 1 : d == Direction.Down ? -1 : 0;
        }

        /// <summary>
        /// One piece per lane cell: half a cell out of the spawn, a straight cell or a quarter circle through
        /// each cell between, half a cell into the goal.
        /// </summary>
        private List<Piece> BuildPath(Lane lane)
        {
            var cells = lane.Cells;
            var pieces = new List<Piece>(cells.Count);
            for (var i = 0; i < cells.Count; i++)
            {
                var c = cells[i];
                var din = i > 0 ? Lane.Towards(cells[i - 1], c) : Lane.Towards(c, cells[i + 1]);
                var dout = i < cells.Count - 1 ? Lane.Towards(c, cells[i + 1]) : din;
                Vector(din, out var inX, out var inY);
                Vector(dout, out var outX, out var outY);
                var piece = new Piece { In = din, Out = dout, Heading = (int)din * 90 };
                if (i == 0)
                {
                    piece.FromX = c.X;
                    piece.FromY = c.Y;
                    piece.ToX = c.X + outX * 0.5;
                    piece.ToY = c.Y + outY * 0.5;
                    piece.Length = 0.5;
                }
                else if (i == cells.Count - 1)
                {
                    piece.FromX = c.X - inX * 0.5;
                    piece.FromY = c.Y - inY * 0.5;
                    piece.ToX = c.X;
                    piece.ToY = c.Y;
                    piece.Length = 0.5;
                }
                else if (din == dout)
                {
                    piece.FromX = c.X - inX * 0.5;
                    piece.FromY = c.Y - inY * 0.5;
                    piece.ToX = c.X + outX * 0.5;
                    piece.ToY = c.Y + outY * 0.5;
                    piece.Length = 1;
                }
                else
                {
                    piece.CentreX = c.X - inX * 0.5 + outX * 0.5;
                    piece.CentreY = c.Y - inY * 0.5 + outY * 0.5;
                    // The short way round: +90 for a right turn, -90 for a left one.
                    piece.Turn = ((int)dout - (int)din + 4) % 4 == 1 ? 90 : -90;
                    piece.Length = ArcLength;
                }
                pieces.Add(piece);
            }
            X = cells[0].X;
            Y = cells[0].Y;
            Heading = Normalise(pieces[0].Heading);
            return pieces;
        }

        /// <summary>A straight piece (Turn 0) or a quarter circle round a corner cell.</summary>
        private struct Piece
        {
            public double Length;
            public Direction In, Out;
            /// <summary>The heading at the start of the piece; on a straight, all along it.</summary>
            public double Heading;
            /// <summary>Degrees turned over the piece: 0 on a straight, ±90 round a corner.</summary>
            public double Turn;
            public double FromX, FromY, ToX, ToY;
            public double CentreX, CentreY;
        }
    }
}
