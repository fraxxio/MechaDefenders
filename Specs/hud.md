# HUD, start panel and end screen

## What the player gets

While the level runs, the goal's health, the money and the wave ("Wave 2 of 3") stand near the edges of the screen, change the moment they change in the game, and stay readable on a desktop, a tablet or a phone held either way, without covering the middle of the view. Before the waves start, a panel says what to do and has a Start button. Meanwhile the player can already walk and place towers. Start, or Enter as before, starts the waves, and the panel goes away. When the battle is won or lost, an end screen says "You won" or "You lost", with the health left and how many UFOs were destroyed, and a Play again button. Play again brings back a fresh level, waiting for Start, as often as the player likes. Every button works with a mouse click or a tap; no keyboard is needed.

## Rules

The words (Core, `HudText` in `Core/Runtime/HudText.cs`). Each takes the battle and shows what it holds now. No number is written into the HUD, so the future config panel changes what it shows:
- Health: `HudText.Health`, such as "Health 7/10": the goal's health now, then its starting health (`Battle.GoalHealth`, `Battle.StartingGoalHealth`). "Health 0/10" once lost.
- Money: `HudText.Money`, such as "Money 50" (`Battle.Money`).
- Wave: `HudText.Wave`, such as "Wave 2 of 3" (`Battle.Wave` of `Battle.WaveCount`). Before the start it reads "Wave 0 of 3". During the break after a wave it keeps that wave's number. After a win it reads "Wave 3 of 3".
- Outcome: `HudText.Outcome` is "You won" once the battle is won, "You lost" once it is lost (also when lost before the start, by UFOs sent by hand), and "" before.
- Health left: `HudText.HealthLeft`, such as "Health left: 7 of 10".
- UFOs destroyed: `HudText.Destroyed`, such as "UFOs destroyed: 22" (`Battle.EnemiesDestroyed`; UFOs that reached the goal don't count). "UFOs destroyed: 0" when none were.
- Each refuses a missing battle with `ArgumentNullException`.

Play again (Core, `Battle.Restart()` in `Core/Runtime/Battle.cs`):
- Only once the battle is won or lost. It then returns true and makes the battle as it was when it was made: full goal health, the starting money, no towers, no UFOs, wave 0, waiting for Start, and every count at 0 (arrived, destroyed, refused placements). The character stands still on the level's start cell (6,3 on the main level), facing away from the camera (facing 0).
- Before the end (waiting or running) it changes nothing and returns false.
- It uses the numbers the battle was made with, even if the settings were changed afterwards.
- A fresh battle plays exactly as a new one: the same game gives the same result, time after time. This works any number of times in a row, after a win and after a loss, and also for a battle lost before the start or one made from a lane alone (which still has no character).

In the running game (`HudView` in `Assets/Game/Runtime/HudView.cs`, and `BattleView`):
- `HudView` is in MainLevel, outside the `Level` object, or is made with it. It shows the words of `HudText` for the `BattleView`'s battle and holds no rules. Each part is a uGUI object with this name; each text is a uGUI `Text` on that object, opaque (the built-in font is fine):
  - HUD: `HudHealth`, `HudMoney`, `HudWave` (`HudView.HealthName`, `MoneyName`, `WaveName`). They show the whole time the level is loaded, end screen included.
  - Start panel: `StartPanel`, with a text that says what to do (at least 20 letters, such as "Keep the UFOs from the goal. Walk with WASD. Press Start or Enter to send the first wave.") and a uGUI `Button` named `StartButton` whose label says "Start".
  - End screen: `EndPanel`, with texts `EndTitle` (the outcome), `EndHealth` (health left), `EndDestroyed` (UFOs destroyed) and a `Button` named `PlayAgainButton` whose label says "Play again".
- At once: a change shows by the next frame at the latest (a tower placed, money earned, health lost, a new wave).
- The start panel is active exactly while the battle waits for its start; the end screen exactly once it is won or lost. Hidden means inactive, not just see-through.
- While the start panel shows, the character walks and towers can be placed as before; neither starts the waves.
- Start (`BattleView.StartWaves()`) does what Enter does. Enter still works and is still counted in `input.starts`; Start is not.
- Play again (`BattleView.PlayAgain()`) calls `Battle.Restart()` and shows the fresh level. No UFO, tower (`Tower x,y`) or shot is left in the scene, and the `Player` object stands on 6,3. The last refusal is forgotten (`towers.refusal` is `none`), the start panel is back and the end screen gone. It is counted in `BattleView.Restarts`. The pause is left as it is. No key does Play again: Enter after the end still does nothing, as `Specs/waves.md` says.
- A mouse click and a tap each press a button once. The scene's EventSystem must read both.
- Layout, checked on 1280×720, 1920×1080, 1024×768, 720×1280, 1080×2340 and 2340×1080:
  - "The middle" is the box from a quarter to three quarters of the screen's width and of its height. The letters of the three HUD texts, and the whole start panel, stay out of it. The HUD texts don't overlap one another or the start panel.
  - Everything listed above lies wholly on the screen, with all its letters drawn (none cut off).
  - Letters (measured as drawn) are at least 2.5% of the screen's shorter side tall and at least 14 pixels. The end title is at least 6%.
  - Each button is at least 8% of the shorter side tall and 20% of it wide.
- New keys of `unity command game state` (outside Play mode texts are `none`, numbers 0):
  - `hud.health`, `hud.money`, `hud.wave`, `hud.end.title`, `hud.end.health`, `hud.end.destroyed`: the text shown, or `none` while that object is hidden.
  - `hud.start.shown`, `hud.end.shown`: 1 while the panel is active.
  - `restarts`: how often Play again brought back a fresh level since the level was loaded.
  - `screen.width`, `screen.height`: the Game view's size in pixels.

## Out of scope

- Placing towers as a player (a build menu, a tap on a cell): towers are still placed by command. The instructions don't promise it.
- A touch joystick: on a phone the character can't walk yet. Only the buttons need no keyboard.
- A keyboard shortcut for Play again; a gamepad for the buttons.
- A countdown to the next wave, wave or kill pop-ups, health bars over UFOs, a pause button, a main menu, a next level, scores or stars.
- Sounds, animations or effects on the panels.
- Keeping anything (money, towers) from one game to the next.
- The config panel: only the HUD's habit of reading every number from the battle is made now.

## Done when

- The tests in `Core/Tests/HudTextTests.cs` and `Core/Tests/PlayAgainTests.cs` pass, in `dotnet test` and in Unity's Edit mode.
- The tests in `Assets/Game/Tests/PlayMode/Hud/HudPlayTests.cs` pass.
- All earlier tests still pass: every other file in `Core/Tests/`, `Assets/Game/Tests/EditMode/EnemyWalkSceneTests.cs`, `Assets/Game/Tests/EditMode/MainLevelSceneTests.cs`, `Assets/Game/Tests/EditMode/MoveSceneTests.cs`, `Assets/Game/Tests/PlayMode/MainLevelPlayTests.cs`, and the tests in `Assets/Game/Tests/PlayMode/EnemyWalk/`, `Money/`, `Move/`, `PauseKey/`, `Tower/` and `Waves/`.
- The play checks in `PlayChecks/hud.json` pass, and those in `PlayChecks/enemy-walk.json`, `money.json`, `move.json`, `pause-key.json`, `tower.json` and `waves.json` still do.
- The Unity Console shows no errors.

## Play checks

- **The HUD shows at once, and a click on Start starts the waves**: walk right with D and see the HUD and the start panel; place a tower and see the money drop to 30 at once; click Start and see wave 1 begin and the panel go.
- **On a phone held upright the HUD stays readable, and Enter still starts**: make the view 720×1280 and see the HUD and panel fit; press Enter and see the panel go; set the view back to 1280×720.
- **A loss shows the loss screen, and Play again brings back a fresh level**: place a tower out of reach, press Enter, wait about 45 s for "You lost" with 0 health and 0 UFOs destroyed, click Play again and see full health, 50 money, no tower and the start panel back, then click Start.
- **A win shows the win screen, and Play again brings back a fresh level**: place towers on 10,11 and 11,11, click Start, wait about 50 s until wave 3 comes and see "Wave 3 of 3", wait about 30 s more for "You won" with "Health left: 7 of 10" and "UFOs destroyed: 22", and click Play again.

## Only the owner can judge

- Whether the HUD, panel and end screen look good and read well over the level: font, colours, backgrounds, outlines, where exactly they sit.
- Whether the wording reads well: "Health 7/10", "Money 50", "Wave 0 of 3", "You won", "You lost", "Health left: 7 of 10", "UFOs destroyed: 22", and the instructions.
- Whether the sizes feel right on a real phone. The tests ask only for minimums (letters 2.5% of the shorter side, buttons 8% tall).
- Whether the end screen, which may cover the middle, still lets the stopped level show enough behind it.

## Open questions

- **What does the wave read before the start?** The draft says "Wave 0 of 3", which is what the rules hold (`Battle.Wave` is 0). "Wave 1 of 3" or "3 waves" are other choices.
- **Does Play again use the numbers of the old game or the config panel's newest ones?** The draft keeps the old game's numbers. Once the config panel exists, it may want Play again to take the new ones.
- **Should Play again have a key?** The draft gives it none, so Enter after the end still does nothing, as the waves spec says.
- **Does the end screen count all UFOs that left the lane, or only the ones towers destroyed?** The draft counts only those destroyed by towers.
- **Should the start panel's text mention towers?** The draft leaves them out, since the player can't build them yet.
- **Play again while paused** leaves the game paused. The draft doesn't unpause it.
