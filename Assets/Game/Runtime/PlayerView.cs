using UnityEngine;

namespace RoboDefenders.Game
{
    /// <summary>
    /// Shows the character of the running level (Core <see cref="RoboDefenders.Core.Player"/>, held by the battle)
    /// as an object named <see cref="ObjectName"/>, and passes it the Move direction from <see cref="GameInput"/>,
    /// turned to the camera, with Time.deltaTime. Spec: Specs/move.md.
    /// </summary>
    public sealed class PlayerView : MonoBehaviour
    {
        /// <summary>The name of the object that shows the character.</summary>
        public const string ObjectName = "Player";

        [SerializeField] private MoveSettings settings;

        /// <summary>The numbers of the movement and the camera.</summary>
        public MoveSettings Settings => settings;
    }
}
