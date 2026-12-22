using System;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/enemy-walk.md: enemies on a lane, and the goal's health.
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    public class GoalHealthTests
    {
        private const float Near = 0.001f;
        private const float MainTrip = 15.8f; // a little more than the 15.749 s an enemy takes on the main lane

        [Test]
        public void ABattleStartsWithTenHealthAndNoEnemies()
        {
            var battle = new Battle(Level.Main.Lane);
            Assert.That(battle.Lane, Is.SameAs(Level.Main.Lane));
            Assert.That(battle.StartingGoalHealth, Is.EqualTo(10));
            Assert.That(battle.GoalHealth, Is.EqualTo(10));
            Assert.That(battle.Enemies, Is.Empty);
            Assert.That(battle.EnemiesArrived, Is.EqualTo(0));
            Assert.Throws<ArgumentNullException>(() => new Battle(null));
        }

        [Test]
        public void TimePassingWithoutEnemiesChangesNothing()
        {
            var battle = new Battle(Level.Main.Lane);
            battle.Advance(100f);
            Assert.That(battle.GoalHealth, Is.EqualTo(10));
            Assert.That(battle.Enemies, Is.Empty, "no enemy comes unless one is sent");
            Assert.That(battle.EnemiesArrived, Is.EqualTo(0));
        }

        [Test]
        public void ASentEnemyStandsOnTheSpawnUntilTimePasses()
        {
            var battle = new Battle(Level.Main.Lane);
            var enemy = battle.SendEnemy();
            Assert.That(battle.Enemies, Is.EqualTo(new[] { enemy }));
            Assert.That(enemy.X, Is.EqualTo(3f).Within(Near));
            Assert.That(enemy.Y, Is.EqualTo(2f).Within(Near));
            Assert.That(enemy.Walked, Is.EqualTo(0f));
            battle.Advance(1f);
            Assert.That(enemy.Walked, Is.EqualTo(2f).Within(Near));
            Assert.That(enemy.Y, Is.EqualTo(4f).Within(Near));
        }

        [Test]
        public void AnEnemyThatReachesTheGoalDisappearsAndCostsOneHealth()
        {
            var battle = new Battle(Level.Main.Lane);
            var enemy = battle.SendEnemy();
            battle.Advance(15.7f);
            Assert.That(battle.Enemies, Is.EqualTo(new[] { enemy }), "still walking after 15.7 s");
            Assert.That(battle.GoalHealth, Is.EqualTo(10));
            Assert.That(battle.EnemiesArrived, Is.EqualTo(0));
            battle.Advance(0.1f);
            Assert.That(battle.Enemies, Is.Empty, "gone once it reaches the goal");
            Assert.That(battle.GoalHealth, Is.EqualTo(9));
            Assert.That(battle.EnemiesArrived, Is.EqualTo(1));
            Assert.That(enemy.ReachedGoal, Is.True);
            battle.Advance(100f);
            Assert.That(battle.GoalHealth, Is.EqualTo(9), "an enemy costs health only once");
            Assert.That(battle.EnemiesArrived, Is.EqualTo(1));
        }

        [Test]
        public void EnemiesWalkOnTheirOwnInTheOrderTheyWereSent()
        {
            var battle = new Battle(Level.Main.Lane);
            var first = battle.SendEnemy();
            battle.Advance(5f);
            var second = battle.SendEnemy();
            Assert.That(battle.Enemies, Is.EqualTo(new[] { first, second }));
            battle.Advance(1f);
            Assert.That(first.Walked, Is.EqualTo(12f).Within(Near));
            Assert.That(second.Walked, Is.EqualTo(2f).Within(Near));

            battle.Advance(MainTrip - 6f);
            Assert.That(battle.Enemies, Is.EqualTo(new[] { second }), "the first one arrived, the second walks on");
            Assert.That(battle.GoalHealth, Is.EqualTo(9));
            battle.Advance(5f);
            Assert.That(battle.Enemies, Is.Empty);
            Assert.That(battle.GoalHealth, Is.EqualTo(8));
            Assert.That(battle.EnemiesArrived, Is.EqualTo(2));
        }

        [Test]
        public void EnemiesSentTogetherArriveTogether()
        {
            var battle = new Battle(Level.Main.Lane);
            for (var i = 0; i < 3; i++) battle.SendEnemy();
            Assert.That(battle.Enemies.Count, Is.EqualTo(3));
            battle.Advance(MainTrip);
            Assert.That(battle.Enemies, Is.Empty);
            Assert.That(battle.GoalHealth, Is.EqualTo(7));
            Assert.That(battle.EnemiesArrived, Is.EqualTo(3));
        }

        [Test]
        public void TenEnemiesTakeTheHealthToZeroAndItGoesNoLower()
        {
            var battle = new Battle(Level.Main.Lane);
            for (var i = 0; i < 9; i++) battle.SendEnemy();
            battle.Advance(MainTrip);
            Assert.That(battle.GoalHealth, Is.EqualTo(1));
            battle.SendEnemy();
            battle.Advance(MainTrip);
            Assert.That(battle.GoalHealth, Is.EqualTo(0));
            for (var i = 0; i < 2; i++) battle.SendEnemy();
            battle.Advance(MainTrip);
            Assert.That(battle.GoalHealth, Is.EqualTo(0), "never below 0");
            // Changed by Specs/waves.md: at 0 the battle is lost and no enemy can be sent any more, so how many
            // arrived after that is no longer checked here (Core/Tests/WavesTests.cs does).
            Assert.That(battle.Enemies, Is.Empty);
        }

        [Test]
        public void NegativeTimeIsRefusedAndChangesNothing()
        {
            var battle = new Battle(Level.Main.Lane);
            var enemy = battle.SendEnemy();
            battle.Advance(1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => battle.Advance(-1f));
            Assert.That(enemy.Walked, Is.EqualTo(2f).Within(Near));
            Assert.That(battle.Enemies, Is.EqualTo(new[] { enemy }));
            Assert.That(battle.GoalHealth, Is.EqualTo(10));
        }

        [Test]
        public void ManySmallStepsArriveLikeOneBigStep()
        {
            var battle = new Battle(new Lane(new Cell(0, 0), new Cell(2, 0), new Cell(2, 2)));
            battle.SendEnemy();
            var steps = 0;
            while (battle.Enemies.Count > 0)
            {
                Assert.That(steps++, Is.LessThan(1000), "the enemy never arrives");
                battle.Advance(0.01f);
            }
            // 4 steps with one corner rounded: 3.785 cells, 1.893 s.
            Assert.That(steps * 0.01f, Is.EqualTo(1.9f).Within(0.011f));
            Assert.That(battle.GoalHealth, Is.EqualTo(9));
        }
    }
}
