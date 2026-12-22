using RoboDefenders.Core;
using UnityEngine;

namespace RoboDefenders.Game
{
    /// <summary>
    /// Shows the character of the running level (Core <see cref="RoboDefenders.Core.Player"/>, held by the battle)
    /// as an object named <see cref="ObjectName"/>, and passes it the Move direction from <see cref="GameInput"/>,
    /// turned to the camera, with Time.deltaTime. Spec: Specs/move.md.
    /// </summary>
    /// <remarks>
    /// The object this is on is the character's object: it stands where the character is and faces the way it
    /// faces. Its capsule and visor are made when the level starts, sized from <see cref="Settings"/>.
    /// </remarks>
    public sealed class PlayerView : MonoBehaviour
    {
        /// <summary>The name of the object that shows the character.</summary>
        public const string ObjectName = "Player";

        [SerializeField] private MoveSettings settings;
        [Tooltip("How tall the capsule is drawn, in cells.")]
        [SerializeField, Range(0.5f, 2f)] private float height = 1f;
        [SerializeField] private Color bodyColor = new Color(0.95f, 0.55f, 0.15f, 1f);
        [SerializeField] private Color visorColor = new Color(0.1f, 0.85f, 1f, 1f);

        private BattleView battleView;
        private GameInput input;
        private Camera view;
        private readonly System.Collections.Generic.List<Material> materials = new System.Collections.Generic.List<Material>();

        /// <summary>The numbers of the movement and the camera.</summary>
        public MoveSettings Settings => settings;

        /// <summary>The character, or null when the scene has no battle.</summary>
        public Player Player => battleView != null ? battleView.Player : null;

        private void Awake()
        {
            if (gameObject.name != ObjectName) Debug.LogWarning($"PlayerView is on '{gameObject.name}'; name it '{ObjectName}'.", this);
            if (settings == null) Debug.LogError("PlayerView has no MoveSettings; set it to the MoveSettings asset.", this);
            else
            {
                // Once per level start; the level goes on with the numbers used instead. Spec: Specs/build-tower.md.
                foreach (var problem in settings.Problems()) Debug.LogWarning($"{nameof(MoveSettings)}: {problem}.", settings);
            }
            battleView = FindAnyObjectByType<BattleView>();
            if (battleView == null) Debug.LogError("PlayerView found no BattleView, so there is no character to show.", this);
            input = FindAnyObjectByType<GameInput>();
            if (input == null) Debug.LogError("PlayerView found no GameInput, so the character can't be walked.", this);
            CreateBody();
            Show();
        }

        private void Update()
        {
            var player = Player;
            if (player == null) return;
            var move = input != null ? input.Move : Vector2.zero;
            var level = ToLevel(move);
            player.Advance(level.x, level.y, Time.deltaTime);
            Show();
        }

        private void OnDestroy()
        {
            foreach (var m in materials)
                if (m != null) Destroy(m);
        }

        /// <summary>
        /// Turns the Move direction (up is +Y) so that up is away from the camera, in level terms. The camera never
        /// turns, but this keeps WASD right if it is ever placed differently.
        /// </summary>
        private Vector2 ToLevel(Vector2 move)
        {
            if (view == null) view = Camera.main;
            if (view == null) return move;
            var forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 1e-6f) forward = Vector3.ProjectOnPlane(view.transform.up, Vector3.up);
            forward.Normalize();
            var right = new Vector3(forward.z, 0f, -forward.x);
            var world = right * move.x + forward * move.y;
            return new Vector2(world.x, world.z);
        }

        /// <summary>Puts this object where the character is, on the ground, facing the way it faces.</summary>
        private void Show()
        {
            var player = Player;
            if (player == null) return;
            transform.SetPositionAndRotation(new Vector3(player.X, 0f, player.Y), Quaternion.Euler(0f, player.Facing, 0f));
        }

        /// <summary>
        /// A capsule as wide as the body and <see cref="height"/> tall, standing on the ground tiles, and a visor on
        /// its front (+Z) that shows which way it faces. Drawn only: movement and blocking are Core's.
        /// </summary>
        private void CreateBody()
        {
            var radius = settings != null ? settings.Radius : PlayerSettings.DefaultRadius;
            var width = 2f * radius;

            var body = Part(PrimitiveType.Capsule, "Body", bodyColor);
            // The capsule primitive is 1 wide and 2 tall.
            body.localScale = new Vector3(width, height / 2f, width);
            body.localPosition = new Vector3(0f, LevelView.GroundHeight + height / 2f, 0f);

            var visor = Part(PrimitiveType.Cube, "Visor", visorColor);
            visor.localScale = new Vector3(width * 0.75f, height * 0.15f, radius * 0.5f);
            visor.localPosition = new Vector3(0f, LevelView.GroundHeight + height * 0.75f, radius * 0.85f);
        }

        private Transform Part(PrimitiveType shape, string partName, Color color)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = partName;
            var collider = part.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            var renderer = part.GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null)
            {
                var material = new Material(renderer.sharedMaterial) { color = color };
                materials.Add(material);
                renderer.sharedMaterial = material;
            }
            part.transform.SetParent(transform, false);
            part.transform.localRotation = Quaternion.identity;
            return part.transform;
        }
    }
}
