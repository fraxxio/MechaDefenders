# A tower that shoots

## What the player gets

Towers can stand beside the lane. For now a game command places them, for free, on any free cell; a refused placement says why and is counted. A tower reaches enemies up to 3 steps away. Once a second it hits the enemy in reach that is closest to the goal, for 1 damage, at once. UFOs now have 3 health and disappear at 0, so they no longer all reach the goal: with towers in the right places, the level can be won. The tower's turret turns to its target, and each shot shows for a moment.

## Rules

The numbers (Core, `BattleSettings` in `Core/Runtime/BattleSettings.cs`):
- Four new numbers join the others in `BattleSettings`, so a later config panel can change and save them: how many steps a tower reaches (`TowerRange`, default 3), the seconds between two shots of one tower (`TowerFireInterval`, default 1), the health one shot takes (`TowerDamage`, default 1) and the health every enemy comes with (`EnemyHealth`, default 3). The defaults are also `BattleSettings.DefaultTowerRange`, `DefaultTowerFireInterval`, `DefaultTowerDamage` and `DefaultEnemyHealth`.
- As before, the rules never use these numbers directly: a battle is given them when it is made and keeps a copy (`Battle.TowerRange`, `TowerFireInterval`, `TowerDamage`, `EnemyHealth`). Changing the settings afterwards changes only battles made afterwards.
- A battle refuses, with `ArgumentOutOfRangeException`, a range below 0, a fire interval of 0 or less or that isn't finite, a damage below 1 and an enemy health below 1. A range of 0 is allowed: such a tower reaches only its own cell, where no enemy walks, so it never shoots.

Placing towers (Core, `Battle` in `Core/Runtime/Battle.cs`, `Tower` and `TowerPlacement` in `Core/Runtime/Tower.cs`):
- To know the level's edges, a battle is now made from the level: `Battle.ForLevel(level, settings)` (no level: `ArgumentNullException`; it also refuses what `new Battle(lane, settings)` refuses). `Battle.Level` is that level. A battle made from a lane alone, as before, has no level (`Level` is null) and refuses every tower as outside it.
- `Battle.PlaceTower(cell)` puts a tower on the cell, for free, and returns `Placed`. Or it places nothing and returns why: `OutsideLevel` (beyond the level's edges), `OnLane` (any lane cell, the spawn and the goal included), `OnTower` (a tower stands there already), or `BattleOver` (the battle is won or lost).
- `Battle.Towers` lists the towers in the order they were placed; `Tower.Cell` is where one stands. `Battle.TowersRefused` counts every refused placement.
- A tower may stand next to another tower or next to the lane. Placing one starts nothing, and it can be done before Enter, during a wave or in a break.

Where an enemy is (Core, `Enemy` in `Core/Runtime/Enemy.cs`):
- `Enemy.Cell` is the lane cell the enemy is crossing. Exactly on the edge between two cells, it is in the one it enters. Round a corner it is in the corner cell for the whole quarter circle.

Shooting (Core, `Battle` and `Tower`):
- Every enemy comes with `EnemyHealth` (3) health (`Enemy.Health`), whether sent by hand or in a wave.
- A tower reaches an enemy whose cell is at most `TowerRange` (3) steps from the tower's cell, counted with `Cell.DistanceTo`: 3 steps is in reach, 4 is not.
- Of the enemies in reach, the tower aims at the one closest to the goal along the lane: the one that has walked the furthest, not the one nearest the tower or nearest the goal across the grid. That one is `Tower.Target`, null when no enemy is in reach. It changes the moment the target leaves reach or another enemy is closer to the goal, also while the tower waits to fire.
- A tower fires the moment it has a target and is ready. A shot hits at once: the target loses `TowerDamage` (1) health. Then the tower waits `TowerFireInterval` (1) seconds before it can fire again. A new tower is ready at once.
- A tower with no target stays ready but saves no shots: after a long wait it fires once when an enemy comes in reach, then once a second. The wait after a shot runs on while no enemy is in reach.
- `Tower.Shots` counts a tower's shots; `Tower.LastHit` is the enemy its last shot hit, kept after that enemy is destroyed.
- At 0 health an enemy is destroyed at once: it leaves `Battle.Enemies`, never reaches the goal, costs no health, and is counted in `Battle.EnemiesDestroyed`. Health never goes below 0.
- Towers fire one after another in the order they were placed. A tower whose target was destroyed a moment before by another tower aims at the next enemy in reach, or holds its shot if there is none: no shot is wasted.
- An enemy that has reached the goal is gone, and can't be shot.
- A destroyed enemy counts as gone for its wave (Specs/waves.md): when every enemy of a wave has come and the lane is empty, the break starts; when the last wave is gone with health left, the battle is won.
- Towers also shoot enemies sent by hand before Enter. Once the battle is won or lost, towers stop shooting, as everything else stops.
- As before, one big step of time ends where many small steps of the same total end, towers and shots included.

In the running game:
- `BattleView` (`Assets/Game/Runtime/BattleView.cs`) makes its battle with `Battle.ForLevel(Level.Main, …)` and `BattleView.PlaceTower(cell)` places a tower and shows it. It reports `Towers`, `TowersRefused`, `LastRefusal`, `Shots` (all towers together) and `EnemiesDestroyed`.
- A tower is shown as an object at the scene's root named `Tower x,y` (such as `Tower 4,4`), standing on its cell (`LevelView.ToWorld`), with a Kenney tower model and a part named `Turret` (the Kenney `weapon-turret`) whose forward (+Z) points at its target, turning to it quickly (within a fraction of a second). With no target it stays where it last pointed.
- Each shot shows as an object named `Shot`, such as a short bright streak or flash from the turret to the enemy it hit, for a moment (well under half a second), then disappears. A destroyed UFO disappears at once.
- Shooting runs on game time, so a pause (P) also holds the towers' fire.
- A new command `unity command game place_tower --x 4 --y 4` places a tower, Play mode only. When the tower stands, it reports it. When the placement is refused, it still succeeds, reports `placed=false` and the reason, and warns why in words (for example "3,3 is on the lane"). The refusal is also counted in the game state.
- New keys of `unity command game state` (0, or `none`, outside Play mode):
  - `towers`: how many towers stand.
  - `towers.refused`: how many placements were refused since the level started.
  - `towers.refusal`: why the last one was refused (`OutsideLevel`, `OnLane`, `OnTower` or `BattleOver`); `none` before the first refusal.
  - `shots`: how many shots all towers together have fired.
  - `enemies.destroyed`: how many enemies towers have destroyed.
- `enemies` no longer counts destroyed enemies. Loading the level again starts it without towers.

## Out of scope

- Placing towers as a player: with the character, a key, a click or a build menu. Only the command places them for now.
- Money or any cost; selling, moving or upgrading towers; other kinds of tower.
- Towers blocking the player or the enemies; checking scenery on a cell (there is none yet besides the lane).
- Health bars or numbers over UFOs, a range ring, a highlight of free cells, a message on screen for a refusal.
- Projectiles that fly and can miss: a hit is instant, the shot is only shown.
- Sounds, explosions or other effects beyond the shot.
- The config panel and saving the numbers: only the place that holds them is made now. The running game uses the defaults.

## Done when

- The tests in `Core/Tests/TowerTests.cs` and `Core/Tests/TowerSettingsTests.cs` pass, in `dotnet test` and in Unity's Edit mode.
- The tests in `Assets/Game/Tests/PlayMode/Tower/TowerPlayTests.cs` pass.
- All earlier tests still pass: `Core/Tests/BattleSettingsTests.cs`, `Core/Tests/CellDistanceTests.cs`, `Core/Tests/EnemyWalkTests.cs`, `Core/Tests/GoalHealthTests.cs`, `Core/Tests/LaneDistanceTests.cs`, `Core/Tests/LaneTests.cs`, `Core/Tests/PauseSwitchTests.cs`, `Core/Tests/WaveSettingsTests.cs`, `Core/Tests/WavesTests.cs`, `Assets/Game/Tests/EditMode/EnemyWalkSceneTests.cs`, `Assets/Game/Tests/EditMode/MainLevelSceneTests.cs`, `Assets/Game/Tests/PlayMode/MainLevelPlayTests.cs`, `Assets/Game/Tests/PlayMode/EnemyWalk/EnemyWalkPlayTests.cs`, `Assets/Game/Tests/PlayMode/PauseKey/PauseKeyPlayTests.cs`, `Assets/Game/Tests/PlayMode/Waves/WavesPlayTests.cs`.
- The play checks in `PlayChecks/tower.json` pass, and those in `PlayChecks/enemy-walk.json`, `PlayChecks/pause-key.json` and `PlayChecks/waves.json` still do.
- The Unity Console shows no errors.

## Play checks

- **A tower shoots the UFOs that come in reach**: place a tower on 4,4 with the command and see it beside the lane; press Enter and see the first UFO shot at once, the turret aiming at it; wait 3 seconds and see the third hit destroy it, with no health lost at the goal.
- **A tower stands only on a free cell**: try the lane (3,3) and see it refused as on the lane; place one on 4,4; try 4,4 again and see it refused as on a tower; try 20,3 and see it refused as outside the level. Each refusal is counted and the one tower stays.

## Only the owner can judge

- Whether the tower and turret models look right on their cell, at the right size.
- Whether the shot reads as a shot: its look, colour and how long it shows.
- Whether the turret turns smoothly and quickly enough to look like it is aiming.
- Whether one tower of these numbers (3 steps, 1 shot a second, 3 health) feels about right; with one tower on 4,4 most of wave 1 still gets through.

## Open questions

- **When does a tower fire first?** The draft says: the moment an enemy comes in reach, then once a second while it has a target; an idle tower saves no shots.
- **"Closest to the goal" for two enemies in the same spot** (sent by hand at the same moment): the draft hits the one that came first.
- **Can towers be placed after the battle is won or lost?** The draft says no (`BattleOver`), since nothing comes after the end.
- **Does a refusal make the command fail?** The draft lets it succeed with `placed=false` and a reason, so a play check can go on, and counts it in the state.
- **Is the goal cell in reach?** The draft says an enemy that reaches the goal is gone at once and can't be shot, even at the same moment.
