using System;
using System.Collections.Generic;

namespace RoboDefenders.Core
{
    /// <summary>
    /// The numbers of the character's movement, all in one place. A <see cref="Battle"/> made with
    /// <see cref="Battle.ForLevel(Level, BattleSettings, PlayerSettings)"/> gives its <see cref="Player"/> a copy:
    /// changing these afterwards changes only battles made afterwards. Specs: Specs/move.md, Specs/build-tower.md.
    /// </summary>
    /// <remarks>
    /// In the running game the numbers come from the MoveSettings asset (Assets/Game/Runtime/MoveSettings.cs),
    /// which can be changed in the Inspector.
    /// </remarks>
    public sealed class PlayerSettings
    {
        /// <summary>Top speed by default, in cells per second.</summary>
        public const float DefaultSpeed = 4f;

        /// <summary>Seconds from standing still to top speed, by default.</summary>
        public const float DefaultSpeedUpTime = 0.1f;

        /// <summary>Seconds from top speed to standing still, by default.</summary>
        public const float DefaultSlowDownTime = 0.1f;

        /// <summary>How fast the character turns, by default, in degrees per second.</summary>
        public const float DefaultTurnSpeed = 720f;

        /// <summary>The radius of the character's body, by default, in cells.</summary>
        public const float DefaultRadius = 0.3f;

        /// <summary>Top speed in cells per second, the same in every direction. Refused: 0 or less, or not finite.</summary>
        public float Speed { get; set; } = DefaultSpeed;

        /// <summary>Seconds from standing still to top speed; 0 is at once. Refused: below 0, or not finite.</summary>
        public float SpeedUpTime { get; set; } = DefaultSpeedUpTime;

        /// <summary>Seconds from top speed to standing still; 0 is at once. Refused: below 0, or not finite.</summary>
        public float SlowDownTime { get; set; } = DefaultSlowDownTime;

        /// <summary>Degrees per second the character turns. Refused: 0 or less, or not finite.</summary>
        public float TurnSpeed { get; set; } = DefaultTurnSpeed;

        /// <summary>The radius of the character's round body, in cells. Refused: 0 or less, or 0.5 or more.</summary>
        public float Radius { get; set; } = DefaultRadius;

        /// <summary>
        /// A new copy in which every number a battle would refuse is replaced by its default; the others are kept.
        /// <paramref name="problems"/> has one line for each number replaced, naming the member (such as "Radius"),
        /// the value given and the value used. Spec: Specs/build-tower.md.
        /// </summary>
        public PlayerSettings Usable(out IReadOnlyList<string> problems)
        {
            var found = new List<string>();
            float Use(string name, float given, bool usable, float standard)
            {
                if (usable) return given;
                found.Add(FormattableString.Invariant($"{name} can't be {given}; {standard} is used instead"));
                return standard;
            }
            var copy = new PlayerSettings
            {
                Speed = Use(nameof(Speed), Speed, AboveZero(Speed), DefaultSpeed),
                SpeedUpTime = Use(nameof(SpeedUpTime), SpeedUpTime, ZeroOrMore(SpeedUpTime), DefaultSpeedUpTime),
                SlowDownTime = Use(nameof(SlowDownTime), SlowDownTime, ZeroOrMore(SlowDownTime), DefaultSlowDownTime),
                TurnSpeed = Use(nameof(TurnSpeed), TurnSpeed, AboveZero(TurnSpeed), DefaultTurnSpeed),
                Radius = Use(nameof(Radius), Radius, FitsInCell(Radius), DefaultRadius),
            };
            problems = found;
            return copy;
        }

        // Which numbers a battle takes: the one rule for refusing them (Player.Check) and for replacing them (Usable).

        /// <summary>True for a finite number above 0: a speed.</summary>
        internal static bool AboveZero(float value) => value > 0f && !float.IsInfinity(value);

        /// <summary>True for a finite number of 0 or more: a time.</summary>
        internal static bool ZeroOrMore(float value) => value >= 0f && !float.IsInfinity(value);

        /// <summary>True for a radius above 0 and below half a cell.</summary>
        internal static bool FitsInCell(float radius) => radius > 0f && radius < 0.5f;
    }
}
