# Enemies walk the lane

## What the player gets

A UFO can be sent down the lane. It appears on the spawn, glides along the middle of the lane at 2 cells per second, curves round each corner instead of stopping to turn, and disappears when it reaches the goal. The goal starts with 10 health and loses 1 for each UFO that gets there. For now a UFO comes only when the studio sends one with a game command, and the goal's health shows only in the game state: there is no health bar on screen yet.

## Rules

Walking (Core, `Enemy` in `Core/Runtime/Enemy.cs`):
- A new enemy stands on the centre of the spawn, facing along the lane's first leg. Positions are in cells: the centre of cell x,y is at x,y (`Enemy.X`, `Enemy.Y`).
- It walks along its path at 2 cells per second (`Enemy.Speed`) of game time, when told how many seconds have passed (`Enemy.Advance(seconds)`). Time 0 moves it nowhere.
- The path runs along the centres of the lane cells. In each corner cell it follows a quarter circle of radius half a cell, from the middle of the edge it enters by to the middle of the edge it leaves by, around the corner of the cell on the inside of the turn. So it never stands on a corner cell's centre and never turns on the spot. The spawn and the goal are never corners.
- Two corners side by side (a U-turn) join directly, with no straight part between them.
- The path's length (`Enemy.PathLength`) is (lane cells − 1) − corners × (1 − π/4), about 0.215 shorter per corner. On the main level: 34 cells and 7 corners, so about 31.50 cells, which takes about 15.75 seconds.
- How far it has walked is `Enemy.Walked`: 0 on the spawn, the path's length on the goal.
- Its heading (`Enemy.Heading`) is the way it faces, in degrees clockwise from up: up 0, right 90, down 180, left 270, always from 0 up to but not including 360. On a straight it is the direction of travel. Through a corner it turns steadily with the curve, the short way (from up to left it passes 315, not 90 and 180): halfway round a corner it is halfway between the two directions.
- It stops on the goal's centre and goes no further (`Enemy.ReachedGoal` becomes true). It faces along the last leg there.
- Many small steps of time end where one big step of the same total ends.
- Negative time is refused with `ArgumentOutOfRangeException` and changes nothing.

Enemies and the goal (Core, `Battle` in `Core/Runtime/Battle.cs`):
- A battle is made for one lane (`new Battle(lane)`; no lane is refused with `ArgumentNullException`). It starts with the goal at 10 health (`Battle.StartingGoalHealth`, `Battle.GoalHealth`), no enemies (`Battle.Enemies`) and none arrived (`Battle.EnemiesArrived`).
- No enemy comes unless one is sent. `Battle.SendEnemy()` puts one new enemy on the spawn, adds it to the end of `Enemies` and returns it. Each call sends exactly one; enemies already on the lane walk on.
- `Battle.Advance(seconds)` lets that much game time pass for every enemy. Enemies walk independently: they don't block, push or wait for each other, and two sent at the same moment overlap all the way.
- An enemy that reaches the goal leaves `Enemies` in that same step, adds 1 to `EnemiesArrived` and takes 1 from `GoalHealth`, once.
- The goal's health never goes below 0. At 0, enemies still disappear at the goal and are still counted as arrived; nothing else happens.
- Negative time is refused with `ArgumentOutOfRangeException` and changes nothing.

In the running game:
- `BattleView` (`Assets/Game/Runtime/BattleView.cs`) holds a `Battle` on the main level's lane and passes it `Time.deltaTime` every frame, so enemies stand still while the level is paused (P) and walk on afterwards. There is exactly one, in the MainLevel scene, outside the `Level` object (the level builder replaces everything below that).
- `BattleView.SendEnemy()` sends one enemy. Its members `GoalHealth`, `EnemiesOnLane`, `EnemiesArrived` and `LeadWalked` report the battle.
- Each enemy on the lane is shown by one active object named `Enemy` (`BattleView.EnemyName`), not below the `Level` object, showing the UFO model `enemy-ufo-a` from the Kenney kit (the project's `Assets/Prefabs/enemy-ufo-a.prefab`). It appears in the frame after the enemy is sent, and disappears when the enemy reaches the goal.
- What it draws is centred on the enemy's position (one cell is one unit, `LevelView.ToWorld`), no lower than the top of the ground tiles and no higher than 2 units, and between 0.3 and 1 unit across, so it fits in one cell.
- It turns with the heading: heading 0 faces world +Z, 90 faces world +X.
- New command `unity command game send_enemy`: sends one enemy, in Play mode only. Outside Play mode, or when the scene has no `BattleView`, it fails and sends nothing. Before reporting success it checks that the new enemy is there.
- New keys of `unity command game state`:
  - `goal.health`: the goal's health, 10 at the start.
  - `enemies`: how many enemies are on the lane.
  - `enemies.arrived`: how many have reached the goal since the level started.
  - `enemies.lead`: how far, in cells along the path, the enemy nearest the goal has walked, 3 decimals; 0 when there is none.
  - Outside Play mode all four are 0.
- Loading the level again starts it with 10 health and no enemies.

## Out of scope

- A health bar or any number on screen; the HUD comes later.
- Losing the game, or anything else happening when the health reaches 0.
- Waves, timers or any enemy that comes without the command; a key or button to send one.
- Other UFO models, other enemy kinds, different speeds, enemy health, towers shooting them.
- Enemies blocking or avoiding each other, or the player.
- Effects or sound when an enemy appears or reaches the goal; a hit animation on the goal.
- Bobbing, hovering or tilting of the UFO; only its position and heading are set.

## Done when

- The tests in `Core/Tests/EnemyWalkTests.cs` and `Core/Tests/GoalHealthTests.cs` pass, in `dotnet test` and in Unity's Edit mode.
- The test in `Assets/Game/Tests/EditMode/EnemyWalkSceneTests.cs` passes.
- The tests in `Assets/Game/Tests/PlayMode/EnemyWalk/EnemyWalkPlayTests.cs` pass.
- All earlier tests still pass: `Core/Tests/CellDistanceTests.cs`, `Core/Tests/LaneDistanceTests.cs`, `Core/Tests/LaneTests.cs`, `Core/Tests/PauseSwitchTests.cs`, `Assets/Game/Tests/EditMode/MainLevelSceneTests.cs`, `Assets/Game/Tests/PlayMode/MainLevelPlayTests.cs`, `Assets/Game/Tests/PlayMode/PauseKey/PauseKeyPlayTests.cs`.
- The play checks in `PlayChecks/enemy-walk.json` pass, and those in `PlayChecks/pause-key.json` still do.
- The Unity Console shows no errors.

## Play checks

- **An enemy walks the lane to the goal**: send one enemy and see a UFO on the spawn, see it round the first corner two seconds later, then wait until it disappears at the goal and the goal's health is 9.
- **Each send adds one more enemy**: send one, wait a second, send another, and see two UFOs on the lane.
- **An enemy stands still while paused**: send one, pause with P and see it stay put, then press P again and see it walk on.

## Only the owner can judge

- Whether the UFO looks right: its size in the cell, its height above the lane, and which side of the model faces forward.
- Whether the corners look smooth enough, and whether 2 cells per second feels right.
- Whether a UFO just vanishing at the goal is acceptable for now.

## Open questions

- **What does "turn smoothly" mean?** The draft assumes the UFO curves through each corner on a quarter circle (cutting it, like the rounded corner tiles), turning with the curve. The other reading is that it walks to the corner's centre and only rotates smoothly there, which would make the trip about 1.5 cells longer and the UFO pause at each corner.
- **Which UFO?** The kit has four (a to d). The draft uses `enemy-ufo-a`, the one the project already has a prefab for.
- **What happens at 0 health?** The draft assumes nothing yet: enemies keep disappearing at the goal and the health stays at 0. Losing the level is left for a later feature.
- **Can the command send another enemy while one is walking?** The draft assumes yes: each command adds one more, and they walk at the same time.
