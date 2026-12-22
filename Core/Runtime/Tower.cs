using System;

namespace RoboDefenders.Core
{
    /// <summary>
    /// A tower standing on a cell of a battle's level. It shoots the enemy in reach that is closest to the goal.
    /// Towers are made by <see cref="Battle.PlaceTower"/>; the battle makes them fire. Spec: Specs/tower.md.
    /// </summary>
    public sealed class Tower
    {
        private readonly Battle battle;

        internal Tower(Battle battle, Cell cell)
        {
            this.battle = battle;
            Cell = cell;
        }

        /// <summary>The cell it stands on.</summary>
        public Cell Cell { get; }

        /// <summary>
        /// The enemy it aims at now: of the enemies on the lane within <see cref="Battle.TowerRange"/> steps, the one
        /// closest to the goal along the lane. Null when none is in reach. Also while it waits to fire again.
        /// </summary>
        public Enemy Target
        {
            get
            {
                Enemy target = null;
                // In the order they came, and only one further along replaces it: of two in the same spot, the first.
                foreach (var enemy in battle.Enemies)
                {
                    if (enemy.ReachedGoal || enemy.Health == 0) continue;
                    if (Cell.DistanceTo(enemy.Cell) > battle.TowerRange) continue;
                    if (target == null || enemy.Walked > target.Walked) target = enemy;
                }
                return target;
            }
        }

        /// <summary>How many shots it has fired since it was placed.</summary>
        public int Shots { get; private set; }

        /// <summary>The enemy its last shot hit, also once that enemy is destroyed; null before its first shot.</summary>
        public Enemy LastHit { get; private set; }

        /// <summary>Seconds until it can fire again; 0 when it is ready. It never goes below 0, so no shot is saved.</summary>
        internal double Reload { get; private set; }

        /// <summary>Lets this much time pass for its reload.</summary>
        internal void Wait(double seconds) => Reload = Math.Max(0.0, Reload - seconds);

        /// <summary>
        /// Fires at its target if it is ready (<paramref name="ready"/> absorbs rounding) and has one: the target
        /// loses <paramref name="damage"/>, and the reload starts. Returns the enemy hit, or null if it held its shot.
        /// </summary>
        internal Enemy Fire(double ready, int damage, double interval)
        {
            if (Reload > ready) return null;
            var target = Target;
            if (target == null) return null;
            target.Hit(damage);
            Shots++;
            LastHit = target;
            Reload = interval;
            return target;
        }
    }

    /// <summary>What <see cref="Battle.PlaceTower"/> did. Spec: Specs/tower.md.</summary>
    public enum TowerPlacement
    {
        /// <summary>The tower stands.</summary>
        Placed,
        /// <summary>Refused: the cell is outside the level, or the battle has no level.</summary>
        OutsideLevel,
        /// <summary>Refused: the cell is on the lane, the spawn and goal included.</summary>
        OnLane,
        /// <summary>Refused: a tower already stands there.</summary>
        OnTower,
        /// <summary>Refused: the battle is won or lost.</summary>
        BattleOver,
        /// <summary>Refused: the player has less money than a tower costs. Spec: Specs/money.md.</summary>
        NotEnoughMoney,
        /// <summary>Refused: the character's body is on the cell. Spec: Specs/move.md.</summary>
        OnPlayer,
    }
}
