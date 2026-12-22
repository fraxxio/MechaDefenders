using UnityEngine;

namespace RoboDefenders.Game
{
    /// <summary>
    /// On the Main Camera: looks down at the character at a fixed angle, never turns, and follows it smoothly.
    /// Spec: Specs/move.md.
    /// </summary>
    /// <remarks>
    /// It looks along the level (+Z), <see cref="MoveSettings.CameraPitch"/> degrees down, at a point on the ground
    /// (world height 0) from <see cref="MoveSettings.CameraDistance"/> away. That point starts under the character
    /// and closes in on it by game time, so it holds still while paused.
    /// </remarks>
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] private MoveSettings settings;

        private PlayerView player;
        private Vector2 focus;
        private bool started;

        /// <summary>The numbers of the movement and the camera: the same asset as the <see cref="PlayerView"/>'s.</summary>
        public MoveSettings Settings => settings;

        /// <summary>The point on the ground in the middle of the view, in cells (x, Core y).</summary>
        public Vector2 Focus => focus;

        private void Start()
        {
            if (settings == null) Debug.LogError("FollowCamera has no MoveSettings; set it to the MoveSettings asset.", this);
            player = FindAnyObjectByType<PlayerView>();
            if (player == null) Debug.LogError("FollowCamera found no PlayerView to follow.", this);
            Follow(0f);
        }

        private void LateUpdate() => Follow(Time.deltaTime);

        /// <summary>Moves the focus towards the character for this much game time, and places the camera.</summary>
        private void Follow(float seconds)
        {
            if (settings == null) return;
            var character = player != null ? player.Player : null;
            if (character != null)
            {
                var target = new Vector2(character.X, character.Y);
                if (!started || settings.CameraFollowTime <= 0f) focus = target;
                else if (seconds > 0f) focus = Vector2.Lerp(focus, target, 1f - Mathf.Exp(-seconds / settings.CameraFollowTime));
                started = true;
            }
            var rotation = Quaternion.Euler(settings.CameraPitch, 0f, 0f);
            var at = new Vector3(focus.x, 0f, focus.y);
            transform.SetPositionAndRotation(at - rotation * Vector3.forward * settings.CameraDistance, rotation);
        }
    }
}
