using System;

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
        /// <summary>
        /// A new enemy standing on the centre of the lane's spawn, facing along the first leg, that walks at
        /// <paramref name="speed"/> cells per second (a battle passes its <see cref="BattleSettings.EnemySpeed"/>).
        /// A null lane throws <see cref="ArgumentNullException"/>; a speed of 0 or less throws
        /// <see cref="ArgumentOutOfRangeException"/>.
        /// </summary>
        public Enemy(Lane lane, float speed) => throw new NotImplementedException();

        /// <summary>How fast this enemy walks along its path, in cells per second.</summary>
        public float Speed => throw new NotImplementedException();

        /// <summary>Where the enemy is, in cells, along Core's X.</summary>
        public float X => throw new NotImplementedException();

        /// <summary>Where the enemy is, in cells, along Core's Y (the world's Z).</summary>
        public float Y => throw new NotImplementedException();

        /// <summary>The way the enemy faces, in degrees clockwise from Up: Up 0, Right 90, Down 180, Left 270. Always in [0, 360).</summary>
        public float Heading => throw new NotImplementedException();

        /// <summary>How far the enemy has walked along its path, in cells. 0 at the spawn, <see cref="PathLength"/> at the goal.</summary>
        public float Walked => throw new NotImplementedException();

        /// <summary>The length of the whole path from the spawn's centre to the goal's centre, in cells.</summary>
        public float PathLength => throw new NotImplementedException();

        /// <summary>True once the enemy stands on the centre of the goal.</summary>
        public bool ReachedGoal => throw new NotImplementedException();

        /// <summary>
        /// Walks on for this many seconds of game time, at its <see cref="Speed"/>, never past the goal.
        /// Negative time throws <see cref="ArgumentOutOfRangeException"/> and changes nothing.
        /// </summary>
        public void Advance(float seconds) => throw new NotImplementedException();
    }
}
