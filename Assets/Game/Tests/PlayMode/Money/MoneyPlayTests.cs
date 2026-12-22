using System.Collections;
using NUnit.Framework;
using RoboDefenders.Core;
using RoboDefenders.Game;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RoboDefenders.PlayModeTests
{
    // Acceptance tests of Specs/money.md, in the running MainLevel.
    // A tower on 4,4 reaches an enemy sent by hand the moment it comes: it is hit at 0, 1 and 2 s and destroyed at
    // 2 s (Specs/tower.md). Towers on 10,11 and 11,11 stand inside the lane's far loop, out of the spawn's reach.
    public class MoneyPlayTests
    {
        [UnitySetUp]
        public IEnumerator LoadLevel()
        {
            yield return SceneManager.LoadSceneAsync("MainLevel");
            yield return null;
        }

        [TearDown]
        public void CleanUp()
        {
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator TowersCostTwentyAThirdIsRefusedForMoneyAndAKillEarnsFive()
        {
            Assert.That(Value("money"), Is.EqualTo("50"), "the level starts with 50 money");

            Assert.That(View().PlaceTower(new Cell(4, 4)), Is.EqualTo(TowerPlacement.Placed));
            yield return null;
            Assert.That(Value("money"), Is.EqualTo("30"));
            Assert.That(View().PlaceTower(new Cell(10, 11)), Is.EqualTo(TowerPlacement.Placed));
            yield return null;
            Assert.That(Value("money"), Is.EqualTo("10"));

            Assert.That(View().PlaceTower(new Cell(11, 11)), Is.EqualTo(TowerPlacement.NotEnoughMoney));
            yield return null;
            Assert.That(Value("money"), Is.EqualTo("10"), "a refused tower costs nothing");
            Assert.That(Value("towers"), Is.EqualTo("2"));
            Assert.That(Value("towers.refused"), Is.EqualTo("1"));
            Assert.That(Value("towers.refusal"), Is.EqualTo(nameof(TowerPlacement.NotEnoughMoney)));

            View().SendEnemy();
            yield return new WaitForSeconds(1.5f);
            Assert.That(Value("money"), Is.EqualTo("10"), "hits earn nothing");
            yield return new WaitForSeconds(1.0f); // 2.5 s
            Assert.That(Value("enemies.destroyed"), Is.EqualTo("1"));
            Assert.That(Value("money"), Is.EqualTo("15"), "the destroyed UFO earns 5");
        }

        [UnityTest]
        public IEnumerator LoadingTheLevelAgainStartsWithFiftyMoney()
        {
            View().PlaceTower(new Cell(4, 4));
            yield return null;
            Assert.That(Value("money"), Is.EqualTo("30"));
            yield return SceneManager.LoadSceneAsync("MainLevel");
            yield return null;
            Assert.That(Value("money"), Is.EqualTo("50"));
            Assert.That(Value("towers"), Is.EqualTo("0"));
        }

        private static BattleView View()
        {
            var views = Object.FindObjectsByType<BattleView>(FindObjectsSortMode.None);
            Assert.That(views.Length, Is.EqualTo(1), "one BattleView in the running MainLevel");
            return views[0];
        }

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
