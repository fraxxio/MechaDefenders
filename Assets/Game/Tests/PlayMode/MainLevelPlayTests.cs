using System.Collections;
using NUnit.Framework;
using RoboDefenders.Game;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RoboDefenders.PlayModeTests
{
    public class MainLevelPlayTests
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
        public void RemoveKeyboard() => InputSystem.RemoveDevice(keyboard);

        [UnityTest]
        public IEnumerator KeysReachTheGameState()
        {
            Assert.That(State(), Does.Contain("\ninput.move.y=0\n").And.Contain("\ninput.interactions=0"));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.E));
            yield return null;
            yield return null;
            Assert.That(State(), Does.Contain("\ninput.move.y=1\n").And.Contain("\ninput.interactions=1"));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
            Assert.That(State(), Does.Contain("\ninput.move.y=0\n").And.Contain("\ninput.interactions=1"));
        }

        [UnityTest]
        public IEnumerator SpawnAndGoalAreOnTheScreen()
        {
            yield return null;
            foreach (var target in new[] { "Spawn", "Goal" })
            {
                Assert.That(ScreenLocator.Locate(target, out var p, out var error), Is.EqualTo(LocateResult.Found), error);
                Assert.That(p.OnScreen, Is.True, $"{target} at {p.At} of {p.Screen}");
            }
        }

        private static string State()
        {
            Assert.That(GameState.TryDescribe(out var state, out var error), Is.True, error);
            return state;
        }
    }
}
