using System;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/money.md: earning and spending money.
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    //
    // Most tests use the level of Core/Tests/TowerTests.cs: 9 by 3 cells, a straight lane from 0,1 to 8,1. A tower
    // on 4,0 reaches lane cells 2,1 to 6,1; it hits an enemy that came at 0 s at 0.75, 1.75 and 2.75 s, and the
    // third hit destroys an enemy of the default 3 health. The enemy would reach the goal at 4 s.
    public class MoneyTests
    {
        private static Level Field() => new Level(9, 3, new Lane(new Cell(0, 1), new Cell(8, 1)));

        private static Battle Make(BattleSettings settings = null) => Battle.ForLevel(Field(), settings ?? new BattleSettings());

        private static void Place(Battle battle, int x, int y)
        {
            Assert.That(battle.PlaceTower(new Cell(x, y)), Is.EqualTo(TowerPlacement.Placed), $"a tower on {x},{y}");
        }

        private static bool Over(Battle battle) => battle.Phase == BattlePhase.Won || battle.Phase == BattlePhase.Lost;

        /// <summary>Plays until the battle is won or lost, in steps of a sixtieth of a second, as frames do.</summary>
        private static void PlayToTheEnd(Battle battle)
        {
            for (var i = 0; i < 60 * 3600 && !Over(battle); i++) battle.Advance(1f / 60f);
            Assert.That(Over(battle), Is.True, "the battle ends within an hour of game time");
        }

        [Test]
        public void TheDefaultsAreFiftyToStartTwentyATowerAndFiveAKill()
        {
            Assert.That(BattleSettings.DefaultStartingMoney, Is.EqualTo(50));
            Assert.That(BattleSettings.DefaultTowerCost, Is.EqualTo(20));
            Assert.That(BattleSettings.DefaultKillReward, Is.EqualTo(5));

            var settings = new BattleSettings();
            Assert.That(settings.StartingMoney, Is.EqualTo(50));
            Assert.That(settings.TowerCost, Is.EqualTo(20));
            Assert.That(settings.KillReward, Is.EqualTo(5));

            var battle = Battle.ForLevel(Field(), settings);
            Assert.That(battle.StartingMoney, Is.EqualTo(50));
            Assert.That(battle.TowerCost, Is.EqualTo(20));
            Assert.That(battle.KillReward, Is.EqualTo(5));
            Assert.That(battle.Money, Is.EqualTo(50), "the player starts with the starting money");

            var laneOnly = new Battle(Field().Lane);
            Assert.That(laneOnly.Money, Is.EqualTo(50), "a battle made without settings uses the defaults");
            Assert.That(laneOnly.TowerCost, Is.EqualTo(20));
            Assert.That(laneOnly.KillReward, Is.EqualTo(5));
        }

        [Test]
        public void ABattleKeepsTheMoneyNumbersItWasMadeWith()
        {
            var settings = new BattleSettings { StartingMoney = 100, TowerCost = 30, KillReward = 7 };
            var battle = Battle.ForLevel(Field(), settings);
            settings.StartingMoney = 1;
            settings.TowerCost = 99;
            settings.KillReward = 0;
            Assert.That(battle.StartingMoney, Is.EqualTo(100), "changing the settings afterwards changes only later battles");
            Assert.That(battle.TowerCost, Is.EqualTo(30));
            Assert.That(battle.KillReward, Is.EqualTo(7));
            Assert.That(battle.Money, Is.EqualTo(100));
            Place(battle, 4, 0);
            Assert.That(battle.Money, Is.EqualTo(70), "the tower costs what the battle was made with");
            Assert.That(Battle.ForLevel(Field(), settings).Money, Is.EqualTo(1));
            Assert.That(new BattleSettings().StartingMoney, Is.EqualTo(50), "nor the defaults");
        }

        [Test]
        public void ABattleRefusesMoneyNumbersBelowZeroAndAllowsZero()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Battle.ForLevel(Field(), new BattleSettings { StartingMoney = -1 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Battle.ForLevel(Field(), new BattleSettings { TowerCost = -1 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Battle.ForLevel(Field(), new BattleSettings { KillReward = -1 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(Field().Lane, new BattleSettings { StartingMoney = -5 }),
                "a battle made with a lane alone checks them too");
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(Field().Lane, new BattleSettings { TowerCost = -5 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(Field().Lane, new BattleSettings { KillReward = -5 }));

            var zero = Battle.ForLevel(Field(), new BattleSettings { StartingMoney = 0, TowerCost = 0, KillReward = 0 });
            Assert.That(zero.StartingMoney, Is.EqualTo(0));
            Assert.That(zero.TowerCost, Is.EqualTo(0));
            Assert.That(zero.KillReward, Is.EqualTo(0));
            Assert.That(zero.Money, Is.EqualTo(0));
        }

        [Test]
        public void ATowerCostsTwentyAndWithoutEnoughMoneyItIsRefusedAndNothingIsSpent()
        {
            var battle = Make();
            Place(battle, 4, 0);
            Assert.That(battle.Money, Is.EqualTo(30));
            Place(battle, 4, 2);
            Assert.That(battle.Money, Is.EqualTo(10));

            Assert.That(battle.PlaceTower(new Cell(2, 0)), Is.EqualTo(TowerPlacement.NotEnoughMoney), "10 is less than 20");
            Assert.That(battle.Money, Is.EqualTo(10), "a refused tower costs nothing");
            Assert.That(battle.Towers.Count, Is.EqualTo(2));
            Assert.That(battle.TowersRefused, Is.EqualTo(1), "the refusal is counted like any other");
            Assert.That(battle.PlaceTower(new Cell(2, 0)), Is.EqualTo(TowerPlacement.NotEnoughMoney), "asking again changes nothing");
            Assert.That(battle.Money, Is.EqualTo(10));
            Assert.That(battle.TowersRefused, Is.EqualTo(2));
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Waiting), "spending starts nothing");
        }

        [Test]
        public void ExactlyEnoughMoneyBuysATowerAndLeavesNothing()
        {
            var battle = Make(new BattleSettings { StartingMoney = 40 });
            Place(battle, 4, 0);
            Place(battle, 4, 2);
            Assert.That(battle.Money, Is.EqualTo(0));
            Assert.That(battle.PlaceTower(new Cell(2, 0)), Is.EqualTo(TowerPlacement.NotEnoughMoney));
            Assert.That(battle.Money, Is.EqualTo(0), "money never goes below 0");
            Assert.That(battle.Towers.Count, Is.EqualTo(2));

            var poor = Make(new BattleSettings { StartingMoney = 19 });
            Assert.That(poor.PlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.NotEnoughMoney), "19 is one short");
            Assert.That(poor.Money, Is.EqualTo(19));
            Assert.That(poor.Towers, Is.Empty);
        }

        [Test]
        public void AnyOtherRefusalCostsNothingAndComesBeforeTheMoney()
        {
            var battle = Make();
            Place(battle, 4, 0);
            Assert.That(battle.PlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.OnTower));
            Assert.That(battle.PlaceTower(new Cell(4, 1)), Is.EqualTo(TowerPlacement.OnLane));
            Assert.That(battle.PlaceTower(new Cell(9, 0)), Is.EqualTo(TowerPlacement.OutsideLevel));
            Assert.That(battle.Money, Is.EqualTo(30), "only a tower that stands costs money");

            // With no money left, a cell that is not free still says why it is not free.
            var broke = Make(new BattleSettings { StartingMoney = 0 });
            Assert.That(broke.PlaceTower(new Cell(4, 1)), Is.EqualTo(TowerPlacement.OnLane));
            Assert.That(broke.PlaceTower(new Cell(9, 0)), Is.EqualTo(TowerPlacement.OutsideLevel));
            Assert.That(broke.PlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.NotEnoughMoney));
            Assert.That(broke.TowersRefused, Is.EqualTo(3));

            var laneOnly = new Battle(Field().Lane);
            Assert.That(laneOnly.PlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.OutsideLevel));
            Assert.That(laneOnly.Money, Is.EqualTo(50));
        }

        [Test]
        public void AnEnemyDestroyedByATowerEarnsFiveTheMomentItIsDestroyed()
        {
            var battle = Make();
            Place(battle, 4, 0);
            battle.SendEnemy();
            battle.Advance(2.7f);
            Assert.That(battle.Money, Is.EqualTo(30), "hits earn nothing, only the kill");
            battle.Advance(0.1f); // 2.8 s: destroyed at 2.75 s
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(1));
            Assert.That(battle.Money, Is.EqualTo(35));

            battle.SendEnemy();
            battle.Advance(3f);
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(2));
            Assert.That(battle.Money, Is.EqualTo(40), "5 for each enemy destroyed");
            battle.Advance(10f);
            Assert.That(battle.Money, Is.EqualTo(40), "nothing is earned while nothing happens");
        }

        [Test]
        public void AnEnemyKilledByTwoTowersEarnsFiveOnce()
        {
            var battle = Make();
            Place(battle, 4, 0);
            Place(battle, 4, 2);
            battle.SendEnemy();
            battle.Advance(2f); // both hit at 0.75 s, one finishes it at 1.75 s
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(1));
            Assert.That(battle.Money, Is.EqualTo(15));
        }

        [Test]
        public void AnEnemyThatReachesTheGoalEarnsNothing()
        {
            // 100 health: the tower hits the enemy five times, but it reaches the goal at 4 s.
            var battle = Make(new BattleSettings { EnemyHealth = 100 });
            Place(battle, 4, 0);
            battle.SendEnemy();
            battle.Advance(5f);
            Assert.That(battle.EnemiesArrived, Is.EqualTo(1));
            Assert.That(battle.GoalHealth, Is.EqualTo(9));
            Assert.That(battle.Money, Is.EqualTo(30), "an enemy that arrives earns nothing, however often it was hit");

            var noTowers = Make();
            noTowers.SendEnemy();
            noTowers.Advance(5f);
            Assert.That(noTowers.EnemiesArrived, Is.EqualTo(1));
            Assert.That(noTowers.Money, Is.EqualTo(50), "and costs no money");
        }

        [Test]
        public void MoneyEarnedCanBeSpentAtOnce()
        {
            var battle = Make(new BattleSettings { StartingMoney = 20, KillReward = 20 });
            Place(battle, 4, 0);
            Assert.That(battle.Money, Is.EqualTo(0));
            Assert.That(battle.PlaceTower(new Cell(4, 2)), Is.EqualTo(TowerPlacement.NotEnoughMoney));
            battle.SendEnemy();
            battle.Advance(2.8f);
            Assert.That(battle.Money, Is.EqualTo(20), "the reward comes from the settings");
            Assert.That(battle.PlaceTower(new Cell(4, 2)), Is.EqualTo(TowerPlacement.Placed), "money earned buys a tower");
            Assert.That(battle.Money, Is.EqualTo(0));
            Assert.That(battle.Towers.Count, Is.EqualTo(2));
        }

        [Test]
        public void TheCostAndTheRewardComeFromTheSettings()
        {
            var battle = Make(new BattleSettings { StartingMoney = 10, TowerCost = 7, KillReward = 3 });
            Place(battle, 4, 0);
            Assert.That(battle.Money, Is.EqualTo(3));
            Assert.That(battle.PlaceTower(new Cell(4, 2)), Is.EqualTo(TowerPlacement.NotEnoughMoney));
            battle.SendEnemy();
            battle.Advance(2.8f);
            Assert.That(battle.Money, Is.EqualTo(6));

            var free = Make(new BattleSettings { StartingMoney = 0, TowerCost = 0, KillReward = 0 });
            Place(free, 4, 0);
            Place(free, 4, 2);
            Place(free, 2, 0);
            Assert.That(free.Money, Is.EqualTo(0), "towers that cost 0 are free");
            free.SendEnemy();
            free.Advance(3f);
            Assert.That(free.EnemiesDestroyed, Is.EqualTo(1));
            Assert.That(free.Money, Is.EqualTo(0), "a reward of 0 earns nothing");
        }

        [Test]
        public void WithoutTowersTheMainLevelIsLostAndTheMoneyIsUntouched()
        {
            var battle = Battle.ForLevel(Level.Main, new BattleSettings());
            Assert.That(battle.Money, Is.EqualTo(50));
            Assert.That(battle.StartWaves(), Is.True);
            PlayToTheEnd(battle);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Lost));
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(0));
            Assert.That(battle.Money, Is.EqualTo(50), "enemies that reach the goal earn nothing");
            Assert.That(battle.PlaceTower(new Cell(10, 11)), Is.EqualTo(TowerPlacement.BattleOver));
            Assert.That(battle.Money, Is.EqualTo(50), "a tower refused after the end costs nothing");
        }

        [Test]
        public void WithTowersOnTenElevenAndElevenElevenTheMainLevelIsWon()
        {
            var battle = Battle.ForLevel(Level.Main, new BattleSettings());
            Assert.That(battle.PlaceTower(new Cell(10, 11)), Is.EqualTo(TowerPlacement.Placed));
            Assert.That(battle.PlaceTower(new Cell(11, 11)), Is.EqualTo(TowerPlacement.Placed));
            Assert.That(battle.Money, Is.EqualTo(10), "50 less two towers of 20");
            Assert.That(battle.PlaceTower(new Cell(4, 4)), Is.EqualTo(TowerPlacement.NotEnoughMoney), "a third is too dear at the start");
            Assert.That(battle.Towers.Count, Is.EqualTo(2));

            Assert.That(battle.StartWaves(), Is.True);
            PlayToTheEnd(battle);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Won));
            Assert.That(battle.EnemiesDestroyed + battle.EnemiesArrived, Is.EqualTo(25), "every enemy of the three waves is gone");
            Assert.That(battle.EnemiesDestroyed, Is.GreaterThan(0));
            Assert.That(battle.Money, Is.EqualTo(10 + 5 * battle.EnemiesDestroyed), "5 for each enemy the towers destroyed");
            // Under the rules of Specs/tower.md these two towers destroy 22 enemies and let 3 through.
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(22));
            Assert.That(battle.Money, Is.EqualTo(120));
            var money = battle.Money;
            battle.Advance(60f);
            Assert.That(battle.Money, Is.EqualTo(money), "nothing is earned after the end");
            Assert.That(battle.PlaceTower(new Cell(4, 4)), Is.EqualTo(TowerPlacement.BattleOver), "after the end the battle refuses towers as over, not for money");
            Assert.That(battle.Money, Is.EqualTo(money));
        }

        [Test]
        public void OneBigStepOfTimeEarnsWhatManySmallStepsEarn()
        {
            Battle Run(bool small)
            {
                var b = Battle.ForLevel(Level.Main, new BattleSettings());
                Place(b, 10, 11);
                Place(b, 11, 11);
                b.StartWaves();
                if (small)
                    for (var i = 0; i < 400; i++) b.Advance(0.1f);
                else
                    b.Advance(40f);
                return b;
            }

            var big = Run(false);
            var many = Run(true);
            Assert.That(big.EnemiesDestroyed, Is.GreaterThan(0), "the towers destroyed some");
            Assert.That(big.Money, Is.EqualTo(10 + 5 * big.EnemiesDestroyed));
            Assert.That(many.Money, Is.EqualTo(big.Money));
            Assert.That(many.EnemiesDestroyed, Is.EqualTo(big.EnemiesDestroyed));
        }
    }
}
