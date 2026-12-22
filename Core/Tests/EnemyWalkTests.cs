using System;
using System.Linq;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/enemy-walk.md: one enemy on its path.
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    public class EnemyWalkTests
    {
        private const float Near = 0.001f;
        private const float Speed = 2f; // the default speed; the settings' defaults are tested in BattleSettingsTests
        private static readonly float Corner = (float)(1 - Math.PI / 4); // what rounding one corner saves

        // An L: 0,0 1,0 2,0 (corner) 2,1 2,2. Walks right, then up.
        private static Lane RightThenUp() => new Lane(new Cell(0, 0), new Cell(2, 0), new Cell(2, 2));

        // 2,0 2,1 2,2 (corner) 1,2 0,2. Walks up, then left.
        private static Lane UpThenLeft() => new Lane(new Cell(2, 0), new Cell(2, 2), new Cell(0, 2));

        private static Enemy Walker(Lane lane) => new Enemy(lane, Speed);

        [Test]
        public void ANewEnemyStandsOnTheSpawnFacingTheFirstLeg()
        {
            var enemy = Walker(Level.Main.Lane);
            Assert.That(enemy.X, Is.EqualTo(3f).Within(Near));
            Assert.That(enemy.Y, Is.EqualTo(2f).Within(Near));
            Assert.That(enemy.Heading, Is.EqualTo(0f).Within(Near), "the main lane starts upwards");
            Assert.That(enemy.Walked, Is.EqualTo(0f));
            Assert.That(enemy.Speed, Is.EqualTo(Speed));
            Assert.That(enemy.ReachedGoal, Is.False);

            var left = Walker(new Lane(new Cell(4, 1), new Cell(0, 1)));
            Assert.That(left.Heading, Is.EqualTo(270f).Within(Near), "a lane that starts leftwards");
            var down = Walker(new Lane(new Cell(1, 4), new Cell(1, 0)));
            Assert.That(down.Heading, Is.EqualTo(180f).Within(Near), "a lane that starts downwards");
            var right = Walker(new Lane(new Cell(0, 1), new Cell(4, 1)));
            Assert.That(right.Heading, Is.EqualTo(90f).Within(Near), "a lane that starts rightwards");
        }

        [Test]
        public void AnEnemyWithoutALaneOrWithoutSpeedIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new Enemy(null, Speed));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Enemy(RightThenUp(), 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Enemy(RightThenUp(), -1f));
        }

        [Test]
        public void OnAStraightLegTheEnemyWalksAtItsSpeedAlongTheCentres()
        {
            var enemy = Walker(new Lane(new Cell(0, 3), new Cell(6, 3)));
            enemy.Advance(0.25f);
            Assert.That(enemy.X, Is.EqualTo(0.5f).Within(Near));
            Assert.That(enemy.Y, Is.EqualTo(3f).Within(Near));
            Assert.That(enemy.Walked, Is.EqualTo(0.5f).Within(Near));
            enemy.Advance(1f);
            Assert.That(enemy.X, Is.EqualTo(2.5f).Within(Near));
            Assert.That(enemy.Y, Is.EqualTo(3f).Within(Near));
            Assert.That(enemy.Heading, Is.EqualTo(90f).Within(Near));
            Assert.That(enemy.ReachedGoal, Is.False);

            var slow = new Enemy(new Lane(new Cell(0, 3), new Cell(6, 3)), 0.5f);
            slow.Advance(3f);
            Assert.That(slow.Speed, Is.EqualTo(0.5f));
            Assert.That(slow.X, Is.EqualTo(1.5f).Within(Near), "half a cell per second for 3 s");
            Assert.That(slow.Walked, Is.EqualTo(1.5f).Within(Near));
        }

        [Test]
        public void NoTimeMeansNoStep()
        {
            var enemy = Walker(RightThenUp());
            enemy.Advance(0.5f);
            enemy.Advance(0f);
            Assert.That(enemy.X, Is.EqualTo(1f).Within(Near));
            Assert.That(enemy.Walked, Is.EqualTo(1f).Within(Near));
        }

        [Test]
        public void NegativeTimeIsRefusedAndChangesNothing()
        {
            var enemy = Walker(RightThenUp());
            enemy.Advance(0.5f);
            Assert.Throws<ArgumentOutOfRangeException>(() => enemy.Advance(-0.1f));
            Assert.That(enemy.X, Is.EqualTo(1f).Within(Near));
            Assert.That(enemy.Y, Is.EqualTo(0f).Within(Near));
            Assert.That(enemy.Walked, Is.EqualTo(1f).Within(Near));
        }

        [Test]
        public void ACornerIsAQuarterCircleThroughTheCornerCell()
        {
            var lane = RightThenUp();
            var enemy = Walker(lane);
            Assert.That(enemy.PathLength, Is.EqualTo(4 - Corner).Within(Near), "4 steps, one corner rounded");

            // The curve starts at the middle of the corner cell's left edge...
            enemy.Advance(1.5f / Speed);
            Assert.That(enemy.X, Is.EqualTo(1.5f).Within(Near));
            Assert.That(enemy.Y, Is.EqualTo(0f).Within(Near));
            Assert.That(enemy.Heading, Is.EqualTo(90f).Within(Near));

            // ...is halfway round after an eighth of a circle of radius 0.5, around the inner corner 1.5,0.5...
            enemy.Advance((float)(Math.PI / 8) / Speed);
            var h = (float)(0.5 * Math.Sqrt(0.5));
            Assert.That(enemy.X, Is.EqualTo(1.5f + h).Within(Near));
            Assert.That(enemy.Y, Is.EqualTo(0.5f - h).Within(Near));
            Assert.That(enemy.Heading, Is.EqualTo(45f).Within(0.01f), "halfway between right and up");

            // ...and ends at the middle of its top edge, facing up. The enemy never stands on the corner's centre.
            enemy.Advance((float)(Math.PI / 8) / Speed);
            Assert.That(enemy.X, Is.EqualTo(2f).Within(Near));
            Assert.That(enemy.Y, Is.EqualTo(0.5f).Within(Near));
            Assert.That(enemy.Heading, Is.EqualTo(0f).Within(0.01f).Or.EqualTo(360f).Within(0.01f));
            Assert.That(enemy.Heading, Is.LessThan(360f));
        }

        [Test]
        public void ATurnTheOtherWayTurnsThroughTheShortSide()
        {
            // Up (0) then left (270): it turns through 315, not through 90 and 180.
            var enemy = Walker(UpThenLeft());
            enemy.Advance((1.5f + (float)(Math.PI / 8)) / Speed);
            var h = (float)(0.5 * Math.Sqrt(0.5));
            Assert.That(enemy.X, Is.EqualTo(1.5f + h).Within(Near));
            Assert.That(enemy.Y, Is.EqualTo(1.5f + h).Within(Near));
            Assert.That(enemy.Heading, Is.EqualTo(315f).Within(0.01f));
            enemy.Advance((float)(Math.PI / 8) / Speed);
            Assert.That(enemy.X, Is.EqualTo(1.5f).Within(Near));
            Assert.That(enemy.Y, Is.EqualTo(2f).Within(Near));
            Assert.That(enemy.Heading, Is.EqualTo(270f).Within(0.01f));
        }

        [Test]
        public void TwoCornersSideBySideJoinWithoutAStraightBetweenThem()
        {
            // A U: 0,0 1,0 2,0 (corner) 2,1 (corner) 1,1 0,1. 5 steps, two corners rounded.
            var enemy = Walker(new Lane(new Cell(0, 0), new Cell(2, 0), new Cell(2, 1), new Cell(0, 1)));
            Assert.That(enemy.PathLength, Is.EqualTo(5 - 2 * Corner).Within(Near));
            enemy.Advance((1.5f + (float)(Math.PI / 4)) / Speed);
            Assert.That(enemy.X, Is.EqualTo(2f).Within(Near), "between the two corner cells");
            Assert.That(enemy.Y, Is.EqualTo(0.5f).Within(Near));
            Assert.That(enemy.Heading, Is.EqualTo(0f).Within(0.01f).Or.EqualTo(360f).Within(0.01f));
            enemy.Advance((float)(Math.PI / 4) / Speed);
            Assert.That(enemy.X, Is.EqualTo(1.5f).Within(Near));
            Assert.That(enemy.Y, Is.EqualTo(1f).Within(Near));
            Assert.That(enemy.Heading, Is.EqualTo(270f).Within(0.01f));
        }

        [Test]
        public void TheMainPathIsAbout31AndAHalfCellsAndTakesAbout15And3QuarterSeconds()
        {
            var enemy = Walker(Level.Main.Lane);
            var length = 33 - 7 * Corner; // 34 cells, 7 corners
            Assert.That(enemy.PathLength, Is.EqualTo(length).Within(Near));
            Assert.That(length, Is.EqualTo(31.498f).Within(Near));

            enemy.Advance(15.7f);
            Assert.That(enemy.ReachedGoal, Is.False, "not yet after 15.7 s");
            Assert.That(enemy.Walked, Is.EqualTo(31.4f).Within(Near));
            enemy.Advance(0.1f);
            Assert.That(enemy.ReachedGoal, Is.True, "there after 15.8 s");
        }

        [Test]
        public void AtTheGoalTheEnemyStandsOnItsCentreAndGoesNoFurther()
        {
            var enemy = Walker(Level.Main.Lane);
            enemy.Advance(100f);
            Assert.That(enemy.ReachedGoal, Is.True);
            Assert.That(enemy.X, Is.EqualTo(2f).Within(Near));
            Assert.That(enemy.Y, Is.EqualTo(10f).Within(Near));
            Assert.That(enemy.Walked, Is.EqualTo(enemy.PathLength).Within(Near));
            Assert.That(enemy.Heading, Is.EqualTo(270f).Within(Near), "the last leg runs left");
            enemy.Advance(1f);
            Assert.That(enemy.X, Is.EqualTo(2f).Within(Near));
            Assert.That(enemy.Y, Is.EqualTo(10f).Within(Near));
            Assert.That(enemy.ReachedGoal, Is.True);
        }

        [Test]
        public void TheShortestLaneIsOneCellAndHalfASecond()
        {
            var enemy = Walker(new Lane(new Cell(5, 5), new Cell(5, 4)));
            Assert.That(enemy.PathLength, Is.EqualTo(1f).Within(Near));
            Assert.That(enemy.Heading, Is.EqualTo(180f).Within(Near));
            enemy.Advance(0.49f);
            Assert.That(enemy.ReachedGoal, Is.False);
            enemy.Advance(0.01f);
            Assert.That(enemy.ReachedGoal, Is.True);
            Assert.That(enemy.Y, Is.EqualTo(4f).Within(Near));
        }

        [Test]
        public void ManySmallStepsEndWhereOneBigStepEnds()
        {
            var big = Walker(Level.Main.Lane);
            var small = Walker(Level.Main.Lane);
            var odd = Walker(Level.Main.Lane);
            big.Advance(10f);
            for (var i = 0; i < 1000; i++) small.Advance(0.01f);
            foreach (var dt in new[] { 0.7f, 3.3f, 0.016f, 2.984f, 3f }) odd.Advance(dt);
            foreach (var other in new[] { small, odd })
            {
                Assert.That(other.X, Is.EqualTo(big.X).Within(0.01f));
                Assert.That(other.Y, Is.EqualTo(big.Y).Within(0.01f));
                Assert.That(other.Walked, Is.EqualTo(20f).Within(0.01f));
                Assert.That(other.Heading, Is.EqualTo(big.Heading).Within(0.5f));
            }
            Assert.That(big.Walked, Is.EqualTo(20f).Within(Near));
        }

        [Test]
        public void TheEnemyMovesAndTurnsSmoothlyAndStaysOnTheLane()
        {
            var lane = Level.Main.Lane;
            var enemy = Walker(lane);
            const float dt = 0.01f;
            float x = enemy.X, y = enemy.Y, heading = enemy.Heading;
            var steps = 0;
            while (!enemy.ReachedGoal)
            {
                Assert.That(steps++, Is.LessThan(2000), "the enemy never arrives");
                enemy.Advance(dt);
                var moved = Math.Sqrt((enemy.X - x) * (enemy.X - x) + (enemy.Y - y) * (enemy.Y - y));
                Assert.That(moved, Is.LessThanOrEqualTo(Speed * dt + Near), $"a jump at {x},{y}");
                Assert.That(moved, Is.GreaterThan(0.0), $"stuck at {x},{y}");
                var turn = Math.Abs(enemy.Heading - heading);
                turn = Math.Min(turn, 360 - turn);
                // A quarter turn over a quarter circle of radius 0.5 is 90 degrees per 0.785 cells: about 2.3 degrees per step.
                Assert.That(turn, Is.LessThanOrEqualTo(3.0), $"a sudden turn at {enemy.X},{enemy.Y}");
                Assert.That(enemy.Heading, Is.GreaterThanOrEqualTo(0f).And.LessThan(360f));
                var onLane = lane.Cells.Any(c => Math.Abs(c.X - enemy.X) <= 0.5f + Near && Math.Abs(c.Y - enemy.Y) <= 0.5f + Near);
                Assert.That(onLane, Is.True, $"off the lane at {enemy.X},{enemy.Y}");
                x = enemy.X;
                y = enemy.Y;
                heading = enemy.Heading;
            }
            Assert.That(steps * dt, Is.EqualTo(15.75f).Within(0.02f));
        }
    }
}
