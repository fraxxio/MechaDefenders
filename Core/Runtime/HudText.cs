using System;

namespace RoboDefenders.Core
{
    /// <summary>
    /// The words the HUD, the start panel, the end screen and building show, made from what a <see cref="Battle"/> holds now.
    /// The view only shows them. Every number comes from the battle, never from a constant here.
    /// Each method throws <see cref="ArgumentNullException"/> for a null battle. Specs: Specs/hud.md, Specs/build-tower.md.
    /// </summary>
    public static class HudText
    {
        /// <summary>The goal's health of its starting health, such as "Health 7/10".</summary>
        public static string Health(Battle battle)
        {
            Check(battle);
            return $"Health {battle.GoalHealth}/{battle.StartingGoalHealth}";
        }

        /// <summary>The price of a tower, such as "Tower 20" (<see cref="Battle.TowerCost"/>). Spec: Specs/build-tower.md.</summary>
        public static string Price(Battle battle)
        {
            Check(battle);
            return $"Tower {battle.TowerCost}";
        }

        /// <summary>
        /// Why a tower was not built, as a short message, or "" for <see cref="TowerPlacement.Placed"/>.
        /// Spec: Specs/build-tower.md.
        /// </summary>
        public static string Refusal(Battle battle, TowerPlacement placement)
        {
            Check(battle);
            switch (placement)
            {
                case TowerPlacement.BattleOver: return "The battle is over";
                case TowerPlacement.OutsideLevel: return "Can't build outside the level";
                case TowerPlacement.OnLane: return "Can't build on the lane";
                case TowerPlacement.OnTower: return "A tower already stands there";
                case TowerPlacement.OnPlayer: return "The character stands there";
                case TowerPlacement.NotEnoughMoney: return $"Not enough money: a tower costs {battle.TowerCost}, you have {battle.Money}";
                default: return "";
            }
        }

        /// <summary>The player's money, such as "Money 50".</summary>
        public static string Money(Battle battle)
        {
            Check(battle);
            return $"Money {battle.Money}";
        }

        /// <summary>The wave that started last of all waves, such as "Wave 2 of 3"; "Wave 0 of 3" before the start.</summary>
        public static string Wave(Battle battle)
        {
            Check(battle);
            return $"Wave {battle.Wave} of {battle.WaveCount}";
        }

        /// <summary>"You won" once the battle is won, "You lost" once it is lost, and "" before.</summary>
        public static string Outcome(Battle battle)
        {
            Check(battle);
            switch (battle.Phase)
            {
                case BattlePhase.Won: return "You won";
                case BattlePhase.Lost: return "You lost";
                default: return "";
            }
        }

        /// <summary>The health left of the starting health, such as "Health left: 7 of 10".</summary>
        public static string HealthLeft(Battle battle)
        {
            Check(battle);
            return $"Health left: {battle.GoalHealth} of {battle.StartingGoalHealth}";
        }

        /// <summary>How many enemies towers destroyed, such as "UFOs destroyed: 22".</summary>
        public static string Destroyed(Battle battle)
        {
            Check(battle);
            return $"UFOs destroyed: {battle.EnemiesDestroyed}";
        }

        private static void Check(Battle battle)
        {
            if (battle == null) throw new ArgumentNullException(nameof(battle));
        }
    }
}
