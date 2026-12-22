# Earning and spending money

## What the player gets

Towers are no longer free. The player starts each game with 50 money. A tower costs 20, so two can stand at the start. Each UFO a tower destroys earns 5, and the money can buy more towers at once. A UFO that reaches the goal earns nothing. Without enough money a tower is refused, the refusal says why, and nothing is spent. Two towers in the right places (10,11 and 11,11) still win the level.

## Rules

The numbers (Core, `BattleSettings` in `Core/Runtime/BattleSettings.cs`):
- Three new numbers join the others in `BattleSettings`, so a later config panel can change and save them: the money at the start (`StartingMoney`, default 50), what a tower costs (`TowerCost`, default 20) and what each enemy destroyed by a tower earns (`KillReward`, default 5). The defaults are also `BattleSettings.DefaultStartingMoney`, `DefaultTowerCost` and `DefaultKillReward`.
- As before, the rules never use these numbers directly: a battle is given them when it is made and keeps a copy (`Battle.StartingMoney`, `TowerCost`, `KillReward`). Changing the settings afterwards changes only battles made afterwards.
- A battle refuses, with `ArgumentOutOfRangeException`, any of the three below 0. Each may be 0: no money at the start, free towers, or kills that earn nothing.
- Money is a whole number.

Money (Core, `Battle` in `Core/Runtime/Battle.cs`, `TowerPlacement` in `Core/Runtime/Tower.cs`):
- `Battle.Money` is the money the player has now. A new battle has `StartingMoney` (50), also before Enter, and also a battle made from a lane alone.
- A tower that stands costs `TowerCost` (20) at once.
- With less money than a tower costs, `Battle.PlaceTower` places nothing and returns the new reason `NotEnoughMoney`; with exactly the cost it places the tower and leaves 0. Money never goes below 0.
- A refused tower costs nothing, whatever the reason. It is counted in `Battle.TowersRefused` like every other refusal.
- The other reasons come first: a cell on the lane, on a tower or outside the level is refused for that, even with no money; once the battle is over, every tower is refused as `BattleOver`. Only a tower that would otherwise stand is refused for money.
- Each enemy a tower destroys earns `KillReward` (5), once, the moment it is destroyed: also when two towers hit it, and also an enemy sent by hand. Hits earn nothing, only the kill.
- An enemy that reaches the goal earns nothing and costs no money, however often it was hit.
- Money earned can be spent at once, before Enter, during a wave or in a break.
- Once the battle is won or lost, the money stays as it is.
- As before, one big step of time ends where many small steps of the same total end, money included.

Whole games on the main level, with the default numbers:
- With no towers, the game is lost; nothing is destroyed and the money stays 50.
- With towers on 10,11 and 11,11 the money is 10 at the start, and a third tower is refused for money. The game is won: the towers destroy 22 UFOs and 3 reach the goal, so it ends with 10 + 22 × 5 = 120 money.

In the running game:
- `BattleView` (`Assets/Game/Runtime/BattleView.cs`) reports `Money`.
- A new key of `unity command game state`: `money`, the money the player has now (0 outside Play mode).
- A tower refused for money sets `towers.refusal` to `NotEnoughMoney` and counts in `towers.refused`, as other refusals do.
- `unity command game place_tower` still succeeds when the tower is refused for money, reports `placed=false` and the reason, and warns in words, such as "No tower placed on 11,11: it costs 20 and you have 10". Its description no longer says "for free".
- Loading the level again starts it with 50 money.

## Out of scope

- Showing the money on screen; any sound or effect when money is earned or spent.
- Selling, moving or upgrading towers; towers of different prices.
- Money for anything else: a bonus for a wave, for health left, or interest.
- Placing towers as a player (character, key, click, build menu): the command still places them.
- The config panel and saving the numbers: only the place that holds them is made now. The running game uses the defaults.
- Keeping money from one game to the next.

## Done when

- The tests in `Core/Tests/MoneyTests.cs` pass, in `dotnet test` and in Unity's Edit mode.
- The tests in `Assets/Game/Tests/PlayMode/Money/MoneyPlayTests.cs` pass.
- All earlier tests still pass: `Core/Tests/BattleSettingsTests.cs`, `Core/Tests/CellDistanceTests.cs`, `Core/Tests/EnemyWalkTests.cs`, `Core/Tests/GoalHealthTests.cs`, `Core/Tests/LaneDistanceTests.cs`, `Core/Tests/LaneTests.cs`, `Core/Tests/PauseSwitchTests.cs`, `Core/Tests/TowerSettingsTests.cs`, `Core/Tests/TowerTests.cs` (changed as below), `Core/Tests/WaveSettingsTests.cs`, `Core/Tests/WavesTests.cs`, `Assets/Game/Tests/EditMode/EnemyWalkSceneTests.cs`, `Assets/Game/Tests/EditMode/MainLevelSceneTests.cs`, `Assets/Game/Tests/PlayMode/MainLevelPlayTests.cs`, `Assets/Game/Tests/PlayMode/EnemyWalk/EnemyWalkPlayTests.cs`, `Assets/Game/Tests/PlayMode/PauseKey/PauseKeyPlayTests.cs`, `Assets/Game/Tests/PlayMode/Tower/TowerPlayTests.cs`, `Assets/Game/Tests/PlayMode/Waves/WavesPlayTests.cs`.
- The play checks in `PlayChecks/money.json` pass, and those in `PlayChecks/enemy-walk.json`, `PlayChecks/pause-key.json`, `PlayChecks/tower.json` and `PlayChecks/waves.json` still do.
- The Unity Console shows no errors.

## Play checks

- **Towers cost 20 and a third one is too dear**: place a tower on 4,4 and see the money go from 50 to 30; place one on 10,11 and see 10; try 11,11 and see it refused for money, with the money still 10 and still two towers.
- **A UFO destroyed by a tower earns 5**: place a tower on 4,4 (30 money), press Enter, wait 3 seconds and see the first UFO destroyed and the money at 35 or more.

## Changed earlier tests

- `Core/Tests/TowerTests.cs`: two tests place more towers than 50 money buys. `ATowerStandsOnAFreeCellOfTheLevel` places four, so its battle now starts with 80 money; `OneBigStepOfTimeEndsWhereManySmallStepsEndAlsoWithTowers` places three, so its battles start with 60. Nothing else in them changes. The brief makes towers cost money, which these tests did not expect.

## Only the owner can judge

- Whether 50 to start, 20 a tower and 5 a kill feel right. With two towers on 10,11 and 11,11 the player ends with 120, enough for six more towers; with one tower on 4,4 most of wave 1 still gets through.
- Whether the warning for a tower refused for money reads well.

## Open questions

- **Should the money show on screen?** The brief doesn't say. The draft shows it only in the game state (`money`), since towers are still placed only by command; a money counter on screen would come with placing towers as a player.
- **Which refusal wins when a cell is both taken and too dear?** The draft says the cell's reason (on the lane, on a tower, outside the level, battle over) comes before the money, so the player learns the cell is wrong rather than that they are short.
- **Should a tower placed before Enter cost the same as one placed later?** The draft says yes: 20 at any time.
