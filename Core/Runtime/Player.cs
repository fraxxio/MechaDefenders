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
        internal Player()
        {
        }

        /// <summary>Where the centre of its body is, across (+X is right).</summary>
        public float X => throw new NotImplementedException();

        /// <summary>Where the centre of its body is, along (+Y is away from the camera).</summary>
        public float Y => throw new NotImplementedException();

        /// <summary>The cell the centre of its body is in.</summary>
        public Cell Cell => throw new NotImplementedException();

        /// <summary>The way it faces, in degrees from 0 (inclusive) to 360 (exclusive). It starts at 0.</summary>
        public float Facing => throw new NotImplementedException();

        /// <summary>How fast it moves now, in cells per second.</summary>
        public float Speed => throw new NotImplementedException();

        /// <summary>Its top speed, copied from the settings it was made with.</summary>
        public float TopSpeed => throw new NotImplementedException();

        /// <summary>Seconds from standing to top speed, copied from its settings.</summary>
        public float SpeedUpTime => throw new NotImplementedException();

        /// <summary>Seconds from top speed to standing, copied from its settings.</summary>
        public float SlowDownTime => throw new NotImplementedException();

        /// <summary>Degrees per second it turns, copied from its settings.</summary>
        public float TurnSpeed => throw new NotImplementedException();

        /// <summary>The radius of its round body, in cells, copied from its settings.</summary>
        public float Radius => throw new NotImplementedException();

        /// <summary>True if its body overlaps this cell's square by more than touching it.</summary>
        public bool Covers(Cell cell) => throw new NotImplementedException();

        /// <summary>
        /// Lets this many seconds of game time pass while the player asks to move in this direction, in level terms
        /// (+X right, +Y away from the camera). A direction longer than 1 counts as 1; a shorter one asks for that
        /// part of the top speed. Negative time throws <see cref="ArgumentOutOfRangeException"/> and changes nothing.
        /// </summary>
        public void Advance(float moveX, float moveY, float seconds) => throw new NotImplementedException();
    }
}
