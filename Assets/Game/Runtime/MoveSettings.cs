using System;
using System.Collections.Generic;
using RoboDefenders.Core;
using UnityEngine;

namespace RoboDefenders.Game
{
    /// <summary>
    /// Every number of the character's movement and of the camera, in one asset that can be changed in the
    /// Inspector. The character's view and the camera both use the same asset. A number the game can't use is replaced
    /// by its default and named by <see cref="Problems"/>. Specs: Specs/move.md, Specs/build-tower.md.
    /// </summary>
    [CreateAssetMenu(fileName = "MoveSettings", menuName = "RoboDefenders/Move Settings")]
    public sealed class MoveSettings : ScriptableObject
    {
        private const float DefaultCameraPitch = 55f;
        private const float DefaultCameraDistance = 17f;
        private const float DefaultCameraFollowTime = 0.2f;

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
        [SerializeField] private float cameraPitch = DefaultCameraPitch;
        [Tooltip("How far the camera is from the point it looks at, in cells.")]
        [SerializeField] private float cameraDistance = DefaultCameraDistance;
        [Tooltip("About how many seconds the camera takes to catch up with the character.")]
        [SerializeField] private float cameraFollowTime = DefaultCameraFollowTime;

        // The numbers the game uses: those above, or the default for one it can't use (Specs/build-tower.md).
        public float Speed => ToPlayerSettings().Speed;
        public float SpeedUpTime => ToPlayerSettings().SpeedUpTime;
        public float SlowDownTime => ToPlayerSettings().SlowDownTime;
        public float TurnSpeed => ToPlayerSettings().TurnSpeed;
        public float Radius => ToPlayerSettings().Radius;
        public float CameraPitch => cameraPitch > 0f && cameraPitch <= 90f ? cameraPitch : DefaultCameraPitch;
        public float CameraDistance => cameraDistance > 0f && !float.IsInfinity(cameraDistance) ? cameraDistance : DefaultCameraDistance;
        public float CameraFollowTime => cameraFollowTime >= 0f && !float.IsInfinity(cameraFollowTime) ? cameraFollowTime : DefaultCameraFollowTime;

        /// <summary>
        /// One line for each number the game can't use, naming it as the Inspector does (such as "Camera Pitch") and
        /// saying which value is used instead. Empty when every number can be used. Spec: Specs/build-tower.md.
        /// </summary>
        public IReadOnlyList<string> Problems()
        {
            var problems = new List<string>();
            // A number that isn't the one used was replaced; NaN is never equal to anything, so it shows too.
            void Compare(string name, float given, float used)
            {
                if (given != used) problems.Add(FormattableString.Invariant($"{name} can't be {given}; {used} is used instead"));
            }
            var player = ToPlayerSettings();
            Compare("Speed", speed, player.Speed);
            Compare("Speed Up Time", speedUpTime, player.SpeedUpTime);
            Compare("Slow Down Time", slowDownTime, player.SlowDownTime);
            Compare("Turn Speed", turnSpeed, player.TurnSpeed);
            Compare("Radius", radius, player.Radius);
            Compare("Camera Pitch", cameraPitch, CameraPitch);
            Compare("Camera Distance", cameraDistance, CameraDistance);
            Compare("Camera Follow Time", cameraFollowTime, CameraFollowTime);
            return problems;
        }

        /// <summary>The movement numbers as Core takes them, each one it can't use replaced by its default.</summary>
        public PlayerSettings ToPlayerSettings() => new PlayerSettings
        {
            Speed = speed,
            SpeedUpTime = speedUpTime,
            SlowDownTime = slowDownTime,
            TurnSpeed = turnSpeed,
            Radius = radius,
        }.Usable(out _);
    }
}
