using System;

namespace RoboDefenders.Core
{
    /// <summary>
    /// Whether the level is paused, flipped by the player's pause key. Spec: Specs/pause-key.md.
    /// STUB: the rules are not built yet.
    /// </summary>
    public sealed class PauseSwitch
    {
        /// <summary>True while the level is paused. A new switch is not paused.</summary>
        public bool IsPaused => throw new NotImplementedException();

        /// <summary>How fast game time runs: 1 while running, 0 while paused.</summary>
        public float TimeScale => throw new NotImplementedException();

        /// <summary>One press of the pause key: pauses a running level, lets a paused one go on.</summary>
        public void Press() => throw new NotImplementedException();
    }
}
