using RoboDefenders.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RoboDefenders.Game
{
    /// <summary>
    /// Building towers through the character: the highlight on the cell in front of it, the Build button, the price
    /// and the message that says why a tower wasn't built. It reads Interact from <see cref="GameInput"/> and asks the
    /// <see cref="BattleView"/> to build; the rules are in Core (Battle.BuildTower, Player.BuildCell, HudText).
    /// Spec: Specs/build-tower.md.
    /// </summary>
    /// <remarks>
    /// The highlight and the UI are made when the level starts; the UI is put on the <see cref="HudView"/>'s canvas
    /// and made with its parts, so it looks like the rest of the HUD. The button sits on the right just above the
    /// start panel, the message along the top just below the HUD: both stay out of the middle on every screen.
    /// </remarks>
    public sealed class BuildView : MonoBehaviour
    {
        /// <summary>The flat marker on the cell a tower would be built on: green when it can, red when not.</summary>
        public const string HighlightName = "BuildHighlight";

        /// <summary>The uGUI Button that builds, as E does.</summary>
        public const string ButtonName = "BuildButton";

        /// <summary>The uGUI Text that shows a tower's price.</summary>
        public const string PriceName = "BuildPrice";

        /// <summary>The uGUI Text that says why the last tower wasn't built.</summary>
        public const string MessageName = "BuildMessage";

        /// <summary>How far the highlight lies above the ground tiles, so the two don't flicker through each other.</summary>
        private const float Lift = 0.02f;

        [Tooltip("The highlight where a tower can stand.")]
        [SerializeField] private Color canBuildColor = new Color(0.15f, 1f, 0.05f, 0.88f);
        [Tooltip("The highlight where a tower can't stand.")]
        [SerializeField] private Color cannotBuildColor = new Color(1f, 0.1f, 0.1f, 0.88f);
        [Tooltip("How wide the highlight is, in cells.")]
        [SerializeField, Range(0.7f, 1f)] private float highlightWidth = 0.94f;

        private BattleView battleView;
        private HudView hud;
        private GameInput input;
        private Transform highlight;
        private Material highlightMaterial;
        private Button button;
        private Text price, message;
        /// <summary>How many Interact presses this view has dealt with.</summary>
        private int pressesSeen;
        /// <summary>True if the battle was over when this view last looked.</summary>
        private bool wasOver;
        /// <summary>The moment, in unscaled time, at which the message shown goes.</summary>
        private float messageUntil;

        private bool Over => battleView.Phase == BattlePhase.Won || battleView.Phase == BattlePhase.Lost;

        private void Start()
        {
            battleView = FindAnyObjectByType<BattleView>();
            if (battleView == null) Debug.LogError("BuildView found no BattleView, so there is nothing to build on.", this);
            input = FindAnyObjectByType<GameInput>();
            if (input == null) Debug.LogError("BuildView found no GameInput, so Interact can't build.", this);
            else pressesSeen = input.Interactions;
            hud = FindAnyObjectByType<HudView>();
            if (hud == null) Debug.LogError("BuildView found no HudView, so there is no Build button, price or message.", this);
            else CreateUi();
            CreateHighlight();
            Refresh();
        }

        // After every Update, so a press is counted, the character has moved and the battle has gone on by now.
        private void LateUpdate()
        {
            if (battleView == null) return;
            var over = Over;
            if (input != null)
            {
                // A press after the end, or together with Play again, is let go: it must not build in the next battle.
                if (over || wasOver) pressesSeen = input.Interactions;
                while (pressesSeen < input.Interactions)
                {
                    pressesSeen++;
                    Build();
                }
            }
            wasOver = over;
            Refresh();
        }

        private void OnDestroy()
        {
            if (highlightMaterial != null) Destroy(highlightMaterial);
        }

        /// <summary>Asks once for a tower in front of the character, and says why if there is none. Nothing once the battle is over.</summary>
        private void Build()
        {
            if (battleView == null || Over) return;
            var result = battleView.BuildTower();
            if (message == null) return;
            var built = result == TowerPlacement.Placed;
            if (!built)
            {
                message.text = HudText.Refusal(battleView.Battle, result);
                // Real time, so that it also goes while the game is paused.
                messageUntil = Time.unscaledTime + hud.MessageSeconds;
            }
            message.gameObject.SetActive(!built);
        }

        private void OnBuildButton()
        {
            HudView.ClearSelection();
            Build();
        }

        /// <summary>Shows what the battle holds now: where the highlight is and its colour, the price, and what is hidden once it is over.</summary>
        private void Refresh()
        {
            if (battleView == null) return;
            var over = Over;
            var player = battleView.Player;
            Show(highlight.gameObject, !over && player != null);
            if (!over && player != null)
            {
                var cell = player.BuildCell;
                highlight.position = LevelView.ToWorld(cell) + Vector3.up * (LevelView.GroundHeight + Lift);
                var can = battleView.Battle.CanPlaceTower(cell) == TowerPlacement.Placed;
                highlightMaterial.color = can ? canBuildColor : cannotBuildColor;
            }
            if (hud == null) return;
            Show(button.gameObject, !over);
            HudView.Set(price, HudText.Price(battleView.Battle));
            if (over || Time.unscaledTime >= messageUntil) Show(message.gameObject, false);
        }

        private static void Show(GameObject o, bool shown)
        {
            if (o.activeSelf != shown) o.SetActive(shown);
        }

        /// <summary>A flat, slightly see-through square, drawn only: it blocks nothing.</summary>
        private void CreateHighlight()
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Quad);
            o.name = HighlightName;
            var body = o.GetComponent<Collider>();
            if (body != null) Destroy(body);
            highlight = o.transform;
            highlight.SetParent(transform, false);
            // The quad stands upright; this lays it down, facing up.
            highlight.localRotation = Quaternion.Euler(90f, 0f, 0f);
            highlight.localScale = new Vector3(highlightWidth, highlightWidth, 1f);
            var renderer = o.GetComponent<Renderer>();
            // See-through and unlit, so it reads the same on every tile. The shots of BattleView use it too.
            var shader = Shader.Find("Sprites/Default");
            highlightMaterial = shader != null ? new Material(shader) : new Material(renderer.sharedMaterial);
            renderer.sharedMaterial = highlightMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            o.SetActive(false);
        }

        /// <summary>The Build button with the price on it, and the message. Sizes are in the HUD's canvas units.</summary>
        private void CreateUi()
        {
            // Above the start panel, which ends at 236 at most, and right of (or, on a tall screen, below) the middle.
            button = hud.MakeButton(ButtonName, "Build", hud.Root);
            HudView.Place((RectTransform)button.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 256f), new Vector2(270f, 140f));
            button.onClick.AddListener(OnBuildButton);
            var words = button.GetComponentInChildren<Text>().rectTransform;
            HudView.Place(words, new Vector2(0f, 0.45f), Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            price = hud.MakeText(PriceName, button.transform, TextAnchor.MiddleCenter);
            HudView.Place(price.rectTransform, Vector2.zero, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // Below the health and the money, which end 148 from the top, and above the middle. The longest message
            // is one line on every screen; with longer numbers it takes a second on a tall one, which has room for it.
            message = hud.MakeText(MessageName, hud.Root, TextAnchor.UpperCenter);
            message.horizontalOverflow = HorizontalWrapMode.Wrap;
            HudView.Place(message.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -166f), new Vector2(-56f, 70f));
            message.gameObject.SetActive(false);
        }
    }
}
