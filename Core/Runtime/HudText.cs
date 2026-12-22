using System;

namespace RoboDefenders.Core
{
    /// <summary>
    /// The words the HUD, the start panel and the end screen show, made from what a <see cref="Battle"/> holds now.
    /// The view only shows them. Every number comes from the battle, never from a constant here.
    /// Each method throws <see cref="ArgumentNullException"/> for a null battle. Spec: Specs/hud.md.
    /// </summary>
    public static class HudText
    {
        /// <summary>The goal's health of its starting health, such as "Health 7/10".</summary>
        public static string Health(Battle battle) => throw new NotImplementedException();

        /// <summary>The player's money, such as "Money 50".</summary>
        public static string Money(Battle battle) => throw new NotImplementedException();

        /// <summary>The wave that started last of all waves, such as "Wave 2 of 3"; "Wave 0 of 3" before the start.</summary>
        public static string Wave(Battle battle) => throw new NotImplementedException();

        /// <summary>"You won" once the battle is won, "You lost" once it is lost, and "" before.</summary>
        public static string Outcome(Battle battle) => throw new NotImplementedException();

        /// <summary>The health left of the starting health, such as "Health left: 7 of 10".</summary>
        public static string HealthLeft(Battle battle) => throw new NotImplementedException();

        /// <summary>How many enemies towers destroyed, such as "UFOs destroyed: 22".</summary>
        public static string Destroyed(Battle battle) => throw new NotImplementedException();
    }
}
