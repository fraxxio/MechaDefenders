using System;

namespace RoboDefenders.Core
{
    /// <summary>
    /// A tower standing on a cell of a battle's level. It shoots the enemy in reach that is closest to the goal.
    /// Towers are made by <see cref="Battle.PlaceTower"/>. Spec: Specs/tower.md. Stub: not built yet.
    /// </summary>
    public sealed class Tower
    {
        private Tower()
        {
        }

        /// <summary>The cell it stands on.</summary>
        public Cell Cell => throw new NotImplementedException("Specs/tower.md");

        /// <summary>
        /// The enemy it aims at now: of the enemies on the lane within <see cref="Battle.TowerRange"/> steps, the one
        /// closest to the goal along the lane. Null when none is in reach. Also while it waits to fire again.
        /// </summary>
        public Enemy Target => throw new NotImplementedException("Specs/tower.md");

        /// <summary>How many shots it has fired since it was placed.</summary>
        public int Shots => throw new NotImplementedException("Specs/tower.md");

        /// <summary>The enemy its last shot hit, also once that enemy is destroyed; null before its first shot.</summary>
        public Enemy LastHit => throw new NotImplementedException("Specs/tower.md");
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
    }
}
