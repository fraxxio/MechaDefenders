using System;
using System.Linq;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    public class LaneTests
    {
        [Test]
        public void ALaneFillsInTheCellsBetweenItsCorners()
        {
            var lane = new Lane(new Cell(0, 0), new Cell(2, 0), new Cell(2, 1));
            Assert.That(lane.Cells, Is.EqualTo(new[] { new Cell(0, 0), new Cell(1, 0), new Cell(2, 0), new Cell(2, 1) }));
            Assert.That(lane.Spawn, Is.EqualTo(new Cell(0, 0)));
            Assert.That(lane.Goal, Is.EqualTo(new Cell(2, 1)));
        }

        [Test]
        public void ALaneRefusesADiagonalLegACrossingAndASinglePoint()
        {
            Assert.Throws<ArgumentException>(() => new Lane(new Cell(0, 0), new Cell(1, 1)));
            Assert.Throws<ArgumentException>(() => new Lane(new Cell(0, 0), new Cell(2, 0), new Cell(2, 1), new Cell(1, 1), new Cell(1, 0)));
            Assert.Throws<ArgumentException>(() => new Lane(new Cell(0, 0)));
        }

        [Test]
        public void ALevelRefusesALaneThatLeavesIt() =>
            Assert.Throws<ArgumentException>(() => new Level(2, 2, new Lane(new Cell(0, 0), new Cell(2, 0))));

        [Test]
        public void TheMainLaneIsOneStepAtATime()
        {
            var cells = Level.Main.Lane.Cells;
            foreach (var (a, b) in cells.Zip(cells.Skip(1), (a, b) => (a, b)))
                Assert.That(Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y), Is.EqualTo(1), $"{a} to {b}");
        }
    }
}
