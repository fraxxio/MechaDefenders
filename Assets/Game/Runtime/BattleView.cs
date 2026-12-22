using UnityEngine;

namespace RoboDefenders.Game
{
    /// <summary>
    /// Shows the enemies of the running level and lets game time pass for them. Holds a Core
    /// <see cref="RoboDefenders.Core.Battle"/> on the level's lane; the rules are there.
    /// Spec: Specs/enemy-walk.md.
    /// </summary>
    /// <remarks>Stub: the builder of Specs/enemy-walk.md fills it in and puts it in MainLevel, outside the Level object.</remarks>
    public sealed class BattleView : MonoBehaviour
    {
        /// <summary>The name of every object that shows an enemy.</summary>
        public const string EnemyName = "Enemy";

        /// <summary>The goal's health.</summary>
        public int GoalHealth => 0;

        /// <summary>How many enemies are on the lane now.</summary>
        public int EnemiesOnLane => 0;

        /// <summary>How many enemies have reached the goal since the level started.</summary>
        public int EnemiesArrived => 0;

        /// <summary>How far, in cells along its path, the enemy nearest the goal has walked. 0 with no enemy on the lane.</summary>
        public float LeadWalked => 0f;

        /// <summary>Sends one enemy from the spawn.</summary>
        public void SendEnemy()
        {
        }
    }
}
