using System;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/waves.md: the numbers of the waves, kept in BattleSettings and passed to a battle.
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    public class WaveSettingsTests
    {
        private const float Near = 0.01f;

        // A straight lane of 9 cells: a path of 8 cells, 4 s at the default speed.
        private static Lane Straight() => new Lane(new Cell(0, 0), new Cell(8, 0));

        [Test]
        public void TheDefaultsAreWavesOfFiveEightAndTwelveOneASecondAndAFiveSecondBreak()
        {
            Assert.That(BattleSettings.DefaultWaveSizes, Is.EqualTo(new[] { 5, 8, 12 }));
            Assert.That(BattleSettings.DefaultSpawnInterval, Is.EqualTo(1f));
            Assert.That(BattleSettings.DefaultWaveBreak, Is.EqualTo(5f));

            var settings = new BattleSettings();
            Assert.That(settings.WaveSizes, Is.EqualTo(new[] { 5, 8, 12 }));
            Assert.That(settings.SpawnInterval, Is.EqualTo(1f));
            Assert.That(settings.WaveBreak, Is.EqualTo(5f));

            var battle = new Battle(Straight());
            Assert.That(battle.WaveSizes, Is.EqualTo(new[] { 5, 8, 12 }), "a battle made without settings uses the defaults");
            Assert.That(battle.WaveCount, Is.EqualTo(3));
            Assert.That(battle.SpawnInterval, Is.EqualTo(1f));
            Assert.That(battle.WaveBreak, Is.EqualTo(5f));
        }

        [Test]
        public void EachSettingsHasItsOwnWaveSizes()
        {
            var settings = new BattleSettings();
            settings.WaveSizes[0] = 99;
            Assert.That(new BattleSettings().WaveSizes, Is.EqualTo(new[] { 5, 8, 12 }), "changing one settings object changes no other");
            Assert.That(BattleSettings.DefaultWaveSizes, Is.EqualTo(new[] { 5, 8, 12 }), "nor the defaults");
        }

        [Test]
        public void ABattleMadeWithOtherWaveNumbersFollowsThem()
        {
            // Speed 4: 2 s on the lane. Wave 1: one enemy at 0 s, gone at 2 s. Wave 2 at 4 s: enemies at 4 and
            // 4.5 s, arriving at 6 and 6.5 s: won at 6.5 s.
            var settings = new BattleSettings { EnemySpeed = 4f, WaveSizes = new[] { 1, 2 }, SpawnInterval = 0.5f, WaveBreak = 2f };
            var battle = new Battle(Straight(), settings);
            Assert.That(battle.WaveSizes, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(battle.WaveCount, Is.EqualTo(2));
            Assert.That(battle.SpawnInterval, Is.EqualTo(0.5f));
            Assert.That(battle.WaveBreak, Is.EqualTo(2f));

            battle.StartWaves();
            battle.Advance(3.9f);
            Assert.That(battle.Wave, Is.EqualTo(1));
            Assert.That(battle.Enemies, Is.Empty, "a wave of one, then a break");
            Assert.That(battle.EnemiesArrived, Is.EqualTo(1));
            battle.Advance(0.2f); // 4.1 s
            Assert.That(battle.Wave, Is.EqualTo(2), "the break is 2 s");
            Assert.That(battle.Enemies.Count, Is.EqualTo(1));
            battle.Advance(0.5f); // 4.6 s
            Assert.That(battle.Enemies.Count, Is.EqualTo(2), "the second half a second later");
            battle.Advance(1.8f); // 6.4 s
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Running));
            Assert.That(battle.Enemies.Count, Is.EqualTo(1));
            battle.Advance(0.2f); // 6.6 s
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Won), "two waves, then won");
            Assert.That(battle.Wave, Is.EqualTo(2));
            Assert.That(battle.EnemiesArrived, Is.EqualTo(3));
        }

        [Test]
        public void ABreakOfZeroStartsTheNextWaveTheMomentTheLaneIsEmpty()
        {
            var battle = new Battle(Straight(), new BattleSettings { WaveSizes = new[] { 1, 1 }, WaveBreak = 0f });
            battle.StartWaves();
            battle.Advance(4.1f);
            Assert.That(battle.Wave, Is.EqualTo(2));
            Assert.That(battle.Enemies.Count, Is.EqualTo(1));
            Assert.That(battle.Enemies[0].Walked, Is.EqualTo(0.2f).Within(Near), "it came at 4 s");
        }

        [Test]
        public void ABattleKeepsTheWaveNumbersItWasMadeWith()
        {
            var sizes = new[] { 1, 1 };
            var settings = new BattleSettings { WaveSizes = sizes, SpawnInterval = 2f, WaveBreak = 3f };
            var battle = new Battle(Straight(), settings);
            sizes[0] = 7;
            settings.WaveSizes = new[] { 9, 9, 9 };
            settings.SpawnInterval = 0.1f;
            settings.WaveBreak = 0f;
            Assert.That(battle.WaveSizes, Is.EqualTo(new[] { 1, 1 }));
            Assert.That(battle.WaveCount, Is.EqualTo(2));
            Assert.That(battle.SpawnInterval, Is.EqualTo(2f));
            Assert.That(battle.WaveBreak, Is.EqualTo(3f));
            battle.StartWaves();
            battle.Advance(1f);
            Assert.That(battle.Enemies.Count, Is.EqualTo(1), "still one enemy in wave 1");

            var next = new Battle(Straight(), settings);
            Assert.That(next.WaveSizes, Is.EqualTo(new[] { 9, 9, 9 }), "a battle made afterwards gets the new numbers");
            Assert.That(next.WaveBreak, Is.EqualTo(0f));
        }

        [Test]
        public void WaveNumbersThatMakeNoSenseAreRefused()
        {
            var lane = Straight();
            Assert.Throws<ArgumentNullException>(() => new Battle(lane, new BattleSettings { WaveSizes = null }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(lane, new BattleSettings { WaveSizes = new int[0] }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(lane, new BattleSettings { WaveSizes = new[] { 5, 0, 12 } }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(lane, new BattleSettings { WaveSizes = new[] { -1 } }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(lane, new BattleSettings { SpawnInterval = 0f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(lane, new BattleSettings { SpawnInterval = -1f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(lane, new BattleSettings { SpawnInterval = float.NaN }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(lane, new BattleSettings { SpawnInterval = float.PositiveInfinity }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(lane, new BattleSettings { WaveBreak = -0.5f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(lane, new BattleSettings { WaveBreak = float.NaN }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(lane, new BattleSettings { WaveBreak = float.PositiveInfinity }));

            var smallest = new Battle(lane, new BattleSettings { WaveSizes = new[] { 1 }, SpawnInterval = 0.01f, WaveBreak = 0f });
            Assert.That(smallest.WaveCount, Is.EqualTo(1), "the smallest numbers allowed");
        }
    }
}
