using System;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/move.md: the character walks, turns, stays on the level and is blocked by towers.
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    //
    // All on Level.Main (15 by 16 cells), the character starting on 6,3 with the default numbers: top speed 4, 0.1 s
    // to speed up and to slow down (so 40 cells/s² either way), 720 degrees a second, radius 0.3.
    // With equal speed-up and slow-down times, holding a direction for T >= 0.1 s from standing, then letting go
    // until it stands, carries it exactly 4 T cells: what the slower start loses, the slower stop gives back.
    public class PlayerTests
    {
        private const float Near = 0.01f;

        private static Battle Make(BattleSettings settings = null) => Battle.ForLevel(Level.Main, settings ?? new BattleSettings());

        private static Battle FreeTowers() => Make(new BattleSettings { TowerCost = 0 });

        private static void Place(Battle battle, int x, int y)
        {
            Assert.That(battle.PlaceTower(new Cell(x, y)), Is.EqualTo(TowerPlacement.Placed), $"a tower on {x},{y}");
        }

        /// <summary>Lets go of the keys for a whole second: long enough to stand still.</summary>
        private static void Settle(Player p) => p.Advance(0f, 0f, 1f);

        private static void At(Player p, float x, float y, float within, string what)
        {
            Assert.That(p.X, Is.EqualTo(x).Within(within), $"{what}: X");
            Assert.That(p.Y, Is.EqualTo(y).Within(within), $"{what}: Y");
        }

        private static float AngleBetween(float a, float b) => Math.Abs((((a - b) % 360f) + 540f) % 360f - 180f);

        private static void Facing(Player p, float degrees, string what)
        {
            Assert.That(p.Facing, Is.GreaterThanOrEqualTo(0f).And.LessThan(360f), $"{what}: facing stays from 0 to 360");
            Assert.That(AngleBetween(p.Facing, degrees), Is.LessThanOrEqualTo(0.5f), $"{what}: facing {p.Facing}, not {degrees}");
        }

        [Test]
        public void TheCharacterStartsStandingOnSixThreeFacingAwayFromTheCamera()
        {
            Assert.That(Level.Main.PlayerStart, Is.EqualTo(new Cell(6, 3)));
            var p = Make().Player;
            Assert.That(p, Is.Not.Null);
            Assert.That(p.X, Is.EqualTo(6f));
            Assert.That(p.Y, Is.EqualTo(3f));
            Assert.That(p.Cell, Is.EqualTo(new Cell(6, 3)));
            Assert.That(p.Speed, Is.EqualTo(0f));
            Assert.That(p.Facing, Is.EqualTo(0f));
            Assert.That(new Battle(Level.Main.Lane).Player, Is.Null, "a battle made from a lane alone has no character");
        }

        [Test]
        public void HoldingADirectionWalksFourCellsASecond()
        {
            var right = Make().Player;
            right.Advance(1f, 0f, 1f);
            Assert.That(right.Speed, Is.EqualTo(4f).Within(Near), "top speed");
            Settle(right);
            At(right, 10f, 3f, Near, "1 s to the right");
            Assert.That(right.Y, Is.EqualTo(3f).Within(1e-4f), "walking straight right never drifts up or down");
            Assert.That(right.Cell, Is.EqualTo(new Cell(10, 3)));
            Assert.That(right.Speed, Is.EqualTo(0f), "it stands once let go");

            var down = Make().Player;
            down.Advance(0f, -1f, 0.5f);
            Settle(down);
            At(down, 6f, 1f, Near, "0.5 s down");
        }

        [Test]
        public void ItWalksOnAndAcrossTheLaneAndThroughUfos()
        {
            var up = Make().Player;
            up.Advance(0f, 1f, 0.5f);
            Settle(up);
            At(up, 6f, 5f, Near, "0.5 s up, onto the lane at 6,5");

            // A UFO comes up the lane from 3,2 at 2 cells a second; the character crosses 3,3 as it passes.
            var battle = Make();
            battle.SendEnemy();
            var p = battle.Player;
            for (var i = 0; i < 100; i++)
            {
                p.Advance(-1f, 0f, 0.01f);
                battle.Advance(0.01f);
            }
            Settle(p);
            At(p, 2f, 3f, Near, "1 s to the left, across the lane at 3,3 and through the UFO on it");
        }

        [Test]
        public void ItGetsGoingAndStopsInATenthOfASecond()
        {
            var p = Make().Player;
            p.Advance(1f, 0f, 0.05f);
            Assert.That(p.Speed, Is.EqualTo(2f).Within(Near), "half way to top speed after 0.05 s");
            Assert.That(p.X, Is.EqualTo(6.05f).Within(Near));
            p.Advance(1f, 0f, 0.05f);
            Assert.That(p.Speed, Is.EqualTo(4f).Within(Near), "top speed after 0.1 s");
            Assert.That(p.X, Is.EqualTo(6.2f).Within(Near));
            p.Advance(1f, 0f, 1f);
            Assert.That(p.Speed, Is.EqualTo(4f).Within(Near), "never faster than top speed");
            Assert.That(p.X, Is.EqualTo(10.2f).Within(Near));
            p.Advance(0f, 0f, 0.05f);
            Assert.That(p.Speed, Is.EqualTo(2f).Within(Near), "half way to standing 0.05 s after letting go");
            Assert.That(p.X, Is.EqualTo(10.35f).Within(Near));
            p.Advance(0f, 0f, 0.05f);
            Assert.That(p.Speed, Is.EqualTo(0f).Within(Near), "standing 0.1 s after letting go");
            Assert.That(p.X, Is.EqualTo(10.4f).Within(Near));
            p.Advance(0f, 0f, 1f);
            Assert.That(p.X, Is.EqualTo(10.4f).Within(Near), "it stays where it stopped");
            Assert.That(p.Speed, Is.EqualTo(0f));
        }

        [Test]
        public void ItWalksAtTheSameSpeedInEveryDirection()
        {
            var diagonal = Make().Player;
            diagonal.Advance(1f, 1f, 1f);
            Assert.That(diagonal.Speed, Is.EqualTo(4f).Within(Near), "diagonally no faster than straight");
            Settle(diagonal);
            var gone = (float)Math.Sqrt((diagonal.X - 6f) * (diagonal.X - 6f) + (diagonal.Y - 3f) * (diagonal.Y - 3f));
            Assert.That(gone, Is.EqualTo(4f).Within(Near), "4 cells in 1 s, diagonally too");
            Assert.That(diagonal.X - 6f, Is.EqualTo(diagonal.Y - 3f).Within(Near), "straight along the diagonal");

            var downRight = Make().Player;
            downRight.Advance(1f, -1f, 0.5f);
            Settle(downRight);
            At(downRight, 6f + 2f / (float)Math.Sqrt(2), 3f - 2f / (float)Math.Sqrt(2), Near, "0.5 s down and right");

            var tooLong = Make().Player;
            tooLong.Advance(3f, 4f, 0.5f);
            Assert.That(tooLong.Speed, Is.EqualTo(4f).Within(Near), "a direction longer than 1 counts as 1");
            Settle(tooLong);
            At(tooLong, 6f + 0.6f * 2f, 3f + 0.8f * 2f, Near, "0.5 s along 3,4");

            var half = Make().Player;
            half.Advance(0.5f, 0f, 1f);
            Assert.That(half.Speed, Is.EqualTo(2f).Within(Near), "a half-pushed stick asks for half the top speed");
        }

        [Test]
        public void OneBigStepEndsWhereManySmallStepsDo()
        {
            var big = Make().Player;
            big.Advance(1f, 1f, 0.37f);
            big.Advance(-1f, 0f, 0.21f);
            big.Advance(0f, 0f, 0.3f);

            var small = Make().Player;
            for (var i = 0; i < 37; i++) small.Advance(1f, 1f, 0.01f);
            for (var i = 0; i < 21; i++) small.Advance(-1f, 0f, 0.01f);
            for (var i = 0; i < 18; i++) small.Advance(0f, 0f, 1f / 60f);

            At(small, big.X, big.Y, Near, "small steps against one big step each");
            Assert.That(small.Speed, Is.EqualTo(big.Speed).Within(Near));
            Assert.That(AngleBetween(small.Facing, big.Facing), Is.LessThanOrEqualTo(0.5f));

            var blockedBig = FreeTowers();
            Place(blockedBig, 8, 3);
            blockedBig.Player.Advance(1f, 0f, 1.3f);
            var blockedSmall = FreeTowers();
            Place(blockedSmall, 8, 3);
            for (var i = 0; i < 130; i++) blockedSmall.Player.Advance(1f, 0f, 0.01f);
            At(blockedBig.Player, 7.2f, 3f, 0.001f, "one big step into a tower");
            At(blockedSmall.Player, 7.2f, 3f, 0.001f, "small steps into a tower");
        }

        [Test]
        public void NoTimeChangesNothingAndTimeCannotRunBackwards()
        {
            var p = Make().Player;
            p.Advance(1f, 0f, 0f);
            At(p, 6f, 3f, 0f, "no time");
            Assert.That(p.Speed, Is.EqualTo(0f));
            Assert.That(p.Facing, Is.EqualTo(0f));

            p.Advance(1f, 0f, 0.2f);
            var x = p.X;
            var speed = p.Speed;
            var facing = p.Facing;
            Assert.Throws<ArgumentOutOfRangeException>(() => p.Advance(-1f, 0f, -0.1f));
            Assert.That(p.X, Is.EqualTo(x), "a refused step changes nothing");
            Assert.That(p.Speed, Is.EqualTo(speed));
            Assert.That(p.Facing, Is.EqualTo(facing));
        }

        [Test]
        public void ItTurnsToFaceTheWayItIsAskedToWalkAt720DegreesASecond()
        {
            var p = Make().Player;
            p.Advance(1f, 0f, 0.0625f);
            Facing(p, 45f, "an eighth of a turn after 1/16 s");
            p.Advance(1f, 0f, 0.0625f);
            Facing(p, 90f, "facing right after 1/8 s");
            p.Advance(1f, 0f, 0.5f);
            Facing(p, 90f, "it stops turning when it faces the way it walks");
            p.Advance(0f, 0f, 1f);
            Facing(p, 90f, "standing, it keeps facing the way it last walked");

            // Exactly behind it: it turns clockwise (to its right), from 90 by 180 and 270.
            p.Advance(-1f, 0f, 0.125f);
            Facing(p, 180f, "half way round to the left, clockwise");
            p.Advance(-1f, 0f, 0.125f);
            Facing(p, 270f, "facing left");
            // The shorter way: from 270 to 0 is a quarter turn clockwise, through 315.
            p.Advance(0f, 1f, 0.0625f);
            Facing(p, 315f, "the shorter way round to up");
            p.Advance(0f, 1f, 0.0625f);
            Facing(p, 0f, "facing up again");

            var left = Make().Player;
            left.Advance(-1f, 0f, 0.0625f);
            Facing(left, 315f, "from 0 to the left is the shorter way anticlockwise");

            var diagonal = Make().Player;
            diagonal.Advance(1f, 1f, 0.5f);
            Facing(diagonal, 45f, "up and right");

            var behind = Make().Player;
            behind.Advance(0f, -1f, 0.125f);
            Facing(behind, 90f, "from 0 to straight down it turns clockwise, through 90");
        }

        [Test]
        public void ItCannotWalkOffTheLevel()
        {
            var left = Make().Player;
            left.Advance(-1f, 0f, 10f);
            At(left, -0.2f, 3f, 0.001f, "the body stops at the left edge, half a cell left of column 0");
            left.Advance(-1f, 0f, 0.5f);
            Assert.That(left.X, Is.EqualTo(-0.2f).Within(0.001f), "pushing on does nothing");
            Assert.That(left.Speed, Is.EqualTo(0f).Within(Near), "it doesn't move while it pushes against the edge");

            var right = Make().Player;
            right.Advance(1f, 0f, 10f);
            Assert.That(right.X, Is.EqualTo(14.2f).Within(0.001f), "right edge");

            var down = Make().Player;
            down.Advance(0f, -1f, 10f);
            Assert.That(down.Y, Is.EqualTo(-0.2f).Within(0.001f), "bottom edge");

            var corner = Make().Player;
            corner.Advance(1f, 1f, 20f);
            At(corner, 14.2f, 15.2f, 0.001f, "the far corner");
            corner.Advance(-1f, 1f, 1f);
            Assert.That(corner.Y, Is.EqualTo(15.2f).Within(0.001f), "it slides along the edge");
            Assert.That(corner.X, Is.LessThan(12f), "it slides along the edge, not stopped dead");

            var wide = Battle.ForLevel(Level.Main, new BattleSettings(), new PlayerSettings { Radius = 0.45f }).Player;
            wide.Advance(-1f, 0f, 10f);
            Assert.That(wide.X, Is.EqualTo(-0.05f).Within(0.001f), "a wider body stops further in");
        }

        [Test]
        public void TowersBlockItFromEverySide()
        {
            var battle = FreeTowers();
            Place(battle, 8, 3);
            Place(battle, 4, 3);
            Place(battle, 6, 1);
            var p = battle.Player;
            p.Advance(1f, 0f, 2f);
            At(p, 7.2f, 3f, 0.001f, "against the left side of the tower on 8,3");
            Assert.That(p.Speed, Is.EqualTo(0f).Within(Near), "it doesn't move while it pushes against a tower");
            Facing(p, 90f, "it still faces the tower it pushes against");

            p.Advance(-1f, 0f, 2f);
            At(p, 4.8f, 3f, 0.001f, "against the right side of the tower on 4,3");

            var below = FreeTowers();
            Place(below, 6, 1);
            below.Player.Advance(0f, -1f, 2f);
            At(below.Player, 6f, 1.8f, 0.001f, "against the top of the tower on 6,1");

            var above = FreeTowers();
            Place(above, 6, 4);
            above.Player.Advance(0f, 1f, 2f);
            At(above.Player, 6f, 3.2f, 0.001f, "against the bottom of the tower on 6,4");
        }

        [Test]
        public void ItSlidesAlongTowersInsteadOfStoppingDead()
        {
            var battle = FreeTowers();
            Place(battle, 8, 3);
            var p = battle.Player;
            p.Advance(1f, 0f, 1f);
            At(p, 7.2f, 3f, 0.001f, "against the tower on 8,3");
            p.Advance(1f, 1f, 0.15f);
            Assert.That(p.X, Is.EqualTo(7.2f).Within(0.001f), "pushed up and right, it stays against the tower's side");
            Assert.That(p.Y, Is.GreaterThan(3.15f), "and slides up along it");
            Facing(p, 45f, "it faces the way it is asked to walk, not the way it slides");
            p.Advance(1f, 1f, 1f);
            Assert.That(p.Y, Is.GreaterThan(4f), "past the tower's corner");
            Assert.That(p.X, Is.GreaterThan(7.7f), "and on up and right, round the corner");

            // A wall of five towers on 8,0 to 8,4: it slides down along it without catching where two towers meet.
            var wall = FreeTowers();
            for (var y = 0; y <= 4; y++) Place(wall, 8, y);
            var w = wall.Player;
            w.Advance(1f, 0f, 1f);
            w.Advance(1f, -1f, 0.3f);
            var y0 = w.Y;
            w.Advance(1f, -1f, 0.1f);
            Assert.That(y0 - w.Y, Is.EqualTo(0.4f / (float)Math.Sqrt(2)).Within(Near),
                "pushed down and right at a wall, it slides at the part of its speed along the wall: 2.83 cells/s");
            Assert.That(w.X, Is.EqualTo(7.2f).Within(0.001f), "still against the wall");
            w.Advance(1f, -1f, 2f);
            At(w, 7.2f, -0.2f, 0.001f, "down to the level's bottom edge, where the wall meets it");
        }

        [Test]
        public void ATowerCannotBePlacedWhereTheCharacterStandsAndTheRefusalCostsNothing()
        {
            var battle = Make();
            Assert.That(battle.PlaceTower(new Cell(6, 3)), Is.EqualTo(TowerPlacement.OnPlayer));
            Assert.That(battle.Towers.Count, Is.EqualTo(0));
            Assert.That(battle.TowersRefused, Is.EqualTo(1), "counted like every refusal");
            Assert.That(battle.Money, Is.EqualTo(50), "a refusal costs nothing");
            Place(battle, 5, 3);
            Place(battle, 7, 3);
            Assert.That(battle.Money, Is.EqualTo(10), "the cells beside it are free");

            var poor = Make(new BattleSettings { StartingMoney = 0 });
            Assert.That(poor.PlaceTower(new Cell(6, 3)), Is.EqualTo(TowerPlacement.OnPlayer), "the character comes before money");
        }

        [Test]
        public void ATowerIsRefusedOnEveryCellTheBodyCovers()
        {
            var half = FreeTowers();
            half.Player.Advance(1f, 0f, 0.125f);
            Settle(half.Player);
            At(half.Player, 6.5f, 3f, Near, "on the edge between 6,3 and 7,3");
            Assert.That(half.Player.Covers(new Cell(6, 3)), Is.True);
            Assert.That(half.Player.Covers(new Cell(7, 3)), Is.True);
            Assert.That(half.Player.Covers(new Cell(5, 3)), Is.False);
            Assert.That(half.Player.Covers(new Cell(7, 4)), Is.False);
            Assert.That(half.PlaceTower(new Cell(7, 3)), Is.EqualTo(TowerPlacement.OnPlayer));
            Assert.That(half.PlaceTower(new Cell(6, 3)), Is.EqualTo(TowerPlacement.OnPlayer));
            Place(half, 5, 3);
            Place(half, 6, 4);
            Place(half, 7, 4);

            // 0.44 cells up and right from 6,3: 0.27 from the corner of 7,4, so the body reaches into it.
            var diagonal = FreeTowers();
            diagonal.Player.Advance(1f, 1f, 0.11f);
            Settle(diagonal.Player);
            Assert.That(diagonal.Player.Covers(new Cell(7, 4)), Is.True);
            Assert.That(diagonal.PlaceTower(new Cell(7, 4)), Is.EqualTo(TowerPlacement.OnPlayer), "the corner cell it reaches into");
            Assert.That(diagonal.PlaceTower(new Cell(6, 4)), Is.EqualTo(TowerPlacement.OnPlayer));

            // 0.1 cell right of 6,3: the body ends at 6.4, short of 7,3.
            var near = FreeTowers();
            near.Player.Advance(1f, 0f, 0.05f);
            Settle(near.Player);
            At(near.Player, 6.1f, 3f, Near, "0.1 cell right of the centre of 6,3");
            Assert.That(near.Player.Covers(new Cell(7, 3)), Is.False);
            Place(near, 7, 3);
            Assert.That(near.Player.Cell, Is.EqualTo(new Cell(6, 3)));
        }

        [Test]
        public void TheOtherReasonsComeFirst()
        {
            var lane = FreeTowers();
            lane.Player.Advance(-1f, 0f, 0.75f);
            Settle(lane.Player);
            At(lane.Player, 3f, 3f, Near, "on the lane at 3,3");
            Assert.That(lane.PlaceTower(new Cell(3, 3)), Is.EqualTo(TowerPlacement.OnLane));

            var lost = Make(new BattleSettings { WaveSizes = new[] { 1 }, StartingGoalHealth = 1 });
            lost.StartWaves();
            lost.Advance(100f);
            Assert.That(lost.Phase, Is.EqualTo(BattlePhase.Lost));
            Assert.That(lost.PlaceTower(new Cell(6, 3)), Is.EqualTo(TowerPlacement.BattleOver));
            lost.Player.Advance(1f, 0f, 0.5f);
            Assert.That(lost.Player.X, Is.GreaterThan(7f), "the character still walks once the battle is over");
        }
    }
}
