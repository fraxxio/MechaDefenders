using UnityEngine;

namespace RoboDefenders.Game
{
    /// <summary>
    /// The HUD (the goal's health, the money, the wave), the start panel with its Start button, and the end screen
    /// with its Play again button. It shows the words of Core's <see cref="RoboDefenders.Core.HudText"/> for the
    /// <see cref="BattleView"/>'s battle and passes the buttons on to the <see cref="BattleView"/>; it holds no rules.
    /// Each part is a uGUI object with the name below; each text is a uGUI Text on that object. Spec: Specs/hud.md.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        /// <summary>The text that shows the goal's health, such as "Health 7/10".</summary>
        public const string HealthName = "HudHealth";

        /// <summary>The text that shows the money, such as "Money 50".</summary>
        public const string MoneyName = "HudMoney";

        /// <summary>The text that shows the wave, such as "Wave 2 of 3".</summary>
        public const string WaveName = "HudWave";

        /// <summary>The panel that says what to do, active only while the battle waits for its start.</summary>
        public const string StartPanelName = "StartPanel";

        /// <summary>The button in the start panel that starts the waves.</summary>
        public const string StartButtonName = "StartButton";

        /// <summary>The end screen, active only once the battle is won or lost.</summary>
        public const string EndPanelName = "EndPanel";

        /// <summary>The text of the end screen that says whether the battle was won or lost.</summary>
        public const string EndTitleName = "EndTitle";

        /// <summary>The text of the end screen with the health left.</summary>
        public const string EndHealthName = "EndHealth";

        /// <summary>The text of the end screen with how many UFOs were destroyed.</summary>
        public const string EndDestroyedName = "EndDestroyed";

        /// <summary>The button of the end screen that brings back a fresh level.</summary>
        public const string PlayAgainButtonName = "PlayAgainButton";
    }
}
