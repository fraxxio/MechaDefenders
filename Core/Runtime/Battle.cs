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
}
