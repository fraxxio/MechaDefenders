using UnityEngine;

namespace RoboDefenders.Game
{
    /// <summary>
    /// Building towers through the character: the highlight on the cell in front of it, the Build button, the price
    /// and the message that says why a tower wasn't built. It reads Interact from <see cref="GameInput"/> and asks the
    /// <see cref="BattleView"/> to build; the rules are in Core (Battle.BuildTower, Player.BuildCell, HudText).
    /// Spec: Specs/build-tower.md.
    /// </summary>
    public sealed class BuildView : MonoBehaviour
    {
        /// <summary>The flat marker on the cell a tower would be built on: green when it can, red when not.</summary>
        public const string HighlightName = "BuildHighlight";

        /// <summary>The uGUI Button that builds, as E does.</summary>
        public const string ButtonName = "BuildButton";

        /// <summary>The uGUI Text that shows a tower's price.</summary>
        public const string PriceName = "BuildPrice";

        /// <summary>The uGUI Text that says why the last tower wasn't built.</summary>
        public const string MessageName = "BuildMessage";
    }
}
