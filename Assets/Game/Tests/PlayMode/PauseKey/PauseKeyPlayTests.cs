using System.Collections;
using NUnit.Framework;
using RoboDefenders.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RoboDefenders.PlayModeTests
{
    // Acceptance tests of Specs/pause-key.md, in the running MainLevel.
    public class PauseKeyPlayTests
    {
        private const string Label = "PausedLabel";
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
            Time.timeScale = 1f; // so a paused test never leaves later tests without game time
        }

        [UnityTest]
        public IEnumerator TheLevelStartsRunningAndPPausesIt()
        {
            Assert.That(Value("paused"), Is.EqualTo("0"), "the level starts unpaused");
            Assert.That(LabelShown(), Is.False, "no PAUSED label at the start");
            yield return GameTimeMoves("before P is pressed");

            yield return Press(Key.P);
            Assert.That(Value("paused"), Is.EqualTo("1"));
            yield return GameTimeStandsStill("after P");
        }

        [UnityTest]
        public IEnumerator PressingPAgainLetsTheLevelGoOn()
        {
            yield return Press(Key.P);
            Assert.That(Value("paused"), Is.EqualTo("1"));
            yield return Press(Key.P);
            Assert.That(Value("paused"), Is.EqualTo("0"));
            Assert.That(LabelShown(), Is.False, "the PAUSED label is gone");
            yield return GameTimeMoves("after the second P");

            yield return Press(Key.P);
            Assert.That(Value("paused"), Is.EqualTo("1"), "a third press pauses again");
            Assert.That(LabelShown(), Is.True, "the PAUSED label is back");
        }

        [UnityTest]
        public IEnumerator HoldingPDownPausesOnlyOnce()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.P));
            for (var i = 0; i < 15; i++) yield return null;
            Assert.That(Value("paused"), Is.EqualTo("1"), "held for 15 frames");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            for (var i = 0; i < 3; i++) yield return null;
            Assert.That(Value("paused"), Is.EqualTo("1"), "letting go of P changes nothing");
        }

        [UnityTest]
        public IEnumerator WhilePausedTheWordPausedStandsLargeInTheMiddle()
        {
            Assert.That(LabelShown(), Is.False, "no PAUSED label before P");
            yield return Press(Key.P);
            yield return null;
            Assert.That(ScreenLocator.Locate(Label, out var p, out var error), Is.EqualTo(LocateResult.Found), error);
            var screen = new Vector2(Screen.width, Screen.height);
            Assert.That(Mathf.Abs(p.At.x - screen.x / 2), Is.LessThanOrEqualTo(screen.x * 0.05f), $"centre {p.At} on {screen}");
            Assert.That(Mathf.Abs(p.At.y - screen.y / 2), Is.LessThanOrEqualTo(screen.y * 0.05f), $"centre {p.At} on {screen}");

            var text = GameObject.Find(Label).GetComponent<Text>();
            Assert.That(text, Is.Not.Null, "PausedLabel has a UI Text");
            Assert.That(text.enabled, Is.True);
            Assert.That(text.text, Is.EqualTo("PAUSED"));
            Assert.That(text.color.a, Is.GreaterThan(0.9f), "the word is not see-through");

            var gen = text.cachedTextGenerator;
            Assert.That(gen.characterCountVisible, Is.EqualTo(6), "all six letters are drawn");
            var canvas = text.canvas.rootCanvas;
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            var verts = gen.verts;
            for (var i = 0; i < gen.characterCountVisible * 4 && i < verts.Count; i++)
            {
                var world = text.rectTransform.TransformPoint(verts[i].position / text.pixelsPerUnit);
                var s = RectTransformUtility.WorldToScreenPoint(cam, world);
                min = Vector2.Min(min, s);
                max = Vector2.Max(max, s);
            }
            Assert.That(max.y - min.y, Is.GreaterThanOrEqualTo(screen.y * 0.1f), $"letters from {min} to {max} on {screen}");
            Assert.That(min.x, Is.GreaterThanOrEqualTo(0f), "the word fits on the screen");
            Assert.That(min.y, Is.GreaterThanOrEqualTo(0f), "the word fits on the screen");
            Assert.That(max.x, Is.LessThanOrEqualTo(screen.x), "the word fits on the screen");
            Assert.That(max.y, Is.LessThanOrEqualTo(screen.y), "the word fits on the screen");
        }

        [UnityTest]
        public IEnumerator LoadingTheLevelAgainStartsItUnpaused()
        {
            yield return Press(Key.P);
            Assert.That(Value("paused"), Is.EqualTo("1"));
            yield return SceneManager.LoadSceneAsync("MainLevel");
            yield return null;
            Assert.That(Value("paused"), Is.EqualTo("0"));
            Assert.That(LabelShown(), Is.False, "no PAUSED label after loading");
            yield return GameTimeMoves("after loading the level again");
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

        private static IEnumerator GameTimeMoves(string when)
        {
            var time = Time.time;
            var state = Value("time.game");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(Time.time - time, Is.GreaterThan(0.15f), $"game time runs {when}");
            Assert.That(Value("time.game"), Is.Not.EqualTo(state), $"time.game runs {when}");
        }

        private static IEnumerator GameTimeStandsStill(string when)
        {
            var time = Time.time;
            var state = Value("time.game");
            var real = Time.unscaledTime;
            var frame = Time.frameCount;
            yield return new WaitForSecondsRealtime(0.3f);
            for (var i = 0; i < 5; i++) yield return null;
            Assert.That(Time.unscaledTime - real, Is.GreaterThan(0.25f), "real time goes on");
            Assert.That(Time.frameCount - frame, Is.GreaterThanOrEqualTo(5), "frames go on");
            Assert.That(Time.time, Is.EqualTo(time), $"game time stands still {when}");
            Assert.That(Time.deltaTime, Is.EqualTo(0f), $"no game time passes in a frame {when}");
            Assert.That(Value("time.game"), Is.EqualTo(state), $"time.game stands still {when}");
            Assert.That(Value("paused"), Is.EqualTo("1"), $"still paused {when}");
            Assert.That(LabelShown(), Is.True, $"the PAUSED label shows {when}");
        }

        private static bool LabelShown() => ScreenLocator.Locate(Label, out _, out _) == LocateResult.Found;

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
