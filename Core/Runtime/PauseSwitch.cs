namespace RoboDefenders.Core
{
    /// <summary>
    /// Whether the level is paused, flipped by the player's pause key. Spec: Specs/pause-key.md.
    /// </summary>
    public sealed class PauseSwitch
    {
        /// <summary>True while the level is paused. A new switch is not paused.</summary>
        public bool IsPaused { get; private set; }

        /// <summary>How fast game time runs: 1 while running, 0 while paused.</summary>
        public float TimeScale => IsPaused ? 0f : 1f;

        /// <summary>One press of the pause key: pauses a running level, lets a paused one go on.</summary>
        public void Press() => IsPaused = !IsPaused;
    }
}
