using System;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/move.md: the numbers of the character's movement, and where it starts.
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    public class PlayerSettingsTests
    {
        private static Battle Make(PlayerSettings settings) => Battle.ForLevel(Level.Main, new BattleSettings(), settings);

        [Test]
        public void TheDefaultsAreFourCellsASecondATenthOfASecondToStartAndStop720DegreesAndARadiusOf03()
        {
            Assert.That(PlayerSettings.DefaultSpeed, Is.EqualTo(4f));
            Assert.That(PlayerSettings.DefaultSpeedUpTime, Is.EqualTo(0.1f));
            Assert.That(PlayerSettings.DefaultSlowDownTime, Is.EqualTo(0.1f));
            Assert.That(PlayerSettings.DefaultTurnSpeed, Is.EqualTo(720f));
            Assert.That(PlayerSettings.DefaultRadius, Is.EqualTo(0.3f));

            var settings = new PlayerSettings();
            Assert.That(settings.Speed, Is.EqualTo(4f));
            Assert.That(settings.SpeedUpTime, Is.EqualTo(0.1f));
            Assert.That(settings.SlowDownTime, Is.EqualTo(0.1f));
            Assert.That(settings.TurnSpeed, Is.EqualTo(720f));
            Assert.That(settings.Radius, Is.EqualTo(0.3f));

            foreach (var battle in new[] { Battle.ForLevel(Level.Main, new BattleSettings()), Make(new PlayerSettings()) })
            {
                var p = battle.Player;
                Assert.That(p.TopSpeed, Is.EqualTo(4f));
                Assert.That(p.SpeedUpTime, Is.EqualTo(0.1f));
                Assert.That(p.SlowDownTime, Is.EqualTo(0.1f));
                Assert.That(p.TurnSpeed, Is.EqualTo(720f));
                Assert.That(p.Radius, Is.EqualTo(0.3f));
            }
        }

        [Test]
        public void ACharacterKeepsTheNumbersItWasMadeWith()
        {
            var settings = new PlayerSettings { Speed = 6f, SpeedUpTime = 0f, SlowDownTime = 0f, TurnSpeed = 90f, Radius = 0.4f };
            var p = Make(settings).Player;
            settings.Speed = 1f;
            settings.SpeedUpTime = 1f;
            settings.SlowDownTime = 1f;
            settings.TurnSpeed = 1f;
            settings.Radius = 0.1f;
            Assert.That(p.TopSpeed, Is.EqualTo(6f), "changing the settings later changes nothing");
            Assert.That(p.SpeedUpTime, Is.EqualTo(0f));
            Assert.That(p.SlowDownTime, Is.EqualTo(0f));
            Assert.That(p.TurnSpeed, Is.EqualTo(90f));
            Assert.That(p.Radius, Is.EqualTo(0.4f));

            p.Advance(1f, 0f, 0.5f);
            Assert.That(p.Speed, Is.EqualTo(6f).Within(0.01f), "with no speed-up time it is at top speed at once");
            Assert.That(p.X, Is.EqualTo(9f).Within(0.01f), "6 cells a second for 0.5 s");
            Assert.That(p.Facing, Is.EqualTo(45f).Within(0.5f), "90 degrees a second for 0.5 s");
            p.Advance(0f, 0f, 0.01f);
            Assert.That(p.Speed, Is.EqualTo(0f), "with no slow-down time it stands at once");
            Assert.That(p.X, Is.EqualTo(9f).Within(0.01f));
            p.Advance(1f, 0f, 10f);
            Assert.That(p.X, Is.EqualTo(14.1f).Within(0.001f), "a body of radius 0.4 stops 0.4 short of the right edge");
        }

        [Test]
        public void ABattleRefusesNumbersTheCharacterCannotMoveBy()
        {
            Assert.Throws<ArgumentNullException>(() => Make(null));
            Assert.Throws<ArgumentNullException>(() => Battle.ForLevel(null, new BattleSettings(), new PlayerSettings()));

            void Refused(string what, Action<PlayerSettings> change)
            {
                var settings = new PlayerSettings();
                change(settings);
                Assert.Throws<ArgumentOutOfRangeException>(() => Make(settings), what);
            }

            void Allowed(string what, Action<PlayerSettings> change)
            {
                var settings = new PlayerSettings();
                change(settings);
                Assert.That(Make(settings).Player, Is.Not.Null, what);
            }

            Refused("speed 0", s => s.Speed = 0f);
            Refused("speed below 0", s => s.Speed = -1f);
            Refused("speed NaN", s => s.Speed = float.NaN);
            Refused("speed infinite", s => s.Speed = float.PositiveInfinity);
            Refused("speed-up time below 0", s => s.SpeedUpTime = -0.1f);
            Refused("speed-up time NaN", s => s.SpeedUpTime = float.NaN);
            Refused("speed-up time infinite", s => s.SpeedUpTime = float.PositiveInfinity);
            Refused("slow-down time below 0", s => s.SlowDownTime = -0.1f);
            Refused("slow-down time NaN", s => s.SlowDownTime = float.NaN);
            Refused("slow-down time infinite", s => s.SlowDownTime = float.PositiveInfinity);
            Refused("turn speed 0", s => s.TurnSpeed = 0f);
            Refused("turn speed below 0", s => s.TurnSpeed = -90f);
            Refused("turn speed NaN", s => s.TurnSpeed = float.NaN);
            Refused("turn speed infinite", s => s.TurnSpeed = float.PositiveInfinity);
            Refused("radius 0", s => s.Radius = 0f);
            Refused("radius below 0", s => s.Radius = -0.1f);
            Refused("radius half a cell", s => s.Radius = 0.5f);
            Refused("radius NaN", s => s.Radius = float.NaN);

            Allowed("no speed-up time", s => s.SpeedUpTime = 0f);
            Allowed("no slow-down time", s => s.SlowDownTime = 0f);
            Allowed("radius just under half a cell", s => s.Radius = 0.49f);
        }

        [Test]
        public void TheCharacterStartsOnItsLevelsStartCell()
        {
            Assert.That(Level.Main.PlayerStart, Is.EqualTo(new Cell(6, 3)));

            var lane = new Lane(new Cell(0, 1), new Cell(8, 1));
            var withStart = new Level(9, 3, lane, new Cell(2, 0));
            Assert.That(withStart.PlayerStart, Is.EqualTo(new Cell(2, 0)));
            Assert.That(withStart.Width, Is.EqualTo(9));
            Assert.That(withStart.Height, Is.EqualTo(3));
            Assert.That(withStart.Lane, Is.SameAs(lane));
            var p = Battle.ForLevel(withStart, new BattleSettings()).Player;
            Assert.That(p.X, Is.EqualTo(2f));
            Assert.That(p.Y, Is.EqualTo(0f));

            var withoutStart = new Level(9, 3, lane);
            Assert.That(withoutStart.PlayerStart, Is.EqualTo(new Cell(0, 1)), "a level made without a start puts the character on the spawn");

            Assert.Throws(Is.InstanceOf<ArgumentException>(), () => new Level(9, 3, lane, new Cell(9, 0)), "a start outside the level");
            Assert.Throws(Is.InstanceOf<ArgumentException>(), () => new Level(9, 3, lane, new Cell(0, -1)), "a start outside the level");
            Assert.Throws<ArgumentNullException>(() => new Level(9, 3, null, new Cell(2, 0)));
        }
    }
}
