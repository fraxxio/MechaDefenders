using UnityEngine;
using UnityEngine.InputSystem;

namespace RoboDefenders.Game
{
    /// <summary>What the player asks for, read from the project's input actions (Assets/InputSystem_Actions.inputactions).</summary>
    public sealed class GameInput : MonoBehaviour
    {
        private InputAction move;
        private InputAction interact;
        private InputAction pause;
        private InputAction startWaves;

        /// <summary>Right is +X, up is +Y; length at most 1.</summary>
        public Vector2 Move { get; private set; }

        /// <summary>How often Interact was pressed since the scene started.</summary>
        public int Interactions { get; private set; }

        /// <summary>How often Pause was pressed since the scene started. Holding the key counts once.</summary>
        public int PausePresses { get; private set; }

        /// <summary>
        /// How often StartWaves (Enter) was pressed since the scene started, also when it did nothing. Holding the key
        /// counts once. Read from the action "Player/StartWaves". Spec: Specs/waves.md.
        /// </summary>
        public int StartPresses { get; private set; }

        private void Awake()
        {
            move = InputSystem.actions.FindAction("Player/Move", throwIfNotFound: true);
            interact = InputSystem.actions.FindAction("Player/Interact", throwIfNotFound: true);
            pause = InputSystem.actions.FindAction("Player/Pause", throwIfNotFound: true);
            startWaves = InputSystem.actions.FindAction("Player/StartWaves", throwIfNotFound: true);
        }

        private void Update()
        {
            Move = move.ReadValue<Vector2>();
            if (interact.WasPressedThisFrame()) Interactions++;
            if (pause.WasPressedThisFrame()) PausePresses++;
            if (startWaves.WasPressedThisFrame()) StartPresses++;
        }
    }
}
