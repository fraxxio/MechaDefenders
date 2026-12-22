using System;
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
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace RoboDefenders.PlayModeTests
{
    // Acceptance tests of Specs/hud.md, in the running MainLevel.
    // Buttons are pressed as a player does: a mouse click or a tap where `game where` finds them.
    // With no towers the level is lost in wave 2 (44.5 s after the start); towers on 10,11 and 11,11 win it with
    // 7 health left and 22 UFOs destroyed (Specs/money.md). Ten UFOs sent by hand at once lose it before the start.
    public class HudPlayTests
    {
        /// <summary>The screens the layout is checked on: desktops, a tablet, and phones held both ways.</summary>
        private static readonly Vector2Int[] Sizes =
        {
            new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(1024, 768),
            new Vector2Int(720, 1280), new Vector2Int(1080, 2340), new Vector2Int(2340, 1080),
        };

        private Keyboard keyboard;
        private Mouse mouse;
        private Touchscreen touch;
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
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
#if UNITY_EDITOR
            if (viewWidth > 0 && viewHeight > 0)
                UnityEditor.PlayModeWindow.SetCustomRenderingResolution(viewWidth, viewHeight, $"Fixed {viewWidth}x{viewHeight}");
#endif
        }

        [UnityTest]
        public IEnumerator TheHudShowsHealthMoneyAndWaveAndFollowsThemAtOnce()
        {
            Assert.That(TextOf(HudView.HealthName).text, Is.EqualTo("Health 10/10"));
            Assert.That(TextOf(HudView.MoneyName).text, Is.EqualTo("Money 50"));
            Assert.That(TextOf(HudView.WaveName).text, Is.EqualTo("Wave 0 of 3"));
            Assert.That(Value("hud.health"), Is.EqualTo("Health 10/10"));
            Assert.That(Value("hud.money"), Is.EqualTo("Money 50"));
            Assert.That(Value("hud.wave"), Is.EqualTo("Wave 0 of 3"));

            Assert.That(View().PlaceTower(new Cell(4, 4)), Is.EqualTo(TowerPlacement.Placed));
            yield return null;
            yield return null;
            Assert.That(Value("hud.money"), Is.EqualTo("Money 30"), "the money shows at once");

            yield return Press(Key.Enter);
            Assert.That(Value("hud.wave"), Is.EqualTo("Wave 1 of 3"), "the wave shows at once");

            // Ten game seconds for each hundred frames. Every frame the HUD shows what the state says now, or said
            // one frame before.
            Time.captureDeltaTime = 0.1f;
            var before = Expected();
            var seenWave2 = false;
            for (var frames = 0; Value("battle.lost") != "1"; frames++)
            {
                Assert.That(frames, Is.LessThan(2000), "the level with one tower on 4,4 is lost");
                yield return null;
                var now = Expected();
                var shown = Hud();
                Assert.That(shown == now || shown == before, Is.True, $"the HUD shows '{shown}' while the state says '{now}', and said '{before}' a frame before");
                before = now;
                if (Value("hud.wave") == "Wave 2 of 3") seenWave2 = true;
            }
            Assert.That(seenWave2, Is.True, "wave 2 was shown");
            Assert.That(Number("enemies.destroyed"), Is.GreaterThan(0f), "the tower destroyed UFOs, so the money changed");
            yield return null;
            Assert.That(Hud(), Is.EqualTo(Expected()), "the HUD stays with the state after the end");
            Assert.That(Value("hud.health"), Is.EqualTo("Health 0/10"));
        }

        [UnityTest]
        public IEnumerator TheStartPanelShowsUntilStartAndTheCharacterCanWalkAndPlaceTowersMeanwhile()
        {
            Assert.That(Value("hud.start.shown"), Is.EqualTo("1"), "the start panel shows when the level starts");
            Assert.That(Value("hud.end.shown"), Is.EqualTo("0"));
            Assert.That(Shown(HudView.StartPanelName), Is.True);
            Assert.That(Shown(HudView.EndPanelName), Is.False, "no end screen before the end");
            Assert.That(Instructions(), Is.Not.Null, "the start panel says what to do");
            AssertButton(HudView.StartButtonName, "start");

            var x = Number("player.x");
            yield return Hold(Key.D, 0.5f);
            Assert.That(Number("player.x"), Is.GreaterThan(x + 1f), "the character walks while the panel shows");
            Assert.That(View().PlaceTower(new Cell(8, 8)), Is.EqualTo(TowerPlacement.Placed), "towers can be placed while the panel shows");
            yield return null;
            Assert.That(Value("hud.start.shown"), Is.EqualTo("1"), "walking and placing towers start nothing");
            Assert.That(Value("wave"), Is.EqualTo("0"));
            Assert.That(Value("enemies"), Is.EqualTo("0"));

            yield return Click(HudView.StartButtonName);
            Assert.That(Value("wave"), Is.EqualTo("1"), "a click on Start starts the waves");
            Assert.That(Value("enemies"), Is.EqualTo("1"));
            Assert.That(Value("input.starts"), Is.EqualTo("0"), "no key was needed");
            Assert.That(Value("hud.start.shown"), Is.EqualTo("0"), "the panel goes away once the waves start");
            Assert.That(Shown(HudView.StartPanelName), Is.False);
            Assert.That(Shown(HudView.StartButtonName), Is.False);
            Assert.That(Value("hud.wave"), Is.EqualTo("Wave 1 of 3"));

            yield return new WaitForSeconds(1.2f);
            Assert.That(Value("hud.start.shown"), Is.EqualTo("0"), "and stays away");
            Assert.That(Value("hud.end.shown"), Is.EqualTo("0"));
        }

        [UnityTest]
        public IEnumerator EnterStillStartsTheWavesAndThePanelGoes()
        {
            Assert.That(Value("hud.start.shown"), Is.EqualTo("1"));
            yield return Press(Key.Enter);
            Assert.That(Value("input.starts"), Is.EqualTo("1"));
            Assert.That(Value("wave"), Is.EqualTo("1"));
            Assert.That(Value("hud.start.shown"), Is.EqualTo("0"), "the panel goes away once the waves start");
            Assert.That(Shown(HudView.StartPanelName), Is.False);
        }

        [UnityTest]
        public IEnumerator ATapOnStartStartsTheWaves()
        {
            Assert.That(Value("hud.start.shown"), Is.EqualTo("1"));
            yield return Tap(HudView.StartButtonName);
            Assert.That(Value("wave"), Is.EqualTo("1"), "a tap on Start starts the waves");
            Assert.That(Value("enemies"), Is.EqualTo("1"));
            Assert.That(Value("hud.start.shown"), Is.EqualTo("0"));
        }

        [UnityTest]
        public IEnumerator TheHudAndTheStartPanelFitEveryScreenAndLeaveTheMiddleFree()
        {
            foreach (var size in Sizes)
            {
                yield return SetScreen(size);
                var on = $"on {size.x}x{size.y}";
                var hud = new[] { HudView.HealthName, HudView.MoneyName, HudView.WaveName }.Select(n => Drawn(TextOf(n), 0.025f, on)).ToList();
                for (var i = 0; i < hud.Count; i++)
                {
                    AssertOnScreen(hud[i], $"HUD text {i} {on}");
                    Assert.That(hud[i].Overlaps(Middle()), Is.False, $"HUD text {i} at {hud[i]} covers the middle {Middle()} {on}");
                    for (var j = i + 1; j < hud.Count; j++)
                        Assert.That(hud[i].Overlaps(hud[j]), Is.False, $"HUD texts {i} and {j} overlap {on}: {hud[i]} and {hud[j]}");
                }

                var panel = Area(HudView.StartPanelName);
                AssertOnScreen(panel, $"the start panel {on}");
                Assert.That(panel.Overlaps(Middle()), Is.False, $"the start panel at {panel} covers the middle {Middle()} {on}");
                foreach (var text in hud)
                    Assert.That(panel.Overlaps(text), Is.False, $"the start panel at {panel} covers HUD text at {text} {on}");
                var instructions = Instructions();
                Assert.That(instructions, Is.Not.Null, $"the start panel says what to do {on}");
                AssertOnScreen(Drawn(instructions, 0.025f, on), $"the instructions {on}");
                AssertButton(HudView.StartButtonName, "start", on);
            }

            // On a phone held upright, a tap on Start works.
            yield return SetScreen(new Vector2Int(720, 1280));
            yield return Tap(HudView.StartButtonName);
            Assert.That(Value("wave"), Is.EqualTo("1"), "a tap on Start starts the waves on a phone");
            Assert.That(Value("screen.width"), Is.EqualTo("720"));
            Assert.That(Value("screen.height"), Is.EqualTo("1280"));
        }

        [UnityTest]
        public IEnumerator TheEndScreenAfterALossBeforeTheStartFitsEveryScreen()
        {
            for (var i = 0; i < 10; i++) View().SendEnemy();
            yield return RunUntil(() => Value("battle.lost") == "1", 600, "ten UFOs sent by hand lose the level");
            Assert.That(Value("wave"), Is.EqualTo("0"), "lost before the start");
            Assert.That(Value("hud.end.shown"), Is.EqualTo("1"), "the end screen shows");
            Assert.That(Value("hud.start.shown"), Is.EqualTo("0"), "the start panel goes once the level is lost");
            Assert.That(Shown(HudView.StartPanelName), Is.False);
            Assert.That(Value("hud.end.title"), Is.EqualTo("You lost"));
            Assert.That(Value("hud.end.health"), Is.EqualTo("Health left: 0 of 10"));
            Assert.That(Value("hud.end.destroyed"), Is.EqualTo("UFOs destroyed: 0"));

            foreach (var size in Sizes)
            {
                yield return SetScreen(size);
                var on = $"on {size.x}x{size.y}";
                AssertOnScreen(Area(HudView.EndPanelName), $"the end screen {on}");
                AssertOnScreen(Drawn(TextOf(HudView.EndTitleName), 0.06f, on), $"the title {on}");
                AssertOnScreen(Drawn(TextOf(HudView.EndHealthName), 0.025f, on), $"the health left {on}");
                AssertOnScreen(Drawn(TextOf(HudView.EndDestroyedName), 0.025f, on), $"the UFOs destroyed {on}");
                AssertButton(HudView.PlayAgainButtonName, "play again", on);
            }

            yield return SetScreen(new Vector2Int(720, 1280));
            yield return Tap(HudView.PlayAgainButtonName);
            yield return AssertFresh(1, "after a tap on Play again on a phone");
        }

        [UnityTest]
        public IEnumerator LosingShowsTheLossScreenAndPlayAgainBringsBackAFreshLevel()
        {
            Assert.That(Value("hud.end.shown"), Is.EqualTo("0"));
            Assert.That(Value("restarts"), Is.EqualTo("0"));
            Assert.That(View().PlaceTower(new Cell(4, 4)), Is.EqualTo(TowerPlacement.Placed));
            Assert.That(View().PlaceTower(new Cell(3, 3)), Is.EqualTo(TowerPlacement.OnLane));
            yield return Hold(Key.D, 0.3f);
            yield return Press(Key.Enter);
            Assert.That(Value("wave"), Is.EqualTo("1"));

            yield return RunUntil(() => Value("battle.lost") == "1", 2000, "the level with one tower on 4,4 is lost");
            Assert.That(Value("hud.end.shown"), Is.EqualTo("1"), "the end screen shows once lost");
            Assert.That(Shown(HudView.EndPanelName), Is.True);
            Assert.That(Value("hud.start.shown"), Is.EqualTo("0"));
            Assert.That(TextOf(HudView.EndTitleName).text, Is.EqualTo("You lost"));
            Assert.That(Value("hud.end.title"), Is.EqualTo("You lost"));
            Assert.That(Value("hud.end.health"), Is.EqualTo("Health left: 0 of 10"));
            var destroyed = Value("enemies.destroyed");
            Assert.That(int.Parse(destroyed), Is.GreaterThan(0), "the tower destroyed some UFOs");
            Assert.That(Value("hud.end.destroyed"), Is.EqualTo($"UFOs destroyed: {destroyed}"));
            AssertButton(HudView.PlayAgainButtonName, "play again");

            yield return new WaitForSeconds(0.5f);
            Assert.That(Value("hud.end.shown"), Is.EqualTo("1"), "the end screen stays until Play again");
            Assert.That(Value("restarts"), Is.EqualTo("0"), "nothing restarts on its own");

            yield return Click(HudView.PlayAgainButtonName);
            yield return AssertFresh(1, "after a click on Play again");

            yield return new WaitForSeconds(1.5f);
            Assert.That(Value("enemies"), Is.EqualTo("0"), "the fresh level waits for Start");
            Assert.That(Value("hud.start.shown"), Is.EqualTo("1"));
            yield return Press(Key.Enter);
            Assert.That(Value("wave"), Is.EqualTo("1"), "Enter starts the fresh level");
            Assert.That(Value("enemies"), Is.EqualTo("1"));
            Assert.That(Value("hud.start.shown"), Is.EqualTo("0"));
        }

        [UnityTest]
        public IEnumerator WinningShowsTheWinScreenAndPlayAgainWorksAgainAndAgain()
        {
            for (var game = 1; game <= 2; game++)
            {
                var when = $"in game {game}";
                Assert.That(View().PlaceTower(new Cell(10, 11)), Is.EqualTo(TowerPlacement.Placed), when);
                Assert.That(View().PlaceTower(new Cell(11, 11)), Is.EqualTo(TowerPlacement.Placed), when);
                if (game == 1) yield return Click(HudView.StartButtonName);
                else yield return Press(Key.Enter);
                Assert.That(Value("wave"), Is.EqualTo("1"), when);

                yield return RunUntil(() => Value("battle.won") == "1" || Value("battle.lost") == "1", 2000, $"the level ends {when}");
                Assert.That(Value("battle.won"), Is.EqualTo("1"), $"two towers win {when}");
                Assert.That(Value("hud.end.shown"), Is.EqualTo("1"), $"the end screen shows once won {when}");
                Assert.That(TextOf(HudView.EndTitleName).text, Is.EqualTo("You won"), when);
                Assert.That(Value("hud.end.title"), Is.EqualTo("You won"), when);
                Assert.That(Value("hud.end.health"), Is.EqualTo("Health left: 7 of 10"), when);
                Assert.That(Value("hud.end.destroyed"), Is.EqualTo("UFOs destroyed: 22"), when);
                Assert.That(Value("hud.wave"), Is.EqualTo("Wave 3 of 3"), when);
                AssertButton(HudView.PlayAgainButtonName, "play again");

                if (game == 1) yield return Tap(HudView.PlayAgainButtonName);
                else yield return Click(HudView.PlayAgainButtonName);
                yield return AssertFresh(2 * game - 1, $"after Play again {when}");

                // A loss before the start, and Play again once more.
                for (var i = 0; i < 10; i++) View().SendEnemy();
                yield return RunUntil(() => Value("battle.lost") == "1", 600, $"ten UFOs sent by hand lose the level {when}");
                Assert.That(Value("hud.end.title"), Is.EqualTo("You lost"), when);
                Assert.That(Value("hud.start.shown"), Is.EqualTo("0"), when);
                yield return Click(HudView.PlayAgainButtonName);
                yield return AssertFresh(2 * game, $"after the second Play again {when}");
            }
        }

        // The state of a fresh level, read after Play again.
        private IEnumerator AssertFresh(int restarts, string when)
        {
            Time.captureDeltaTime = 0f;
            yield return null;
            yield return null;
            Assert.That(Value("restarts"), Is.EqualTo(restarts.ToString()), $"restarts {when}");
            var expected = new Dictionary<string, string>
            {
                ["goal.health"] = "10", ["money"] = "50", ["towers"] = "0", ["towers.refused"] = "0", ["towers.refusal"] = "none",
                ["shots"] = "0", ["enemies"] = "0", ["enemies.arrived"] = "0", ["enemies.destroyed"] = "0", ["wave"] = "0",
                ["battle.won"] = "0", ["battle.lost"] = "0", ["hud.start.shown"] = "1", ["hud.end.shown"] = "0",
                ["hud.health"] = "Health 10/10", ["hud.money"] = "Money 50", ["hud.wave"] = "Wave 0 of 3", ["hud.end.title"] = "none",
            };
            foreach (var pair in expected) Assert.That(Value(pair.Key), Is.EqualTo(pair.Value), $"{pair.Key} {when}");
            Assert.That(Number("player.x"), Is.EqualTo(6f).Within(0.001f), $"the character on its start cell {when}");
            Assert.That(Number("player.y"), Is.EqualTo(3f).Within(0.001f), $"the character on its start cell {when}");
            Assert.That(Number("player.speed"), Is.EqualTo(0f), $"the character stands still {when}");
            Assert.That(Number("player.facing"), Is.EqualTo(0f).Within(0.001f), $"the character faces away from the camera {when}");
            var player = GameObject.Find(PlayerView.ObjectName);
            Assert.That(player, Is.Not.Null, when);
            Assert.That(player.transform.position.x, Is.EqualTo(6f).Within(0.01f), $"the Player object stands on 6,3 {when}");
            Assert.That(player.transform.position.z, Is.EqualTo(3f).Within(0.01f), $"the Player object stands on 6,3 {when}");
            var left = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.gameObject.activeInHierarchy && t.parent == null &&
                            (t.name == BattleView.EnemyName || t.name == BattleView.ShotName || t.name.StartsWith(BattleView.TowerName + " ")))
                .Select(t => t.name).ToList();
            Assert.That(left, Is.Empty, $"no UFO, tower or shot is shown {when}");
            Assert.That(Shown(HudView.StartPanelName), Is.True, $"the start panel is back {when}");
            Assert.That(Shown(HudView.EndPanelName), Is.False, $"the end screen is gone {when}");
        }

        private static string Expected() =>
            $"Health {Value("goal.health")}/10|Money {Value("money")}|Wave {Value("wave")} of 3";

        private static string Hud() =>
            $"{TextOf(HudView.HealthName).text}|{TextOf(HudView.MoneyName).text}|{TextOf(HudView.WaveName).text}";

        /// <summary>Lets game time run ten times as fast until the condition holds.</summary>
        private static IEnumerator RunUntil(Func<bool> done, int maxFrames, string what)
        {
            Time.captureDeltaTime = 0.1f;
            for (var frames = 0; !done(); frames++)
            {
                Assert.That(frames, Is.LessThan(maxFrames), $"{what}: not after {maxFrames} frames");
                yield return null;
            }
            Time.captureDeltaTime = 0f;
            yield return null;
            yield return null;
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

        /// <summary>An active button with this name, with a label that says this, large enough to tap, on the screen.</summary>
        private static void AssertButton(string name, string label, string on = "")
        {
            Assert.That(Shown(name), Is.True, $"{name} shows {on}");
            var button = GameObject.Find(name).GetComponent<Button>();
            Assert.That(button, Is.Not.Null, $"{name} is a uGUI Button");
            Assert.That(button.IsInteractable(), Is.True, $"{name} can be pressed");
            var area = Area(name);
            AssertOnScreen(area, $"{name} {on}");
            Assert.That(area.height, Is.GreaterThanOrEqualTo(Shorter * 0.08f), $"{name} is {area.height} px tall {on}");
            Assert.That(area.width, Is.GreaterThanOrEqualTo(Shorter * 0.2f), $"{name} is {area.width} px wide {on}");
            var texts = button.GetComponentsInChildren<Text>().Where(t => t.isActiveAndEnabled).ToList();
            Assert.That(texts.Any(t => t.text.ToLowerInvariant().Contains(label)), Is.True, $"{name} says '{label}' {on}");
            foreach (var t in texts) AssertOnScreen(Drawn(t, 0.025f, on), $"the label of {name} {on}");
        }

        /// <summary>The active text of the start panel that says what to do: at least 20 letters, not on the Start button.</summary>
        private static Text Instructions()
        {
            var panel = GameObject.Find(HudView.StartPanelName);
            if (panel == null) return null;
            return panel.GetComponentsInChildren<Text>()
                .Where(t => t.isActiveAndEnabled && t.GetComponentInParent<Button>() == null)
                .FirstOrDefault(t => t.text.Count(char.IsLetter) >= 20);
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

        /// <summary>The area of a named object's RectTransform on the screen, in pixels from the bottom left.</summary>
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

        /// <summary>
        /// Where the letters of a text are drawn on the screen. Every letter must be drawn, opaque, and at least
        /// this part of the screen's shorter side tall (and 14 pixels).
        /// </summary>
        private static Rect Drawn(Text text, float part, string on)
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
            var least = Mathf.Max(14f, Shorter * part);
            Assert.That(r.height, Is.GreaterThanOrEqualTo(least), $"'{text.text}' is drawn {r.height} px tall, less than {least} {on}");
            return r;
        }

        private static bool Shown(string name) => ScreenLocator.Locate(name, out _, out _) == LocateResult.Found;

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
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
            yield return null;
            yield return null;
            yield return null;
        }

        private IEnumerator Tap(string name)
        {
            Canvas.ForceUpdateCanvases();
            var at = Where(name);
            touchId++;
            InputSystem.QueueStateEvent(touch, new TouchState { touchId = touchId, phase = UnityEngine.InputSystem.TouchPhase.Began, position = at, pressure = 1f });
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(touch, new TouchState { touchId = touchId, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = at });
            yield return null;
            yield return null;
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

        private IEnumerator Hold(Key key, float seconds)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return new WaitForSeconds(seconds);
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

        private static float Number(string key) => float.Parse(Value(key), System.Globalization.CultureInfo.InvariantCulture);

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
