using System.Collections.Generic;
using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/tower.md: placing towers, and towers that shoot.
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    //
    // Most tests use a level of 9 by 3 cells with a straight lane along its middle row, from 0,1 to 8,1: a path of
    // 8 cells, 4 s at the default speed of 2 cells a second. An enemy that has walked d cells is in cell 0 while
    // d < 0.5 and in cell k while k - 0.5 <= d < k + 0.5, so it enters cell k at (k - 0.5) / 2 s after it came.
    // A tower on 4,0 is |x - 4| + 1 steps from lane cell x,1, so with a range of 3 it reaches cells 2,1 to 6,1:
    // an enemy is in reach from 0.75 s to 3.25 s after it came.
    public class TowerTests
    {
        private const float Near = 0.001f;

        private static Level Field() => new Level(9, 3, new Lane(new Cell(0, 1), new Cell(8, 1)));

        private static Battle Make(BattleSettings settings = null) => Battle.ForLevel(Field(), settings ?? new BattleSettings());

        private static Tower Place(Battle battle, int x, int y)
        {
            Assert.That(battle.PlaceTower(new Cell(x, y)), Is.EqualTo(TowerPlacement.Placed), $"a tower on {x},{y}");
            return battle.Towers[battle.Towers.Count - 1];
        }

        [Test]
        public void ATowerStandsOnAFreeCellOfTheLevel()
        {
            // Specs/money.md: enough money for the four towers of this test.
            var battle = Make(new BattleSettings { StartingMoney = 80 });
            Assert.That(battle.Towers, Is.Empty);
            Assert.That(battle.TowersRefused, Is.EqualTo(0));
            Assert.That(battle.PlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.Placed));
            Assert.That(battle.PlaceTower(new Cell(0, 0)), Is.EqualTo(TowerPlacement.Placed), "a corner of the level is inside it");
            Assert.That(battle.PlaceTower(new Cell(8, 2)), Is.EqualTo(TowerPlacement.Placed), "the far corner too");
            Assert.That(battle.PlaceTower(new Cell(3, 0)), Is.EqualTo(TowerPlacement.Placed), "next to another tower is fine");
            Assert.That(battle.Towers.Count, Is.EqualTo(4));
            Assert.That(battle.Towers[0].Cell, Is.EqualTo(new Cell(4, 0)), "in the order they were placed");
            Assert.That(battle.Towers[1].Cell, Is.EqualTo(new Cell(0, 0)));
            Assert.That(battle.Towers[2].Cell, Is.EqualTo(new Cell(8, 2)));
            Assert.That(battle.Towers[3].Cell, Is.EqualTo(new Cell(3, 0)));
            Assert.That(battle.TowersRefused, Is.EqualTo(0));
            var tower = battle.Towers[0];
            Assert.That(tower.Shots, Is.EqualTo(0));
            Assert.That(tower.Target, Is.Null);
            Assert.That(tower.LastHit, Is.Null);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Waiting), "placing a tower starts nothing");
            Assert.That(battle.Enemies, Is.Empty);
            Assert.That(battle.GoalHealth, Is.EqualTo(10));
        }

        [Test]
        public void APlacementOnTheLaneOnATowerOrOutsideTheLevelIsRefusedSaysWhyAndIsCounted()
        {
            var battle = Make();
            Place(battle, 4, 0);

            Assert.That(battle.PlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.OnTower));
            Assert.That(battle.TowersRefused, Is.EqualTo(1));
            Assert.That(battle.PlaceTower(new Cell(4, 1)), Is.EqualTo(TowerPlacement.OnLane));
            Assert.That(battle.PlaceTower(new Cell(0, 1)), Is.EqualTo(TowerPlacement.OnLane), "the spawn is on the lane");
            Assert.That(battle.PlaceTower(new Cell(8, 1)), Is.EqualTo(TowerPlacement.OnLane), "the goal is on the lane");
            Assert.That(battle.TowersRefused, Is.EqualTo(4));
            Assert.That(battle.PlaceTower(new Cell(-1, 0)), Is.EqualTo(TowerPlacement.OutsideLevel));
            Assert.That(battle.PlaceTower(new Cell(9, 0)), Is.EqualTo(TowerPlacement.OutsideLevel), "x runs 0 to 8");
            Assert.That(battle.PlaceTower(new Cell(0, 3)), Is.EqualTo(TowerPlacement.OutsideLevel), "y runs 0 to 2");
            Assert.That(battle.PlaceTower(new Cell(0, -1)), Is.EqualTo(TowerPlacement.OutsideLevel));
            Assert.That(battle.PlaceTower(new Cell(100, 100)), Is.EqualTo(TowerPlacement.OutsideLevel));
            Assert.That(battle.TowersRefused, Is.EqualTo(9), "each refusal counts once");
            Assert.That(battle.Towers.Count, Is.EqualTo(1), "a refusal places nothing");
            Assert.That(battle.Towers[0].Cell, Is.EqualTo(new Cell(4, 0)));
        }

        [Test]
        public void ABattleMadeWithALaneAloneHasNoLevelAndRefusesEveryTowerAsOutsideIt()
        {
            var battle = new Battle(new Lane(new Cell(0, 1), new Cell(8, 1)));
            Assert.That(battle.Level, Is.Null);
            Assert.That(battle.PlaceTower(new Cell(4, 0)), Is.EqualTo(TowerPlacement.OutsideLevel));
            Assert.That(battle.Towers, Is.Empty);
            Assert.That(battle.TowersRefused, Is.EqualTo(1));

            var level = Field();
            Assert.That(Battle.ForLevel(level, new BattleSettings()).Level, Is.SameAs(level));
        }

        [Test]
        public void AnEnemyIsInTheLaneCellItIsCrossingAndOnTheEdgeInTheOneItEnters()
        {
            var battle = Make();
            var enemy = battle.SendEnemy();
            Assert.That(enemy.Cell, Is.EqualTo(new Cell(0, 1)), "on the spawn");
            battle.Advance(0.2f); // 0.4 cells
            Assert.That(enemy.Cell, Is.EqualTo(new Cell(0, 1)));
            battle.Advance(0.05f); // 0.5 cells: on the edge
            Assert.That(enemy.Cell, Is.EqualTo(new Cell(1, 1)), "on the edge, in the cell it enters");
            battle.Advance(0.45f); // 1.4 cells
            Assert.That(enemy.Cell, Is.EqualTo(new Cell(1, 1)));
            battle.Advance(0.1f); // 1.6 cells
            Assert.That(enemy.Cell, Is.EqualTo(new Cell(2, 1)));

            // Round a corner: on the lane 0,0 > 4,0 > 4,2 the corner 4,0 is crossed from 3.5 to 3.5 + pi/4 cells.
            var bend = new Battle(new Lane(new Cell(0, 0), new Cell(4, 0), new Cell(4, 2)));
            var e = bend.SendEnemy();
            bend.Advance(1.8f); // 3.6 cells
            Assert.That(e.Cell, Is.EqualTo(new Cell(4, 0)), "in the corner cell");
            bend.Advance(0.3f); // 4.2 cells
            Assert.That(e.Cell, Is.EqualTo(new Cell(4, 0)), "still in the corner cell, about 4.285 cells long");
            bend.Advance(0.1f); // 4.4 cells
            Assert.That(e.Cell, Is.EqualTo(new Cell(4, 1)));
        }

        [Test]
        public void EnemiesComeWithThreeHealth()
        {
            var battle = Make();
            var sent = battle.SendEnemy();
            Assert.That(sent.Health, Is.EqualTo(3), "sent by hand");
            battle.StartWaves();
            Assert.That(battle.Enemies[1].Health, Is.EqualTo(3), "in a wave");
            battle.Advance(1f);
            Assert.That(sent.Health, Is.EqualTo(3), "nothing hurts them without towers");
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(0));
        }

        [Test]
        public void ATowerHitsTheEnemyInReachOnceASecondForOneAndTheThirdHitDestroysIt()
        {
            var battle = Make();
            var tower = Place(battle, 4, 0);
            var enemy = battle.SendEnemy();

            battle.Advance(0.7f); // 1.4 cells: in cell 1,1, 4 steps from the tower
            Assert.That(enemy.Health, Is.EqualTo(3), "4 steps away is out of reach");
            Assert.That(tower.Target, Is.Null);
            Assert.That(tower.Shots, Is.EqualTo(0));

            battle.Advance(0.1f); // it entered cell 2,1, 3 steps away, at 0.75 s
            Assert.That(enemy.Health, Is.EqualTo(2), "3 steps away is in reach: hit the moment it comes in reach");
            Assert.That(tower.Shots, Is.EqualTo(1));
            Assert.That(tower.LastHit, Is.SameAs(enemy));
            Assert.That(tower.Target, Is.SameAs(enemy));

            battle.Advance(0.9f); // 1.7 s
            Assert.That(enemy.Health, Is.EqualTo(2), "no second shot before a second has passed");
            Assert.That(tower.Target, Is.SameAs(enemy), "it keeps aiming while it waits");
            battle.Advance(0.1f); // 1.8 s: the second shot came at 1.75 s
            Assert.That(enemy.Health, Is.EqualTo(1));
            Assert.That(tower.Shots, Is.EqualTo(2));

            battle.Advance(0.9f); // 2.7 s
            Assert.That(enemy.Health, Is.EqualTo(1));
            Assert.That(battle.Enemies, Is.EqualTo(new[] { enemy }));
            battle.Advance(0.1f); // 2.8 s: the third shot came at 2.75 s
            Assert.That(enemy.Health, Is.EqualTo(0));
            Assert.That(battle.Enemies, Is.Empty, "at 0 health the enemy disappears");
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(1));
            Assert.That(tower.Shots, Is.EqualTo(3));
            Assert.That(tower.LastHit, Is.SameAs(enemy), "the last hit is kept after the enemy is gone");
            Assert.That(tower.Target, Is.Null, "nothing left to aim at");

            battle.Advance(5f);
            Assert.That(battle.EnemiesArrived, Is.EqualTo(0), "a destroyed enemy never reaches the goal");
            Assert.That(battle.GoalHealth, Is.EqualTo(10));
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(1));
            Assert.That(tower.Shots, Is.EqualTo(3));
        }

        [Test]
        public void ATowerReachesThreeStepsAndNotFour()
        {
            // 100 health, so nothing is destroyed; a shot every 0.6 s: at 0.75, 1.35, 1.95, 2.55 and 3.15 s.
            // At 3.25 s the enemy enters cell 7,1, 4 steps away; the next shot would have been at 3.75 s.
            var battle = Make(new BattleSettings { EnemyHealth = 100, TowerFireInterval = 0.6f });
            var tower = Place(battle, 4, 0);
            var enemy = battle.SendEnemy();
            battle.Advance(3.2f);
            Assert.That(enemy.Health, Is.EqualTo(95));
            Assert.That(tower.Shots, Is.EqualTo(5));
            Assert.That(tower.Target, Is.SameAs(enemy), "in cell 6,1, 3 steps away");
            battle.Advance(0.1f); // 3.3 s: in cell 7,1
            Assert.That(tower.Target, Is.Null, "4 steps away is out of reach");
            battle.Advance(10f);
            Assert.That(enemy.Health, Is.EqualTo(95), "no shot once it is 4 steps away, nor on the goal");
            Assert.That(tower.Shots, Is.EqualTo(5));
            Assert.That(battle.EnemiesArrived, Is.EqualTo(1), "an enemy with health left reaches the goal as before");
            Assert.That(battle.GoalHealth, Is.EqualTo(9));
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(0));
        }

        [Test]
        public void AnIdleTowerFiresTheMomentAnEnemyComesInReachButSavesNoShots()
        {
            var battle = Make();
            var tower = Place(battle, 4, 0);
            battle.Advance(10f);
            Assert.That(tower.Shots, Is.EqualTo(0), "no shot without an enemy in reach");
            var enemy = battle.SendEnemy();
            battle.Advance(0.8f);
            Assert.That(enemy.Health, Is.EqualTo(2), "one shot when it comes in reach, not one for each idle second");
            Assert.That(tower.Shots, Is.EqualTo(1));
            battle.Advance(0.9f);
            Assert.That(enemy.Health, Is.EqualTo(2));
            battle.Advance(0.1f);
            Assert.That(enemy.Health, Is.EqualTo(1));
        }

        [Test]
        public void TheSecondAfterAShotRunsOnWhileNoEnemyIsInReach()
        {
            // Enemies with 1 health. A comes at 0 s, in reach at 0.75 s: destroyed. B comes at 0.4 s, in reach at
            // 1.15 s, but the tower can fire again only at 1.75 s.
            var battle = Make(new BattleSettings { EnemyHealth = 1 });
            var tower = Place(battle, 4, 0);
            var a = battle.SendEnemy();
            battle.Advance(0.4f);
            var b = battle.SendEnemy();
            battle.Advance(0.4f); // 0.8 s
            Assert.That(a.Health, Is.EqualTo(0));
            Assert.That(battle.Enemies, Is.EqualTo(new[] { b }));
            battle.Advance(0.8f); // 1.6 s
            Assert.That(b.Health, Is.EqualTo(1), "in reach since 1.15 s, but the tower waits until 1.75 s");
            Assert.That(tower.Target, Is.SameAs(b));
            battle.Advance(0.2f); // 1.8 s
            Assert.That(b.Health, Is.EqualTo(0));
            Assert.That(battle.Enemies, Is.Empty);
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(2));
            Assert.That(tower.Shots, Is.EqualTo(2));
        }

        [Test]
        public void ATowerHitsTheEnemyInReachClosestToTheGoalAndSwitchesWhenItLeavesReach()
        {
            // 100 health. A comes at 0 s, B at 1 s. Shots at 0.75, 1.75 and 2.75 s hit A, the one ahead. At 3.25 s
            // A leaves reach; B, in reach since 1.75 s, takes the shot at 3.75 s; it leaves reach at 4.25 s.
            var battle = Make(new BattleSettings { EnemyHealth = 100 });
            var tower = Place(battle, 4, 0);
            var a = battle.SendEnemy();
            battle.Advance(1f);
            var b = battle.SendEnemy();
            battle.Advance(1.9f); // 2.9 s: A has walked 5.8 cells, B 3.8, both in reach
            Assert.That(a.Health, Is.EqualTo(97));
            Assert.That(b.Health, Is.EqualTo(100), "the one closer to the goal is hit, not the one that came in reach last");
            Assert.That(tower.Target, Is.SameAs(a));
            battle.Advance(0.8f); // 3.7 s: A is in cell 7,1, out of reach
            Assert.That(tower.Target, Is.SameAs(b), "the target changes as soon as A leaves reach");
            Assert.That(b.Health, Is.EqualTo(100));
            battle.Advance(0.1f); // 3.8 s
            Assert.That(b.Health, Is.EqualTo(99));
            Assert.That(tower.LastHit, Is.SameAs(b));
            battle.Advance(10f);
            Assert.That(a.Health, Is.EqualTo(97));
            Assert.That(b.Health, Is.EqualTo(99));
            Assert.That(tower.Shots, Is.EqualTo(4));
            Assert.That(battle.EnemiesArrived, Is.EqualTo(2));
        }

        [Test]
        public void ClosestToTheGoalIsCountedAlongTheLaneNotAcrossTheGrid()
        {
            // A U-shaped lane 0,0 > 4,0 > 4,2 > 0,2 on a level of 5 by 3; the goal is 0,2.
            // A comes at 0 s and B at 2.3 s; at 2.8 s A has walked 5.6 cells and is in the corner 4,2, B has walked
            // 1 cell and is in 1,0. From a tower on 2,1, B is nearer (2 steps against 3) and, across the grid, B is
            // also nearer the goal (3 steps against 4); but along the lane A is far closer to the goal.
            var level = new Level(5, 3, new Lane(new Cell(0, 0), new Cell(4, 0), new Cell(4, 2), new Cell(0, 2)));
            var battle = Battle.ForLevel(level, new BattleSettings());
            var a = battle.SendEnemy();
            battle.Advance(2.3f);
            var b = battle.SendEnemy();
            battle.Advance(0.5f);
            Assert.That(a.Cell, Is.EqualTo(new Cell(4, 2)));
            Assert.That(b.Cell, Is.EqualTo(new Cell(1, 0)));

            var tower = Place(battle, 2, 1);
            battle.Advance(0.01f);
            Assert.That(tower.Shots, Is.EqualTo(1), "a tower placed with enemies in reach fires at once");
            Assert.That(tower.LastHit, Is.SameAs(a));
            Assert.That(a.Health, Is.EqualTo(2));
            Assert.That(b.Health, Is.EqualTo(3));
            Assert.That(tower.Target, Is.SameAs(a));
        }

        [Test]
        public void TwoTowersNeverWasteAShotOnAnEnemyAlreadyDestroyed()
        {
            // Enemies with 1 health; towers on 4,0 (placed first) and 4,2 reach the same cells. A comes at 0 s and
            // is in reach at 0.75 s; B comes at 0.5 s and is in reach at 1.25 s.
            var battle = Make(new BattleSettings { EnemyHealth = 1 });
            var first = Place(battle, 4, 0);
            var second = Place(battle, 4, 2);
            var a = battle.SendEnemy();
            battle.Advance(0.5f);
            var b = battle.SendEnemy();
            battle.Advance(0.3f); // 0.8 s
            Assert.That(a.Health, Is.EqualTo(0), "the tower placed first fires first");
            Assert.That(first.Shots, Is.EqualTo(1));
            Assert.That(second.Shots, Is.EqualTo(0), "the other one holds its shot: its target is gone");
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(1));
            Assert.That(b.Health, Is.EqualTo(1));
            battle.Advance(0.5f); // 1.3 s
            Assert.That(b.Health, Is.EqualTo(0), "the other one fires the moment B comes in reach");
            Assert.That(second.Shots, Is.EqualTo(1));
            Assert.That(second.LastHit, Is.SameAs(b));
            Assert.That(first.Shots, Is.EqualTo(1), "the first is still waiting until 1.75 s");
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(2));
        }

        [Test]
        public void TwoTowersTogetherDestroyAnEnemyFaster()
        {
            var battle = Make();
            var first = Place(battle, 4, 0);
            var second = Place(battle, 4, 2);
            var enemy = battle.SendEnemy();
            battle.Advance(0.8f);
            Assert.That(enemy.Health, Is.EqualTo(1), "both hit it at 0.75 s");
            Assert.That(first.Shots + second.Shots, Is.EqualTo(2));
            battle.Advance(1f); // 1.8 s
            Assert.That(enemy.Health, Is.EqualTo(0), "health never goes below 0");
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(1));
            Assert.That(first.Shots + second.Shots, Is.EqualTo(3), "the second tower's shot is not wasted on it");
        }

        [Test]
        public void TheRangeDamageFireIntervalAndEnemyHealthComeFromTheSettings()
        {
            // Range 1: a tower on 4,0 reaches only 4,1, entered at 1.75 s and left at 2.25 s.
            // Damage 2 and enemy health 5: two hits leave 1; the third takes it to 0, not below.
            var battle = Make(new BattleSettings { TowerRange = 1, TowerDamage = 2, EnemyHealth = 5, TowerFireInterval = 0.2f });
            var tower = Place(battle, 4, 0);
            var enemy = battle.SendEnemy();
            Assert.That(enemy.Health, Is.EqualTo(5));
            battle.Advance(1.7f);
            Assert.That(enemy.Health, Is.EqualTo(5), "3,1 is 2 steps away: out of a range of 1");
            battle.Advance(0.1f); // 1.8 s: hit at 1.75 s
            Assert.That(enemy.Health, Is.EqualTo(3));
            battle.Advance(0.2f); // 2.0 s: hit at 1.95 s
            Assert.That(enemy.Health, Is.EqualTo(1));
            battle.Advance(0.2f); // 2.2 s: hit at 2.15 s
            Assert.That(enemy.Health, Is.EqualTo(0));
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(1));
            Assert.That(tower.Shots, Is.EqualTo(3));
        }

        [Test]
        public void ATowerWithARangeOfZeroNeverShoots()
        {
            var battle = Make(new BattleSettings { TowerRange = 0 });
            var tower = Place(battle, 4, 0);
            var enemy = battle.SendEnemy();
            battle.Advance(10f);
            Assert.That(tower.Shots, Is.EqualTo(0), "it reaches only its own cell, where no enemy walks");
            Assert.That(enemy.Health, Is.EqualTo(3));
            Assert.That(battle.EnemiesArrived, Is.EqualTo(1));
        }

        [Test]
        public void ADestroyedEnemyCountsAsGoneForItsWave()
        {
            // One enemy per wave, 1 health, a break of 5 s. Each is destroyed 0.75 s after it comes.
            var battle = Make(new BattleSettings { WaveSizes = new[] { 1, 1 }, EnemyHealth = 1 });
            Place(battle, 4, 0);
            battle.StartWaves();
            battle.Advance(0.8f);
            Assert.That(battle.Enemies, Is.Empty);
            Assert.That(battle.Wave, Is.EqualTo(1));
            battle.Advance(4.9f); // 5.7 s
            Assert.That(battle.Wave, Is.EqualTo(1), "the break started when the enemy was destroyed, at 0.75 s");
            battle.Advance(0.1f); // 5.8 s
            Assert.That(battle.Wave, Is.EqualTo(2), "and ended at 5.75 s");
            Assert.That(battle.Enemies.Count, Is.EqualTo(1));
            battle.Advance(1f); // 6.8 s
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Won), "every wave destroyed: won with full health");
            Assert.That(battle.GoalHealth, Is.EqualTo(10));
            Assert.That(battle.EnemiesDestroyed, Is.EqualTo(2));
            Assert.That(battle.EnemiesArrived, Is.EqualTo(0));
        }

        [Test]
        public void TowersShootBeforeTheStartButStopAndCanNoLongerBePlacedOnceTheBattleIsOver()
        {
            // Goal health 1, enemies with 100 health. A comes at 0 s, B at 2 s. The tower hits A at 0.75, 1.75 and
            // 2.75 s, then B at 3.75 s; A arrives at 4 s: lost. B then stands on 4,1, in reach.
            var battle = Make(new BattleSettings { StartingGoalHealth = 1, EnemyHealth = 100 });
            var tower = Place(battle, 4, 0);
            var a = battle.SendEnemy();
            battle.Advance(2f);
            var b = battle.SendEnemy();
            Assert.That(a.Health, Is.EqualTo(98), "towers shoot enemies sent before the start");
            battle.Advance(3f);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Lost));
            Assert.That(b.Health, Is.EqualTo(99));
            Assert.That(tower.Shots, Is.EqualTo(4));
            Assert.That(b.Walked, Is.EqualTo(4f).Within(Near));

            battle.Advance(5f);
            Assert.That(b.Health, Is.EqualTo(99), "no shot after the end");
            Assert.That(tower.Shots, Is.EqualTo(4));
            Assert.That(battle.PlaceTower(new Cell(2, 0)), Is.EqualTo(TowerPlacement.BattleOver));
            Assert.That(battle.Towers.Count, Is.EqualTo(1));
            Assert.That(battle.TowersRefused, Is.EqualTo(1));
        }

        [Test]
        public void OneBigStepOfTimeEndsWhereManySmallStepsEndAlsoWithTowers()
        {
            Battle Run(bool small)
            {
                // Specs/money.md: enough money for the three towers of this test.
                var b = Make(new BattleSettings { StartingMoney = 60 });
                Place(b, 2, 0);
                Place(b, 4, 2);
                Place(b, 6, 0);
                b.StartWaves();
                if (small)
                    for (var i = 0; i < 299; i++) b.Advance(0.1f);
                else
                    b.Advance(29.9f);
                return b;
            }

            var big = Run(false);
            var many = Run(true);
            Assert.That(big.EnemiesDestroyed, Is.GreaterThan(0), "the towers destroyed some");
            Assert.That(many.EnemiesDestroyed, Is.EqualTo(big.EnemiesDestroyed));
            Assert.That(many.EnemiesArrived, Is.EqualTo(big.EnemiesArrived));
            Assert.That(many.GoalHealth, Is.EqualTo(big.GoalHealth));
            Assert.That(many.Phase, Is.EqualTo(big.Phase));
            Assert.That(many.Wave, Is.EqualTo(big.Wave));
            Assert.That(many.Enemies.Count, Is.EqualTo(big.Enemies.Count));
            for (var i = 0; i < big.Enemies.Count; i++)
            {
                Assert.That(many.Enemies[i].Walked, Is.EqualTo(big.Enemies[i].Walked).Within(Near));
                Assert.That(many.Enemies[i].Health, Is.EqualTo(big.Enemies[i].Health));
            }
            for (var i = 0; i < 3; i++)
                Assert.That(many.Towers[i].Shots, Is.EqualTo(big.Towers[i].Shots));
        }
    }
}
