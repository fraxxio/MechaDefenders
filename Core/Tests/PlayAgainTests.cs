using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/hud.md: Play again, Battle.Restart().
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    //
    // The small level is the one of Core/Tests/TowerTests.cs: 9 by 3 cells, a straight lane from 0,1 to 8,1, the
    // character starting on the spawn 0,1. An enemy takes 4 s to the goal. With one wave of 3 enemies, a goal health
    // of 2 and a tower on 4,0, the tower destroys the first enemy and the other two arrive: the battle is lost.
    public class PlayAgainTests
    {
        private static Level Field() => new Level(9, 3, new Lane(new Cell(0, 1), new Cell(8, 1)));

        private static BattleSettings Short() => new BattleSettings { WaveSizes = new[] { 3 }, StartingGoalHealth = 2 };

        private static bool Over(Battle battle) => battle.Phase == BattlePhase.Won || battle.Phase == BattlePhase.Lost;

        /// <summary>Plays until the battle is won or lost, in steps of a sixtieth of a second, as frames do; returns the seconds it took.</summary>
        private static float PlayToTheEnd(Battle battle)
        {
            var seconds = 0f;
            for (var i = 0; i < 60 * 3600 && !Over(battle); i++)
            {
                battle.Advance(1f / 60f);
                seconds += 1f / 60f;
            }
            Assert.That(Over(battle), Is.True, "the battle ends within an hour of game time");
            return seconds;
        }

        /// <summary>Everything the player sees of a game that has ended.</summary>
        private static string Summary(Battle battle, float seconds) =>
            $"{battle.Phase} after {seconds:F2} s, wave {battle.Wave}, health {battle.GoalHealth}, money {battle.Money}, " +
            $"arrived {battle.EnemiesArrived}, destroyed {battle.EnemiesDestroyed}, on the lane {battle.Enemies.Count}, towers {battle.Towers.Count}";

        /// <summary>The battle is as it was when it was made.</summary>
        private static void AssertFresh(Battle battle, int health, int money, string when)
        {
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Waiting), $"waiting for the start {when}");
            Assert.That(battle.Wave, Is.EqualTo(0), $"wave 0 {when}");
            Assert.That(battle.GoalHealth, Is.EqualTo(health), $"full health {when}");
            Assert.That(battle.Money, Is.EqualTo(money), $"the starting money {when}");
            Assert.That(battle.Towers, Is.Empty, $"no towers {when}");
            Assert.That(battle.Enemies, Is.Empty, $"no enemies {when}");
            Assert.That(battle.EnemiesArrived, Is.EqualTo(0), $"no enemy arrived {when}");
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(0), $"no enemy destroyed {when}");
            Assert.That(battle.TowersRefused, Is.EqualTo(0), $"no refusal {when}");
            if (battle.Player == null) return;
            Assert.That(battle.Player.X, Is.EqualTo(battle.Level.PlayerStart.X).Within(1e-4f), $"the character on its start cell {when}");
            Assert.That(battle.Player.Y, Is.EqualTo(battle.Level.PlayerStart.Y).Within(1e-4f), $"the character on its start cell {when}");
            Assert.That(battle.Player.Speed, Is.EqualTo(0f), $"the character stands still {when}");
            Assert.That(battle.Player.Facing, Is.EqualTo(0f).Within(1e-4f), $"the character faces away from the camera {when}");
        }

        [Test]
        public void PlayAgainChangesNothingBeforeTheBattleIsOver()
        {
            var battle = Battle.ForLevel(Field(), Short());
            Assert.That(battle.Restart(), Is.False, "a new battle is not over");
            AssertFresh(battle, 2, 50, "after a refused restart");

            Assert.That(battle.PlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.Placed));
            battle.Player.Advance(0f, 1f, 0.3f);
            var y = battle.Player.Y;
            battle.SendEnemy();
            battle.Advance(1f);
            Assert.That(battle.Restart(), Is.False, "waiting, with a tower and an enemy sent by hand");
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Waiting));
            Assert.That(battle.Towers.Count, Is.EqualTo(1), "the tower stays");
            Assert.That(battle.Money, Is.EqualTo(30), "the money stays");
            Assert.That(battle.Enemies.Count, Is.EqualTo(1), "the enemy stays");
            Assert.That(battle.Player.Y, Is.EqualTo(y), "the character stays");

            Assert.That(battle.StartWaves(), Is.True);
            battle.Advance(0.5f);
            Assert.That(battle.Restart(), Is.False, "running");
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Running));
            Assert.That(battle.Wave, Is.EqualTo(1));
            Assert.That(battle.Enemies.Count, Is.EqualTo(2), "the enemy sent by hand and the first of the wave");
            Assert.That(battle.Towers.Count, Is.EqualTo(1));
        }

        [Test]
        public void AfterALossPlayAgainBringsBackAFreshLevelAnyNumberOfTimes()
        {
            var battle = Battle.ForLevel(Field(), Short());
            string first = null;
            for (var game = 1; game <= 3; game++)
            {
                Assert.That(battle.PlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.Placed), $"game {game}: the cell is free again");
                Assert.That(battle.PlaceTower(new Cell(3, 1)), Is.EqualTo(TowerPlacement.OnLane), $"game {game}");
                battle.Player.Advance(1f, 1f, 0.5f);
                Assert.That(battle.StartWaves(), Is.True, $"game {game}: Start works again");
                var seconds = PlayToTheEnd(battle);
                Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Lost), $"game {game}");
                Assert.That(battle.EnemiesDestroyed, Is.GreaterThanOrEqualTo(1), $"game {game}");
                var summary = Summary(battle, seconds);
                if (first == null) first = summary;
                else Assert.That(summary, Is.EqualTo(first), $"game {game} plays as the first did");

                Assert.That(battle.Restart(), Is.True, $"after the loss of game {game}");
                AssertFresh(battle, 2, 50, $"after the loss of game {game}");
                Assert.That(battle.Restart(), Is.False, $"a fresh battle of game {game} is not over");

                battle.Advance(30f);
                Assert.That(battle.Enemies, Is.Empty, "nothing comes before the start, as in a new battle");
                Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Waiting));
            }
        }

        [Test]
        public void AfterAWinPlayAgainBringsBackAFreshLevelThatCanBeWonOrLostAgain()
        {
            // Specs/money.md: towers on 10,11 and 11,11 win the main level with 120 money, 22 destroyed, 3 arrived.
            var battle = Battle.ForLevel(Level.Main, new BattleSettings());
            string first = null;
            for (var game = 1; game <= 2; game++)
            {
                Assert.That(battle.PlaceTower(new Cell(10, 11)), Is.EqualTo(TowerPlacement.Placed), $"game {game}");
                Assert.That(battle.PlaceTower(new Cell(11, 11)), Is.EqualTo(TowerPlacement.Placed), $"game {game}");
                Assert.That(battle.Money, Is.EqualTo(10), $"game {game} started with 50");
                battle.StartWaves();
                var seconds = PlayToTheEnd(battle);
                Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Won), $"game {game}");
                Assert.That(battle.Money, Is.EqualTo(120), $"game {game}");
                Assert.That(battle.GoalHealth, Is.EqualTo(7), $"game {game}");
                var summary = Summary(battle, seconds);
                if (first == null) first = summary;
                else Assert.That(summary, Is.EqualTo(first), $"game {game} plays as the first did");

                Assert.That(battle.Restart(), Is.True, $"after the win of game {game}");
                AssertFresh(battle, 10, 50, $"after the win of game {game}");
                Assert.That(battle.Player.X, Is.EqualTo(6f).Within(1e-4f), "the main level's character starts on 6,3");
                Assert.That(battle.Player.Y, Is.EqualTo(3f).Within(1e-4f), "the main level's character starts on 6,3");
            }

            // Without towers the fresh level is lost in wave 2, with three enemies left on the lane, as a new one is.
            battle.StartWaves();
            PlayToTheEnd(battle);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Lost));
            Assert.That(battle.Wave, Is.EqualTo(2));
            Assert.That(battle.Enemies.Count, Is.EqualTo(3));
            Assert.That(battle.Restart(), Is.True, "after a loss that followed a win");
            AssertFresh(battle, 10, 50, "after the loss that followed a win");
            Assert.That(battle.WaveCount, Is.EqualTo(3));

            battle.Player.Advance(1f, 0f, 1f);
            Assert.That(battle.Player.X, Is.GreaterThan(6.5f), "the character walks again");
        }

        [Test]
        public void PlayAgainUsesTheNumbersTheBattleWasMadeWith()
        {
            var settings = new BattleSettings { WaveSizes = new[] { 3 }, StartingGoalHealth = 2, StartingMoney = 80, TowerCost = 25 };
            var battle = Battle.ForLevel(Field(), settings);
            settings.StartingGoalHealth = 9;
            settings.StartingMoney = 5;
            settings.TowerCost = 1;
            settings.WaveSizes[0] = 7;
            battle.StartWaves();
            PlayToTheEnd(battle);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Lost));

            Assert.That(battle.Restart(), Is.True);
            AssertFresh(battle, 2, 80, "after the restart");
            Assert.That(battle.StartingGoalHealth, Is.EqualTo(2));
            Assert.That(battle.StartingMoney, Is.EqualTo(80));
            Assert.That(battle.TowerCost, Is.EqualTo(25));
            Assert.That(battle.WaveSizes, Is.EqualTo(new[] { 3 }));
            Assert.That(battle.PlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.Placed));
            Assert.That(battle.Money, Is.EqualTo(55), "a tower still costs 25");
        }

        [Test]
        public void ABattleLostBeforeTheStartOrMadeFromALaneAlonePlaysAgainToo()
        {
            var lane = new Battle(Field().Lane, new BattleSettings { StartingGoalHealth = 1 });
            lane.SendEnemy();
            lane.Advance(5f);
            Assert.That(lane.Phase, Is.EqualTo(BattlePhase.Lost), "lost by an enemy sent by hand, before the start");
            Assert.That(lane.Restart(), Is.True);
            AssertFresh(lane, 1, 50, "after the restart of a battle of a lane alone");
            Assert.That(lane.Player, Is.Null, "still no character");
            Assert.That(lane.Level, Is.Null, "still no level");
            Assert.That(lane.StartWaves(), Is.True);
            Assert.That(lane.Enemies.Count, Is.EqualTo(1), "the first wave comes");

            var field = Battle.ForLevel(Field(), new BattleSettings { StartingGoalHealth = 2 });
            field.SendEnemy();
            field.SendEnemy();
            field.Advance(5f);
            Assert.That(field.Phase, Is.EqualTo(BattlePhase.Lost));
            Assert.That(field.Wave, Is.EqualTo(0));
            Assert.That(field.Restart(), Is.True);
            AssertFresh(field, 2, 50, "after the restart of a battle lost before the start");
            Assert.That(field.SendEnemy(), Is.Not.Null, "enemies can be sent again");
        }
    }
}
