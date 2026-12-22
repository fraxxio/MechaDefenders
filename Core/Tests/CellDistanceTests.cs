using System;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/cell-distance.md.
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    public class CellDistanceTests
    {
        static readonly Direction[] AllDirections = { Direction.Up, Direction.Right, Direction.Down, Direction.Left };

        [Test]
        public void ACellIsZeroStepsFromItself()
        {
            Assert.That(new Cell(0, 0).DistanceTo(new Cell(0, 0)), Is.EqualTo(0));
            Assert.That(new Cell(7, 3).DistanceTo(new Cell(7, 3)), Is.EqualTo(0));
            Assert.That(new Cell(-4, -9).DistanceTo(new Cell(-4, -9)), Is.EqualTo(0));
        }

        [Test]
        public void EachNeighbourLeftRightUpOrDownIsOneStepAway()
        {
            var c = new Cell(5, 5);
            Assert.That(c.DistanceTo(new Cell(4, 5)), Is.EqualTo(1), "left");
            Assert.That(c.DistanceTo(new Cell(6, 5)), Is.EqualTo(1), "right");
            Assert.That(c.DistanceTo(new Cell(5, 6)), Is.EqualTo(1), "up");
            Assert.That(c.DistanceTo(new Cell(5, 4)), Is.EqualTo(1), "down");
            foreach (var d in AllDirections)
                Assert.That(c.DistanceTo(c.Step(d)), Is.EqualTo(1), d.ToString());
        }

        [Test]
        public void ADiagonalNeighbourIsTwoStepsAway()
        {
            var c = new Cell(5, 5);
            Assert.That(c.DistanceTo(new Cell(6, 6)), Is.EqualTo(2));
            Assert.That(c.DistanceTo(new Cell(4, 6)), Is.EqualTo(2));
            Assert.That(c.DistanceTo(new Cell(6, 4)), Is.EqualTo(2));
            Assert.That(c.DistanceTo(new Cell(4, 4)), Is.EqualTo(2));
        }

        [Test]
        public void AlongARowOrAColumnTheDistanceIsTheNumberOfCellsMoved()
        {
            Assert.That(new Cell(0, 0).DistanceTo(new Cell(5, 0)), Is.EqualTo(5));
            Assert.That(new Cell(2, 1).DistanceTo(new Cell(2, 8)), Is.EqualTo(7));
            Assert.That(new Cell(14, 3).DistanceTo(new Cell(0, 3)), Is.EqualTo(14));
        }

        [Test]
        public void OtherwiseTheStepsAcrossAndTheStepsUpOrDownAddUp()
        {
            Assert.That(new Cell(1, 2).DistanceTo(new Cell(4, 6)), Is.EqualTo(3 + 4));
            Assert.That(new Cell(12, 13).DistanceTo(new Cell(3, 2)), Is.EqualTo(9 + 11));
            Assert.That(new Cell(0, 15).DistanceTo(new Cell(14, 0)), Is.EqualTo(14 + 15));
        }

        [Test]
        public void CellsWithNegativeCoordinatesCountTheSameWay()
        {
            Assert.That(new Cell(-2, -3).DistanceTo(new Cell(4, 1)), Is.EqualTo(6 + 4));
            Assert.That(new Cell(-1, 0).DistanceTo(new Cell(0, 0)), Is.EqualTo(1));
            Assert.That(new Cell(-5, 2).DistanceTo(new Cell(-1, -2)), Is.EqualTo(4 + 4));
        }

        [Test]
        public void TheDistanceIsTheSameInBothDirections()
        {
            var cells = new[]
            {
                new Cell(0, 0), new Cell(3, 2), new Cell(9, 9), new Cell(-2, 5), new Cell(12, -7), new Cell(14, 15),
            };
            foreach (var a in cells)
                foreach (var b in cells)
                    Assert.That(a.DistanceTo(b), Is.EqualTo(b.DistanceTo(a)), $"{a} and {b}");
            Assert.That(new Cell(3, 2).DistanceTo(new Cell(9, 9)), Is.EqualTo(13));
            Assert.That(new Cell(9, 9).DistanceTo(new Cell(3, 2)), Is.EqualTo(13));
        }

        [Test]
        public void TheLaneAndTheEdgeOfTheLevelDoNotChangeTheDistance()
        {
            // A U-shaped lane: 16 cells from spawn to goal, yet the two are only 3 cells apart.
            var level = new Level(4, 6, new Lane(new Cell(0, 0), new Cell(0, 5), new Cell(3, 5), new Cell(3, 0)));
            var spawn = level.Lane.Spawn;
            var goal = level.Lane.Goal;
            Assert.That(spawn.DistanceTo(goal), Is.EqualTo(3));
            Assert.That(goal.DistanceTo(spawn), Is.EqualTo(3));

            // A cell outside the level is still counted like any other.
            var outside = new Cell(level.Width, 0);
            Assert.That(level.Contains(outside), Is.False);
            Assert.That(goal.DistanceTo(outside), Is.EqualTo(1));
            Assert.That(spawn.DistanceTo(outside), Is.EqualTo(4));
        }
    }
}
