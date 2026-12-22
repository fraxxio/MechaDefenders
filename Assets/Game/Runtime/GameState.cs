using System;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RoboDefenders.Game
{
    /// <summary>
    /// The game's state as flat text, one `key=value` per line, for tests, play checks and agents.
    /// Every feature adds the values its tests need to read. Existing keys keep their name and meaning.
    /// </summary>
    public static class GameState
    {
        /// <summary>False, with the reason, if the active scene has no level to describe.</summary>
        public static bool TryDescribe(out string state, out string error)
        {
            state = error = null;
            var scene = SceneManager.GetActiveScene().name;
            var view = Object.FindAnyObjectByType<LevelView>();
            if (view == null)
            {
                error = $"The active scene '{scene}' has no LevelView, so there is no game to describe. Load a level first.";
                return false;
            }
            var text = new StringBuilder();
            void Add(string key, object value) => text.Append(key).Append('=').Append(Convert.ToString(value, CultureInfo.InvariantCulture)).Append('\n');

            Add("scene", scene);
            Add("playing", Application.isPlaying ? 1 : 0);
            Add("frame", Application.isPlaying ? Time.frameCount : 0);
            Add("level.width", view.Level.Width);
            Add("level.height", view.Level.Height);
            Add("lane.cells", view.Level.Lane.Cells.Count);
            Add("lane.spawn", view.Level.Lane.Spawn);
            Add("lane.goal", view.Level.Lane.Goal);
            var input = Object.FindAnyObjectByType<GameInput>();
            Add("input.move.x", Round(input ? input.Move.x : 0f));
            Add("input.move.y", Round(input ? input.Move.y : 0f));
            Add("input.interactions", input ? input.Interactions : 0);
            var pause = Object.FindAnyObjectByType<PauseController>();
            Add("paused", pause != null && pause.IsPaused ? 1 : 0);
            // Game time stands still while paused; real time goes on. Seconds since Play mode started.
            Add("time.game", Application.isPlaying ? Round(Time.time) : 0);
            Add("time.real", Application.isPlaying ? Round(Time.unscaledTime) : 0);
            // Specs/enemy-walk.md. Outside Play mode all four are 0.
            var battle = Application.isPlaying ? Object.FindAnyObjectByType<BattleView>() : null;
            Add("goal.health", battle != null ? battle.GoalHealth : 0);
            Add("enemies", battle != null ? battle.EnemiesOnLane : 0);
            Add("enemies.arrived", battle != null ? battle.EnemiesArrived : 0);
            Add("enemies.lead", battle != null ? Round(battle.LeadWalked) : 0);
            // Specs/waves.md. Outside Play mode all are 0.
            Add("input.starts", Application.isPlaying && input ? input.StartPresses : 0);
            Add("wave", battle != null ? battle.Wave : 0);
            Add("waves", battle != null ? battle.WaveCount : 0);
            Add("battle.won", battle != null && battle.Phase == RoboDefenders.Core.BattlePhase.Won ? 1 : 0);
            Add("battle.lost", battle != null && battle.Phase == RoboDefenders.Core.BattlePhase.Lost ? 1 : 0);
            // Specs/tower.md. Outside Play mode the numbers are 0 and the refusal is none.
            Add("towers", battle != null ? battle.Towers : 0);
            Add("towers.refused", battle != null ? battle.TowersRefused : 0);
            Add("towers.refusal", battle != null && battle.LastRefusal.HasValue ? battle.LastRefusal.Value.ToString() : "none");
            Add("shots", battle != null ? battle.Shots : 0);
            Add("enemies.destroyed", battle != null ? battle.EnemiesDestroyed : 0);
            // Specs/money.md. Outside Play mode it is 0.
            Add("money", battle != null ? battle.Money : 0);
            // Specs/move.md. In cells and degrees, 3 decimals. Outside Play mode all are 0.
            var player = battle != null ? battle.Player : null;
            Add("player.x", player != null ? Round(player.X) : 0);
            Add("player.y", player != null ? Round(player.Y) : 0);
            Add("player.facing", player != null ? Round(player.Facing) % 360 : 0);
            Add("player.speed", player != null ? Round(player.Speed) : 0);
            var follow = Application.isPlaying ? Object.FindAnyObjectByType<FollowCamera>() : null;
            Add("camera.focus.x", follow != null ? Round(follow.Focus.x) : 0);
            Add("camera.focus.y", follow != null ? Round(follow.Focus.y) : 0);
            // Specs/hud.md. What the HUD, the start panel and the end screen show now: the text of the active uGUI
            // Text of that name, or none; 1 while a panel is active. Outside Play mode the texts are none and the
            // numbers 0.
            var playing = Application.isPlaying;
            Add("hud.health", playing ? Shown(HudView.HealthName) : "none");
            Add("hud.money", playing ? Shown(HudView.MoneyName) : "none");
            Add("hud.wave", playing ? Shown(HudView.WaveName) : "none");
            Add("hud.start.shown", playing && Active(HudView.StartPanelName) ? 1 : 0);
            Add("hud.end.shown", playing && Active(HudView.EndPanelName) ? 1 : 0);
            Add("hud.end.title", playing ? Shown(HudView.EndTitleName) : "none");
            Add("hud.end.health", playing ? Shown(HudView.EndHealthName) : "none");
            Add("hud.end.destroyed", playing ? Shown(HudView.EndDestroyedName) : "none");
            Add("restarts", battle != null ? battle.Restarts : 0);
            Add("screen.width", playing ? Screen.width : 0);
            Add("screen.height", playing ? Screen.height : 0);
            // Specs/build-tower.md. Read from what the screen shows. Outside Play mode: none and 0.
            var highlight = playing ? GameObject.Find(BuildView.HighlightName) : null;
            Add("build.cell", highlight != null ? $"{Mathf.RoundToInt(highlight.transform.position.x)},{Mathf.RoundToInt(highlight.transform.position.z)}" : "none");
            Add("build.ok", highlight != null && Green(highlight) ? 1 : 0);
            Add("build.button.shown", playing && Active(BuildView.ButtonName) ? 1 : 0);
            Add("build.price", playing ? Shown(BuildView.PriceName) : "none");
            Add("build.message", playing ? Shown(BuildView.MessageName) : "none");
            state = text.ToString().TrimEnd('\n');
            return true;
        }

        /// <summary>The text of the one active uGUI Text with this name, on one line; none if there is none, or more than one.</summary>
        private static string Shown(string name)
        {
            UnityEngine.UI.Text found = null;
            foreach (var t in Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Exclude))
            {
                if (t.gameObject.name != name || !t.isActiveAndEnabled) continue;
                if (found != null) return "none";
                found = t;
            }
            if (found == null || string.IsNullOrEmpty(found.text)) return "none";
            return found.text.Replace('\n', ' ').Replace("\r", "");
        }

        /// <summary>True if an active object has this name.</summary>
        private static bool Active(string name)
        {
            foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Exclude))
                if (t.gameObject.name == name && t.gameObject.activeInHierarchy) return true;
            return false;
        }

        /// <summary>True if the object's first renderer has a material whose main colour is mostly green.</summary>
        private static bool Green(GameObject o)
        {
            var renderer = o.GetComponentInChildren<Renderer>();
            if (renderer == null || renderer.sharedMaterial == null) return false;
            var c = renderer.sharedMaterial.color;
            return c.g > c.r && c.g > c.b;
        }

        private static double Round(float f) => Math.Round(f, 3);
    }
}
