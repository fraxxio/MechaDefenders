using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/build-tower.md: a number of the character's movement that a battle would refuse is
    // replaced by its default and named, so the level still starts (PlayerSettings.Usable).
    public class UsableSettingsTests
    {
        private static PlayerSettings Good() => new PlayerSettings { Speed = 5f, SpeedUpTime = 0.2f, SlowDownTime = 0.3f, TurnSpeed = 400f, Radius = 0.25f };

        [Test]
        public void UsableNumbersAreKeptAndNothingIsNamed()
        {
            var given = Good();
            var usable = given.Usable(out var problems);
            Assert.That(problems, Is.Empty);
            Assert.That(usable, Is.Not.SameAs(given), "a copy");
            Assert.That(usable.Speed, Is.EqualTo(5f));
            Assert.That(usable.SpeedUpTime, Is.EqualTo(0.2f));
            Assert.That(usable.SlowDownTime, Is.EqualTo(0.3f));
            Assert.That(usable.TurnSpeed, Is.EqualTo(400f));
            Assert.That(usable.Radius, Is.EqualTo(0.25f));

            new PlayerSettings().Usable(out var none);
            Assert.That(none, Is.Empty, "the defaults are usable");
        }

        [Test]
        public void TheEdgesThatABattleAcceptsAreKept()
        {
            var given = new PlayerSettings { SpeedUpTime = 0f, SlowDownTime = 0f, Radius = 0.49f, Speed = 0.01f, TurnSpeed = 0.01f };
            var usable = given.Usable(out var problems);
            Assert.That(problems, Is.Empty);
            Assert.That(usable.SpeedUpTime, Is.EqualTo(0f));
            Assert.That(usable.SlowDownTime, Is.EqualTo(0f));
            Assert.That(usable.Radius, Is.EqualTo(0.49f));
            Assert.That(usable.Speed, Is.EqualTo(0.01f));
            Assert.That(usable.TurnSpeed, Is.EqualTo(0.01f));
        }

        private static IEnumerable<TestCaseData> Unusable()
        {
            foreach (var v in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
                yield return new TestCaseData("Speed", v);
            foreach (var v in new[] { -0.01f, float.NaN, float.PositiveInfinity })
            {
                yield return new TestCaseData("SpeedUpTime", v);
                yield return new TestCaseData("SlowDownTime", v);
            }
            foreach (var v in new[] { 0f, -720f, float.NaN, float.NegativeInfinity })
                yield return new TestCaseData("TurnSpeed", v);
            foreach (var v in new[] { 0f, -0.1f, 0.5f, 0.8f, float.NaN })
                yield return new TestCaseData("Radius", v);
        }

        [TestCaseSource(nameof(Unusable))]
        public void AnUnusableNumberIsReplacedByItsDefaultAndNamed(string member, float value)
        {
            var given = Good();
            var property = typeof(PlayerSettings).GetProperty(member);
            property.SetValue(given, value);

            var usable = given.Usable(out var problems);

            Assert.That(problems.Count, Is.EqualTo(1), "one number is named");
            Assert.That(problems[0], Does.Contain(member));
            var defaults = new PlayerSettings();
            foreach (var p in typeof(PlayerSettings).GetProperties())
            {
                var expected = p.Name == member ? p.GetValue(defaults) : p.GetValue(Good());
                Assert.That(p.GetValue(usable), Is.EqualTo(expected), p.Name);
            }
            Assert.That(property.GetValue(given), Is.EqualTo(value), "the settings given stay as they were");
            Assert.DoesNotThrow(() => Battle.ForLevel(Level.Main, new BattleSettings(), usable), "a battle takes them");
        }

        [Test]
        public void EveryUnusableNumberIsNamedOnce()
        {
            var given = new PlayerSettings { Speed = -4f, SpeedUpTime = float.NaN, SlowDownTime = -1f, TurnSpeed = 0f, Radius = 2f };
            var usable = given.Usable(out var problems);
            Assert.That(problems.Count, Is.EqualTo(5));
            foreach (var name in new[] { "SpeedUpTime", "SlowDownTime", "TurnSpeed", "Radius" })
            {
                var named = false;
                foreach (var line in problems) named |= line.Contains(name);
                Assert.That(named, Is.True, $"{name} is named in: {string.Join(" | ", problems)}");
            }
            Assert.That(usable.Speed, Is.EqualTo(PlayerSettings.DefaultSpeed));
            Assert.That(usable.Radius, Is.EqualTo(PlayerSettings.DefaultRadius));
            var battle = Battle.ForLevel(Level.Main, new BattleSettings(), usable);
            Assert.That(battle.Player.TopSpeed, Is.EqualTo(PlayerSettings.DefaultSpeed));
        }
    }
}
