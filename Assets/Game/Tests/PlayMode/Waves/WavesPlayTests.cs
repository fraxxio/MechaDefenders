using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RoboDefenders.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RoboDefenders.PlayModeTests
{
    // Acceptance tests of Specs/waves.md, in the running MainLevel.
    // On the main lane an enemy takes 15.75 s. From Enter: wave 1 comes at 0 to 4 s and is gone at 19.75 s;
    // wave 2 starts at 24.75 s; its fifth enemy arrives at 44.5 s and takes the goal's health to 0.
    public class WavesPlayTests
    {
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
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator NothingComesUntilEnterThenTheFirstWaveComesOneEnemyASecond()
        {
            Assert.That(Value("waves"), Is.EqualTo("3"));
            Assert.That(Value("wave"), Is.EqualTo("0"));
            Assert.That(Value("input.starts"), Is.EqualTo("0"));
            Assert.That(Value("battle.won"), Is.EqualTo("0"));
            Assert.That(Value("battle.lost"), Is.EqualTo("0"));
            yield return new WaitForSeconds(1.5f);
            Assert.That(Enemies(), Is.Empty, "nothing comes before Enter");
            Assert.That(Value("wave"), Is.EqualTo("0"));

            yield return Press(Key.Enter);
            Assert.That(Value("input.starts"), Is.EqualTo("1"));
            Assert.That(Value("wave"), Is.EqualTo("1"), "Enter starts wave 1");
            Assert.That(Value("enemies"), Is.EqualTo("1"), "its first enemy comes at once");
            Assert.That(Enemies().Count, Is.EqualTo(1), "and is shown");

            yield return new WaitForSeconds(4.3f);
            Assert.That(Value("enemies"), Is.EqualTo("5"), "one a second: five after 4 s");
            Assert.That(Enemies().Count, Is.EqualTo(5));

            yield return Press(Key.Enter);
            Assert.That(Value("input.starts"), Is.EqualTo("2"), "the second press is read");
            yield return new WaitForSeconds(1.2f);
            Assert.That(Value("wave"), Is.EqualTo("1"), "Enter during a wave changes nothing");
            Assert.That(Value("enemies"), Is.EqualTo("5"), "no sixth enemy in wave 1");
        }

        [UnityTest]
        public IEnumerator PausingHoldsTheWaveBack()
        {
            yield return Press(Key.Enter);
            yield return Press(Key.P);
            Assert.That(Value("paused"), Is.EqualTo("1"));
            Assert.That(Value("enemies"), Is.EqualTo("1"));
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(Value("enemies"), Is.EqualTo("1"), "no enemy comes while paused");
            Assert.That(Enemies().Count, Is.EqualTo(1));

            yield return Press(Key.P);
            yield return new WaitForSeconds(1.2f);
            Assert.That(Value("enemies"), Is.EqualTo("2"), "they come again after the pause");
        }

        [UnityTest]
        public IEnumerator TheLevelIsLostInTheSecondWaveAndThenNothingMoves()
        {
            // Ten game seconds for each hundred frames, so the 45 s of the battle don't take 45 s.
            Time.captureDeltaTime = 0.1f;
            var start = Time.time;
            yield return Press(Key.Enter);
            Assert.That(Value("wave"), Is.EqualTo("1"));

            float? laneEmpty = null, wave2 = null;
            var frames = 0;
            while (Value("battle.lost") != "1")
            {
                Assert.That(frames++, Is.LessThan(700), $"not lost after {Time.time - start} s; health {Value("goal.health")}");
                yield return null;
                if (laneEmpty == null && Value("enemies") == "0") laneEmpty = Time.time;
                if (wave2 == null && Value("wave") == "2") wave2 = Time.time;
                Assert.That(Value("battle.won"), Is.EqualTo("0"));
            }
            var lostAt = Time.time - start;
            Assert.That(laneEmpty, Is.Not.Null, "wave 1 went");
            Assert.That(laneEmpty.Value - start, Is.InRange(19.3f, 20.6f), "wave 1 is gone at 19.75 s");
            Assert.That(wave2, Is.Not.Null, "wave 2 came");
            Assert.That(wave2.Value - laneEmpty.Value, Is.EqualTo(5f).Within(0.35f), "wave 2 starts 5 s after wave 1 is gone");
            Assert.That(lostAt, Is.InRange(44.0f, 45.4f), "lost at 44.5 s");
            Assert.That(Value("goal.health"), Is.EqualTo("0"));
            Assert.That(Value("wave"), Is.EqualTo("2"));
            Assert.That(Value("enemies.arrived"), Is.EqualTo("10"));
            Assert.That(Value("enemies"), Is.EqualTo("3"), "three of wave 2 are still on the lane");

            var shown = Enemies();
            Assert.That(shown.Count, Is.EqualTo(3), "and are still shown");
            var at = shown.Select(e => e.position).ToList();
            var lead = Value("enemies.lead");
            yield return new WaitForSeconds(2f);
            Assert.That(Value("enemies.lead"), Is.EqualTo(lead), "nothing moves after the loss");
            Assert.That(Enemies().Count, Is.EqualTo(3), "nothing comes or goes");
            for (var i = 0; i < 3; i++)
                Assert.That(Vector3.Distance(shown[i].position, at[i]), Is.LessThan(0.001f), "the UFOs stand still");

            yield return Press(Key.Enter);
            Assert.That(Value("input.starts"), Is.EqualTo("2"), "the press is read");
            yield return new WaitForSeconds(1f);
            Assert.That(Value("battle.lost"), Is.EqualTo("1"), "Enter does nothing after the loss");
            Assert.That(Value("wave"), Is.EqualTo("2"));
            Assert.That(Value("enemies"), Is.EqualTo("3"));
            Assert.That(Value("enemies.lead"), Is.EqualTo(lead));

            View().SendEnemy();
            yield return null;
            Assert.That(Value("enemies"), Is.EqualTo("3"), "no enemy can be sent after the loss");
            Assert.That(Enemies().Count, Is.EqualTo(3));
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
