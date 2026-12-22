using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/build-tower.md: building towers through the character.
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    //
    // Level.Main: 15 by 16 cells; the character starts on 6,3 facing away from the camera (+Y); the lane runs
    // 3,2 → 3,5 → 9,5 → …, so 6,4 is free and 6,5 is on the lane.
    // Field: 9 by 3 cells, a straight lane from 0,1 to 8,1 (as in Core/Tests/MoneyTests.cs).
    public class BuildTowerTests
    {
        private const float Frame = 0.01f;

        private static Battle OnMain(BattleSettings settings) => Battle.ForLevel(Level.Main, settings);

        private static Battle OnMain() => OnMain(new BattleSettings());

        private static Level Field() => new Level(9, 3, new Lane(new Cell(0, 1), new Cell(8, 1)));

        /// <summary>Holds this direction for so many seconds, in steps of a hundredth, then lets go until it stands.</summary>
        private static void Walk(Battle battle, float x, float y, float seconds)
        {
            for (var t = 0f; t < seconds - 1e-4f; t += Frame) battle.Player.Advance(x, y, Frame);
            for (var i = 0; i < 50; i++) battle.Player.Advance(0f, 0f, Frame);
            Assert.That(battle.Player.Speed, Is.EqualTo(0f).Within(1e-4f), "the character stands still again");
        }

        private static void LoseBeforeTheStart(Battle battle)
        {
            for (var i = 0; i < battle.StartingGoalHealth; i++) battle.SendEnemy();
            for (var i = 0; i < 100000 && battle.Phase != BattlePhase.Lost; i++) battle.Advance(0.05f);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Lost), "UFOs sent by hand lose the battle");
        }

        // Where the highlight is: Player.BuildCell.

        [Test]
        public void AtTheStartTheBuildCellIsTheFreeCellInFrontOfTheCharacter()
        {
            var battle = OnMain();
            Assert.That(battle.Player.Cell, Is.EqualTo(new Cell(6, 3)));
            Assert.That(battle.Player.Facing, Is.EqualTo(0f));
            Assert.That(battle.Player.BuildCell, Is.EqualTo(new Cell(6, 4)), "facing +Y from 6,3");
            Assert.That(battle.Player.Covers(battle.Player.BuildCell), Is.False);
            Assert.That(battle.CanPlaceTower(new Cell(6, 4)), Is.EqualTo(TowerPlacement.Placed));
        }

        [Test]
        public void WalkingOneCellTowardsTheLaneTurnsTheBuildCellOntoTheLane()
        {
            var battle = OnMain();
            Walk(battle, 0f, 1f, 0.25f); // carries it 4 × 0.25 = 1 cell
            Assert.That(battle.Player.Y, Is.EqualTo(4f).Within(0.05f), "precondition: one cell up");
            Assert.That(battle.Player.Cell, Is.EqualTo(new Cell(6, 4)));
            Assert.That(battle.Player.BuildCell, Is.EqualTo(new Cell(6, 5)));
            Assert.That(battle.CanPlaceTower(battle.Player.BuildCell), Is.EqualTo(TowerPlacement.OnLane));
            Assert.That(battle.BuildTower(), Is.EqualTo(TowerPlacement.OnLane));
            Assert.That(battle.Towers.Count, Is.EqualTo(0));
            Assert.That(battle.Money, Is.EqualTo(50), "a refusal spends nothing");
            Assert.That(battle.TowersRefused, Is.EqualTo(1), "and is counted");
        }

        [Test]
        public void FacingRightAgainstATowerTheBuildCellIsThatTower()
        {
            var battle = OnMain();
            Assert.That(battle.PlaceTower(new Cell(8, 3)), Is.EqualTo(TowerPlacement.Placed));
            Walk(battle, 1f, 0f, 1f);
            Assert.That(battle.Player.X, Is.EqualTo(7.2f).Within(0.01f), "precondition: it stops against the tower");
            Assert.That(battle.Player.Facing, Is.EqualTo(90f).Within(0.01f));
            Assert.That(battle.Player.BuildCell, Is.EqualTo(new Cell(8, 3)));
            Assert.That(battle.CanPlaceTower(new Cell(8, 3)), Is.EqualTo(TowerPlacement.OnTower));
            Assert.That(battle.BuildTower(), Is.EqualTo(TowerPlacement.OnTower));
            Assert.That(battle.Towers.Count, Is.EqualTo(1));
            Assert.That(battle.Money, Is.EqualTo(30), "only the first tower was paid for");
            Assert.That(battle.TowersRefused, Is.EqualTo(1));
        }

        [Test]
        public void AtTheLeftEdgeFacingLeftTheBuildCellIsOutsideTheLevel()
        {
            var battle = OnMain();
            Walk(battle, -1f, 0f, 3f);
            Assert.That(battle.Player.X, Is.EqualTo(-0.2f).Within(0.01f), "precondition: against the left edge");
            Assert.That(battle.Player.BuildCell, Is.EqualTo(new Cell(-1, 3)));
            Assert.That(battle.BuildTower(), Is.EqualTo(TowerPlacement.OutsideLevel));
            Assert.That(battle.Money, Is.EqualTo(50));
            Assert.That(battle.TowersRefused, Is.EqualTo(1));
        }

        [Test]
        public void AtTheNearEdgeFacingTheCameraTheBuildCellIsOutsideTheLevel()
        {
            var battle = OnMain();
            Walk(battle, 0f, -1f, 2f);
            Assert.That(battle.Player.Y, Is.EqualTo(-0.2f).Within(0.01f), "precondition: against the near edge");
            Assert.That(battle.Player.Facing, Is.EqualTo(180f).Within(0.01f));
            Assert.That(battle.Player.BuildCell, Is.EqualTo(new Cell(6, -1)));
            Assert.That(battle.CanPlaceTower(new Cell(6, -1)), Is.EqualTo(TowerPlacement.OutsideLevel));
        }

        [Test]
        public void ACellTheBodyCoversIsSkippedForTheNextOne()
        {
            var battle = OnMain();
            Walk(battle, 1f, 0f, 0.09f);
            var p = battle.Player;
            Assert.That(p.Cell, Is.EqualTo(new Cell(6, 3)), $"precondition: still in 6,3 at x {p.X}");
            Assert.That(p.Covers(new Cell(7, 3)), Is.True, $"precondition: at x {p.X} the body reaches into 7,3");
            Assert.That(p.Facing, Is.GreaterThan(45f).And.LessThan(135f), "precondition: closest to facing right");
            Assert.That(p.BuildCell, Is.EqualTo(new Cell(8, 3)), "7,3 is under the body, so the next cell");
            Assert.That(battle.BuildTower(), Is.EqualTo(TowerPlacement.Placed));
            Assert.That(battle.Towers[0].Cell, Is.EqualTo(new Cell(8, 3)));
        }

        [Test]
        public void TheBuildCellIsNeverUnderTheBodyAndIsTheFirstFreeCellAlongTheFacing()
        {
            var battle = OnMain(new BattleSettings { StartingMoney = 1000 });
            foreach (var c in new[] { new Cell(10, 3), new Cell(11, 7), new Cell(1, 8), new Cell(6, 8) })
                Assert.That(battle.PlaceTower(c), Is.EqualTo(TowerPlacement.Placed));
            var random = new Random(7);
            var checkedSteps = 0;
            for (var leg = 0; leg < 300; leg++)
            {
                var angle = random.NextDouble() * Math.PI * 2;
                var x = (float)Math.Cos(angle) * (random.Next(3) == 0 ? 0.5f : 1f);
                var y = (float)Math.Sin(angle);
                var frames = 1 + random.Next(40);
                for (var f = 0; f < frames; f++)
                {
                    battle.Player.Advance(random.Next(5) == 0 ? 0f : x, random.Next(5) == 0 ? 0f : y, Frame);
                    var p = battle.Player;
                    var build = p.BuildCell;
                    Assert.That(p.Covers(build), Is.False, $"the build cell {build} is under the body at {p.X},{p.Y}");
                    var quarter = (int)Math.Floor((p.Facing + 45.0) / 90.0) % 4; // halfway goes clockwise
                    var dx = quarter == 1 ? 1 : quarter == 3 ? -1 : 0;
                    var dy = quarter == 0 ? 1 : quarter == 2 ? -1 : 0;
                    var next = new Cell(p.Cell.X + dx, p.Cell.Y + dy);
                    var expected = p.Covers(next) ? new Cell(next.X + dx, next.Y + dy) : next;
                    Assert.That(build, Is.EqualTo(expected), $"at {p.X},{p.Y} facing {p.Facing}");
                    checkedSteps++;
                }
            }
            Assert.That(checkedSteps, Is.GreaterThan(1000));
        }

        // Building: Battle.BuildTower and Battle.CanPlaceTower.

        [Test]
        public void BuildingPutsATowerOnTheBuildCellForItsPrice()
        {
            var battle = OnMain();
            Assert.That(battle.BuildTower(), Is.EqualTo(TowerPlacement.Placed));
            Assert.That(battle.Towers.Count, Is.EqualTo(1));
            Assert.That(battle.Towers[0].Cell, Is.EqualTo(new Cell(6, 4)));
            Assert.That(battle.Money, Is.EqualTo(30), "50 less 20");
            Assert.That(battle.TowersRefused, Is.EqualTo(0));

            Assert.That(battle.BuildTower(), Is.EqualTo(TowerPlacement.OnTower), "the same cell again");
            Assert.That(battle.Towers.Count, Is.EqualTo(1));
            Assert.That(battle.Money, Is.EqualTo(30));
            Assert.That(battle.TowersRefused, Is.EqualTo(1));
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Waiting), "building starts nothing");
            Assert.That(battle.Enemies.Count, Is.EqualTo(0));
        }

        [Test]
        public void WithoutEnoughMoneyNothingIsBuiltOrSpent()
        {
            var battle = OnMain(new BattleSettings { StartingMoney = 19 });
            Assert.That(battle.CanPlaceTower(new Cell(6, 4)), Is.EqualTo(TowerPlacement.NotEnoughMoney));
            Assert.That(battle.BuildTower(), Is.EqualTo(TowerPlacement.NotEnoughMoney));
            Assert.That(battle.Money, Is.EqualTo(19));
            Assert.That(battle.Towers.Count, Is.EqualTo(0));
            Assert.That(battle.TowersRefused, Is.EqualTo(1));

            var exact = OnMain(new BattleSettings { StartingMoney = 20 });
            Assert.That(exact.BuildTower(), Is.EqualTo(TowerPlacement.Placed), "exactly the price is enough");
            Assert.That(exact.Money, Is.EqualTo(0));
        }

        [Test]
        public void CanPlaceTowerAnswersAsPlaceTowerWouldAndChangesNothing()
        {
            var battle = OnMain(new BattleSettings { StartingMoney = 20 });
            Assert.That(battle.PlaceTower(new Cell(8, 8)), Is.EqualTo(TowerPlacement.Placed));
            var cases = new Dictionary<Cell, TowerPlacement>
            {
                { new Cell(3, 3), TowerPlacement.OnLane },
                { new Cell(8, 8), TowerPlacement.OnTower },
                { new Cell(20, 3), TowerPlacement.OutsideLevel },
                { new Cell(-1, 0), TowerPlacement.OutsideLevel },
                { new Cell(6, 3), TowerPlacement.OnPlayer },
                { new Cell(6, 4), TowerPlacement.NotEnoughMoney },
            };
            for (var round = 0; round < 3; round++)
                foreach (var c in cases)
                    Assert.That(battle.CanPlaceTower(c.Key), Is.EqualTo(c.Value), $"{c.Key}");
            Assert.That(battle.Money, Is.EqualTo(0));
            Assert.That(battle.TowersRefused, Is.EqualTo(0), "asking counts nothing");
            Assert.That(battle.Towers.Count, Is.EqualTo(1));

            var rich = OnMain();
            Assert.That(rich.CanPlaceTower(new Cell(6, 4)), Is.EqualTo(TowerPlacement.Placed));
            Assert.That(rich.Towers.Count, Is.EqualTo(0), "asking builds nothing");
            Assert.That(rich.Money, Is.EqualTo(50));
        }

        [Test]
        public void BuildingWorksDuringTheWavesAndStopsOnceTheBattleIsOver()
        {
            var battle = OnMain();
            Assert.That(battle.StartWaves(), Is.True);
            battle.Advance(2f);
            Assert.That(battle.BuildTower(), Is.EqualTo(TowerPlacement.Placed), "during a wave");

            var lost = OnMain();
            LoseBeforeTheStart(lost);
            Assert.That(lost.CanPlaceTower(new Cell(6, 4)), Is.EqualTo(TowerPlacement.BattleOver));
            Assert.That(lost.BuildTower(), Is.EqualTo(TowerPlacement.BattleOver));
            Assert.That(lost.Towers.Count, Is.EqualTo(0));
            Assert.That(lost.Money, Is.EqualTo(50));
        }

        [Test]
        public void ABattleWithoutACharacterBuildsNothing()
        {
            var battle = new Battle(new Lane(new Cell(0, 1), new Cell(8, 1)));
            Assert.That(battle.Player, Is.Null);
            Assert.That(battle.BuildTower(), Is.EqualTo(TowerPlacement.OutsideLevel));
            Assert.That(battle.CanPlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.OutsideLevel));
            Assert.That(battle.TowersRefused, Is.EqualTo(1));
            Assert.That(battle.Money, Is.EqualTo(50));
        }

        // A tower placed while no game time passes (paused) doesn't fire until time passes.

        [Test]
        public void ATowerPlacedWhileNoTimePassesFiresOnlyOnceTimePasses()
        {
            var battle = Battle.ForLevel(Field(), new BattleSettings());
            var enemy = battle.SendEnemy();
            battle.Advance(1f); // 2 cells walked: on 2,1, 3 steps from 4,0
            Assert.That(battle.PlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.Placed));
            for (var i = 0; i < 5; i++) battle.Advance(0f);
            Assert.That(battle.Towers[0].Shots, Is.EqualTo(0), "no time passed, so no shot");
            Assert.That(enemy.Health, Is.EqualTo(3));
            Assert.That(battle.Towers[0].Target, Is.SameAs(enemy), "it aims, all the same");

            battle.Advance(0.001f);
            Assert.That(battle.Towers[0].Shots, Is.EqualTo(1), "it fires the moment time passes");
            Assert.That(enemy.Health, Is.EqualTo(2));
        }

        [Test]
        public void ATowerPlacedWhileNoTimePassesPlaysOnAsOnePlacedJustBefore()
        {
            Battle Make()
            {
                var b = Battle.ForLevel(Field(), new BattleSettings());
                b.SendEnemy();
                b.Advance(1f);
                Assert.That(b.PlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.Placed));
                return b;
            }
            var paused = Make();
            paused.Advance(0f);
            Assert.That(paused.Towers[0].Shots, Is.EqualTo(0), "no shot while no time passes");
            paused.Advance(2.5f);
            var straight = Make();
            straight.Advance(2.5f);
            Assert.That(paused.Towers[0].Shots, Is.EqualTo(straight.Towers[0].Shots));
            Assert.That(paused.EnemiesDestroyed, Is.EqualTo(straight.EnemiesDestroyed));
            Assert.That(paused.Money, Is.EqualTo(straight.Money));
        }

        // The words: HudText.Price and HudText.Refusal.

        [Test]
        public void ThePriceReadsTowerAndTheCost()
        {
            Assert.That(HudText.Price(OnMain()), Is.EqualTo("Tower 20"));
            Assert.That(HudText.Price(OnMain(new BattleSettings { TowerCost = 35 })), Is.EqualTo("Tower 35"));
            Assert.That(HudText.Price(OnMain(new BattleSettings { TowerCost = 0 })), Is.EqualTo("Tower 0"));
            Assert.Throws<ArgumentNullException>(() => HudText.Price(null));
        }

        [Test]
        public void EachRefusalHasItsMessage()
        {
            var battle = OnMain(new BattleSettings { StartingMoney = 10 });
            Assert.That(HudText.Refusal(battle, TowerPlacement.OnLane), Is.EqualTo("Can't build on the lane"));
            Assert.That(HudText.Refusal(battle, TowerPlacement.OnTower), Is.EqualTo("A tower already stands there"));
            Assert.That(HudText.Refusal(battle, TowerPlacement.OutsideLevel), Is.EqualTo("Can't build outside the level"));
            Assert.That(HudText.Refusal(battle, TowerPlacement.NotEnoughMoney), Is.EqualTo("Not enough money: a tower costs 20, you have 10"));
            Assert.That(HudText.Refusal(battle, TowerPlacement.OnPlayer), Is.EqualTo("The character stands there"));
            Assert.That(HudText.Refusal(battle, TowerPlacement.BattleOver), Is.EqualTo("The battle is over"));
            Assert.That(HudText.Refusal(battle, TowerPlacement.Placed), Is.EqualTo(""));
            Assert.That(HudText.Refusal(OnMain(new BattleSettings { TowerCost = 60 }), TowerPlacement.NotEnoughMoney),
                Is.EqualTo("Not enough money: a tower costs 60, you have 50"));
            Assert.Throws<ArgumentNullException>(() => HudText.Refusal(null, TowerPlacement.OnLane));
        }
    }
}
