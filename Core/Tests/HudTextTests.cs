using System;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/hud.md: the words the HUD and the end screen show.
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    //
    // Most tests use the level of Core/Tests/TowerTests.cs: 9 by 3 cells, a straight lane from 0,1 to 8,1. An enemy
    // takes 4 s to reach the goal. A tower on 4,0 hits an enemy that came at 0 s at 0.75, 1.75 and 2.75 s, and the
    // third hit destroys an enemy of the default 3 health.
    public class HudTextTests
    {
        private static Level Field() => new Level(9, 3, new Lane(new Cell(0, 1), new Cell(8, 1)));

        private static Battle Make(BattleSettings settings = null) => Battle.ForLevel(Field(), settings ?? new BattleSettings());

        private static bool Over(Battle battle) => battle.Phase == BattlePhase.Won || battle.Phase == BattlePhase.Lost;

        /// <summary>Plays until the battle is won or lost, in steps of a sixtieth of a second, as frames do.</summary>
        private static void PlayToTheEnd(Battle battle)
        {
            for (var i = 0; i < 60 * 3600 && !Over(battle); i++) battle.Advance(1f / 60f);
            Assert.That(Over(battle), Is.True, "the battle ends within an hour of game time");
        }

        [Test]
        public void TheHealthReadsTheGoalsHealthOfItsStartingHealth()
        {
            var battle = Make();
            Assert.That(HudText.Health(battle), Is.EqualTo("Health 10/10"), "full health at the start");
            battle.SendEnemy();
            battle.Advance(4.1f);
            Assert.That(battle.GoalHealth, Is.EqualTo(9));
            Assert.That(HudText.Health(battle), Is.EqualTo("Health 9/10"), "at once after an enemy arrives");

            var other = Make(new BattleSettings { StartingGoalHealth = 25, HealthCostPerEnemy = 4 });
            Assert.That(HudText.Health(other), Is.EqualTo("Health 25/25"), "the numbers come from the battle");
            other.SendEnemy();
            other.Advance(4.1f);
            Assert.That(HudText.Health(other), Is.EqualTo("Health 21/25"));

            var last = Make(new BattleSettings { StartingGoalHealth = 1 });
            last.SendEnemy();
            last.Advance(4.1f);
            Assert.That(last.Phase, Is.EqualTo(BattlePhase.Lost));
            Assert.That(HudText.Health(last), Is.EqualTo("Health 0/1"), "0 once lost");
        }

        [Test]
        public void TheMoneyReadsWhatThePlayerHasNow()
        {
            Assert.That(HudText.Money(Make()), Is.EqualTo("Money 50"), "the starting money");

            var battle = Make(new BattleSettings { StartingMoney = 100, TowerCost = 30, KillReward = 7 });
            Assert.That(HudText.Money(battle), Is.EqualTo("Money 100"), "the numbers come from the battle");
            Assert.That(battle.PlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.Placed));
            Assert.That(HudText.Money(battle), Is.EqualTo("Money 70"), "at once after a tower is placed");
            battle.SendEnemy();
            battle.Advance(3f);
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(1));
            Assert.That(HudText.Money(battle), Is.EqualTo("Money 77"), "at once after a kill");

            Assert.That(HudText.Money(Make(new BattleSettings { StartingMoney = 0 })), Is.EqualTo("Money 0"));
        }

        [Test]
        public void TheWaveReadsTheWaveThatStartedLastOfAllWaves()
        {
            var battle = Make();
            Assert.That(HudText.Wave(battle), Is.EqualTo("Wave 0 of 3"), "before the start");
            battle.Advance(2f);
            Assert.That(HudText.Wave(battle), Is.EqualTo("Wave 0 of 3"), "still waiting");
            Assert.That(battle.StartWaves(), Is.True);
            Assert.That(HudText.Wave(battle), Is.EqualTo("Wave 1 of 3"), "at once after the start");
            // Wave 1: five enemies at 0 to 4 s, the last arrives at 8 s; the break ends at 13 s.
            battle.Advance(10f);
            Assert.That(battle.Wave, Is.EqualTo(1));
            Assert.That(battle.Enemies.Count, Is.EqualTo(0), "in the break");
            Assert.That(HudText.Wave(battle), Is.EqualTo("Wave 1 of 3"), "the wave stays during the break after it");
            battle.Advance(3.5f);
            Assert.That(battle.Wave, Is.EqualTo(2));
            Assert.That(HudText.Wave(battle), Is.EqualTo("Wave 2 of 3"));

            var five = Make(new BattleSettings { WaveSizes = new[] { 1, 1, 1, 1, 1 } });
            Assert.That(HudText.Wave(five), Is.EqualTo("Wave 0 of 5"), "the number of waves comes from the battle");
            five.StartWaves();
            Assert.That(HudText.Wave(five), Is.EqualTo("Wave 1 of 5"));

            var one = Make(new BattleSettings { WaveSizes = new[] { 4 } });
            one.StartWaves();
            Assert.That(HudText.Wave(one), Is.EqualTo("Wave 1 of 1"));
        }

        [Test]
        public void TheEndScreenSaysTheBattleIsLostWithTheHealthLeftAndTheUfosDestroyed()
        {
            var battle = Make(new BattleSettings { StartingGoalHealth = 1 });
            Assert.That(HudText.Outcome(battle), Is.EqualTo(""), "no outcome while waiting");
            battle.SendEnemy();
            battle.Advance(4.1f);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Lost), "lost before the start, by an enemy sent by hand");
            Assert.That(HudText.Outcome(battle), Is.EqualTo("You lost"));
            Assert.That(HudText.HealthLeft(battle), Is.EqualTo("Health left: 0 of 1"));
            Assert.That(HudText.Destroyed(battle), Is.EqualTo("UFOs destroyed: 0"));

            // The main level without towers is lost in wave 2.
            var main = Battle.ForLevel(Level.Main, new BattleSettings());
            main.StartWaves();
            main.Advance(10f);
            Assert.That(HudText.Outcome(main), Is.EqualTo(""), "no outcome while running");
            PlayToTheEnd(main);
            Assert.That(main.Phase, Is.EqualTo(BattlePhase.Lost));
            Assert.That(HudText.Outcome(main), Is.EqualTo("You lost"));
            Assert.That(HudText.HealthLeft(main), Is.EqualTo("Health left: 0 of 10"));
            Assert.That(HudText.Destroyed(main), Is.EqualTo("UFOs destroyed: 0"));
        }

        [Test]
        public void TheEndScreenSaysTheBattleIsWonWithTheHealthLeftAndTheUfosDestroyed()
        {
            // One wave of one enemy, destroyed at 2.75 s by a tower on 4,0: won with all health left.
            var small = Make(new BattleSettings { WaveSizes = new[] { 1 }, StartingGoalHealth = 12 });
            Assert.That(small.PlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.Placed));
            small.StartWaves();
            PlayToTheEnd(small);
            Assert.That(small.Phase, Is.EqualTo(BattlePhase.Won));
            Assert.That(HudText.Outcome(small), Is.EqualTo("You won"));
            Assert.That(HudText.HealthLeft(small), Is.EqualTo("Health left: 12 of 12"));
            Assert.That(HudText.Destroyed(small), Is.EqualTo("UFOs destroyed: 1"));

            // Specs/money.md: towers on 10,11 and 11,11 win the main level; 22 destroyed, 3 arrive.
            var main = Battle.ForLevel(Level.Main, new BattleSettings());
            Assert.That(main.PlaceTower(new Cell(10, 11)), Is.EqualTo(TowerPlacement.Placed));
            Assert.That(main.PlaceTower(new Cell(11, 11)), Is.EqualTo(TowerPlacement.Placed));
            main.StartWaves();
            PlayToTheEnd(main);
            Assert.That(main.Phase, Is.EqualTo(BattlePhase.Won));
            Assert.That(HudText.Outcome(main), Is.EqualTo("You won"));
            Assert.That(HudText.HealthLeft(main), Is.EqualTo("Health left: 7 of 10"));
            Assert.That(HudText.Destroyed(main), Is.EqualTo("UFOs destroyed: 22"));
            Assert.That(HudText.Health(main), Is.EqualTo("Health 7/10"), "the HUD keeps showing the end numbers");
            Assert.That(HudText.Money(main), Is.EqualTo("Money 120"));
            Assert.That(HudText.Wave(main), Is.EqualTo("Wave 3 of 3"));
        }

        [Test]
        public void EveryTextRefusesANullBattle()
        {
            Assert.Throws<ArgumentNullException>(() => HudText.Health(null));
            Assert.Throws<ArgumentNullException>(() => HudText.Money(null));
            Assert.Throws<ArgumentNullException>(() => HudText.Wave(null));
            Assert.Throws<ArgumentNullException>(() => HudText.Outcome(null));
            Assert.Throws<ArgumentNullException>(() => HudText.HealthLeft(null));
            Assert.Throws<ArgumentNullException>(() => HudText.Destroyed(null));
        }
    }
}
