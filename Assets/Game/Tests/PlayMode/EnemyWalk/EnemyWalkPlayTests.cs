using System.Collections;
using System.Collections.Generic;
using System.Globalization;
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
    // Acceptance tests of Specs/enemy-walk.md, in the running MainLevel.
    // On the main lane the spawn is 3,2 and the first leg runs up to the corner 3,5, then right.
    public class EnemyWalkPlayTests
    {
        private static readonly Vector2 Spawn = new Vector2(3f, 2f);
        private static readonly Vector2 FirstCorner = new Vector2(3f, 5f);
        private static readonly Vector2 Goal = new Vector2(2f, 10f);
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
        public IEnumerator TheLevelStartsWithTenHealthAndNoEnemyComesUnasked()
        {
            Assert.That(View(), Is.Not.Null);
            Assert.That(Value("goal.health"), Is.EqualTo("10"));
            Assert.That(Value("enemies"), Is.EqualTo("0"));
            Assert.That(Value("enemies.arrived"), Is.EqualTo("0"));
            Assert.That(Number("enemies.lead"), Is.EqualTo(0f));
            yield return new WaitForSeconds(1f);
            Assert.That(Enemies(), Is.Empty, "no enemy without being sent");
            Assert.That(Value("enemies"), Is.EqualTo("0"));
            Assert.That(Value("goal.health"), Is.EqualTo("10"));
        }

        [UnityTest]
        public IEnumerator ASentEnemyIsAUfoThatAppearsOnTheSpawn()
        {
            View().SendEnemy();
            yield return null;
            var enemies = Enemies();
            Assert.That(enemies.Count, Is.EqualTo(1), "one object named Enemy");
            Assert.That(Value("enemies"), Is.EqualTo("1"));
            var enemy = enemies[0];
            Assert.That(enemy.GetComponentInParent<LevelView>(), Is.Null, "not below the Level object, which the level builder replaces");

            var meshes = enemy.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh != null).Select(m => m.sharedMesh.name).ToList();
            Assert.That(meshes.Any(n => n.StartsWith("enemy-ufo-a")), Is.True, $"shows the UFO model; meshes: {string.Join(", ", meshes)}");
            Assert.That(enemy.GetComponentsInChildren<Renderer>().All(r => r.enabled), Is.True);

            var bounds = Bounds(enemy);
            Assert.That(Vector2.Distance(Flat(bounds.center), Spawn), Is.LessThan(0.25f), $"on the spawn: {bounds.center}");
            Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(LevelView.GroundHeight - 0.05f), "not sunk into the ground");
            Assert.That(bounds.max.y, Is.LessThanOrEqualTo(2f), "close above the lane");
            var width = Mathf.Max(bounds.size.x, bounds.size.z);
            Assert.That(width, Is.InRange(0.3f, 1f), "fits in one cell");
        }

        [UnityTest]
        public IEnumerator TheEnemyWalksUpTheFirstLegAtTwoCellsPerSecond()
        {
            View().SendEnemy();
            yield return null;
            var start = Time.time;
            yield return new WaitForSeconds(0.75f);
            var elapsed = Time.time - start;
            Assert.That(elapsed, Is.LessThan(1.2f), "frames this slow can't show a smooth walk");
            var enemy = Enemies().Single();
            var at = Flat(Bounds(enemy).center);
            var lead = Number("enemies.lead");
            Assert.That(lead, Is.EqualTo(2f * elapsed).Within(0.3f), $"walked in {elapsed} s");
            Assert.That(at.x, Is.EqualTo(3f).Within(0.1f), "on the centre line");
            Assert.That(at.y, Is.EqualTo(2f + lead).Within(0.1f), "where enemies.lead says");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(Yaw(enemy), 0f)), Is.LessThanOrEqualTo(2f), "facing up the lane (+Z)");
            Assert.That(Value("enemies"), Is.EqualTo("1"));
        }

        [UnityTest]
        public IEnumerator TheUfoRoundsTheFirstCornerWithoutJumps()
        {
            View().SendEnemy();
            yield return null;
            var enemy = Enemies().Single();
            var last = Flat(Bounds(enemy).center);
            var lastYaw = Yaw(enemy);
            var nearestToCorner = float.MaxValue;
            var cut = false;
            var frames = 0;
            while (Number("enemies.lead") < 4f)
            {
                Assert.That(frames++, Is.LessThan(2000), "the enemy didn't get past the first corner");
                yield return null;
                var at = Flat(Bounds(enemy).center);
                var dt = Time.deltaTime;
                Assert.That(Vector2.Distance(at, last), Is.LessThanOrEqualTo(2f * dt + 0.08f), $"a jump from {last} to {at}");
                var yaw = Yaw(enemy);
                // A quarter turn takes a quarter circle of 0.785 cells: about 115 degrees per cell walked.
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw)), Is.LessThanOrEqualTo(115f * 2f * dt + 3f), $"a sudden turn at {at}");
                nearestToCorner = Mathf.Min(nearestToCorner, Vector2.Distance(at, FirstCorner));
                if (at.x > 3.05f && at.y < 4.95f) cut = true;
                last = at;
                lastYaw = yaw;
            }
            Assert.That(cut, Is.True, "the enemy curves through the corner cell instead of going to its centre and turning there");
            Assert.That(nearestToCorner, Is.GreaterThan(0.15f), "the curve keeps off the corner cell's centre");
            Assert.That(last.y, Is.EqualTo(5f).Within(0.1f), "on the next leg, on the centre line");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(lastYaw, 90f)), Is.LessThanOrEqualTo(2f), "facing right along the next leg (+X)");
        }

        [UnityTest]
        public IEnumerator TheEnemyReachesTheGoalAfterAbout16SecondsAndCostsOneHealth()
        {
            View().SendEnemy();
            yield return null;
            yield return new WaitForSeconds(15f);
            Assert.That(Enemies().Count, Is.EqualTo(1), "still walking after 15 s");
            Assert.That(Value("goal.health"), Is.EqualTo("10"));
            Assert.That(Number("enemies.lead"), Is.InRange(29.5f, 31.5f));

            var near = float.MaxValue;
            var start = Time.time;
            while (Enemies().Count > 0)
            {
                Assert.That(Time.time - start, Is.LessThan(2f), "the enemy didn't arrive by 17 s");
                near = Vector2.Distance(Flat(Bounds(Enemies()[0]).center), Goal);
                yield return null;
            }
            Assert.That(near, Is.LessThan(0.6f), "it disappears on the goal");
            Assert.That(Value("goal.health"), Is.EqualTo("9"));
            Assert.That(Value("enemies"), Is.EqualTo("0"));
            Assert.That(Value("enemies.arrived"), Is.EqualTo("1"));
            Assert.That(Number("enemies.lead"), Is.EqualTo(0f));
            yield return new WaitForSeconds(0.5f);
            Assert.That(Value("goal.health"), Is.EqualTo("9"), "it costs health only once");
            Assert.That(Enemies(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator EachSendAddsOneMoreEnemy()
        {
            View().SendEnemy();
            yield return new WaitForSeconds(1f);
            View().SendEnemy();
            yield return null;
            var enemies = Enemies();
            Assert.That(enemies.Count, Is.EqualTo(2));
            Assert.That(Value("enemies"), Is.EqualTo("2"));
            var a = Flat(Bounds(enemies[0]).center);
            var b = Flat(Bounds(enemies[1]).center);
            Assert.That(Vector2.Distance(a, b), Is.GreaterThan(1.5f), $"one walked on, one is new: {a} and {b}");
            Assert.That(Mathf.Min(Vector2.Distance(a, Spawn), Vector2.Distance(b, Spawn)), Is.LessThan(0.25f), "the new one is on the spawn");
            Assert.That(Number("enemies.lead"), Is.GreaterThan(1.5f), "the lead is the one that walked");
        }

        [UnityTest]
        public IEnumerator AnEnemyStandsStillWhileTheLevelIsPaused()
        {
            View().SendEnemy();
            yield return new WaitForSeconds(0.5f);
            yield return Press(Key.P);
            Assert.That(Value("paused"), Is.EqualTo("1"));
            var enemy = Enemies().Single();
            var at = Flat(Bounds(enemy).center);
            var lead = Value("enemies.lead");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(Value("enemies.lead"), Is.EqualTo(lead), "enemies.lead stands still while paused");
            Assert.That(Vector2.Distance(Flat(Bounds(enemy).center), at), Is.LessThan(0.001f), "the UFO stands still while paused");

            yield return Press(Key.P);
            yield return new WaitForSeconds(0.5f);
            Assert.That(Number("enemies.lead"), Is.GreaterThan(float.Parse(lead, CultureInfo.InvariantCulture) + 0.5f), "it walks on after the pause");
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

        private static BattleView View()
        {
            var views = Object.FindObjectsByType<BattleView>(FindObjectsSortMode.None);
            Assert.That(views.Length, Is.EqualTo(1), "one BattleView in the running MainLevel");
            return views[0];
        }

        private static List<Transform> Enemies() => Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .Where(t => t.name == BattleView.EnemyName && t.gameObject.activeInHierarchy).ToList();

        private static Bounds Bounds(Transform enemy)
        {
            var renderers = enemy.GetComponentsInChildren<Renderer>();
            Assert.That(renderers, Is.Not.Empty, "the enemy draws something");
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            return bounds;
        }

        /// <summary>A world position as a Core cell position: world X is Core's X, world Z Core's Y.</summary>
        private static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        /// <summary>The turn about the vertical axis, 0 facing +Z (Core's Up), 90 facing +X (Core's Right).</summary>
        private static float Yaw(Transform enemy)
        {
            var f = enemy.forward;
            return Mathf.Repeat(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 360f);
        }

        private static float Number(string key) => float.Parse(Value(key), CultureInfo.InvariantCulture);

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
