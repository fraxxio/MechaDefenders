using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RoboDefenders.Core;
using RoboDefenders.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RoboDefenders.PlayModeTests
{
    // Acceptance tests of Specs/tower.md, in the running MainLevel.
    // A tower on 4,4 reaches the lane from the spawn 3,2 (3 steps) to 6,5 (3 steps). An enemy sent by hand is in
    // reach the moment it comes, so it is hit at 0, 1 and 2 s and destroyed at 2 s, long before it leaves reach.
    public class TowerPlayTests
    {
        private static readonly Cell Spot = new Cell(4, 4);
        private Keyboard keyboard;

        [UnitySetUp]
        public IEnumerator LoadLevel()
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("MainLevel");
            yield return null;
        }

        [TearDown]
        public void CleanUp()
        {
            InputSystem.RemoveDevice(keyboard);
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator APlacedTowerIsShownOnItsCellAndARefusedOneIsCountedWithItsReason()
        {
            Assert.That(Value("towers"), Is.EqualTo("0"), "the level starts without towers");
            Assert.That(Value("towers.refused"), Is.EqualTo("0"));
            Assert.That(Value("towers.refusal"), Is.EqualTo("none"));
            Assert.That(Value("shots"), Is.EqualTo("0"));
            Assert.That(Value("enemies.destroyed"), Is.EqualTo("0"));
            Assert.That(Towers(), Is.Empty);

            Assert.That(View().PlaceTower(Spot), Is.EqualTo(TowerPlacement.Placed));
            yield return null;
            Assert.That(Value("towers"), Is.EqualTo("1"));
            var towers = Towers();
            Assert.That(towers.Count, Is.EqualTo(1), "one tower is shown");
            var tower = towers[0];
            Assert.That(tower.name, Is.EqualTo(BattleView.TowerName + " 4,4"));
            var at = LevelView.ToWorld(Spot);
            Assert.That(tower.position.x, Is.EqualTo(at.x).Within(0.01f), "on its cell");
            Assert.That(tower.position.z, Is.EqualTo(at.z).Within(0.01f));
            Assert.That(tower.GetComponentsInChildren<Renderer>(), Is.Not.Empty, "it has a model");
            var turret = Turret(tower);
            Assert.That(turret.GetComponentsInChildren<Renderer>(), Is.Not.Empty, "its turret has a model");
            Assert.That(Value("enemies"), Is.EqualTo("0"), "placing a tower starts nothing");
            Assert.That(Value("wave"), Is.EqualTo("0"));

            Assert.That(View().PlaceTower(new Cell(3, 3)), Is.EqualTo(TowerPlacement.OnLane));
            yield return null;
            Assert.That(Value("towers.refused"), Is.EqualTo("1"));
            Assert.That(Value("towers.refusal"), Is.EqualTo("OnLane"));
            Assert.That(View().PlaceTower(Spot), Is.EqualTo(TowerPlacement.OnTower));
            yield return null;
            Assert.That(Value("towers.refused"), Is.EqualTo("2"));
            Assert.That(Value("towers.refusal"), Is.EqualTo("OnTower"));
            Assert.That(View().PlaceTower(new Cell(20, 3)), Is.EqualTo(TowerPlacement.OutsideLevel), "the level is 15 by 16");
            yield return null;
            Assert.That(Value("towers.refused"), Is.EqualTo("3"));
            Assert.That(Value("towers.refusal"), Is.EqualTo("OutsideLevel"));
            Assert.That(Value("towers"), Is.EqualTo("1"));
            Assert.That(Towers().Count, Is.EqualTo(1), "a refusal shows nothing");
        }

        [UnityTest]
        public IEnumerator TheTowerShootsAVisibleShotTurnsToItsTargetAndDestroysItWithTheThirdHit()
        {
            View().PlaceTower(Spot);
            yield return null;
            var turret = Turret(Towers()[0]);
            View().SendEnemy();

            var shotSeen = false;
            for (var i = 0; i < 10 && !shotSeen; i++)
            {
                yield return null;
                shotSeen = Shots().Count > 0;
            }
            Assert.That(Value("shots"), Is.EqualTo("1"), "the enemy is in reach the moment it comes: hit at once");
            Assert.That(shotSeen, Is.True, $"a shot is shown (an object named '{BattleView.ShotName}')");

            yield return new WaitForSeconds(0.4f);
            var enemies = Enemies();
            Assert.That(enemies.Count, Is.EqualTo(1));
            var toEnemy = Flat(enemies[0].position - turret.position);
            Assert.That(Vector3.Angle(Flat(turret.forward), toEnemy), Is.LessThan(15f), "the turret faces its target");
            Assert.That(Value("shots"), Is.EqualTo("1"), "one shot a second");

            yield return new WaitForSeconds(0.8f); // 1.2 s
            Assert.That(Value("shots"), Is.EqualTo("2"));
            Assert.That(Value("enemies"), Is.EqualTo("1"), "two hits leave it 1 health");
            enemies = Enemies();
            Assert.That(Vector3.Angle(Flat(turret.forward), Flat(enemies[0].position - turret.position)), Is.LessThan(15f),
                "the turret follows its target");

            yield return new WaitForSeconds(1.0f); // 2.2 s
            Assert.That(Value("shots"), Is.EqualTo("3"));
            Assert.That(Value("enemies"), Is.EqualTo("0"), "the third hit destroys it");
            Assert.That(Value("enemies.destroyed"), Is.EqualTo("1"));
            Assert.That(Enemies(), Is.Empty, "and it disappears");

            yield return new WaitForSeconds(1.0f);
            Assert.That(Shots(), Is.Empty, "a shot shows only for a moment");
            Assert.That(Value("shots"), Is.EqualTo("3"), "no shot without an enemy in reach");
            Assert.That(Value("enemies.arrived"), Is.EqualTo("0"));
            Assert.That(Value("goal.health"), Is.EqualTo("10"));
        }

        [UnityTest]
        public IEnumerator TowersHoldTheirFireWhilePaused()
        {
            View().PlaceTower(Spot);
            yield return null;
            View().SendEnemy();
            yield return null;
            yield return null;
            Assert.That(Value("shots"), Is.EqualTo("1"));
            yield return Press(Key.P);
            Assert.That(Value("paused"), Is.EqualTo("1"));
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(Value("shots"), Is.EqualTo("1"), "no shot while paused");
            yield return Press(Key.P);
            yield return new WaitForSeconds(1.2f);
            Assert.That(Value("shots"), Is.EqualTo("2"), "they fire again after the pause");
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static Transform Turret(Transform tower)
        {
            var turret = tower.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == BattleView.TurretName);
            Assert.That(turret, Is.Not.Null, $"the tower has a part named '{BattleView.TurretName}'");
            return turret;
        }

        private static BattleView View()
        {
            var views = Object.FindObjectsByType<BattleView>(FindObjectsSortMode.None);
            Assert.That(views.Length, Is.EqualTo(1), "one BattleView in the running MainLevel");
            return views[0];
        }

        private static List<Transform> Named(System.Func<string, bool> match) => Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .Where(t => match(t.name) && t.gameObject.activeInHierarchy).ToList();

        private static List<Transform> Towers() => Named(n => n.StartsWith(BattleView.TowerName + " "));

        private static List<Transform> Shots() => Named(n => n == BattleView.ShotName);

        private static List<Transform> Enemies() => Named(n => n == BattleView.EnemyName);

        private static string Value(string key)
        {
            Assert.That(GameState.TryDescribe(out var state, out var error), Is.True, error);
            foreach (var line in state.Split('\n'))
                if (line.StartsWith(key + "=")) return line.Substring(key.Length + 1);
            Assert.Fail($"No key '{key}' in the game state:\n{state}");
            return null;
        }
    }
}
