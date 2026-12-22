using System.Collections;
using System.Globalization;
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
    // Acceptance tests of Specs/move.md, in the running MainLevel: WASD walks the character relative to the camera,
    // pausing stops it, towers block it and can't be placed on it, and the camera follows it without turning.
    // Frames make timing rough, so walked distances have wide margins; Core/Tests/PlayerTests.cs pins the numbers.
    public class MovePlayTests
    {
        private Keyboard keyboard;
        private Gamepad gamepad;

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
            if (gamepad != null) InputSystem.RemoveDevice(gamepad);
            gamepad = null;
            Time.timeScale = 1f;
        }

        private static MoveSettings Settings()
        {
            var view = Object.FindAnyObjectByType<PlayerView>();
            Assert.That(view, Is.Not.Null, "MainLevel has a PlayerView");
            Assert.That(view.Settings, Is.Not.Null, "the PlayerView has its MoveSettings");
            return view.Settings;
        }

        [UnityTest]
        public IEnumerator TheCharacterStartsOnSixThreeAndTheCameraLooksDownAtIt()
        {
            Assert.That(Number("player.x"), Is.EqualTo(6f).Within(0.001f));
            Assert.That(Number("player.y"), Is.EqualTo(3f).Within(0.001f));
            Assert.That(Number("player.speed"), Is.EqualTo(0f));
            Assert.That(Number("player.facing"), Is.EqualTo(0f));
            yield return null;
            var body = PlayerObject();
            Assert.That(body.position.x, Is.EqualTo(6f).Within(0.01f), "the Player object stands on 6,3");
            Assert.That(body.position.z, Is.EqualTo(3f).Within(0.01f), "the Player object stands on 6,3");
            Assert.That(Vector3.Angle(body.forward, Vector3.forward), Is.LessThan(1f), "it faces away from the camera");
            Assert.That(body.GetComponentsInChildren<Renderer>().Length, Is.GreaterThan(0), "it is drawn");
            CameraOn(6f, 3f, 0.05f, "at the start, already on the character");
            Assert.That(Number("camera.focus.x"), Is.EqualTo(6f).Within(0.05f));
            Assert.That(Number("camera.focus.y"), Is.EqualTo(3f).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator WasdWalksRelativeToTheCameraAtFourCellsASecond()
        {
            var flatForward = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
            var flatRight = Vector3.ProjectOnPlane(Camera.main.transform.right, Vector3.up).normalized;

            yield return Hold(0.5f, Key.D);
            yield return Wait(0.3f);
            var right = new Vector3(Number("player.x") - 6f, 0f, Number("player.y") - 3f);
            Assert.That(right.magnitude, Is.GreaterThan(1.3f).And.LessThan(3f), "about 2 cells in about half a second");
            Assert.That(Vector3.Angle(right, flatRight), Is.LessThan(1f), "D walks to the camera's right");
            Assert.That(Number("player.facing"), Is.EqualTo(90f).Within(1f), "facing the way it walked");
            Assert.That(Vector3.Angle(PlayerObject().forward, flatRight), Is.LessThan(2f), "the Player object faces the way it walked");
            ObjectOnState();

            var x = Number("player.x");
            var y = Number("player.y");
            yield return Hold(0.5f, Key.W);
            yield return Wait(0.3f);
            var up = new Vector3(Number("player.x") - x, 0f, Number("player.y") - y);
            Assert.That(up.magnitude, Is.GreaterThan(1.3f).And.LessThan(3f));
            Assert.That(Vector3.Angle(up, flatForward), Is.LessThan(1f), "W walks away from the camera");
            Assert.That(Number("player.facing"), Is.EqualTo(0f).Within(1f));

            x = Number("player.x");
            y = Number("player.y");
            yield return Hold(0.3f, Key.A);
            yield return Wait(0.3f);
            Assert.That(Number("player.x"), Is.LessThan(x - 0.6f), "A walks to the left");
            Assert.That(Number("player.facing"), Is.EqualTo(270f).Within(1f));
            yield return Hold(0.3f, Key.S);
            yield return Wait(0.3f);
            Assert.That(Number("player.y"), Is.LessThan(y - 0.6f), "S walks towards the camera");
            Assert.That(Number("player.facing"), Is.EqualTo(180f).Within(1f));
            ObjectOnState();
        }

        [UnityTest]
        public IEnumerator ItReachesFourCellsASecondInEveryDirectionAndStops()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
            yield return Wait(0.4f);
            Assert.That(Number("player.speed"), Is.EqualTo(4f).Within(0.05f), "top speed straight");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.D));
            yield return Wait(0.4f);
            Assert.That(Number("player.speed"), Is.EqualTo(4f).Within(0.05f), "the same top speed diagonally");
            Assert.That(Number("player.facing"), Is.EqualTo(45f).Within(1f));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Wait(0.4f);
            Assert.That(Number("player.speed"), Is.EqualTo(0f), "it stands soon after the keys are let go");
            var x = Number("player.x");
            yield return Wait(0.3f);
            Assert.That(Number("player.x"), Is.EqualTo(x), "and stays");
        }

        [UnityTest]
        public IEnumerator ItWalksByTheMoveActionFromAnyDeviceNotByKeys()
        {
            gamepad = InputSystem.AddDevice<Gamepad>();
            InputSystem.QueueStateEvent(gamepad, new GamepadState { leftStick = new Vector2(1f, 0f) });
            yield return Wait(0.4f);
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            yield return Wait(0.3f);
            Assert.That(Number("player.x"), Is.GreaterThan(6.8f), "a stick pushed right walks it right, as D does");
            Assert.That(Number("player.y"), Is.EqualTo(3f).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator PausingStopsTheCharacter()
        {
            yield return Press(Key.P);
            Assert.That(Number("paused"), Is.EqualTo(1f));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(Number("player.x"), Is.EqualTo(6f), "paused, D moves nothing");
            Assert.That(Number("player.facing"), Is.EqualTo(0f), "paused, it doesn't turn");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Press(Key.P);
            Assert.That(Number("paused"), Is.EqualTo(0f));

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
            yield return Wait(0.3f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.P));
            yield return null;
            yield return null;
            var x = Number("player.x");
            var focus = Number("camera.focus.x");
            Assert.That(x, Is.GreaterThan(6.5f), "it walked before the pause");
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(Number("paused"), Is.EqualTo(1f));
            Assert.That(Number("player.x"), Is.EqualTo(x), "paused in mid-walk, it stops where it is");
            Assert.That(Number("camera.focus.x"), Is.EqualTo(focus), "and so does the camera");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        }

        [UnityTest]
        public IEnumerator TheCameraFollowsSmoothlyAtAFixedAngleAndNeverTurns()
        {
            var settings = Settings();
            var cam = Camera.main.transform;
            var rotation = cam.rotation;
            Assert.That(cam.eulerAngles.x, Is.EqualTo(settings.CameraPitch).Within(0.1f), "it looks down at the angle in MoveSettings");
            Assert.That(Mathf.DeltaAngle(cam.eulerAngles.y, 0f), Is.EqualTo(0f).Within(0.1f), "looking along the level, away from the spawn's row");
            Assert.That(Mathf.DeltaAngle(cam.eulerAngles.z, 0f), Is.EqualTo(0f).Within(0.1f), "level, not tilted");

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
            yield return Wait(0.3f);
            var lag = Number("player.x") - Focus().x;
            if (settings.CameraFollowTime >= 0.05f)
                Assert.That(lag, Is.GreaterThan(0.05f), "it follows smoothly: a moment behind the walking character, not fixed to it");
            Assert.That(Focus().x, Is.GreaterThan(6.05f), "it follows the character");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return Wait(0.3f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Wait(1.5f);
            CameraOn(Number("player.x"), Number("player.y"), 0.05f, "once the character has stood a while");
            Assert.That(Quaternion.Angle(cam.rotation, rotation), Is.LessThan(0.01f), "the camera never turns");
        }

        [UnityTest]
        public IEnumerator TowersBlockTheCharacterAndCannotBePlacedOnIt()
        {
            var battle = Object.FindAnyObjectByType<BattleView>();
            var radius = Settings().Radius;
            Assert.That(battle.PlaceTower(new Cell(6, 3)), Is.EqualTo(TowerPlacement.OnPlayer), "the character stands on 6,3");
            Assert.That(Value("towers.refusal"), Is.EqualTo("OnPlayer"));
            Assert.That(Number("towers.refused"), Is.EqualTo(1f));
            Assert.That(Number("towers"), Is.EqualTo(0f));
            Assert.That(Number("money"), Is.EqualTo(50f), "the refusal costs nothing");

            Assert.That(battle.PlaceTower(new Cell(8, 3)), Is.EqualTo(TowerPlacement.Placed));
            yield return Hold(1.2f, Key.D);
            yield return Wait(0.2f);
            Assert.That(Number("player.x"), Is.EqualTo(7.5f - radius).Within(0.01f), "stopped by the tower on 8,3");
            Assert.That(Number("player.y"), Is.EqualTo(3f).Within(0.01f));

            yield return Hold(0.25f, Key.W, Key.D);
            Assert.That(Number("player.y"), Is.GreaterThan(3.2f), "pushed up and right, it slides up along the tower");
            Assert.That(Number("player.x"), Is.LessThan(7.6f), "not through it");
        }

        // Helpers.

        private static Transform PlayerObject()
        {
            var found = GameObject.Find(PlayerView.ObjectName);
            Assert.That(found, Is.Not.Null, $"an active object named {PlayerView.ObjectName}");
            return found.transform;
        }

        /// <summary>The Player object stands where the state says.</summary>
        private static void ObjectOnState()
        {
            var p = PlayerObject().position;
            Assert.That(p.x, Is.EqualTo(Number("player.x")).Within(0.01f), "the Player object is where the character is");
            Assert.That(p.z, Is.EqualTo(Number("player.y")).Within(0.01f), "the Player object is where the character is");
        }

        /// <summary>Where the middle of the camera's view meets the ground plane (world y = 0), as x and Core y.</summary>
        private static Vector2 Focus()
        {
            var cam = Camera.main.transform;
            Assert.That(cam.forward.y, Is.LessThan(-0.1f), "the camera looks down");
            var t = -cam.position.y / cam.forward.y;
            var at = cam.position + cam.forward * t;
            return new Vector2(at.x, at.z);
        }

        private static void CameraOn(float x, float y, float within, string when)
        {
            var settings = Settings();
            var cam = Camera.main.transform;
            var focus = Focus();
            Assert.That(focus.x, Is.EqualTo(x).Within(within), $"{when}: the camera looks at the character");
            Assert.That(focus.y, Is.EqualTo(y).Within(within), $"{when}: the camera looks at the character");
            Assert.That(cam.eulerAngles.x, Is.EqualTo(settings.CameraPitch).Within(0.1f), $"{when}: at the angle in MoveSettings");
            var distance = Vector3.Distance(cam.position, new Vector3(focus.x, 0f, focus.y));
            Assert.That(distance, Is.EqualTo(settings.CameraDistance).Within(0.05f), $"{when}: from the distance in MoveSettings");
        }

        private IEnumerator Hold(float seconds, params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            yield return Wait(seconds);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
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

        /// <summary>Waits this much game time, and at least two frames, so input has been read.</summary>
        private static IEnumerator Wait(float seconds)
        {
            yield return null;
            yield return new WaitForSeconds(seconds);
            yield return null;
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
