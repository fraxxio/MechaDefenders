using UnityEngine;

namespace RoboDefenders.Game
{
    /// <summary>
    /// Pauses and resumes the running level when the player presses the pause key (P), stops game
    /// time while paused, and shows the PAUSED label. Holds a Core PauseSwitch; the rule is there.
    /// Spec: Specs/pause-key.md. STUB: not built yet, and not in the scene yet.
    /// </summary>
    public sealed class PauseController : MonoBehaviour
    {
        /// <summary>The name of the object that shows the word PAUSED, active only while paused.</summary>
        public const string LabelName = "PausedLabel";

        /// <summary>True while the level is paused.</summary>
        public bool IsPaused => false;
    }
}
