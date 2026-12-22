using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/lane-distance.md. Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14).
    public class LaneDistanceTests
    {
        [Test]
        public void TheGoalIsZeroStepsFromTheGoal()
        {
            var lane = new Lane(new Cell(0, 0), new Cell(3, 0));
            Assert.That(lane.StepsToGoal(new Cell(3, 0)), Is.EqualTo(0));
        }

        [Test]
        public void EachCellBeforeTheGoalIsOneMoreStep()
        {
            // An L with a corner: 0,0 1,0 2,0 2,1 2,2 (goal).
            var lane = new Lane(new Cell(0, 0), new Cell(2, 0), new Cell(2, 2));
            Assert.That(lane.StepsToGoal(new Cell(2, 2)), Is.EqualTo(0));
            Assert.That(lane.StepsToGoal(new Cell(2, 1)), Is.EqualTo(1));
            Assert.That(lane.StepsToGoal(new Cell(2, 0)), Is.EqualTo(2), "the corner");
            Assert.That(lane.StepsToGoal(new Cell(1, 0)), Is.EqualTo(3));
            Assert.That(lane.StepsToGoal(new Cell(0, 0)), Is.EqualTo(4), "the spawn");
        }

        [Test]
        public void TheShortestLaneHasSpawnOneStepFromGoal()
        {
            var lane = new Lane(new Cell(5, 5), new Cell(5, 4));
            Assert.That(lane.StepsToGoal(new Cell(5, 5)), Is.EqualTo(1));
            Assert.That(lane.StepsToGoal(new Cell(5, 4)), Is.EqualTo(0));
        }

        [Test]
        public void StepsCountAlongTheLaneNotInAStraightLine()
        {
            // A U: 0,0 1,0 2,0 2,1 1,1 0,1 (goal). The spawn touches the goal but is 5 steps away by the lane.
            var lane = new Lane(new Cell(0, 0), new Cell(2, 0), new Cell(2, 1), new Cell(0, 1));
            Assert.That(lane.StepsToGoal(new Cell(0, 0)), Is.EqualTo(5));
            Assert.That(lane.StepsToGoal(new Cell(1, 0)), Is.EqualTo(4));
            Assert.That(lane.StepsToGoal(new Cell(1, 1)), Is.EqualTo(1));
        }

        [Test]
        public void ACellOffTheLaneIsMinusOne()
        {
            var lane = new Lane(new Cell(0, 0), new Cell(2, 0));
            Assert.That(lane.StepsToGoal(new Cell(2, 0)), Is.EqualTo(0));
            Assert.That(lane.StepsToGoal(new Cell(3, 0)), Is.EqualTo(-1), "next to the goal, past it");
            Assert.That(lane.StepsToGoal(new Cell(1, 1)), Is.EqualTo(-1), "beside the lane");
            Assert.That(lane.StepsToGoal(new Cell(-1, 0)), Is.EqualTo(-1), "before the spawn");
            Assert.That(lane.StepsToGoal(new Cell(50, 50)), Is.EqualTo(-1), "far away");
        }

        [Test]
        public void ACellOffTheMainLaneIsMinusOne()
        {
            var lane = Level.Main.Lane;
            Assert.That(lane.StepsToGoal(new Cell(1, 10)), Is.EqualTo(-1), "just past the goal");
            Assert.That(lane.StepsToGoal(new Cell(4, 2)), Is.EqualTo(-1), "beside the spawn");
            Assert.That(lane.StepsToGoal(new Cell(7, 9)), Is.EqualTo(-1), "a cell inside the bends");
            Assert.That(lane.StepsToGoal(new Cell(2, 10)), Is.EqualTo(0), "the goal");
        }

        [Test]
        public void OnTheMainLevelTheSpawnIs33StepsFromTheGoal()
        {
            var lane = Level.Main.Lane;
            Assert.That(lane.StepsToGoal(new Cell(3, 2)), Is.EqualTo(33), "the spawn");
            Assert.That(lane.StepsToGoal(new Cell(9, 5)), Is.EqualTo(24), "the second corner");
            Assert.That(lane.StepsToGoal(new Cell(5, 10)), Is.EqualTo(3), "the last corner");
            Assert.That(lane.StepsToGoal(new Cell(2, 10)), Is.EqualTo(0), "the goal");
        }

        [Test]
        public void EveryCellOfTheMainLaneIsOneStepFurtherThanTheNext()
        {
            var cells = Level.Main.Lane.Cells;
            for (var i = 0; i < cells.Count; i++)
                Assert.That(Level.Main.Lane.StepsToGoal(cells[i]), Is.EqualTo(cells.Count - 1 - i), cells[i].ToString());
        }
    }
}
