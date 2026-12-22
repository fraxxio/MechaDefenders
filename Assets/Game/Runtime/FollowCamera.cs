using UnityEngine;

namespace RoboDefenders.Game
{
    /// <summary>
    /// On the Main Camera: looks down at the character at a fixed angle, never turns, and follows it smoothly.
    /// Spec: Specs/move.md.
    /// </summary>
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] private MoveSettings settings;

        /// <summary>The numbers of the movement and the camera: the same asset as the <see cref="PlayerView"/>'s.</summary>
        public MoveSettings Settings => settings;
    }
}
