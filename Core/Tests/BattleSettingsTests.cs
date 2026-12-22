using System;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/enemy-walk.md: the numbers of the rules, kept in BattleSettings and passed to a battle.
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    public class BattleSettingsTests
    {
        private const float Near = 0.001f;

        // A straight lane of 9 cells: a path of 8 cells, 4 s at the default speed.
        private static Lane Straight() => new Lane(new Cell(0, 0), new Cell(8, 0));

        [Test]
        public void TheDefaultsAreTwoCellsPerSecondTenHealthAndOneHealthPerEnemy()
        {
            Assert.That(BattleSettings.DefaultEnemySpeed, Is.EqualTo(2f));
            Assert.That(BattleSettings.DefaultStartingGoalHealth, Is.EqualTo(10));
            Assert.That(BattleSettings.DefaultHealthCostPerEnemy, Is.EqualTo(1));

            var settings = new BattleSettings();
            Assert.That(settings.EnemySpeed, Is.EqualTo(2f));
            Assert.That(settings.StartingGoalHealth, Is.EqualTo(10));
            Assert.That(settings.HealthCostPerEnemy, Is.EqualTo(1));

            var battle = new Battle(Straight());
            Assert.That(battle.EnemySpeed, Is.EqualTo(2f), "a battle made without settings uses the defaults");
            Assert.That(battle.StartingGoalHealth, Is.EqualTo(10));
            Assert.That(battle.HealthCostPerEnemy, Is.EqualTo(1));
            Assert.That(battle.GoalHealth, Is.EqualTo(10));
        }

        [Test]
        public void ABattleMadeWithOtherNumbersFollowsThem()
        {
            var settings = new BattleSettings { EnemySpeed = 4f, StartingGoalHealth = 7, HealthCostPerEnemy = 2 };
            var battle = new Battle(Straight(), settings);
            Assert.That(battle.EnemySpeed, Is.EqualTo(4f));
            Assert.That(battle.StartingGoalHealth, Is.EqualTo(7));
            Assert.That(battle.HealthCostPerEnemy, Is.EqualTo(2));
            Assert.That(battle.GoalHealth, Is.EqualTo(7));

            var enemy = battle.SendEnemy();
            Assert.That(enemy.Speed, Is.EqualTo(4f));
            battle.Advance(1f);
            Assert.That(enemy.Walked, Is.EqualTo(4f).Within(Near), "4 cells per second");
            Assert.That(enemy.X, Is.EqualTo(4f).Within(Near));
            battle.Advance(0.99f);
            Assert.That(battle.Enemies, Is.EqualTo(new[] { enemy }), "not there after 1.99 s");
            Assert.That(battle.GoalHealth, Is.EqualTo(7));
            battle.Advance(0.01f);
            Assert.That(battle.Enemies, Is.Empty, "there after 2 s");
            Assert.That(battle.GoalHealth, Is.EqualTo(5), "an arriving enemy costs 2");
            Assert.That(battle.EnemiesArrived, Is.EqualTo(1));
        }

        [Test]
        public void ACostLargerThanWhatIsLeftTakesTheHealthToZeroAndNoLower()
        {
            var battle = new Battle(Straight(), new BattleSettings { StartingGoalHealth = 5, HealthCostPerEnemy = 3 });
            battle.SendEnemy();
            battle.Advance(5f);
            Assert.That(battle.GoalHealth, Is.EqualTo(2));
            battle.SendEnemy();
            battle.Advance(5f);
            Assert.That(battle.GoalHealth, Is.EqualTo(0), "2 - 3 stops at 0");
            battle.SendEnemy();
            battle.Advance(5f);
            Assert.That(battle.GoalHealth, Is.EqualTo(0));
            // Changed by Specs/waves.md: at 0 the battle is lost and the third enemy is never sent, so how many
            // arrived is no longer checked here (Core/Tests/WavesTests.cs does).
        }

        [Test]
        public void ACostOfZeroLeavesTheHealthAlone()
        {
            var battle = new Battle(Straight(), new BattleSettings { HealthCostPerEnemy = 0 });
            battle.SendEnemy();
            battle.Advance(5f);
            Assert.That(battle.Enemies, Is.Empty, "the enemy still disappears at the goal");
            Assert.That(battle.EnemiesArrived, Is.EqualTo(1));
            Assert.That(battle.GoalHealth, Is.EqualTo(10));
        }

        [Test]
        public void ABattleKeepsTheNumbersItWasMadeWith()
        {
            var settings = new BattleSettings { EnemySpeed = 1f, StartingGoalHealth = 6, HealthCostPerEnemy = 2 };
            var battle = new Battle(Straight(), settings);
            settings.EnemySpeed = 8f;
            settings.StartingGoalHealth = 20;
            settings.HealthCostPerEnemy = 5;
            Assert.That(battle.EnemySpeed, Is.EqualTo(1f));
            Assert.That(battle.StartingGoalHealth, Is.EqualTo(6));
            Assert.That(battle.HealthCostPerEnemy, Is.EqualTo(2));
            var enemy = battle.SendEnemy();
            battle.Advance(1f);
            Assert.That(enemy.Walked, Is.EqualTo(1f).Within(Near), "still 1 cell per second");
            battle.Advance(8f);
            Assert.That(battle.GoalHealth, Is.EqualTo(4), "6 - 2");

            var next = new Battle(Straight(), settings);
            Assert.That(next.GoalHealth, Is.EqualTo(20), "a battle made afterwards gets the new numbers");
            Assert.That(next.EnemySpeed, Is.EqualTo(8f));
        }

        [Test]
        public void NumbersThatMakeNoSenseAreRefused()
        {
            var lane = Straight();
            Assert.Throws<ArgumentNullException>(() => new Battle(lane, null));
            Assert.Throws<ArgumentNullException>(() => new Battle(null, new BattleSettings()));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(lane, new BattleSettings { EnemySpeed = 0f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(lane, new BattleSettings { EnemySpeed = -2f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(lane, new BattleSettings { StartingGoalHealth = 0 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(lane, new BattleSettings { HealthCostPerEnemy = -1 }));

            var smallest = new Battle(lane, new BattleSettings { EnemySpeed = 0.1f, StartingGoalHealth = 1, HealthCostPerEnemy = 0 });
            Assert.That(smallest.GoalHealth, Is.EqualTo(1), "the smallest numbers allowed");
        }
    }
}
