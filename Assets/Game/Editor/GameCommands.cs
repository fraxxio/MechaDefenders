using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RoboDefenders.Core;
using RoboDefenders.Game;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoboDefenders.Editor
{
    /// <summary>
    /// The project's own commands: `unity command game &lt;name&gt;`. Each one reads its effect back
    /// before it reports success.
    /// </summary>
    internal static class GameCommands
    {
        private const string Group = "game";
        /// <summary>Frames an effect may take to show before the command fails.</summary>
        private const int Patience = 120;

        [CliCommand(Group, "state", "The game's state as text, one key=value per line. Fails if no level is loaded.", Effect = CommandEffect.ReadOnly)]
        internal static ExitCode State(CommandContext cmd)
        {
            if (!GameState.TryDescribe(out var state, out var error))
            {
                cmd.Log.Error(error);
                return ExitCode.Failed;
            }
            cmd.Result.Write(state);
            return ExitCode.Success;
        }

        [CliCommand(Group, "where", "Where a named object is on the Game view: x and y in pixels from the bottom left, as 'runtime simulate_pointer' takes them.", Effect = CommandEffect.ReadOnly)]
        internal static ExitCode Where(CommandContext cmd, [CliArg("target", "Exact name of an active object, such as Spawn, Goal or 'Ground 0,0'", Required = true)] string target)
        {
            var result = ScreenLocator.Locate(target, out var p, out var error);
            if (result != LocateResult.Found)
            {
                cmd.Log.Error(error);
                return result == LocateResult.NoSuchTarget ? ExitCode.NotFound : ExitCode.Failed;
            }
            if (!p.OnScreen) cmd.Log.Warning($"'{target}' is outside the view.");
            cmd.Result.Write(new { target, x = Mathf.RoundToInt(p.At.x), y = Mathf.RoundToInt(p.At.y), onScreen = p.OnScreen, screenWidth = (int)p.Screen.x, screenHeight = (int)p.Screen.y });
            return ExitCode.Success;
        }

        [CliCommand(Group, "view_size", "Give the Game view a fixed resolution, whatever the size of its window.", Effect = CommandEffect.Idempotent)]
        internal static async Task<ExitCode> ViewSize(CommandContext cmd,
            [CliArg("width", "Pixels, 64 to 4096")] int width = 1280, [CliArg("height", "Pixels, 64 to 4096")] int height = 720)
        {
            if (width < 64 || width > 4096 || height < 64 || height > 4096)
            {
                cmd.Log.Error($"--width and --height must be 64 to 4096; got {width} and {height}.");
                return ExitCode.InvalidUsage;
            }
            PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
            PlayModeWindow.SetCustomRenderingResolution((uint)width, (uint)height, $"Fixed {width}x{height}");
            uint w = 0, h = 0;
            for (var i = 0; i < Patience; i++)
            {
                await Task.Yield();
                cmd.CancellationToken.ThrowIfCancellationRequested();
                PlayModeWindow.GetRenderingResolution(out w, out h);
                if (w != width || h != height) continue;
                cmd.Result.Write(new { width, height });
                return ExitCode.Success;
            }
            cmd.Log.Error($"The Game view is {w}x{h} after {Patience} frames, not {width}x{height}.");
            return ExitCode.Failed;
        }

        /// <summary>
        /// Specs/enemy-walk.md. Refuses outside Play mode or without a BattleView, calls BattleView.SendEnemy()
        /// once, and reads the new enemy back before it reports success.
        /// </summary>
        [CliCommand(Group, "send_enemy", "Send one enemy from the spawn down the lane. Play mode only.")]
        internal static ExitCode SendEnemy(CommandContext cmd)
        {
            if (!Application.isPlaying)
            {
                cmd.Log.Error("Enemies can only be sent in Play mode. Start it with 'editor.playmode start'.");
                return ExitCode.Failed;
            }
            var views = UnityEngine.Object.FindObjectsByType<BattleView>();
            if (views.Length != 1)
            {
                cmd.Log.Error($"The active scene '{SceneManager.GetActiveScene().name}' has {views.Length} BattleViews, not one. Load MainLevel first.");
                return ExitCode.Failed;
            }
            var view = views[0];
            // Specs/waves.md: nothing comes after the battle is won or lost.
            if (view.Phase == BattlePhase.Won || view.Phase == BattlePhase.Lost)
            {
                cmd.Log.Error($"The battle is {view.Phase.ToString().ToLowerInvariant()}: no enemy can be sent any more. Load the level again to restart.");
                return ExitCode.Failed;
            }
            var before = view.EnemiesOnLane;
            var shownBefore = CountEnemyObjects();
            view.SendEnemy();
            var after = view.EnemiesOnLane;
            var shown = CountEnemyObjects();
            if (after != before + 1 || shown != shownBefore + 1)
            {
                cmd.Log.Error($"Sent an enemy, but the lane went from {before} to {after} enemies and the scene from {shownBefore} to {shown} '{BattleView.EnemyName}' objects.");
                return ExitCode.Failed;
            }
            cmd.Result.Write(new { sent = 1, enemies = after });
            return ExitCode.Success;
        }

        /// <summary>
        /// Specs/tower.md. Play mode only. Calls BattleView.PlaceTower once on the cell. A tower that stands is read
        /// back (the count and its object) before success; a refusal also exits with success, with placed=false and
        /// the reason, and a warning that says why in words. Specs/money.md: a tower costs money, and one refused
        /// for money (NotEnoughMoney) is reported like the other refusals.
        /// </summary>
        [CliCommand(Group, "place_tower", "Place a tower on a free cell of the level (not on the lane, not on another tower, not where the character stands), if the player has the money it costs. Play mode only.")]
        internal static ExitCode PlaceTower(CommandContext cmd,
            [CliArg("x", "The cell's column, from 0 at the left", Required = true)] int x,
            [CliArg("y", "The cell's row, from 0 at the bottom", Required = true)] int y)
        {
            if (!Application.isPlaying)
            {
                cmd.Log.Error("Towers can only be placed in Play mode. Start it with 'editor.playmode start'.");
                return ExitCode.Failed;
            }
            var views = UnityEngine.Object.FindObjectsByType<BattleView>();
            if (views.Length != 1)
            {
                cmd.Log.Error($"The active scene '{SceneManager.GetActiveScene().name}' has {views.Length} BattleViews, not one. Load MainLevel first.");
                return ExitCode.Failed;
            }
            var view = views[0];
            var cell = new Cell(x, y);
            var before = view.Towers;
            var refusedBefore = view.TowersRefused;
            var result = view.PlaceTower(cell);
            if (result != TowerPlacement.Placed)
            {
                if (view.TowersRefused != refusedBefore + 1 || view.Towers != before)
                {
                    cmd.Log.Error($"The tower on {cell} was refused ({result}), but the refusals went from {refusedBefore} to {view.TowersRefused} and the towers from {before} to {view.Towers}.");
                    return ExitCode.Failed;
                }
                cmd.Log.Warning(Why(view, cell, result));
                cmd.Result.Write(new { placed = false, x, y, reason = result.ToString(), towers = view.Towers, refused = view.TowersRefused, money = view.Money });
                return ExitCode.Success;
            }
            var name = $"{BattleView.TowerName} {cell}";
            var shown = UnityEngine.Object.FindObjectsByType<Transform>().Count(t => t.name == name && t.parent == null && t.gameObject.activeInHierarchy);
            if (view.Towers != before + 1 || shown != 1)
            {
                cmd.Log.Error($"Placed a tower on {cell}, but the towers went from {before} to {view.Towers} and the scene has {shown} '{name}' objects, not one.");
                return ExitCode.Failed;
            }
            cmd.Result.Write(new { placed = true, x, y, towers = view.Towers, money = view.Money });
            return ExitCode.Success;
        }

        private static string Why(BattleView view, Cell cell, TowerPlacement refusal) => refusal switch
        {
            TowerPlacement.OutsideLevel => $"No tower placed: {cell} is outside the level, which is {Level.Main.Width} by {Level.Main.Height} cells.",
            TowerPlacement.OnLane => $"No tower placed: {cell} is on the lane.",
            TowerPlacement.OnTower => $"No tower placed: a tower already stands on {cell}.",
            TowerPlacement.BattleOver => $"No tower placed on {cell}: the battle is over. Load the level again to restart.",
            TowerPlacement.OnPlayer => $"No tower placed: the character stands on {cell}.",
            TowerPlacement.NotEnoughMoney => $"No tower placed on {cell}: it costs {view.TowerCost} and you have {view.Money}.",
            _ => $"No tower placed on {cell}: {refusal}.",
        };

        private static int CountEnemyObjects() => UnityEngine.Object.FindObjectsByType<Transform>()
            .Count(t => t.name == BattleView.EnemyName && t.gameObject.activeInHierarchy);

        [CliCommand(Group, "load_scene", "Load a scene from the build settings by name, in Edit or Play mode. In Edit mode, refuses if the open scene has unsaved changes.", Effect = CommandEffect.Idempotent)]
        internal static async Task<ExitCode> LoadScene(CommandContext cmd, [CliArg("name", "Scene name without folder or extension, such as MainLevel", Required = true)] string name)
        {
            var paths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
            var path = paths.FirstOrDefault(p => string.Equals(Path.GetFileNameWithoutExtension(p), name, StringComparison.Ordinal));
            if (path == null)
            {
                cmd.Log.Error($"No scene named '{name}' in the build settings. They have: {string.Join(", ", paths.Select(Path.GetFileNameWithoutExtension))}.");
                return ExitCode.NotFound;
            }
            if (Application.isPlaying)
            {
                var load = SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
                if (load == null)
                {
                    cmd.Log.Error($"Unity refused to load '{path}'. The reason is in the Console ('console get').");
                    return ExitCode.Failed;
                }
                while (!load.isDone)
                {
                    await Task.Yield();
                    cmd.CancellationToken.ThrowIfCancellationRequested();
                }
            }
            else
            {
                for (var i = 0; i < SceneManager.sceneCount; i++)
                {
                    var open = SceneManager.GetSceneAt(i);
                    if (!open.isDirty) continue;
                    cmd.Log.Error($"The open scene '{open.name}' has unsaved changes. Save it, or reopen it to discard them, first.");
                    return ExitCode.Failed;
                }
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }
            var active = SceneManager.GetActiveScene();
            if (active.path != path || !active.isLoaded)
            {
                cmd.Log.Error($"The active scene is '{active.path}' after loading '{path}'.");
                return ExitCode.Failed;
            }
            cmd.Result.Write(new { name = active.name, path, playing = Application.isPlaying });
            return ExitCode.Success;
        }
    }
}
