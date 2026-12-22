# RoboDefenders

A tower defence game in Unity 6.7 (URP, Input System). Enemies follow a lane to a goal; the player moves a character who builds towers.

## Layout

| Path | What it holds |
| --- | --- |
| `Core/Runtime/` | The rules of the game, in plain C#. No engine reference: the build fails if you add one. |
| `Core/Tests/` | Tests of the rules. They run in Unity's Edit mode and under `dotnet test`. |
| `Core/dotnet~/` | The dotnet projects for the same files. Unity ignores this folder. |
| `Assets/Game/Runtime/` | Views, input, physics and UI. They show what Core decides and hold no rules. |
| `Assets/Game/Editor/` | The level builder and the project's commands. |
| `Assets/Game/Tests/EditMode/`, `.../PlayMode/` | Tests of the scene and of the running game. |
| `Specs/` | One spec per feature, approved by the owner. |
| `PlayChecks/` | One JSON file per feature: input the studio sends to the running game, and the state that has to follow. |
| `Assets/Scenes/MainLevel.unity` | The level. Its tiles are laid from `Level.Main` in Core. |
| `Assets/Prefabs/`, `Assets/Third party/` | Prefabs, and the Kenney tower defence art (use `Models/FBX format/`). |

- Put a rule in Core first, with a test, then the view that shows it.
- A rule that takes time advances in Core by the seconds it is given, and a view passes it `Time.deltaTime`. So `dotnet test` can play a whole game without waiting, and a pause or a faster clock needs no rule of its own.
- One cell of the level is one unit: `LevelView.ToWorld()` turns a Core cell into a world position.
- After a change to `Level.Main`, rebuild the scene: `unity command script eval --code 'RoboDefenders.Editor.LevelBuilder.RebuildMainLevel()'`. It replaces everything below the `Level` object, so put other things elsewhere in the scene.
- Player actions are in `Assets/InputSystem_Actions.inputactions` (map `Player`) and are read in `GameInput`.
- Add what your tests or play checks must read to `GameState`, as new keys. Don't rename existing ones.

## Language limits

Unity compiles C# 9 against .NET Standard 2.1:
- no file-scoped namespaces, `record struct`, `global using` or raw string literals;
- no `PriorityQueue` or other types newer than .NET Standard 2.1;
- `init` and `record` need `IsExternalInit`. Core declares it for itself; another assembly that uses them needs its own copy.

Code given to you may break these limits. Read the compile errors and fix the code.

## What you may not edit

- `AGENTS.md`, `CLAUDE.md`, `.agents/`, `.claude/`
- Specs, tests and play checks that your task calls locked, and those of earlier features
- `Packages/`, `ProjectSettings/` and `Assets/Third party/`, unless your task says so

No backups are needed: the studio keeps the branch and makes the commits, and git doesn't work in the sandbox you run in. This replaces the restore point that the `unity-pipeline` skill asks for. Put scratch files in `AgentScripts/`, never in `Assets/`.

## The Editor

A Unity Editor is already running on this project, without a window. Drive it with the `unity` command; the `unity-pipeline` skill explains it. Where the skill and this file differ, follow this file. Never start, close or restart an Editor.

Run each command on its own. A command that is allowed alone may be refused when joined to another, for example with `cd … &&` in front or `; echo $?` behind.

**After every change to a file, in this order:**

1. Write the file.
2. `unity command asset refresh`
3. `unity command script recompile_status`, repeated until it reports a new `id` with status `completed`. If `failed` is true, fix the errors it lists and start again.
4. Run the tests. Tests that run before step 3 is done test the old code.

If only assets changed, there is no compile and no new `id`: go on to step 4. Before the first compile after the Editor started, the status is `idle` and the `id` is null.

## Tests

| What | Command |
| --- | --- |
| Core, fastest (about 2 s) | `dotnet test Core/dotnet~/RoboDefenders.Core.Tests` |
| Edit mode, Core included | `unity command test run --mode editor` |
| Play mode | `unity command test run --mode playmode --async-tests true`, then `unity command test status --id <id>` until it is `completed` |
| Errors in the Console | `unity command console get --level error` |

All of them must pass, with no new errors in the Console, before you finish.

The studio also plays every file in `PlayChecks/`, those of earlier features included. To try a step yourself, start Play mode, read `game state`, send the step's key, click or command, and read `game state` again. So a change must not make an earlier check fail, for example by moving what it clicks or by starting something without being asked.

## Commands of this project

The Editor may start on an empty scene. Load the level first: `unity command game load_scene --name MainLevel`.

| Command | What it does |
| --- | --- |
| `unity command game state` | The game's state, one `key=value` per line |
| `unity command game where --target Goal` | Where a named object is on the Game view, in pixels from the bottom left. `onScreen` doesn't tell whether something covers it |
| `unity command game view_size --width 1280 --height 720` | Fixes the resolution of the Game view |
| `unity command game load_scene --name MainLevel` | Loads a scene, in Edit or Play mode |

- **Simulated input** (`runtime simulate_key`, `runtime simulate_pointer`) works only in Play mode (`unity command editor.playmode start`). In Edit mode it does nothing, yet still reports success. Success only means that the input was sent: read `game state` before and after.
- **Pictures:** set `game view_size`, wait until `unity command script eval --code 'UnityEditor.ShaderUtil.anythingCompiling'` says `false`, capture once and throw it away, then capture again with `unity command capture game_view --output-path AgentScripts/view.png --source screen`. The first picture after a scene load or after Play mode can be black or wrong although the command succeeds. Look at the picture.
