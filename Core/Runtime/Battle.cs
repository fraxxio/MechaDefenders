using System;
using System.Collections.Generic;

namespace RoboDefenders.Core
{
    /// <summary>
    /// The enemies on a lane and the health of its goal. Spec: Specs/enemy-walk.md.
    /// </summary>
    public sealed class Battle
    {
        /// <summary>The goal's health at the start.</summary>
        public const int StartingGoalHealth = 10;

        /// <summary>A battle on this lane: full goal health, no enemies. A null lane throws <see cref="ArgumentNullException"/>.</summary>
        public Battle(Lane lane) => throw new NotImplementedException();

        public Lane Lane => throw new NotImplementedException();

        /// <summary>The goal's health: starts at <see cref="StartingGoalHealth"/>, 1 less for each enemy that arrives, never below 0.</summary>
        public int GoalHealth => throw new NotImplementedException();

        /// <summary>The enemies on the lane, in the order they were sent. An enemy that reaches the goal is no longer here.</summary>
        public IReadOnlyList<Enemy> Enemies => throw new NotImplementedException();

        /// <summary>How many enemies have reached the goal, also those that arrived when health was already 0.</summary>
        public int EnemiesArrived => throw new NotImplementedException();

        /// <summary>Puts one new enemy on the centre of the spawn and returns it. It has not walked yet.</summary>
        public Enemy SendEnemy() => throw new NotImplementedException();

        /// <summary>
        /// Lets this many seconds of game time pass for every enemy. Each one that reaches the goal leaves
        /// <see cref="Enemies"/> and costs the goal 1 health. Negative time throws
        /// <see cref="ArgumentOutOfRangeException"/> and changes nothing.
        /// </summary>
        public void Advance(float seconds) => throw new NotImplementedException();
    }
}
