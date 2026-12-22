# Pause with P

## What the player gets

Pressing P while the level runs pauses it: game time stands still and the word PAUSED stands in large letters in the middle of the screen. Pressing P again takes the word away and lets the level go on where it stopped. Every level starts unpaused.

## Rules

- The level starts unpaused, also when it is loaded again after being left paused.
- Each press of P flips the level: running → paused, paused → running. One press, one flip: holding P down pauses only once, and letting go of it changes nothing.
- The rule is in Core: `PauseSwitch` (`Core/Runtime/PauseSwitch.cs`). A new switch is not paused (`IsPaused` false); `Press()` flips it; `TimeScale` is 1 while running and 0 while paused.
- While paused, game time stands still: Unity's game clock (`Time.time`) does not move, and no game time passes in a frame (`Time.deltaTime` is 0). Real time and frames go on, so the game still draws and still reads the P key.
- When the level goes on, game time runs again at normal speed from where it stopped. Time spent paused is not made up.
- While paused, an object named `PausedLabel` (`PauseController.LabelName`) is active. It is a uGUI `Text` (the built-in legacy font, so nothing needs importing) whose text is exactly `PAUSED`, fully opaque.
  - Its centre is within 5% of the screen's width and height from the middle of the screen.
  - The drawn letters are at least 10% of the screen's height tall, all six of them are drawn, and the whole word fits on the screen.
- While running, no active object is named `PausedLabel` (it is hidden, not merely see-through).
- `PauseController` (`Assets/Game/Runtime/PauseController.cs`) is the view: it reads the key, holds a `PauseSwitch`, applies its `TimeScale` to the game and shows or hides the label. It must be in the MainLevel scene (outside the `Level` object, which the level builder replaces) or be created with it.
- The key is read through a new `Pause` action in the `Player` map of `Assets/InputSystem_Actions.inputactions`, bound to the keyboard's P key, and read in `GameInput`, like the other keys.
- New keys of `unity command game state`:
  - `paused`: 1 while paused, 0 while running.
  - `time.game`: game time in seconds since Play mode started (stands still while paused), 3 decimals.
  - `time.real`: real time in seconds since Play mode started (always goes on), 3 decimals.
  - Outside Play mode all three are 0.

## Out of scope

- A pause menu, buttons, a dimmed or blurred screen, or any other text than PAUSED.
- Other keys to pause (Escape, a gamepad button), or a mouse click on PAUSED.
- Sound, or muting sound while paused.
- Pausing on its own when the window loses focus.
- Blocking other keys while paused. Nothing moves with them yet; when the player character or towers come, those features decide what they do while paused.
- Unity's own Pause button in the Editor.

## Done when

- The tests in `Core/Tests/PauseSwitchTests.cs` pass, in `dotnet test` and in Unity's Edit mode.
- The tests in `Assets/Game/Tests/PlayMode/PauseKey/PauseKeyPlayTests.cs` pass.
- All earlier tests still pass: `Core/Tests/CellDistanceTests.cs`, `Core/Tests/LaneDistanceTests.cs`, `Core/Tests/LaneTests.cs`, `Assets/Game/Tests/EditMode/MainLevelSceneTests.cs`, `Assets/Game/Tests/PlayMode/MainLevelPlayTests.cs`.
- The play checks in `PlayChecks/pause-key.json` pass.
- The Unity Console shows no errors.

## Play checks

- **P pauses the level**: press P and see PAUSED in the middle; then wait 1.5 s, while real time goes on and game time stays where it is.
- **P again lets the level go on**: press P, then P again and see PAUSED gone; then wait 1.5 s, while game time runs again.

## Only the owner can judge

- Whether PAUSED is easy to read over the level: its colour, font, and whether it needs a shadow or outline. The tests only check where it is, how tall it is, and that it is opaque.
- Whether it is large enough, or too large. The draft only asks for letters at least a tenth of the screen tall.
- Whether a pause feels like a pause, with nothing on screen still moving (today nothing moves anyway).

## Open questions

- **Should other input be blocked while paused?** Moving and Interact are still read now, but nothing acts on them yet. The draft assumes they are not blocked here, and later features decide.
- **What colour should PAUSED be?** The draft assumes white, and leaves the choice to the builder within the rules above.
