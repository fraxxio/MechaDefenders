using System;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/tower.md: the numbers of towers and enemy health, kept in BattleSettings and passed
    // to a battle. Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    public class TowerSettingsTests
    {
        private static Level Field() => new Level(9, 3, new Lane(new Cell(0, 1), new Cell(8, 1)));

        [Test]
        public void TheDefaultsAreARangeOfThreeAShotASecondOneDamageAndThreeHealth()
        {
            Assert.That(BattleSettings.DefaultTowerRange, Is.EqualTo(3));
            Assert.That(BattleSettings.DefaultTowerFireInterval, Is.EqualTo(1f));
            Assert.That(BattleSettings.DefaultTowerDamage, Is.EqualTo(1));
            Assert.That(BattleSettings.DefaultEnemyHealth, Is.EqualTo(3));

            var settings = new BattleSettings();
            Assert.That(settings.TowerRange, Is.EqualTo(3));
            Assert.That(settings.TowerFireInterval, Is.EqualTo(1f));
            Assert.That(settings.TowerDamage, Is.EqualTo(1));
            Assert.That(settings.EnemyHealth, Is.EqualTo(3));

            var battle = Battle.ForLevel(Field(),settings);
            Assert.That(battle.TowerRange, Is.EqualTo(3));
            Assert.That(battle.TowerFireInterval, Is.EqualTo(1f));
            Assert.That(battle.TowerDamage, Is.EqualTo(1));
            Assert.That(battle.EnemyHealth, Is.EqualTo(3));

            var laneOnly = new Battle(Field().Lane);
            Assert.That(laneOnly.TowerRange, Is.EqualTo(3), "a battle made without settings uses the defaults");
            Assert.That(laneOnly.EnemyHealth, Is.EqualTo(3));
        }

        [Test]
        public void ABattleKeepsTheNumbersItWasMadeWith()
        {
            var settings = new BattleSettings { TowerRange = 5, TowerFireInterval = 0.5f, TowerDamage = 2, EnemyHealth = 7 };
            var battle = Battle.ForLevel(Field(),settings);
            Assert.That(battle.TowerRange, Is.EqualTo(5));
            Assert.That(battle.TowerFireInterval, Is.EqualTo(0.5f));
            Assert.That(battle.TowerDamage, Is.EqualTo(2));
            Assert.That(battle.EnemyHealth, Is.EqualTo(7));

            settings.TowerRange = 1;
            settings.TowerFireInterval = 4f;
            settings.TowerDamage = 9;
            settings.EnemyHealth = 1;
            Assert.That(battle.TowerRange, Is.EqualTo(5), "changing the settings afterwards changes only later battles");
            Assert.That(battle.TowerFireInterval, Is.EqualTo(0.5f));
            Assert.That(battle.TowerDamage, Is.EqualTo(2));
            Assert.That(battle.EnemyHealth, Is.EqualTo(7));
            Assert.That(battle.SendEnemy().Health, Is.EqualTo(7));
            Assert.That(Battle.ForLevel(Field(),settings).EnemyHealth, Is.EqualTo(1));
            Assert.That(new BattleSettings().TowerRange, Is.EqualTo(3), "nor the defaults");
        }

        [Test]
        public void ABattleRefusesTowerNumbersThatMakeNoSense()
        {
            Assert.Throws<ArgumentNullException>(() => Battle.ForLevel(null, new BattleSettings()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Battle.ForLevel(Field(), new BattleSettings { EnemySpeed = 0f }),
                "it also refuses what a battle made with a lane refuses");
            Assert.Throws<ArgumentNullException>(() => Battle.ForLevel(Field(),null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Battle.ForLevel(Field(),new BattleSettings { TowerRange = -1 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Battle.ForLevel(Field(),new BattleSettings { TowerFireInterval = 0f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Battle.ForLevel(Field(),new BattleSettings { TowerFireInterval = -1f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Battle.ForLevel(Field(),new BattleSettings { TowerFireInterval = float.NaN }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Battle.ForLevel(Field(),new BattleSettings { TowerFireInterval = float.PositiveInfinity }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Battle.ForLevel(Field(),new BattleSettings { TowerDamage = 0 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Battle.ForLevel(Field(),new BattleSettings { EnemyHealth = 0 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Battle(Field().Lane, new BattleSettings { EnemyHealth = -2 }),
                "a battle made with a lane alone checks them too");

            Assert.That(Battle.ForLevel(Field(),new BattleSettings { TowerRange = 0 }).TowerRange, Is.EqualTo(0), "a range of 0 is allowed");
            Assert.That(Battle.ForLevel(Field(),new BattleSettings { TowerFireInterval = 0.01f, TowerDamage = 1, EnemyHealth = 1 }).EnemyHealth, Is.EqualTo(1));
        }
    }
}
