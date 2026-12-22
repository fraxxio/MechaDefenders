# Walking the character

## What the player gets

A character (a plain capsule for now) stands on 6,3, near the spawn. W, A, S and D walk it away from the camera, left, towards the camera and right, at 4 cells a second in every direction, diagonals included. It gets going and stops within a tenth of a second, and turns quickly to face the way it walks. It can walk anywhere on the level, over the lane and through UFOs, but not off the edge. Towers block it, and it slides along them instead of stopping dead. No tower can be placed where it stands; that is refused, with its own reason, and costs nothing. The camera looks down at a fixed angle, never turns, and follows the character smoothly. Pausing stops the character too. All the numbers of the movement and the camera are in one asset that can be changed in the Inspector.

## Rules

The numbers (Core, `PlayerSettings` in `Core/Runtime/PlayerSettings.cs`):
- Top speed `Speed`, default 4 cells a second; time from standing to top speed `SpeedUpTime`, default 0.1 s; time from top speed to standing `SlowDownTime`, default 0.1 s; turning speed `TurnSpeed`, default 720 degrees a second; the radius of the character's round body `Radius`, default 0.3 cells. The defaults are also `PlayerSettings.DefaultSpeed`, `DefaultSpeedUpTime`, `DefaultSlowDownTime`, `DefaultTurnSpeed` and `DefaultRadius`.
- `Battle.ForLevel(level, settings, playerSettings)` makes a battle whose character moves by these numbers, and keeps a copy (`Player.TopSpeed`, `SpeedUpTime`, `SlowDownTime`, `TurnSpeed`, `Radius`): changing the settings afterwards changes only battles made afterwards. `Battle.ForLevel(level, settings)` uses the defaults.
- That battle refuses null player settings with `ArgumentNullException`, and with `ArgumentOutOfRangeException`: a speed or turning speed of 0 or less, a speed-up or slow-down time below 0, any of these not a finite number, and a radius of 0 or less, of half a cell or more, or not a number. A speed-up or slow-down time of 0 is allowed: then it is at top speed, or standing, at once.

Where it starts (Core, `Level` in `Core/Runtime/Level.cs`):
- `Level.PlayerStart` is the cell the character starts on. `Level.Main` starts it on 6,3.
- `new Level(width, height, lane, start)` gives a level its start; a start outside the level throws `ArgumentException`. A level made without a start, as before, puts the character on the lane's spawn.

The character (Core, `Player` in `Core/Runtime/Player.cs`, `Battle.Player`):
- A battle made from a level has a character from the start, standing still on the centre of the level's start cell, facing away from the camera. A battle made from a lane alone has none (`Battle.Player` is null).
- Positions are in cells: `Player.X` and `Player.Y` are the centre of its body; cell x,y has its centre at x,y and reaches half a cell each way. `Player.Cell` is the cell the centre is in. Y grows away from the camera, as in the rest of Core.
- `Player.Advance(moveX, moveY, seconds)` lets game time pass while the player asks to move in that direction (in level terms, +X right, +Y away from the camera). A direction longer than 1 counts as 1, so diagonals are no faster; a shorter one, such as a half-pushed stick, asks for that part of the top speed. No direction asks it to stand. Negative time throws `ArgumentOutOfRangeException` and changes nothing; no time changes nothing.
- Speeding up and slowing down: its velocity moves straight towards the velocity asked for, by at most `Speed / SpeedUpTime` (40 cells/s² by default) each second while a direction is held, and `Speed / SlowDownTime` while none is. So from standing it is at top speed after 0.1 s, and 0.1 s after letting go it stands; holding a direction for T seconds (T at least 0.1) and letting go carries it 4 T cells. `Player.Speed` is how fast it really moves now; never above top speed.
- Turning: `Player.Facing` is in degrees, from 0 to under 360, clockwise from away-from-the-camera: 0 is +Y, 90 is +X (right), 180 towards the camera, 270 left. It starts at 0. While a direction is held it turns towards that direction, the shorter way round, at `TurnSpeed`; exactly behind it, it turns clockwise. It faces the way it is asked to walk, also while it slides along a tower or pushes against one. With no direction held it keeps its facing.
- It walks over every cell of the level: free cells, the lane, the spawn and the goal. UFOs don't block it and it doesn't block them.
- The level's edges: its whole body stays on the level, so its centre stays at least `Radius` inside the outer edges (from -0.2 to 14.2 across and -0.2 to 15.2 along on the main level).
- Towers: each tower blocks its whole cell square. The body never overlaps a tower's square. Pushing straight at a tower or an edge, it stops against it and doesn't move (`Speed` 0). Pushing at it at a slant, it slides along it at the part of the asked velocity along that side (pushed up-and-right against a tower's side, 2.83 cells a second), rounds a tower's corners, and doesn't catch where two towers meet.
- It walks on after the battle is won or lost; nothing in the battle stops it.
- As with the rest of Core, one big step of time ends where many small steps of the same total, with the same direction, end (within 0.01 cells).

Placing towers (Core, `Battle.PlaceTower`, `TowerPlacement` in `Core/Runtime/Tower.cs`):
- `Player.Covers(cell)` is true when its round body overlaps the cell's square by more than touching. At the start it covers only 6,3; on the edge between two cells it covers both; near a corner it can cover a diagonal cell too.
- A tower on a cell the character covers is refused with the new reason `OnPlayer`. Like every refusal, it places nothing, costs nothing and is counted in `TowersRefused`.
- The reasons go in this order: `BattleOver`, `OutsideLevel`, `OnLane`, `OnTower`, `OnPlayer`, `NotEnoughMoney`. So the character standing on the lane gives `OnLane`, and a player without money gets `OnPlayer` on the character's cell.

In the running game:
- The asset: `MoveSettings` (`Assets/Game/Runtime/MoveSettings.cs`) is a ScriptableObject saved as an asset under `Assets/`. It holds every number of the movement (speed 4, speed-up and slow-down times, turning speed, radius) and of the camera: `CameraPitch` (degrees it looks down, default 55), `CameraDistance` (cells from the camera to the point it looks at, default 17) and `CameraFollowTime` (about how many seconds it takes to catch up, default 0.2). `MoveSettings.ToPlayerSettings()` gives the movement numbers to Core. Changing it in the Inspector changes the game the next time the level starts.
- `PlayerView` (`Assets/Game/Runtime/PlayerView.cs`) is in MainLevel, outside the `Level` object, with that asset in `Settings`. `BattleView` makes its battle with the character's numbers from the same asset. Each frame the view passes the `Move` direction read by `GameInput` to the character, turned so that up on the stick or W is away from the camera, with `Time.deltaTime`. It never reads keys itself, so any device bound to `Move` (the gamepad stick now, a touch joystick later) walks the character. W, A, S and D are already bound to `Move`.
- The character shows as an active object named `Player` (`PlayerView.ObjectName`): a capsule about as wide as its body and about a cell tall, standing on the ground tiles, with something on its front (such as a visor) that shows which way it faces. Its position is the character's (x, ground, y); its forward (+Z) points the way it faces. Movement, blocking and edges come from Core only, not from Unity physics.
- Pausing (P) stops game time, so the character neither walks nor turns, and the camera holds still. Letting the game go on lets it walk again.
- `FollowCamera` (`Assets/Game/Runtime/FollowCamera.cs`) is on the Main Camera, with the same asset in `Settings`. The camera looks down at `CameraPitch` degrees, along the level (+Z, as now), never turns and never tilts. It looks at a point on the ground (world height 0) under the character, from `CameraDistance` away. When the level starts it already looks at the character; then it follows smoothly, catching up in about `CameraFollowTime` (so a walking character is a little ahead of the middle of the view). With the defaults the spawn and the goal stay on screen at the start, as an earlier test asks.
- New keys of `unity command game state` (0 outside Play mode), 3 decimals: `player.x` and `player.y` (where the character is, in cells), `player.facing` (degrees, 0 to under 360), `player.speed` (cells a second), `camera.focus.x` and `camera.focus.y` (the point on the ground in the middle of the camera's view, in cells). A tower refused for the character sets `towers.refusal` to `OnPlayer`.
- `unity command game place_tower` reports an `OnPlayer` refusal like the others, and warns in words, such as "No tower placed: the character stands on 6,3."

## Out of scope

- A model, animation or sound for the character: it stays a capsule.
- A touchscreen joystick, gamepad tuning or other key bindings (only what `Move` already has).
- Running, jumping, dashing, or any action of the character other than walking: it doesn't build towers yet.
- Enemies hurting, blocking or noticing the character.
- Turning, zooming or tilting the camera by the player; the camera staying inside the level's edges.
- Scenery other than towers blocking the character.
- Saving the asset's changes made while playing, or a settings panel in the game.

## Done when

- The tests in `Core/Tests/PlayerTests.cs` and `Core/Tests/PlayerSettingsTests.cs` pass, in `dotnet test` and in Unity's Edit mode.
- The tests in `Assets/Game/Tests/EditMode/MoveSceneTests.cs` and `Assets/Game/Tests/PlayMode/Move/MovePlayTests.cs` pass.
- All earlier tests still pass: `Core/Tests/BattleSettingsTests.cs`, `Core/Tests/CellDistanceTests.cs`, `Core/Tests/EnemyWalkTests.cs`, `Core/Tests/GoalHealthTests.cs`, `Core/Tests/LaneDistanceTests.cs`, `Core/Tests/LaneTests.cs`, `Core/Tests/MoneyTests.cs`, `Core/Tests/PauseSwitchTests.cs`, `Core/Tests/TowerSettingsTests.cs`, `Core/Tests/TowerTests.cs`, `Core/Tests/WaveSettingsTests.cs`, `Core/Tests/WavesTests.cs`, `Assets/Game/Tests/EditMode/EnemyWalkSceneTests.cs`, `Assets/Game/Tests/EditMode/MainLevelSceneTests.cs`, `Assets/Game/Tests/PlayMode/MainLevelPlayTests.cs`, `Assets/Game/Tests/PlayMode/EnemyWalk/EnemyWalkPlayTests.cs`, `Assets/Game/Tests/PlayMode/Money/MoneyPlayTests.cs`, `Assets/Game/Tests/PlayMode/PauseKey/PauseKeyPlayTests.cs`, `Assets/Game/Tests/PlayMode/Tower/TowerPlayTests.cs`, `Assets/Game/Tests/PlayMode/Waves/WavesPlayTests.cs`.
- The play checks in `PlayChecks/move.json` pass, and those in `PlayChecks/enemy-walk.json`, `PlayChecks/money.json`, `PlayChecks/pause-key.json`, `PlayChecks/tower.json` and `PlayChecks/waves.json` still do.
- The Unity Console shows no errors.

## Play checks

- **WASD walks the character and the camera follows**: hold D for a second and see it walk about 4 cells right, facing right, with the camera following; then W, A and S, each walking and turning that way.
- **Pausing stops the character**: walk right with D, press P, hold W for a second and see nothing move; press P again and see W walk it.
- **Towers block the character and can't stand on it**: try a tower on 6,3 under the character and see it refused as `OnPlayer`, with the money still 50; place one on 8,3, hold D and see the character stop against it at 7.2; then walk up and down past the tower's side.

## Only the owner can judge

- Whether getting going and stopping feel quick but not abrupt (0.1 s each by default), and whether 720 degrees a second turns smoothly enough.
- Whether the camera's angle (55°), distance (17 cells) and smoothing (0.2 s) give a good view, and whether its lag feels smooth rather than floaty.
- Whether the capsule's size and its facing mark read well on the level, and whether a radius of 0.3 feels right against towers.
- Whether sliding along a tower at the slanted part of the speed feels right, rather than sliding at full speed.

## Open questions

- **How big is the character's body, and does a tower block its whole cell?** The draft assumes a round body of radius 0.3 and towers that block their whole cell square, so the character can pass between towers two cells apart but not one.
- **Which cells does "standing on" mean for placing a tower?** The draft refuses every cell the body overlaps, not only the cell its centre is in, so a tower never traps it.
- **Should the camera stop at the level's edges?** The draft lets it follow the character to the edge, showing the background beyond.
- **The camera's numbers.** The draft assumes 55° down, 17 cells away (close to today's view, so the spawn and the goal both show at the start) and 0.2 s to catch up.
- **Should the character still walk after the battle is won or lost?** The draft says yes; nothing stops it.
- **Which way does the character face at the start?** The draft says away from the camera.
