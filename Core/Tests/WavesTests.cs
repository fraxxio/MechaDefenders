using System;
using System.Linq;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/waves.md: waves of enemies, and winning or losing the battle.
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    //
    // Most tests use a straight lane of 9 cells: a path of 8 cells, 4 s at the default speed. With the default
    // numbers (waves of 5, 8 and 12, one enemy a second, a break of 5 s, 10 health) the battle there goes:
    //   wave 1: enemies come at 0, 1, 2, 3, 4 s and arrive at 4 to 8 s; health 5; the lane is empty at 8 s.
    //   wave 2: starts at 13 s; enemies come at 13 to 20 s and arrive at 17 to 24 s.
    //           The fifth one arrives at 21 s and takes the health to 0: lost. Those that came at 18, 19, 20 s
    //           have walked 6, 4 and 2 cells then.
    //   With 100 health instead: wave 2 is gone at 24 s, wave 3 starts at 29 s, its enemies come at 29 to 40 s,
    //           the last arrives at 44 s: won, with 100 - 25 = 75 health.
    public class WavesTests
    {
        private const float Near = 0.01f;

        private static Lane Straight() => new Lane(new Cell(0, 0), new Cell(8, 0));

        private static Battle Rich() => new Battle(Straight(), new BattleSettings { StartingGoalHealth = 100 });

        /// <summary>Every enemy that has come so far: those on the lane and those that arrived.</summary>
        private static int Came(Battle b) => b.Enemies.Count + b.EnemiesArrived;

        [Test]
        public void NoWaveComesBeforeTheStart()
        {
            var battle = new Battle(Straight());
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Waiting));
            Assert.That(battle.Wave, Is.EqualTo(0));
            Assert.That(battle.WaveCount, Is.EqualTo(3));
            battle.Advance(100f);
            Assert.That(battle.Enemies, Is.Empty, "no enemy comes before the start");
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Waiting));
            Assert.That(battle.Wave, Is.EqualTo(0));

            var sent = battle.SendEnemy();
            Assert.That(sent, Is.Not.Null, "an enemy can still be sent by hand before the start");
            battle.Advance(5f);
            Assert.That(battle.GoalHealth, Is.EqualTo(9));
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Waiting), "a hand-sent enemy starts no wave");
            Assert.That(battle.Wave, Is.EqualTo(0));
        }

        [Test]
        public void TheStartBringsTheFirstEnemyOfTheFirstWaveAtOnce()
        {
            var battle = new Battle(Straight());
            Assert.That(battle.StartWaves(), Is.True);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Running));
            Assert.That(battle.Wave, Is.EqualTo(1));
            Assert.That(battle.Enemies.Count, Is.EqualTo(1));
            Assert.That(battle.Enemies[0].Walked, Is.EqualTo(0f));
        }

        [Test]
        public void StartingAgainChangesNothing()
        {
            var battle = new Battle(Straight());
            battle.StartWaves();
            Assert.That(battle.StartWaves(), Is.False, "the waves have started already");
            Assert.That(battle.Enemies.Count, Is.EqualTo(1), "no extra enemy");
            Assert.That(battle.Wave, Is.EqualTo(1));
            battle.Advance(10f);
            Assert.That(battle.StartWaves(), Is.False, "also not during the break");
            Assert.That(battle.Wave, Is.EqualTo(1), "the break is not cut short");
            Assert.That(battle.Enemies, Is.Empty);
        }

        [Test]
        public void OneEnemyComesEverySecondUntilTheWaveHasFive()
        {
            var battle = new Battle(Straight());
            battle.StartWaves();
            battle.Advance(0.99f);
            Assert.That(Came(battle), Is.EqualTo(1));
            battle.Advance(0.02f);
            Assert.That(Came(battle), Is.EqualTo(2), "the second at 1 s");
            battle.Advance(1f);
            Assert.That(Came(battle), Is.EqualTo(3), "the third at 2 s");
            battle.Advance(1f);
            Assert.That(Came(battle), Is.EqualTo(4), "the fourth at 3 s");
            battle.Advance(1f);
            Assert.That(Came(battle), Is.EqualTo(5), "the fifth at 4 s");
            battle.Advance(0.48f); // 4.49 s
            Assert.That(battle.Enemies.Count, Is.EqualTo(4), "the first arrived at 4 s");
            Assert.That(battle.Enemies.Select(e => e.Walked), Is.EqualTo(new[] { 6.98f, 4.98f, 2.98f, 0.98f }).Within(Near));
            battle.Advance(1f); // 5.49 s
            Assert.That(Came(battle), Is.EqualTo(5), "no sixth: the first wave has five");
        }

        [Test]
        public void AnEnemyThatComesPartwayThroughAStepWalksTheRestOfIt()
        {
            var battle = new Battle(Straight());
            battle.StartWaves();
            battle.Advance(2.5f);
            Assert.That(battle.Enemies.Select(e => e.Walked), Is.EqualTo(new[] { 5f, 3f, 1f }).Within(Near));
        }

        [Test]
        public void TheNextWaveStartsFiveSecondsAfterTheLastEnemyIsGone()
        {
            var battle = new Battle(Straight());
            battle.StartWaves();
            battle.Advance(7.9f);
            Assert.That(battle.Enemies.Count, Is.EqualTo(1), "the last of wave 1 still walks");
            battle.Advance(0.2f); // 8.1 s
            Assert.That(battle.Enemies, Is.Empty, "wave 1 is gone at 8 s");
            Assert.That(battle.GoalHealth, Is.EqualTo(5));
            Assert.That(battle.Wave, Is.EqualTo(1), "the wave number stays during the break");
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Running), "a break is part of the battle");
            battle.Advance(4.8f); // 12.9 s
            Assert.That(battle.Enemies, Is.Empty, "nothing comes during the break");
            Assert.That(battle.Wave, Is.EqualTo(1));
            battle.Advance(0.2f); // 13.1 s
            Assert.That(battle.Wave, Is.EqualTo(2), "wave 2 starts at 13 s");
            Assert.That(battle.Enemies.Count, Is.EqualTo(1), "its first enemy comes at once");
            Assert.That(battle.Enemies[0].Walked, Is.EqualTo(0.2f).Within(Near), "it walked the last 0.1 s of the step");
            battle.Advance(1f); // 14.1 s
            Assert.That(battle.Enemies.Count, Is.EqualTo(2), "then one a second");
        }

        [Test]
        public void TheBreakWaitsForEveryEnemyOnTheLaneAlsoOneSentByHand()
        {
            var battle = new Battle(Straight());
            battle.StartWaves();
            battle.Advance(5.5f);
            battle.SendEnemy(); // arrives at 9.5 s, after the last of wave 1 at 8 s
            battle.Advance(2.6f); // 8.1 s
            Assert.That(battle.Enemies.Count, Is.EqualTo(1), "only the hand-sent one is left");
            battle.Advance(6.3f); // 14.4 s
            Assert.That(battle.Wave, Is.EqualTo(1), "the break counts from 9.5 s, when the lane is empty");
            Assert.That(battle.Enemies, Is.Empty);
            battle.Advance(0.2f); // 14.6 s
            Assert.That(battle.Wave, Is.EqualTo(2));
            Assert.That(battle.Enemies.Count, Is.EqualTo(1));
        }

        [Test]
        public void ThreeWavesOfFiveEightAndTwelveThenTheBattleIsWon()
        {
            var battle = Rich();
            battle.StartWaves();
            battle.Advance(12f);
            Assert.That(Came(battle), Is.EqualTo(5), "wave 1 has 5");
            Assert.That(battle.Wave, Is.EqualTo(1));
            battle.Advance(14f); // 26 s: in the break after wave 2
            Assert.That(Came(battle), Is.EqualTo(13), "wave 2 has 8");
            Assert.That(battle.Wave, Is.EqualTo(2));
            Assert.That(battle.Enemies, Is.Empty);
            battle.Advance(17.9f); // 43.9 s
            Assert.That(Came(battle), Is.EqualTo(25), "wave 3 has 12");
            Assert.That(battle.Wave, Is.EqualTo(3));
            Assert.That(battle.Enemies.Count, Is.EqualTo(1), "the last enemy still walks");
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Running), "not won while an enemy walks");
            battle.Advance(0.2f); // 44.1 s
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Won), "won the moment the last wave is gone");
            Assert.That(battle.GoalHealth, Is.EqualTo(75));
            Assert.That(battle.EnemiesArrived, Is.EqualTo(25));
            Assert.That(battle.Wave, Is.EqualTo(3));
        }

        [Test]
        public void AfterTheWinNothingComesAndNothingStarts()
        {
            var battle = Rich();
            battle.StartWaves();
            battle.Advance(50f);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Won));
            battle.Advance(100f);
            Assert.That(battle.Enemies, Is.Empty, "no fourth wave");
            Assert.That(battle.Wave, Is.EqualTo(3));
            Assert.That(battle.StartWaves(), Is.False);
            Assert.That(battle.SendEnemy(), Is.Null, "no enemy can be sent after the end");
            Assert.That(battle.Enemies, Is.Empty);
            battle.Advance(10f);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Won));
            Assert.That(battle.GoalHealth, Is.EqualTo(75));
            Assert.That(battle.EnemiesArrived, Is.EqualTo(25));
        }

        [Test]
        public void TheBattleIsLostTheMomentTheHealthReachesZero()
        {
            var battle = new Battle(Straight());
            battle.StartWaves();
            battle.Advance(20.9f);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Running));
            Assert.That(battle.GoalHealth, Is.EqualTo(1));
            battle.Advance(0.2f); // 21.1 s
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Lost));
            Assert.That(battle.GoalHealth, Is.EqualTo(0));
            Assert.That(battle.EnemiesArrived, Is.EqualTo(10));
            Assert.That(battle.Wave, Is.EqualTo(2));
            Assert.That(battle.Enemies.Select(e => e.Walked), Is.EqualTo(new[] { 6f, 4f, 2f }).Within(Near),
                "the rest stop where they were at 21 s, when the health reached 0");
        }

        [Test]
        public void AfterTheLossNothingMovesComesOrStarts()
        {
            var battle = new Battle(Straight());
            battle.StartWaves();
            battle.Advance(22f);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Lost));
            var left = battle.Enemies.ToList();
            var walked = left.Select(e => e.Walked).ToList();
            battle.Advance(100f);
            Assert.That(battle.Enemies, Is.EqualTo(left), "no enemy comes or leaves");
            Assert.That(left.Select(e => e.Walked), Is.EqualTo(walked), "no enemy moves");
            Assert.That(battle.EnemiesArrived, Is.EqualTo(10));
            Assert.That(battle.StartWaves(), Is.False);
            Assert.That(battle.SendEnemy(), Is.Null, "no enemy can be sent after the end");
            Assert.That(battle.Enemies, Is.EqualTo(left));
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Lost));
            Assert.That(battle.Wave, Is.EqualTo(2));
        }

        [Test]
        public void TheLastEnemyTakingTheLastHealthLosesTheBattle()
        {
            var lost = new Battle(Straight(), new BattleSettings { WaveSizes = new[] { 2 }, StartingGoalHealth = 2 });
            lost.StartWaves();
            lost.Advance(10f);
            Assert.That(lost.Phase, Is.EqualTo(BattlePhase.Lost), "the last wave is gone, but no health is left");
            Assert.That(lost.GoalHealth, Is.EqualTo(0));

            var won = new Battle(Straight(), new BattleSettings { WaveSizes = new[] { 2 }, StartingGoalHealth = 3 });
            won.StartWaves();
            won.Advance(10f);
            Assert.That(won.Phase, Is.EqualTo(BattlePhase.Won), "1 health is enough");
            Assert.That(won.GoalHealth, Is.EqualTo(1));
        }

        [Test]
        public void HandSentEnemiesCanLoseTheBattleBeforeTheStart()
        {
            var battle = new Battle(Straight(), new BattleSettings { StartingGoalHealth = 1 });
            battle.SendEnemy();
            battle.Advance(5f);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Lost));
            Assert.That(battle.StartWaves(), Is.False, "a lost battle can't be started");
            battle.Advance(10f);
            Assert.That(battle.Enemies, Is.Empty);
            Assert.That(battle.Wave, Is.EqualTo(0));
        }

        [Test]
        public void OneBigStepEndsWhereManySmallStepsEnd()
        {
            var big = new Battle(Straight());
            big.StartWaves();
            big.Advance(30f);
            var small = new Battle(Straight());
            small.StartWaves();
            for (var i = 0; i < 3000; i++) small.Advance(0.01f);
            Assert.That(big.Phase, Is.EqualTo(BattlePhase.Lost));
            Assert.That(small.Phase, Is.EqualTo(BattlePhase.Lost));
            Assert.That(big.EnemiesArrived, Is.EqualTo(10));
            Assert.That(small.EnemiesArrived, Is.EqualTo(10));
            Assert.That(big.Enemies.Select(e => e.Walked), Is.EqualTo(new[] { 6f, 4f, 2f }).Within(Near));
            Assert.That(small.Enemies.Select(e => e.Walked), Is.EqualTo(new[] { 6f, 4f, 2f }).Within(0.05f));

            var bigWin = Rich();
            bigWin.StartWaves();
            bigWin.Advance(60f);
            Assert.That(bigWin.Phase, Is.EqualTo(BattlePhase.Won), "all three waves in one step");
            Assert.That(bigWin.EnemiesArrived, Is.EqualTo(25));
            Assert.That(bigWin.GoalHealth, Is.EqualTo(75));
        }

        [Test]
        public void OnTheMainLaneTheBattleIsLostInTheSecondWave()
        {
            // An enemy takes 15.749 s on the main lane: wave 1 is gone at 19.75 s, wave 2 starts at 24.75 s,
            // and its fifth enemy, which came at 28.75 s, arrives at 44.5 s.
            var battle = new Battle(Level.Main.Lane);
            battle.StartWaves();
            battle.Advance(24.6f);
            Assert.That(battle.Wave, Is.EqualTo(1));
            battle.Advance(0.3f);
            Assert.That(battle.Wave, Is.EqualTo(2));
            battle.Advance(19.5f); // 44.4 s
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Running));
            Assert.That(battle.GoalHealth, Is.EqualTo(1));
            battle.Advance(0.2f); // 44.6 s
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Lost));
            Assert.That(battle.GoalHealth, Is.EqualTo(0));
        }

        [Test]
        public void NegativeTimeIsStillRefusedAndChangesNothing()
        {
            var battle = new Battle(Straight());
            battle.StartWaves();
            battle.Advance(0.5f);
            Assert.Throws<ArgumentOutOfRangeException>(() => battle.Advance(-1f));
            Assert.That(battle.Enemies.Count, Is.EqualTo(1));
            Assert.That(battle.Enemies[0].Walked, Is.EqualTo(1f).Within(Near));
            Assert.That(battle.Wave, Is.EqualTo(1));
        }
    }
}
