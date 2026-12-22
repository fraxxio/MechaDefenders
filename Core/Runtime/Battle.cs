using System;
using System.Collections.Generic;

namespace RoboDefenders.Core
{
    /// <summary>
    /// The enemies on a lane and the health of its goal. Spec: Specs/enemy-walk.md.
    /// </summary>
    public sealed class Battle
    {
        /// <summary>A battle on this lane with the default <see cref="BattleSettings"/>.</summary>
        public Battle(Lane lane) => throw new NotImplementedException();

        /// <summary>
        /// A battle on this lane with these numbers: full goal health, no enemies. It keeps the numbers it is made with.
        /// A null lane or settings throws <see cref="ArgumentNullException"/>; an enemy speed of 0 or less, a starting
        /// health below 1 or a cost below 0 throws <see cref="ArgumentOutOfRangeException"/>.
        /// </summary>
        public Battle(Lane lane, BattleSettings settings) => throw new NotImplementedException();

        public Lane Lane => throw new NotImplementedException();

        /// <summary>The enemy speed this battle was made with, in cells per second.</summary>
        public float EnemySpeed => throw new NotImplementedException();

        /// <summary>The goal's health at the start of this battle.</summary>
        public int StartingGoalHealth => throw new NotImplementedException();

        /// <summary>How much health each enemy that reaches the goal costs in this battle.</summary>
        public int HealthCostPerEnemy => throw new NotImplementedException();

        /// <summary>The goal's health: starts at <see cref="StartingGoalHealth"/>, <see cref="HealthCostPerEnemy"/> less for each enemy that arrives, never below 0.</summary>
        public int GoalHealth => throw new NotImplementedException();

        /// <summary>The enemies on the lane, in the order they were sent. An enemy that reaches the goal is no longer here.</summary>
        public IReadOnlyList<Enemy> Enemies => throw new NotImplementedException();

        /// <summary>How many enemies have reached the goal, also those that arrived when health was already 0.</summary>
        public int EnemiesArrived => throw new NotImplementedException();

        /// <summary>Puts one new enemy, walking at <see cref="EnemySpeed"/>, on the centre of the spawn and returns it. It has not walked yet.</summary>
        public Enemy SendEnemy() => throw new NotImplementedException();

        /// <summary>
        /// Lets this many seconds of game time pass for every enemy. Each one that reaches the goal leaves
        /// <see cref="Enemies"/> and costs the goal <see cref="HealthCostPerEnemy"/>. Negative time throws
        /// <see cref="ArgumentOutOfRangeException"/> and changes nothing.
        /// </summary>
        public void Advance(float seconds) => throw new NotImplementedException();
    }
}
