using System;

namespace RoboDefenders.Core
{
    /// <summary>
    /// The numbers of the battle rules, all in one place, so that a later config panel can change and save them.
    /// A <see cref="Battle"/> is made with them. Spec: Specs/enemy-walk.md.
    /// </summary>
    /// <remarks>
    /// A new <see cref="BattleSettings"/> holds the defaults. A battle keeps the numbers it was made with:
    /// changing these afterwards changes only battles made afterwards.
    /// </remarks>
    public sealed class BattleSettings
    {
        /// <summary>How fast enemies walk by default, in cells per second.</summary>
        public const float DefaultEnemySpeed = 2f;

        /// <summary>The goal's health at the start of a battle, by default.</summary>
        public const int DefaultStartingGoalHealth = 10;

        /// <summary>How much health an enemy that reaches the goal costs, by default.</summary>
        public const int DefaultHealthCostPerEnemy = 1;

        /// <summary>How fast enemies walk along their path, in cells per second. A battle refuses 0 or less.</summary>
        public float EnemySpeed { get; set; } = DefaultEnemySpeed;

        /// <summary>The goal's health at the start of a battle. A battle refuses less than 1.</summary>
        public int StartingGoalHealth { get; set; } = DefaultStartingGoalHealth;

        /// <summary>How much health each enemy that reaches the goal costs. A battle refuses less than 0.</summary>
        public int HealthCostPerEnemy { get; set; } = DefaultHealthCostPerEnemy;
    }
}
