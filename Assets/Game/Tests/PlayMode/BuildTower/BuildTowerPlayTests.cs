using System;
using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RoboDefenders.Core;
using RoboDefenders.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace RoboDefenders.PlayModeTests
{
    // Acceptance tests of Specs/build-tower.md, in the running MainLevel.
    // The character starts on 6,3 facing +Y, so the cell in front is 6,4 (free). Holding W for 0.25 s carries it one
    // cell, to 6,4, where the cell in front, 6,5, is on the lane. Holding A for 2.5 s takes it to the left edge.
    public class BuildTowerPlayTests
    {
        private static readonly Vector2Int[] Sizes =
        {
            new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(1024, 768),
            new Vector2Int(720, 1280), new Vector2Int(1080, 2340), new Vector2Int(2340, 1080),
        };

        private Keyboard keyboard;
        private Mouse mouse;
        private Touchscreen touch;
        private Gamepad gamepad;
        private int touchId;
#if UNITY_EDITOR
        private uint viewWidth, viewHeight;
#endif

        [UnitySetUp]
        public IEnumerator LoadLevel()
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.GetRenderingResolution(out viewWidth, out viewHeight);
#endif
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            touch = InputSystem.AddDevice<Touchscreen>();
            gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync("MainLevel");
            yield return null;
            yield return null;
        }

        [TearDown]
        public void CleanUp()
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(touch);
            InputSystem.RemoveDevice(gamepad);
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
#if UNITY_EDITOR
            if (viewWidth > 0 && viewHeight > 0)
                UnityEditor.PlayModeWindow.SetCustomRenderingResolution(viewWidth, viewHeight, $"Fixed {viewWidth}x{viewHeight}");
#endif
        }

        [UnityTest]
        public IEnumerator TheHighlightLiesOnTheCellInFrontAndShowsWhetherATowerCanStandThere()
        {
            Assert.That(Value("build.cell"), Is.EqualTo("6,4"), "in front of the character on 6,3");
            AssertHighlight(new Cell(6, 4), true);
            Assert.That(Value("build.ok"), Is.EqualTo("1"));

            yield return Hold(Key.W, 0.25f);
            yield return WaitFrames(20);
            var player = View().Player;
            Assert.That(player.Cell, Is.EqualTo(new Cell(6, 4)), "precondition: one cell up");
            Assert.That(player.BuildCell, Is.EqualTo(new Cell(6, 5)));
            Assert.That(Value("build.cell"), Is.EqualTo("6,5"), "the highlight follows at once");
            AssertHighlight(new Cell(6, 5), false);
            Assert.That(Value("build.ok"), Is.EqualTo("0"), "6,5 is on the lane");

            yield return Hold(Key.D, 0.2f);
            yield return WaitFrames(20);
            Assert.That(Value("build.cell"), Is.EqualTo(View().Player.BuildCell.ToString()), "it follows the facing");
            Assert.That(View().Player.Covers(View().Player.BuildCell), Is.False, "never under the character");
        }

        [UnityTest]
        public IEnumerator PressingEBuildsATowerInFrontForItsPriceAndAgainSaysWhyNot()
        {
            Assert.That(Value("build.price"), Is.EqualTo("Tower 20"), "the price shows");
            Assert.That(Value("build.message"), Is.EqualTo("none"));

            yield return Press(Key.E);
            Assert.That(Value("towers"), Is.EqualTo("1"));
            Assert.That(Value("money"), Is.EqualTo("30"), "50 less the price");
            Assert.That(GameObject.Find("Tower 6,4"), Is.Not.Null, "the tower stands on 6,4");
            Assert.That(Value("build.message"), Is.EqualTo("none"), "a tower built says nothing");
            Assert.That(Value("build.ok"), Is.EqualTo("0"), "a tower stands there now");
            Assert.That(Value("hud.start.shown"), Is.EqualTo("1"), "building starts nothing");
            Assert.That(Value("wave"), Is.EqualTo("0"));

            yield return Press(Key.E);
            Assert.That(Value("towers"), Is.EqualTo("1"));
            Assert.That(Value("money"), Is.EqualTo("30"), "a refusal spends nothing");
            Assert.That(Value("towers.refused"), Is.EqualTo("1"));
            Assert.That(Value("build.message"), Is.EqualTo("A tower already stands there"));
        }

        [UnityTest]
        public IEnumerator BuildingGoesThroughTheInteractActionSoAGamepadBuildsToo()
        {
            InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.North));
            yield return WaitFrames(2);
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            yield return WaitFrames(3);
            Assert.That(Value("input.interactions"), Is.EqualTo("1"));
            Assert.That(Value("towers"), Is.EqualTo("1"), "Interact from a gamepad builds");
            Assert.That(Value("money"), Is.EqualTo("30"));
        }

        [UnityTest]
        public IEnumerator EachRefusalSaysWhyForAShortWhile()
        {
            yield return Hold(Key.W, 0.25f);
            yield return WaitFrames(20);
            yield return Press(Key.E);
            Assert.That(Value("towers.refused"), Is.EqualTo("1"));
            Assert.That(Value("build.message"), Is.EqualTo("Can't build on the lane"));
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(Value("build.message"), Is.EqualTo("Can't build on the lane"), "still there after 1 s");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(Value("build.message"), Is.EqualTo("none"), "gone 2 s after");

            // Two towers, then one too many.
            yield return Hold(Key.S, 0.25f); // back to 6,3, facing the camera: 6,2 is free
            yield return WaitFrames(20);
            yield return Press(Key.E);
            Assert.That(Value("towers"), Is.EqualTo("1"));
            yield return Hold(Key.D, 0.25f); // to 7,3, facing right: 8,3 is free
            yield return WaitFrames(20);
            yield return Press(Key.E);
            Assert.That(Value("towers"), Is.EqualTo("2"));
            Assert.That(Value("money"), Is.EqualTo("10"));
            yield return Hold(Key.S, 0.25f); // to 7,2, facing the camera: 7,1 is free, but money is short
            yield return WaitFrames(20);
            Assert.That(Value("build.cell"), Is.EqualTo("7,1"), "precondition: facing 7,1");
            Assert.That(Value("build.ok"), Is.EqualTo("0"), "too dear shows as can't build");
            yield return Press(Key.E);
            Assert.That(Value("towers"), Is.EqualTo("2"));
            Assert.That(Value("money"), Is.EqualTo("10"));
            Assert.That(Value("towers.refusal"), Is.EqualTo("NotEnoughMoney"));
            Assert.That(Value("build.message"), Is.EqualTo("Not enough money: a tower costs 20, you have 10"));

            yield return Hold(Key.S, 1.5f); // to the near edge
            yield return WaitFrames(20);
            Assert.That(Value("build.cell"), Is.EqualTo("7,-1"), "facing out over the near edge");
            Assert.That(Value("build.ok"), Is.EqualTo("0"));
            yield return Press(Key.E);
            Assert.That(Value("build.message"), Is.EqualTo("Can't build outside the level"), "a new message replaces the old");
        }

        [UnityTest]
        public IEnumerator TheBuildButtonBuildsWithAClickAndEnterOrSpaceDontPressItAgain()
        {
            AssertButton(BuildView.ButtonName, "build");
            Assert.That(Value("build.button.shown"), Is.EqualTo("1"));
            yield return Click(BuildView.ButtonName);
            Assert.That(Value("towers"), Is.EqualTo("1"), "a click builds");
            Assert.That(Value("money"), Is.EqualTo("30"));
            Assert.That(Value("input.interactions"), Is.EqualTo("0"), "no key was needed");

            yield return Press(Key.Space);
            yield return Press(Key.Enter);
            yield return WaitFrames(5);
            Assert.That(Value("towers"), Is.EqualTo("1"), "Space and Enter don't press Build");
            Assert.That(Value("towers.refused"), Is.EqualTo("0"), "nor try to build again");
            Assert.That(Value("build.message"), Is.EqualTo("none"));
            Assert.That(Value("wave"), Is.EqualTo("1"), "Enter starts the waves, as before");

            // During the waves the button still builds.
            yield return Hold(Key.S, 0.25f);
            yield return WaitFrames(10);
            yield return Tap(BuildView.ButtonName);
            Assert.That(Value("towers"), Is.EqualTo("2"), "a tap builds, also during a wave");
        }

        [UnityTest]
        public IEnumerator TheBuildButtonThePriceAndTheMessageFitEveryScreenAndLeaveTheMiddleFree()
        {
            yield return Hold(Key.W, 0.25f);
            yield return WaitFrames(20);
            foreach (var size in Sizes)
            {
                yield return SetScreen(size);
                yield return Press(Key.E); // on the lane: the message shows
                Canvas.ForceUpdateCanvases();
                var on = $"on {size.x}x{size.y}";
                var others = new[] { HudView.HealthName, HudView.MoneyName, HudView.WaveName }.Select(n => Drawn(TextOf(n), on)).ToList();
                others.Add(Area(HudView.StartPanelName));

                AssertButton(BuildView.ButtonName, "build", on);
                var button = Area(BuildView.ButtonName);
                var price = Drawn(TextOf(BuildView.PriceName), on);
                var message = Drawn(TextOf(BuildView.MessageName), on);
                foreach (var (what, r) in new[] { ("the Build button", button), ("the price", price), ("the message", message) })
                {
                    AssertOnScreen(r, $"{what} {on}");
                    Assert.That(r.Overlaps(Middle()), Is.False, $"{what} at {r} covers the middle {Middle()} {on}");
                    foreach (var o in others)
                        Assert.That(r.Overlaps(o), Is.False, $"{what} at {r} overlaps the HUD or the start panel at {o} {on}");
                }
                Assert.That(message.Overlaps(button), Is.False, $"the message covers the Build button {on}");
                Assert.That(message.Overlaps(price), Is.False, $"the message covers the price {on}");
            }
            Assert.That(Value("towers.refused"), Is.EqualTo(Sizes.Length.ToString()));
        }

        [UnityTest]
        public IEnumerator WhilePausedATowerCanBeBuiltButFiresOnlyOnceTheGameGoesOn()
        {
            View().SendEnemy();
            Time.captureDeltaTime = 0.05f;
            for (var i = 0; i < 400 && View().LeadWalked < 4.6f; i++) yield return null;
            Time.captureDeltaTime = 0f;
            Assert.That(View().LeadWalked, Is.GreaterThanOrEqualTo(4.6f), "precondition: the UFO is on 5,5, in reach of 6,4");

            yield return Press(Key.P);
            Assert.That(Value("paused"), Is.EqualTo("1"));
            yield return Press(Key.E);
            Assert.That(Value("towers"), Is.EqualTo("1"), "E builds while paused");
            Assert.That(View().PlaceTower(new Cell(4, 4)), Is.EqualTo(TowerPlacement.Placed), "the command places one too");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(Value("shots"), Is.EqualTo("0"), "no tower fires while paused");
            Assert.That(Value("towers"), Is.EqualTo("2"));
            Assert.That(Value("build.cell"), Is.EqualTo("6,4"), "the highlight shows while paused");

            yield return Press(Key.P);
            yield return WaitFrames(5);
            Assert.That(Value("paused"), Is.EqualTo("0"));
            Assert.That(int.Parse(Value("shots")), Is.GreaterThanOrEqualTo(1), "they fire once the game goes on");
        }

        [UnityTest]
        public IEnumerator OnceTheBattleIsLostNothingIsBuiltOrHighlighted()
        {
            Assert.That(Value("build.cell"), Is.EqualTo("6,4"), "the highlight shows before the end");
            Assert.That(Value("build.button.shown"), Is.EqualTo("1"));
            for (var i = 0; i < 10; i++) View().SendEnemy();
            Time.captureDeltaTime = 0.1f;
            for (var i = 0; i < 600 && Value("battle.lost") != "1"; i++) yield return null;
            Time.captureDeltaTime = 0f;
            Assert.That(Value("battle.lost"), Is.EqualTo("1"));
            yield return WaitFrames(2);

            Assert.That(Value("build.cell"), Is.EqualTo("none"), "no highlight after the end");
            Assert.That(Value("build.button.shown"), Is.EqualTo("0"), "no Build button after the end");
            yield return Press(Key.E);
            Assert.That(Value("towers"), Is.EqualTo("0"));
            Assert.That(Value("towers.refused"), Is.EqualTo("0"), "E does nothing at all");
            Assert.That(Value("build.message"), Is.EqualTo("none"));
            Assert.That(Value("money"), Is.EqualTo("50"));
        }

        [UnityTest]
        public IEnumerator TheStartPanelSaysHowToBuild()
        {
            var panel = GameObject.Find(HudView.StartPanelName);
            Assert.That(panel, Is.Not.Null);
            var words = string.Join(" ", panel.GetComponentsInChildren<Text>()
                .Where(t => t.isActiveAndEnabled && t.GetComponentInParent<Button>() == null).Select(t => t.text));
            Assert.That(words.ToLowerInvariant(), Does.Contain("build"), words);
            Assert.That(Regex.IsMatch(words, @"\bE\b"), Is.True, $"it names the E key: {words}");
            Assert.That(Value("build.button.shown"), Is.EqualTo("1"), "and the Build button shows with it");
            yield return null;
        }

        // Helpers, as in Assets/Game/Tests/PlayMode/Hud/HudPlayTests.cs.

        private static void AssertHighlight(Cell cell, bool canBuild)
        {
            var o = GameObject.Find(BuildView.HighlightName);
            Assert.That(o, Is.Not.Null, $"an active {BuildView.HighlightName}");
            var at = LevelView.ToWorld(cell);
            Assert.That(o.transform.position.x, Is.EqualTo(at.x).Within(0.05f), "on the cell's centre");
            Assert.That(o.transform.position.z, Is.EqualTo(at.z).Within(0.05f), "on the cell's centre");
            Assert.That(o.transform.position.y, Is.InRange(0f, 0.6f), "on the ground");
            var renderer = o.GetComponentInChildren<Renderer>();
            Assert.That(renderer, Is.Not.Null, "it is drawn");
            Assert.That(renderer.enabled, Is.True);
            var size = renderer.bounds.size;
            Assert.That(size.x, Is.InRange(0.6f, 1.1f), "about one cell across");
            Assert.That(size.z, Is.InRange(0.6f, 1.1f), "about one cell along");
            var c = renderer.sharedMaterial.color;
            if (canBuild) Assert.That(c.g > c.r && c.g > c.b, Is.True, $"green where a tower can stand, not {c}");
            else Assert.That(c.r > c.g && c.r > c.b, Is.True, $"red where it can't, not {c}");
        }

        private static IEnumerator WaitFrames(int frames)
        {
            for (var i = 0; i < frames; i++) yield return null;
        }

        private static IEnumerator SetScreen(Vector2Int size)
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)size.x, (uint)size.y, $"Fixed {size.x}x{size.y}");
#endif
            for (var i = 0; i < 60 && (Screen.width != size.x || Screen.height != size.y); i++) yield return null;
            Assert.That(new Vector2Int(Screen.width, Screen.height), Is.EqualTo(size), "the Game view takes the size");
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
        }

        private static Rect Middle() => new Rect(Screen.width * 0.25f, Screen.height * 0.25f, Screen.width * 0.5f, Screen.height * 0.5f);

        private static float Shorter => Mathf.Min(Screen.width, Screen.height);

        private static void AssertOnScreen(Rect r, string what)
        {
            Assert.That(r.xMin >= -1f && r.yMin >= -1f && r.xMax <= Screen.width + 1f && r.yMax <= Screen.height + 1f, Is.True,
                $"{what} at {r} is not wholly on the {Screen.width}x{Screen.height} screen");
        }

        private static void AssertButton(string name, string label, string on = "")
        {
            var o = GameObject.Find(name);
            Assert.That(o, Is.Not.Null, $"{name} shows {on}");
            var button = o.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, $"{name} is a uGUI Button");
            Assert.That(button.IsInteractable(), Is.True, $"{name} can be pressed");
            var area = Area(name);
            AssertOnScreen(area, $"{name} {on}");
            Assert.That(area.height, Is.GreaterThanOrEqualTo(Shorter * 0.08f), $"{name} is {area.height} px tall {on}");
            Assert.That(area.width, Is.GreaterThanOrEqualTo(Shorter * 0.2f), $"{name} is {area.width} px wide {on}");
            var texts = button.GetComponentsInChildren<Text>().Where(t => t.isActiveAndEnabled).ToList();
            Assert.That(texts.Any(t => t.text.ToLowerInvariant().Contains(label)), Is.True, $"{name} says '{label}' {on}");
        }

        private static Text TextOf(string name)
        {
            var o = GameObject.Find(name);
            Assert.That(o, Is.Not.Null, $"an active object named {name}");
            var text = o.GetComponent<Text>();
            Assert.That(text, Is.Not.Null, $"{name} has a uGUI Text");
            Assert.That(text.isActiveAndEnabled, Is.True, $"{name} is drawn");
            return text;
        }

        private static Rect Area(string name)
        {
            var o = GameObject.Find(name);
            Assert.That(o, Is.Not.Null, $"an active object named {name}");
            var rect = o.GetComponent<RectTransform>();
            Assert.That(rect, Is.Not.Null, $"{name} is a UI object");
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var cam = Via(rect.GetComponentInParent<Canvas>());
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var c in corners)
            {
                var s = RectTransformUtility.WorldToScreenPoint(cam, c);
                min = Vector2.Min(min, s);
                max = Vector2.Max(max, s);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Camera Via(Canvas canvas)
        {
            if (canvas == null) return null;
            var root = canvas.rootCanvas;
            return root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera != null ? root.worldCamera : Camera.main;
        }

        /// <summary>Where a text's letters are drawn: all of them, opaque, at least 2.5% of the shorter side (and 14 px) tall.</summary>
        private static Rect Drawn(Text text, string on)
        {
            Canvas.ForceUpdateCanvases();
            Assert.That(text.color.a, Is.GreaterThan(0.9f), $"'{text.text}' is not see-through {on}");
            var gen = text.cachedTextGenerator;
            var verts = gen.verts;
            var cam = Via(text.canvas);
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            var drawn = 0;
            for (var q = 0; q + 3 < verts.Count && q < gen.characterCountVisible * 4; q += 4)
            {
                var a = verts[q].position;
                var c = verts[q + 2].position;
                if (Mathf.Abs(c.x - a.x) < 0.01f || Mathf.Abs(c.y - a.y) < 0.01f) continue;
                drawn++;
                for (var k = 0; k < 4; k++)
                {
                    var s = RectTransformUtility.WorldToScreenPoint(cam, text.rectTransform.TransformPoint(verts[q + k].position / text.pixelsPerUnit));
                    min = Vector2.Min(min, s);
                    max = Vector2.Max(max, s);
                }
            }
            var letters = text.text.Count(ch => !char.IsWhiteSpace(ch));
            Assert.That(drawn, Is.EqualTo(letters), $"all of '{text.text}' is drawn {on}");
            var r = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            var least = Mathf.Max(14f, Shorter * 0.025f);
            Assert.That(r.height, Is.GreaterThanOrEqualTo(least), $"'{text.text}' is drawn {r.height} px tall, less than {least} {on}");
            return r;
        }

        private static Vector2 Where(string name)
        {
            Assert.That(ScreenLocator.Locate(name, out var p, out var error), Is.EqualTo(LocateResult.Found), error);
            Assert.That(p.OnScreen, Is.True, $"{name} at {p.At} is on the screen");
            return p.At;
        }

        private IEnumerator Click(string name)
        {
            Canvas.ForceUpdateCanvases();
            var at = Where(name);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
            yield return WaitFrames(2);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left));
            yield return WaitFrames(2);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
            yield return WaitFrames(3);
        }

        private IEnumerator Tap(string name)
        {
            Canvas.ForceUpdateCanvases();
            var at = Where(name);
            touchId++;
            InputSystem.QueueStateEvent(touch, new TouchState { touchId = touchId, phase = UnityEngine.InputSystem.TouchPhase.Began, position = at, pressure = 1f });
            yield return WaitFrames(2);
            InputSystem.QueueStateEvent(touch, new TouchState { touchId = touchId, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = at });
            yield return WaitFrames(3);
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return WaitFrames(2);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return WaitFrames(2);
        }

        private IEnumerator Hold(Key key, float seconds)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return new WaitForSeconds(seconds);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return WaitFrames(2);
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
                if (line.StartsWith(key + "=", StringComparison.Ordinal)) return line.Substring(key.Length + 1);
            Assert.Fail($"the game state has no key {key}");
            return null;
        }
    }
}
