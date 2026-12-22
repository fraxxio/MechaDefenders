using RoboDefenders.Core;
using UnityEngine;

namespace RoboDefenders.Game
{
    /// <summary>
    /// Every number of the character's movement and of the camera, in one asset that can be changed in the
    /// Inspector. The character's view and the camera both use the same asset. Spec: Specs/move.md.
    /// </summary>
    [CreateAssetMenu(fileName = "MoveSettings", menuName = "RoboDefenders/Move Settings")]
    public sealed class MoveSettings : ScriptableObject
    {
        [Tooltip("Top speed, in cells per second, the same in every direction.")]
        [SerializeField] private float speed = PlayerSettings.DefaultSpeed;
        [Tooltip("Seconds from standing still to top speed.")]
        [SerializeField] private float speedUpTime = PlayerSettings.DefaultSpeedUpTime;
        [Tooltip("Seconds from top speed to standing still.")]
        [SerializeField] private float slowDownTime = PlayerSettings.DefaultSlowDownTime;
        [Tooltip("How fast the character turns, in degrees per second.")]
        [SerializeField] private float turnSpeed = PlayerSettings.DefaultTurnSpeed;
        [Tooltip("The radius of the character's body, in cells.")]
        [SerializeField] private float radius = PlayerSettings.DefaultRadius;
        [Tooltip("How far the camera looks down, in degrees below the horizon.")]
        [SerializeField] private float cameraPitch = 55f;
        [Tooltip("How far the camera is from the point it looks at, in cells.")]
        [SerializeField] private float cameraDistance = 17f;
        [Tooltip("About how many seconds the camera takes to catch up with the character.")]
        [SerializeField] private float cameraFollowTime = 0.2f;

        public float Speed => speed;
        public float SpeedUpTime => speedUpTime;
        public float SlowDownTime => slowDownTime;
        public float TurnSpeed => turnSpeed;
        public float Radius => radius;
        public float CameraPitch => cameraPitch;
        public float CameraDistance => cameraDistance;
        public float CameraFollowTime => cameraFollowTime;

        /// <summary>
        /// One line for each number the game can't use, naming it as the Inspector does (such as "Camera Pitch") and
        /// saying which value is used instead. Empty when every number can be used. Spec: Specs/build-tower.md.
        /// </summary>
        public System.Collections.Generic.IReadOnlyList<string> Problems() => throw new System.NotImplementedException();

        /// <summary>The movement numbers as Core takes them.</summary>
        public PlayerSettings ToPlayerSettings() => new PlayerSettings
        {
            Speed = speed,
            SpeedUpTime = speedUpTime,
            SlowDownTime = slowDownTime,
            TurnSpeed = turnSpeed,
            Radius = radius,
        };
    }
}
