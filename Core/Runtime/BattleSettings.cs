using System;
using System.Collections.Generic;

namespace RoboDefenders.Core
{
    /// <summary>
    /// The numbers of the battle rules, all in one place, so that a later config panel can change and save them.
    /// A <see cref="Battle"/> is made with them. Specs: Specs/enemy-walk.md, Specs/waves.md, Specs/tower.md, Specs/money.md.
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

        // Waves. Spec: Specs/waves.md.

        /// <summary>Seconds between two enemies of the same wave, by default.</summary>
        public const float DefaultSpawnInterval = 1f;

        /// <summary>Seconds from the moment a wave is gone to the start of the next, by default.</summary>
        public const float DefaultWaveBreak = 5f;

        /// <summary>How many enemies each wave has, in order, by default: 5, 8 and 12. Read-only.</summary>
        public static IReadOnlyList<int> DefaultWaveSizes { get; } = Array.AsReadOnly(new[] { 5, 8, 12 });

        /// <summary>
        /// How many enemies each wave has, in order; as many waves as entries. A new settings object has its own
        /// copy of <see cref="DefaultWaveSizes"/>. A battle refuses null, no waves, or a wave of fewer than 1.
        /// </summary>
        public int[] WaveSizes { get; set; } = new List<int>(DefaultWaveSizes).ToArray();

        /// <summary>Seconds between two enemies of the same wave. A battle refuses 0 or less.</summary>
        public float SpawnInterval { get; set; } = DefaultSpawnInterval;

        /// <summary>Seconds from the moment a wave is gone to the start of the next. A battle refuses less than 0.</summary>
        public float WaveBreak { get; set; } = DefaultWaveBreak;

        // Towers and enemy health. Spec: Specs/tower.md.

        /// <summary>How many steps (<see cref="Cell.DistanceTo"/>) a tower reaches, by default.</summary>
        public const int DefaultTowerRange = 3;

        /// <summary>Seconds between two shots of the same tower, by default.</summary>
        public const float DefaultTowerFireInterval = 1f;

        /// <summary>How much health one shot takes, by default.</summary>
        public const int DefaultTowerDamage = 1;

        /// <summary>The health every enemy comes with, by default.</summary>
        public const int DefaultEnemyHealth = 3;

        /// <summary>How many steps a tower reaches. A battle refuses less than 0.</summary>
        public int TowerRange { get; set; } = DefaultTowerRange;

        /// <summary>Seconds between two shots of the same tower. A battle refuses 0 or less, or a number that isn't finite.</summary>
        public float TowerFireInterval { get; set; } = DefaultTowerFireInterval;

        /// <summary>How much health one shot takes. A battle refuses less than 1.</summary>
        public int TowerDamage { get; set; } = DefaultTowerDamage;

        /// <summary>The health every enemy comes with. A battle refuses less than 1.</summary>
        public int EnemyHealth { get; set; } = DefaultEnemyHealth;

        // Money. Spec: Specs/money.md.

        /// <summary>The money the player has at the start of a battle, by default.</summary>
        public const int DefaultStartingMoney = 50;

        /// <summary>What one tower costs, by default.</summary>
        public const int DefaultTowerCost = 20;

        /// <summary>What each enemy destroyed by a tower earns, by default.</summary>
        public const int DefaultKillReward = 5;

        /// <summary>The money the player has at the start of a battle. A battle refuses less than 0.</summary>
        public int StartingMoney { get; set; } = DefaultStartingMoney;

        /// <summary>What one tower costs. A battle refuses less than 0; 0 makes towers free.</summary>
        public int TowerCost { get; set; } = DefaultTowerCost;

        /// <summary>What each enemy destroyed by a tower earns. A battle refuses less than 0.</summary>
        public int KillReward { get; set; } = DefaultKillReward;
    }
}
