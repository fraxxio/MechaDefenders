using System;
using System.Collections.Generic;

namespace RoboDefenders.Core
{
    /// <summary>
    /// The enemies on a lane and the health of its goal. Spec: Specs/enemy-walk.md.
    /// </summary>
    public sealed class Battle
    {
        private readonly List<Enemy> enemies = new List<Enemy>();

        /// <summary>A battle on this lane with the default <see cref="BattleSettings"/>.</summary>
        public Battle(Lane lane) : this(lane, new BattleSettings())
        {
        }

        /// <summary>
        /// A battle on this lane with these numbers: full goal health, no enemies. It keeps the numbers it is made with.
        /// A null lane or settings throws <see cref="ArgumentNullException"/>; an enemy speed of 0 or less, a starting
        /// health below 1 or a cost below 0 throws <see cref="ArgumentOutOfRangeException"/>.
        /// </summary>
        public Battle(Lane lane, BattleSettings settings)
        {
            Lane = lane ?? throw new ArgumentNullException(nameof(lane));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (!(settings.EnemySpeed > 0f) || float.IsInfinity(settings.EnemySpeed))
                throw new ArgumentOutOfRangeException(nameof(settings), settings.EnemySpeed, "the enemy speed must be above 0");
            if (settings.StartingGoalHealth < 1)
                throw new ArgumentOutOfRangeException(nameof(settings), settings.StartingGoalHealth, "the goal's starting health must be at least 1");
            if (settings.HealthCostPerEnemy < 0)
                throw new ArgumentOutOfRangeException(nameof(settings), settings.HealthCostPerEnemy, "the health cost per enemy can't be below 0");
            // Copied, so changing the settings later changes only battles made later.
            EnemySpeed = settings.EnemySpeed;
            StartingGoalHealth = settings.StartingGoalHealth;
            HealthCostPerEnemy = settings.HealthCostPerEnemy;
            GoalHealth = StartingGoalHealth;
        }

        public Lane Lane { get; }

        /// <summary>The enemy speed this battle was made with, in cells per second.</summary>
        public float EnemySpeed { get; }

        /// <summary>The goal's health at the start of this battle.</summary>
        public int StartingGoalHealth { get; }

        /// <summary>How much health each enemy that reaches the goal costs in this battle.</summary>
        public int HealthCostPerEnemy { get; }

        /// <summary>The goal's health: starts at <see cref="StartingGoalHealth"/>, <see cref="HealthCostPerEnemy"/> less for each enemy that arrives, never below 0.</summary>
        public int GoalHealth { get; private set; }

        /// <summary>The enemies on the lane, in the order they were sent. An enemy that reaches the goal is no longer here.</summary>
        public IReadOnlyList<Enemy> Enemies => enemies;

        /// <summary>How many enemies have reached the goal, also those that arrived when health was already 0.</summary>
        public int EnemiesArrived { get; private set; }

        // Waves, win and lose. Spec: Specs/waves.md. Stubs: the builder makes them work.

        /// <summary>How many enemies each wave of this battle has, in order: a copy of <see cref="BattleSettings.WaveSizes"/>.</summary>
        public IReadOnlyList<int> WaveSizes => throw new NotImplementedException("Specs/waves.md");

        /// <summary>How many waves this battle has.</summary>
        public int WaveCount => throw new NotImplementedException("Specs/waves.md");

        /// <summary>Seconds between two enemies of the same wave in this battle.</summary>
        public float SpawnInterval => throw new NotImplementedException("Specs/waves.md");

        /// <summary>Seconds from the moment a wave is gone to the start of the next, in this battle.</summary>
        public float WaveBreak => throw new NotImplementedException("Specs/waves.md");

        /// <summary>Waiting for the start, running, won or lost.</summary>
        public BattlePhase Phase => throw new NotImplementedException("Specs/waves.md");

        /// <summary>The number of the wave that started last, from 1; 0 before the start. It stays during the break after it.</summary>
        public int Wave => throw new NotImplementedException("Specs/waves.md");

        /// <summary>
        /// Starts the waves: the first wave starts at once, and its first enemy comes at once. True if it started them;
        /// false, changing nothing, once they have started or the battle is over.
        /// </summary>
        public bool StartWaves() => throw new NotImplementedException("Specs/waves.md");

        /// <summary>Puts one new enemy, walking at <see cref="EnemySpeed"/>, on the centre of the spawn and returns it. It has not walked yet.</summary>
        public Enemy SendEnemy()
        {
            var enemy = new Enemy(Lane, EnemySpeed);
            enemies.Add(enemy);
            return enemy;
        }

        /// <summary>
        /// Lets this many seconds of game time pass for every enemy. Each one that reaches the goal leaves
        /// <see cref="Enemies"/> and costs the goal <see cref="HealthCostPerEnemy"/>. Negative time throws
        /// <see cref="ArgumentOutOfRangeException"/> and changes nothing.
        /// </summary>
        public void Advance(float seconds)
        {
            if (!(seconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "time can't run backwards");
            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                enemy.Advance(seconds);
                if (!enemy.ReachedGoal) continue;
                enemies.RemoveAt(i--);
                EnemiesArrived++;
                GoalHealth = Math.Max(0, GoalHealth - HealthCostPerEnemy);
            }
        }
    }

    /// <summary>Where a battle stands. Spec: Specs/waves.md.</summary>
    public enum BattlePhase
    {
        /// <summary>Before the waves are started. Enemies sent by hand still walk.</summary>
        Waiting,
        /// <summary>From the start of the first wave until the battle is won or lost, breaks included.</summary>
        Running,
        /// <summary>The last wave is gone and the goal has health left. Nothing moves or comes any more.</summary>
        Won,
        /// <summary>The goal's health reached 0. Nothing moves or comes any more.</summary>
        Lost,
    }
}
