# Building towers with the character

## What the player gets

The cell just in front of the character is highlighted, green where a tower can stand and red where it can't. Pressing E, or clicking or tapping the Build button on screen, builds a tower there for its price, which shows on screen. When a tower can't be built, nothing is spent and a short message says why: on the lane, on another tower, outside the level, or not enough money. Building works before the waves start and during them, and stops when the battle is won or lost. A tower built while the game is paused doesn't fire until the game goes on. The start panel says how to build. A number in the `MoveSettings` asset that the game can't use no longer breaks the level: the game names it and uses the default instead.

## Rules

Where the highlight is (Core, `Player.BuildCell` in `Core/Runtime/Player.cs`):
- The character's facing is rounded to the nearest of the four directions: away from the camera (+Y), right, towards the camera, left. Exactly halfway (45°, 135°, 225°, 315°) goes clockwise, so 45° counts as right.
- `Player.BuildCell` is the first cell in that direction from the cell the character's centre is in (`Player.Cell`) that its body doesn't cover (`Player.Covers`). Usually that's the next cell; when the body reaches into the next cell, it's the one after.
- So the build cell is never a cell the character stands on. At the start (6,3, facing away from the camera) it is 6,4.
- It may lie outside the level, such as when the character stands at an edge facing out.

Building (Core, `Battle.BuildTower()` and `Battle.CanPlaceTower(cell)` in `Core/Runtime/Battle.cs`):
- `Battle.BuildTower()` does exactly what `Battle.PlaceTower` does on the build cell: a tower for `TowerCost` (20), or a refusal that spends nothing and counts in `TowersRefused`, with the reasons in the same order as now (`BattleOver`, `OutsideLevel`, `OnLane`, `OnTower`, `OnPlayer`, `NotEnoughMoney`). With exactly the price it builds and leaves 0.
- A battle with no character (made from a lane alone) refuses `BuildTower()` as `OutsideLevel`.
- `Battle.CanPlaceTower(cell)` says what `PlaceTower` would return for that cell now, and changes nothing: no tower, no money, no count.
- Building starts nothing. It works before Enter, during a wave and in a break, and is refused as `BattleOver` once the battle is won or lost.

A tower placed while the game is paused (Core, `Battle.Advance`):
- While paused, the game passes no time to the battle (`Advance(0)`). With no time passing, no tower fires, however it was placed (E, the Build button or the `place_tower` command). It already aims (`Tower.Target`).
- The moment time passes again, a ready tower with a target fires at once, as a new tower does now. Otherwise everything plays on as for a tower placed just before the pause.

The words (Core, `HudText` in `Core/Runtime/HudText.cs`; a missing battle throws `ArgumentNullException`):
- `HudText.Price(battle)`: "Tower 20", from `Battle.TowerCost`.
- `HudText.Refusal(battle, reason)`: `OnLane` "Can't build on the lane"; `OnTower` "A tower already stands there"; `OutsideLevel` "Can't build outside the level"; `NotEnoughMoney` "Not enough money: a tower costs 20, you have 10" (the battle's price and money now); `OnPlayer` "The character stands there"; `BattleOver` "The battle is over"; `Placed` "" (nothing).

Numbers the game can't use (Core, `PlayerSettings.Usable(out problems)` in `Core/Runtime/PlayerSettings.cs`; `MoveSettings` in `Assets/Game/Runtime/MoveSettings.cs`):
- `PlayerSettings.Usable` returns a copy in which each number a battle would refuse (`Specs/move.md`: speed or turn speed 0 or less, a speed-up or slow-down time below 0, any of them not a finite number, a radius of 0 or less, of half a cell or more, or not a number) is replaced by its default. The other numbers are kept, edges included (times of 0, a radius of 0.49). `problems` has one line for each number replaced, naming it (such as "Radius"), the value given and the value used. The settings given stay as they were.
- The camera numbers in `MoveSettings` are usable when: `CameraPitch` is above 0 and at most 90 degrees; `CameraDistance` is above 0 and finite; `CameraFollowTime` is 0 or more and finite. An unusable one is replaced by its default (55, 17, 0.2). `MoveSettings.CameraPitch`, `CameraDistance` and `CameraFollowTime` return the number used.
- `MoveSettings.Problems()` lists one line for each unusable number of the asset, named as the Inspector names it (such as "Camera Pitch", "Speed Up Time") with the value used instead; empty when all are usable. `MoveSettings.ToPlayerSettings()` gives the usable numbers. The fields keep their names, so the asset keeps its values.
- When the level starts with an unusable number, the game writes one warning per problem to the Console (a warning, not an error) and goes on with the defaults. The builder may also make the Inspector refuse such numbers, but a number that gets in another way (a hand-edited file, a later config panel) must still be handled as above.
- The numbers stay together by kind for the config panel to come: the price stays in `BattleSettings` (`TowerCost`), the movement and camera numbers in `MoveSettings`. The one new number, how long a message shows (`MessageSeconds`, 2 seconds), joins the HUD's numbers in `HudView`.

In the running game (`BuildView` in `Assets/Game/Runtime/BuildView.cs`, which must be in MainLevel outside the `Level` object or be made with it, with `BattleView` and `HudView`):
- The highlight is an object named `BuildHighlight` (`BuildView.HighlightName`), flat on the ground on the build cell (`LevelView.ToWorld`), about one cell across, drawn with a material whose main colour (`Material.color`) is green where `CanPlaceTower` says `Placed` and red otherwise (on the lane, on a tower, outside the level, too dear). It follows the character and the money by the next frame. It shows while the battle waits or runs, also while paused, and is hidden (inactive) once won or lost.
- E builds through the `Interact` action read by `GameInput` (each press of `Interact` once), never by reading a key. Anything bound to `Interact` builds, such as a gamepad's north button.
- The Build button: a uGUI `Button` named `BuildButton` (`BuildView.ButtonName`), whose label says "Build". A mouse click or a tap builds once, as E does. It never stays selected, so Enter, Space or a gamepad's submit after a click press nothing (Enter still starts the waves). It shows while the battle waits or runs, and is hidden once won or lost.
- The price: an active uGUI `Text` named `BuildPrice` (`BuildView.PriceName`) shows `HudText.Price`, the whole time the Build button shows.
- The message: an active uGUI `Text` named `BuildMessage` (`BuildView.MessageName`) shows `HudText.Refusal` for a refused build, for 2 seconds of real time (so it also goes while paused), then hides. A new refusal replaces it and starts the 2 seconds again; a tower built hides it.
- Once the battle is won or lost, E and the Build button do nothing: no tower, no refusal counted, no message.
- Layout, on the same six screens as `Specs/hud.md` (1280×720, 1920×1080, 1024×768, 720×1280, 1080×2340, 2340×1080): the Build button, the price and the message lie wholly on the screen, stay out of the middle (a quarter to three quarters of width and height), and don't overlap the HUD texts, the start panel, or each other (the price may sit on the button). Letters are opaque, all drawn, at least 2.5% of the shorter side tall and 14 pixels; the button at least 8% of the shorter side tall and 20% wide. Leave the bottom left free for a touch joystick later.
- The start panel's text says how to build, naming the E key and the word "build", such as "Keep the UFOs from the goal. Walk with WASD. Build a tower in front of you with E or the Build button. Press Start or Enter to send the first wave."
- New keys of `unity command game state` (outside Play mode `none` or 0):
  - `build.cell`: the cell the highlight is on, such as `6,4`, or `none` while it is hidden.
  - `build.ok`: 1 while the highlight shows green, else 0.
  - `build.button.shown`: 1 while the Build button is active.
  - `build.price`: the price shown, such as `Tower 20`, or `none`.
  - `build.message`: the message shown, or `none`.
- A refusal of E or the Build button also sets `towers.refusal` and counts in `towers.refused`, as other refusals do.

## Out of scope

- A touch joystick: a phone still can't walk the character. The Build button is ready for it.
- Choosing a cell with the mouse or a tap on the level, a build menu, kinds of tower, selling, moving or upgrading.
- Changing the place_tower command, or showing a message for it on screen.
- A range ring, a preview of the tower model on the highlight, sounds or effects.
- The config panel itself.

## Done when

- The tests in `Core/Tests/BuildTowerTests.cs` and `Core/Tests/UsableSettingsTests.cs` pass, in `dotnet test` and in Unity's Edit mode.
- The tests in `Assets/Game/Tests/EditMode/BuildTowerSceneTests.cs` and `Assets/Game/Tests/PlayMode/BuildTower/BuildTowerPlayTests.cs` pass.
- All earlier tests still pass: every other file in `Core/Tests/`, `Assets/Game/Tests/EditMode/` and `Assets/Game/Tests/PlayMode/`.
- The play checks in `PlayChecks/build-tower.json` pass, and those in `PlayChecks/enemy-walk.json`, `hud.json`, `money.json`, `move.json`, `pause-key.json`, `tower.json` and `waves.json` still do.
- The Unity Console shows no errors.

## Play checks

- **E builds a tower on the highlighted cell for its price**: press E and see a tower on 6,4, the money drop from 50 to 30 and the highlight turn red; press E again and see it refused with "A tower already stands there".
- **A refusal says why: the lane, the edge**: walk one cell up with W and see the highlight red on the lane; press E and see "Can't build on the lane", gone after 3 seconds; walk to the near edge with S and press E for "Can't build outside the level".
- **The Build button builds, and Enter doesn't press it again**: click Build and see a tower; press Enter and see the waves start with still one tower and no refusal.
- **A tower built while paused waits for the game to go on**: press Enter, let the first UFO come near 6,4, press P, press E and see a tower stand with no shot and no game time passing; press P again and see it fire.

## Only the owner can judge

- Whether the highlight reads at a glance: its green and red, its size and whether it shows well on the tiles and the lane.
- Whether the Build button, the price and the message sit well on each screen, and whether 2 seconds is long enough to read the message.
- Whether the messages and the start panel's new sentence read well.
- Whether picking the cell in front by the nearest of four directions feels right when walking diagonally.

## Open questions

- **Four directions or eight?** The draft rounds the facing to the nearest of four, so a tower is never built diagonally; halfway goes clockwise.
- **What happens after the end?** The draft makes E and the Build button do nothing then, with no message and no count, and hides the highlight and the button.
- **Where does the message duration live?** The draft puts `MessageSeconds` (2 s) with the HUD's other numbers in `HudView`, not in `MoveSettings`, which holds movement and camera numbers.
- **Inspector or game?** For unusable `MoveSettings` numbers the draft makes the game name them in Console warnings and use the defaults; the Inspector may also refuse them, but the tests don't require it.
- **Can the camera look straight down?** The draft accepts a pitch of exactly 90 degrees.
