# Waves, win and lose

## What the player gets

The level now waits, with an empty lane, until the player presses Enter. Then three waves of UFOs come down the lane: 5, then 8, then 12, one a second. When every UFO of a wave is gone, a 5-second break follows and the next wave comes. When the goal's health reaches 0 the level is lost; when the last wave is gone with health left, it is won. Either way everything then stops where it is: no UFO moves or comes any more, and Enter does nothing. There is no start, win or lose screen yet: the outcome shows only in the game state. Since there are no towers yet, the level as it is now is always lost, during wave 2.

## Rules

The numbers (Core, `BattleSettings` in `Core/Runtime/BattleSettings.cs`):
- Three new numbers join the others in `BattleSettings`, so a later config panel can change and save them: the size of each wave (`WaveSizes`, default 5, 8 and 12; as many waves as sizes), the seconds between two enemies of a wave (`SpawnInterval`, default 1) and the seconds of the break after a wave (`WaveBreak`, default 5). The defaults are also `BattleSettings.DefaultWaveSizes`, `DefaultSpawnInterval` and `DefaultWaveBreak`.
- Each new `BattleSettings` has its own list of wave sizes: changing one changes neither another nor the defaults.
- As before, the rules never use these numbers directly: a battle is given them when it is made, keeps a copy (`Battle.WaveSizes`, `WaveCount`, `SpawnInterval`, `WaveBreak`), and changing the settings afterwards (also the list's entries) changes only battles made afterwards.
- A battle refuses wave numbers that make no sense: no list of sizes with `ArgumentNullException`; an empty list, a wave of fewer than 1 enemy, a spawn interval of 0 or less, a break below 0, or a number that isn't finite with `ArgumentOutOfRangeException`. A break of 0 is allowed: the next wave then comes the moment the lane is empty.

Waves (Core, `Battle` in `Core/Runtime/Battle.cs`):
- A new battle waits (`Battle.Phase` is `BattlePhase.Waiting`, `Battle.Wave` is 0). Time passing brings no enemy. Enemies sent by hand (`SendEnemy`, the `game send_enemy` command) still come and walk as before, and start no wave.
- `Battle.StartWaves()` starts wave 1 and returns true; the phase becomes `Running`. Once started, or once the battle is over, it does nothing and returns false.
- A wave's first enemy comes the moment the wave starts; then one more every `SpawnInterval` seconds until the wave has its size. With the defaults the enemies of a wave come at 0, 1, 2, … seconds after its start.
- An enemy that comes partway through a step of time walks the rest of that step. So, as before, one big step ends where many small steps of the same total end, also across new enemies, breaks, waves and the end of the battle.
- A wave is gone when all its enemies have come and the lane is empty. Today the only way to leave the lane is to reach the goal; later, enemies that are destroyed are gone too. An enemy sent by hand that is still on the lane also holds the break back.
- The next wave starts `WaveBreak` seconds (5 by default) after the moment the previous one is gone. Pressing Enter during a break does not cut it short.
- `Battle.Wave` is the number of the wave that started last, from 1; it keeps that number during the break after it.

Winning and losing (Core, `Battle`):
- The battle is lost (`BattlePhase.Lost`) the moment the goal's health reaches 0, whatever is happening: in a wave, in a break, or before the start (enemies sent by hand can do it).
- The battle is won (`BattlePhase.Won`) the moment the last wave is gone with health above 0. If the last enemy takes the last health, the battle is lost, not won.
- From that moment nothing moves and nothing comes: enemies still on the lane stay exactly where they were at that moment (also when the step of time went further), no wave and no enemy comes, `StartWaves()` returns false, and `SendEnemy()` sends nothing and returns null. The health, the count of arrived enemies and the wave number stay as they were.
- Negative time is still refused with `ArgumentOutOfRangeException` and changes nothing.
- This replaces a rule of `Specs/enemy-walk.md`: before, enemies kept coming and arriving at 0 health.
- With the defaults on the main lane (an enemy takes 15.75 s): wave 1 comes 0–4 s after Enter and is gone at 19.75 s, wave 2 starts at 24.75 s, and its fifth enemy arrives at about 44.5 s, taking the health to 0. Three enemies of wave 2 are then left standing on the lane.

In the running game:
- Enter (the keyboard's main Enter key) is read through a new `StartWaves` action in the `Player` map of `Assets/InputSystem_Actions.inputactions`, and counted in `GameInput.StartPresses`: each press counts once, also when it does nothing; holding the key counts once.
- `BattleView` (`Assets/Game/Runtime/BattleView.cs`) calls `StartWaves()` on its battle for each Enter press, and reports `Phase`, `Wave` and `WaveCount`. Enemies of a wave are shown like those sent by hand, and disappear at the goal the same way. After the end they stay shown where they stopped.
- The wave clock runs on game time (`Time.deltaTime`), so a pause (P) also holds back the next enemy and the break.
- `game send_enemy` fails and sends nothing after the battle is won or lost, and `BattleView.SendEnemy()` then shows no new enemy.
- New keys of `unity command game state` (all 0 outside Play mode):
  - `input.starts`: how often Enter was pressed since the level started.
  - `wave`: the wave that started last, 0 before Enter.
  - `waves`: how many waves the level has, 3.
  - `battle.won`: 1 once the level is won, else 0.
  - `battle.lost`: 1 once the level is lost, else 0.
- Loading the level again starts it waiting, at wave 0.

## Out of scope

- Any start, win, lose or wave screen, text or HUD; a countdown to the next wave. The outcome shows only in the game state.
- Restarting after a win or loss (other than loading the level again), a menu, or going on to another level.
- Towers, or any other way to destroy enemies; so the level can't be won in the running game yet.
- Different enemies per wave, or enemies getting faster or stronger.
- The config panel and saving the numbers: only the place that holds them is made now. The running game uses the defaults.
- A gamepad button or the keypad Enter to start; starting the next wave early.
- Freezing the player character after the end (there is none yet).
- Sounds or effects.

## Done when

- The tests in `Core/Tests/WavesTests.cs` and `Core/Tests/WaveSettingsTests.cs` pass, in `dotnet test` and in Unity's Edit mode.
- The tests in `Assets/Game/Tests/PlayMode/Waves/WavesPlayTests.cs` pass.
- All earlier tests still pass: `Core/Tests/BattleSettingsTests.cs`, `Core/Tests/CellDistanceTests.cs`, `Core/Tests/EnemyWalkTests.cs`, `Core/Tests/GoalHealthTests.cs`, `Core/Tests/LaneDistanceTests.cs`, `Core/Tests/LaneTests.cs`, `Core/Tests/PauseSwitchTests.cs`, `Assets/Game/Tests/EditMode/EnemyWalkSceneTests.cs`, `Assets/Game/Tests/EditMode/MainLevelSceneTests.cs`, `Assets/Game/Tests/PlayMode/MainLevelPlayTests.cs`, `Assets/Game/Tests/PlayMode/EnemyWalk/EnemyWalkPlayTests.cs`, `Assets/Game/Tests/PlayMode/PauseKey/PauseKeyPlayTests.cs`.
- The play checks in `PlayChecks/waves.json` pass, and those in `PlayChecks/enemy-walk.json` and `PlayChecks/pause-key.json` still do.
- The Unity Console shows no errors.

## Changed earlier tests

- `Core/Tests/GoalHealthTests.cs`, test `TenEnemiesTakeTheHealthToZeroAndItGoesNoLower`: it sent two more enemies after the health reached 0 and expected them to arrive and be counted (12 arrived). The brief says nothing spawns after the loss, so that count is no longer checked there; the rest of the test stays. `Core/Tests/WavesTests.cs` checks what happens after the loss.
- `Core/Tests/BattleSettingsTests.cs`, test `ACostLargerThanWhatIsLeftTakesTheHealthToZeroAndNoLower`: the same, for a third enemy sent at 0 health (3 arrived). That count is no longer checked; the rest stays.

Both still pass now, and will pass once the feature is built.

## Play checks

- **Enter starts the first wave**: wait 2 s and see no enemy come; press Enter and see wave 1 begin with one UFO; wait and see five UFOs on the lane; press Enter again and see nothing more come.
- **The level is lost when the goal's health reaches 0**: press Enter; wait until wave 1 is gone (health 5) and see the empty lane during the break; see wave 2 come; wait until the health reaches 0 and the level is lost with three UFOs stopped on the lane; wait and see them stay put; press Enter and see nothing start. This takes about 50 seconds.
- Winning can't be played in the running game yet: without towers, every enemy reaches the goal. The Core tests cover it.

## Only the owner can judge

- Whether the pace feels right: one UFO a second, a 5-second break, and waves of 5, 8 and 12.
- Whether UFOs frozen in place on the lane read as "the game is over" until the end screens come.
- Whether waiting on an empty level for Enter, with nothing on screen saying so, is acceptable for now.

## Open questions

- **Do enemies sent by hand hold back the next wave?** The draft says yes: the break starts when the lane is empty, whatever is on it.
- **Can enemies sent by hand lose the level before Enter?** The draft says yes: the level is lost whenever the health reaches 0.
- **Is `game send_enemy` refused after the end?** The draft says yes, since nothing comes after the end. This changes the rule of `Specs/enemy-walk.md` that enemies keep arriving at 0 health.
- **Which wave numbers may the panel allow?** The draft refuses a spawn interval of 0 or less (so a whole wave can't come at once), a negative break and a wave of fewer than 1 enemy, and has no upper limits.
- **Keypad Enter and gamepad:** the draft takes only the main Enter key.
