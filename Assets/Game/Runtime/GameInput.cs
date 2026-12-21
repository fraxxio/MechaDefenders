using UnityEngine;
using UnityEngine.InputSystem;

namespace RoboDefenders.Game
{
    /// <summary>What the player asks for, read from the project's input actions (Assets/InputSystem_Actions.inputactions).</summary>
    public sealed class GameInput : MonoBehaviour
    {
        private InputAction move;
        private InputAction interact;

        /// <summary>Right is +X, up is +Y; length at most 1.</summary>
        public Vector2 Move { get; private set; }

        /// <summary>How often Interact was pressed since the scene started.</summary>
        public int Interactions { get; private set; }

        private void Awake()
        {
            move = InputSystem.actions.FindAction("Player/Move", throwIfNotFound: true);
            interact = InputSystem.actions.FindAction("Player/Interact", throwIfNotFound: true);
        }

        private void Update()
        {
            Move = move.ReadValue<Vector2>();
            if (interact.WasPressedThisFrame()) Interactions++;
        }
    }
}
