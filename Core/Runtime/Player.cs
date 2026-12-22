using System;

namespace RoboDefenders.Core
{
    /// <summary>
    /// The character the player walks around the level. Made with its battle by
    /// <see cref="Battle.ForLevel(Level, BattleSettings, PlayerSettings)"/>; <see cref="Battle.Player"/>.
    /// Positions are in cells: cell x,y has its centre at X = x, Y = y and reaches half a cell each way.
    /// Directions are in degrees, clockwise from +Y (away from the camera): 0 is +Y, 90 is +X.
    /// Spec: Specs/move.md.
    /// </summary>
    public sealed class Player
    {
        /// <summary>The longest piece of time it moves in one go, so that it never jumps into or past a tower.</summary>
        private const double MaxSubStep = 1.0 / 120.0;

        /// <summary>The most a body moves in one piece of time, as a part of its radius.</summary>
        private const double MaxStepOfRadius = 0.1;

        /// <summary>Overlaps this small count as touching: they absorb rounding.</summary>
        private const double Touch = 1e-4;

        /// <summary>A direction shorter than this asks it to stand.</summary>
        private const double NoDirection = 1e-6;

        private readonly Battle battle;
        private readonly Level level;

        // Kept in double, so that one big step and many small ones add up alike.
        private double x, y, vx, vy, facing;

        internal Player(Battle battle, Level level, PlayerSettings settings)
        {
            this.battle = battle;
            this.level = level;
            TopSpeed = settings.Speed;
            SpeedUpTime = settings.SpeedUpTime;
            SlowDownTime = settings.SlowDownTime;
            TurnSpeed = settings.TurnSpeed;
            Radius = settings.Radius;
            x = level.PlayerStart.X;
            y = level.PlayerStart.Y;
        }

        /// <summary>Puts it back as it was made: standing still on the level's start cell, facing 0.</summary>
        internal void Reset()
        {
            x = level.PlayerStart.X;
            y = level.PlayerStart.Y;
            vx = vy = facing = 0.0;
        }

        /// <summary>Throws if a character can't move by these numbers.</summary>
        internal static void Check(PlayerSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (!PlayerSettings.AboveZero(settings.Speed))
                throw new ArgumentOutOfRangeException(nameof(settings), settings.Speed, "the character's speed must be above 0");
            if (!PlayerSettings.ZeroOrMore(settings.SpeedUpTime))
                throw new ArgumentOutOfRangeException(nameof(settings), settings.SpeedUpTime, "the speed-up time can't be below 0");
            if (!PlayerSettings.ZeroOrMore(settings.SlowDownTime))
                throw new ArgumentOutOfRangeException(nameof(settings), settings.SlowDownTime, "the slow-down time can't be below 0");
            if (!PlayerSettings.AboveZero(settings.TurnSpeed))
                throw new ArgumentOutOfRangeException(nameof(settings), settings.TurnSpeed, "the turning speed must be above 0");
            if (!PlayerSettings.FitsInCell(settings.Radius))
                throw new ArgumentOutOfRangeException(nameof(settings), settings.Radius, "the radius must be above 0 and below half a cell");
        }

        /// <summary>Where the centre of its body is, across (+X is right).</summary>
        public float X => (float)x;

        /// <summary>Where the centre of its body is, along (+Y is away from the camera).</summary>
        public float Y => (float)y;

        /// <summary>The cell the centre of its body is in.</summary>
        public Cell Cell => new Cell((int)Math.Floor(x + 0.5), (int)Math.Floor(y + 0.5));

        /// <summary>The way it faces, in degrees from 0 (inclusive) to 360 (exclusive). It starts at 0.</summary>
        public float Facing
        {
            get
            {
                var f = (float)facing;
                return f >= 360f ? 0f : f;
            }
        }

        /// <summary>How fast it moves now, in cells per second.</summary>
        public float Speed => (float)Math.Min(Math.Sqrt(vx * vx + vy * vy), TopSpeed);

        /// <summary>Its top speed, copied from the settings it was made with.</summary>
        public float TopSpeed { get; }

        /// <summary>Seconds from standing to top speed, copied from its settings.</summary>
        public float SpeedUpTime { get; }

        /// <summary>Seconds from top speed to standing, copied from its settings.</summary>
        public float SlowDownTime { get; }

        /// <summary>Degrees per second it turns, copied from its settings.</summary>
        public float TurnSpeed { get; }

        /// <summary>The radius of its round body, in cells, copied from its settings.</summary>
        public float Radius { get; }

        /// <summary>
        /// The cell a tower would be built on: in front of it, along its facing rounded to the nearest of the four
        /// directions (exactly halfway goes clockwise), the first cell from <see cref="Cell"/> its body doesn't cover.
        /// It may lie outside the level. Spec: Specs/build-tower.md.
        /// </summary>
        public Cell BuildCell
        {
            get
            {
                // Quarter turns clockwise from +Y; adding 45 before rounding down sends exactly halfway clockwise.
                var quarter = (int)Math.Floor((Facing + 45.0) / 90.0) % 4;
                var stepX = quarter == 1 ? 1 : quarter == 3 ? -1 : 0;
                var stepY = quarter == 0 ? 1 : quarter == 2 ? -1 : 0;
                var cell = Cell;
                // Ends at once or one cell on: the body is less than a cell wide.
                do cell = new Cell(cell.X + stepX, cell.Y + stepY);
                while (Covers(cell));
                return cell;
            }
        }

        /// <summary>True if its body overlaps this cell's square by more than touching it.</summary>
        public bool Covers(Cell cell)
        {
            var dx = x - Clamp(x, cell.X - 0.5, cell.X + 0.5);
            var dy = y - Clamp(y, cell.Y - 0.5, cell.Y + 0.5);
            return Math.Sqrt(dx * dx + dy * dy) < Radius - Touch;
        }

        /// <summary>
        /// Lets this many seconds of game time pass while the player asks to move in this direction, in level terms
        /// (+X right, +Y away from the camera). A direction longer than 1 counts as 1; a shorter one asks for that
        /// part of the top speed. Negative time throws <see cref="ArgumentOutOfRangeException"/> and changes nothing.
        /// </summary>
        public void Advance(float moveX, float moveY, float seconds)
        {
            if (!(seconds >= 0f) || float.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "time can't run backwards");
            if (seconds == 0f) return;

            double mx = moveX, my = moveY;
            if (double.IsNaN(mx) || double.IsNaN(my)) mx = my = 0.0;
            var length = Math.Sqrt(mx * mx + my * my);
            var held = length > NoDirection;
            if (length > 1.0)
            {
                mx /= length;
                my /= length;
            }
            if (!held) mx = my = 0.0;

            if (held) Turn(mx, my, seconds);

            // The velocity asked for, and how fast the velocity may change towards it (infinite: at once).
            var wantX = mx * TopSpeed;
            var wantY = my * TopSpeed;
            var time = held ? SpeedUpTime : SlowDownTime;
            var accel = time > 0f ? TopSpeed / (double)time : double.PositiveInfinity;

            // Pieces of equal length, short enough that the body never jumps into a tower.
            var longest = Math.Min(MaxSubStep, MaxStepOfRadius * Radius / TopSpeed);
            var pieces = Math.Max(1, (int)Math.Ceiling(seconds / longest));
            var dt = (double)seconds / pieces;
            for (var i = 0; i < pieces; i++)
            {
                if (!held && vx == 0.0 && vy == 0.0) break;
                Move(wantX, wantY, accel, dt);
                Collide();
            }
        }

        /// <summary>Turns towards this direction, the shorter way round (clockwise when exactly behind).</summary>
        private void Turn(double mx, double my, float seconds)
        {
            var target = Math.Atan2(mx, my) * 180.0 / Math.PI;
            var delta = ((target - facing) % 360.0 + 360.0) % 360.0;
            if (delta > 180.0) delta -= 360.0;
            var most = (double)TurnSpeed * seconds;
            facing += Math.Abs(delta) <= most ? delta : Math.Sign(delta) * most;
            facing = (facing % 360.0 + 360.0) % 360.0;
            if (facing >= 360.0) facing = 0.0;
        }

        /// <summary>
        /// Moves the body freely for this time while its velocity changes straight towards the one asked for, by at
        /// most <paramref name="accel"/> each second. Exact, so the length of the pieces doesn't matter.
        /// </summary>
        private void Move(double wantX, double wantY, double accel, double dt)
        {
            var dx = wantX - vx;
            var dy = wantY - vy;
            var gap = Math.Sqrt(dx * dx + dy * dy);
            if (gap <= 0.0)
            {
                x += vx * dt;
                y += vy * dt;
                return;
            }
            var reach = double.IsPositiveInfinity(accel) ? 0.0 : gap / accel;
            if (reach <= dt)
            {
                // Reaches the asked velocity within this piece, then keeps it.
                x += vx * reach + 0.5 * dx * reach + wantX * (dt - reach);
                y += vy * reach + 0.5 * dy * reach + wantY * (dt - reach);
                vx = wantX;
                vy = wantY;
                return;
            }
            var ux = dx / gap;
            var uy = dy / gap;
            x += vx * dt + 0.5 * accel * ux * dt * dt;
            y += vy * dt + 0.5 * accel * uy * dt * dt;
            vx += accel * ux * dt;
            vy += accel * uy * dt;
        }

        /// <summary>
        /// Pushes the body out of every tower's square and back inside the level's edges, and takes away the part of
        /// its velocity that went into them, so it slides along what it pushes against.
        /// </summary>
        private void Collide()
        {
            var r = (double)Radius;
            for (var pass = 0; pass < 4; pass++)
            {
                var moved = false;
                foreach (var tower in battle.Towers)
                {
                    var cx = tower.Cell.X;
                    var cy = tower.Cell.Y;
                    if (Math.Abs(x - cx) >= 0.5 + r || Math.Abs(y - cy) >= 0.5 + r) continue;
                    var qx = Clamp(x, cx - 0.5, cx + 0.5);
                    var qy = Clamp(y, cy - 0.5, cy + 0.5);
                    var nx = x - qx;
                    var ny = y - qy;
                    var distance = Math.Sqrt(nx * nx + ny * ny);
                    if (distance >= r) continue;
                    if (distance <= 1e-9)
                    {
                        // The centre is in the square (it can't get there in one piece): out the nearest side.
                        var left = x - (cx - 0.5);
                        var right = cx + 0.5 - x;
                        var down = y - (cy - 0.5);
                        var up = cy + 0.5 - y;
                        var least = Math.Min(Math.Min(left, right), Math.Min(down, up));
                        nx = least == left ? -1 : least == right ? 1 : 0;
                        ny = nx != 0 ? 0 : least == down ? -1 : 1;
                        x = nx < 0 ? cx - 0.5 - r : nx > 0 ? cx + 0.5 + r : x;
                        y = ny < 0 ? cy - 0.5 - r : ny > 0 ? cy + 0.5 + r : y;
                    }
                    else
                    {
                        nx /= distance;
                        ny /= distance;
                        x = qx + nx * r;
                        y = qy + ny * r;
                    }
                    var into = vx * nx + vy * ny;
                    if (into < 0.0)
                    {
                        vx -= into * nx;
                        vy -= into * ny;
                    }
                    moved = true;
                }
                if (!moved) break;
            }

            var minX = -0.5 + r;
            var maxX = level.Width - 0.5 - r;
            var minY = -0.5 + r;
            var maxY = level.Height - 0.5 - r;
            if (x < minX) { x = minX; if (vx < 0.0) vx = 0.0; }
            if (x > maxX) { x = maxX; if (vx > 0.0) vx = 0.0; }
            if (y < minY) { y = minY; if (vy < 0.0) vy = 0.0; }
            if (y > maxY) { y = maxY; if (vy > 0.0) vy = 0.0; }
        }

        private static double Clamp(double value, double min, double max) => value < min ? min : value > max ? max : value;
    }
}
