using RoboDefenders.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RoboDefenders.Game
{
    /// <summary>
    /// The HUD (the goal's health, the money, the wave), the start panel with its Start button, and the end screen
    /// with its Play again button. It shows the words of Core's <see cref="RoboDefenders.Core.HudText"/> for the
    /// <see cref="BattleView"/>'s battle and passes the buttons on to the <see cref="BattleView"/>; it holds no rules.
    /// Each part is a uGUI object with the name below; each text is a uGUI Text on that object. Spec: Specs/hud.md.
    /// </summary>
    /// <remarks>
    /// The UI is made when the level starts, on a canvas that counts 1000 units along the screen's shorter side, so
    /// every size below is a part of that side and the layout reads the same on a desktop, a tablet or a phone.
    /// The HUD sits in the top corners and the start panel along the bottom: both stay out of the middle.
    /// The <see cref="BuildView"/> puts the Build button, the price and its message on the same canvas, with the parts made here.
    /// </remarks>
    public sealed class HudView : MonoBehaviour
    {
        /// <summary>The text that shows the goal's health, such as "Health 7/10".</summary>
        public const string HealthName = "HudHealth";

        /// <summary>The text that shows the money, such as "Money 50".</summary>
        public const string MoneyName = "HudMoney";

        /// <summary>The text that shows the wave, such as "Wave 2 of 3".</summary>
        public const string WaveName = "HudWave";

        /// <summary>The panel that says what to do, active only while the battle waits for its start.</summary>
        public const string StartPanelName = "StartPanel";

        /// <summary>The button in the start panel that starts the waves.</summary>
        public const string StartButtonName = "StartButton";

        /// <summary>The end screen, active only once the battle is won or lost.</summary>
        public const string EndPanelName = "EndPanel";

        /// <summary>The text of the end screen that says whether the battle was won or lost.</summary>
        public const string EndTitleName = "EndTitle";

        /// <summary>The text of the end screen with the health left.</summary>
        public const string EndHealthName = "EndHealth";

        /// <summary>The text of the end screen with how many UFOs were destroyed.</summary>
        public const string EndDestroyedName = "EndDestroyed";

        /// <summary>The button of the end screen that brings back a fresh level.</summary>
        public const string PlayAgainButtonName = "PlayAgainButton";

        /// <summary>Units of the canvas along the screen's shorter side.</summary>
        private const float Shorter = 1000f;

        [SerializeField, TextArea] private string instructions =
            "Keep the UFOs from the goal. Walk with WASD. Build a tower in front of you with E or the Build button. Press Start or Enter to send the first wave.";
        [SerializeField] private Color textColor = Color.white;
        [SerializeField] private Color outlineColor = new Color(0f, 0f, 0f, 0.85f);
        [SerializeField] private Color panelColor = new Color(0.08f, 0.1f, 0.16f, 0.8f);
        [SerializeField] private Color buttonColor = new Color(0.2f, 0.6f, 0.3f, 1f);
        [SerializeField] private Color buttonTextColor = Color.white;
        /// <summary>Size of the HUD's letters, in thousandths of the screen's shorter side.</summary>
        [SerializeField, Range(30, 80)] private int hudFontSize = 44;
        /// <summary>Size of the letters of the price and the message, in thousandths of the screen's shorter side.</summary>
        [SerializeField, Range(30, 44)] private int messageFontSize = 40;
        /// <summary>Size of the start panel's letters, in thousandths of the screen's shorter side.</summary>
        [SerializeField, Range(30, 60)] private int panelFontSize = 34;
        /// <summary>Size of the end title's letters, in thousandths of the screen's shorter side.</summary>
        [SerializeField, Range(85, 160)] private int titleFontSize = 100;
        /// <summary>How long a message shows, such as why a tower wasn't built, in seconds of real time.</summary>
        [SerializeField, Range(0.5f, 10f)] private float messageSeconds = 2f;

        private BattleView battleView;
        private Font font;
        private Text health, money, wave, endTitle, endHealth, endDestroyed;
        private GameObject startPanel, endPanel;
        private RectTransform canvasRect;

        /// <summary>How long a message shows, in seconds of real time. Spec: Specs/build-tower.md.</summary>
        public float MessageSeconds => messageSeconds;

        /// <summary>The canvas of the HUD, there once this view is awake.</summary>
        internal Transform Root => canvasRect;

        private void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            CreateUi();
        }

        private void Start()
        {
            battleView = FindAnyObjectByType<BattleView>();
            if (battleView == null) Debug.LogError("HudView found no BattleView, so the HUD has nothing to show.", this);
            Refresh();
        }

        // After the BattleView's Update, so a change shows in the frame it happens.
        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            FitStartPanel();
            var battle = battleView != null ? battleView.Battle : null;
            if (battle == null) return;
            Set(health, HudText.Health(battle));
            Set(money, HudText.Money(battle));
            Set(wave, HudText.Wave(battle));
            var waiting = battle.Phase == BattlePhase.Waiting;
            var over = battle.Phase == BattlePhase.Won || battle.Phase == BattlePhase.Lost;
            if (startPanel.activeSelf != waiting) startPanel.SetActive(waiting);
            if (endPanel.activeSelf != over) endPanel.SetActive(over);
            if (!over) return;
            Set(endTitle, HudText.Outcome(battle));
            Set(endHealth, HudText.HealthLeft(battle));
            Set(endDestroyed, HudText.Destroyed(battle));
        }

        internal static void Set(Text text, string words)
        {
            if (text.text != words) text.text = words;
        }

        private void OnStart()
        {
            ClearSelection();
            if (battleView != null) battleView.StartWaves();
            Refresh();
        }

        private void OnPlayAgain()
        {
            ClearSelection();
            if (battleView != null) battleView.PlayAgain();
            Refresh();
        }

        /// <summary>Leaves no button selected, so no Submit key can press it later.</summary>
        internal static void ClearSelection()
        {
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null) events.SetSelectedGameObject(null);
        }

        private void CreateUi()
        {
            var canvasObject = new GameObject("HudCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // Expand on a square reference: the scale is the shorter side over 1000.
            scaler.referenceResolution = new Vector2(Shorter, Shorter);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var root = canvasObject.transform;
            canvasRect = (RectTransform)root;

            // The end screen first, so the HUD is drawn over it and stays readable.
            endPanel = Panel(EndPanelName, root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 520f));
            endTitle = Label(EndTitleName, endPanel.transform, titleFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, textColor);
            Place(endTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(-40f, 130f));
            endHealth = Label(EndHealthName, endPanel.transform, hudFontSize, FontStyle.Normal, TextAnchor.MiddleCenter, textColor);
            Place(endHealth.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -175f), new Vector2(-40f, 60f));
            endDestroyed = Label(EndDestroyedName, endPanel.transform, hudFontSize, FontStyle.Normal, TextAnchor.MiddleCenter, textColor);
            Place(endDestroyed.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -245f), new Vector2(-40f, 60f));
            var playAgain = MakeButton(PlayAgainButtonName, "Play again", endPanel.transform);
            Place((RectTransform)playAgain.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(380f, 120f));
            playAgain.onClick.AddListener(OnPlayAgain);
            endPanel.SetActive(false);

            // Along the bottom, below the middle: as high as the quarter under the middle allows, at most 220.
            startPanel = Panel(StartPanelName, root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(1300f, 220f));
            var words = Label("Instructions", startPanel.transform, panelFontSize, FontStyle.Normal, TextAnchor.MiddleLeft, textColor);
            words.text = instructions;
            words.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(words.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-160f, 0f), new Vector2(-380f, -30f));
            var start = MakeButton(StartButtonName, "Start", startPanel.transform);
            Place((RectTransform)start.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(280f, 120f));
            start.onClick.AddListener(OnStart);

            // The HUD in the top corners: health and money on the left, the wave on the right.
            health = Label(HealthName, root, hudFontSize, FontStyle.Bold, TextAnchor.UpperLeft, textColor);
            Place(health.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -22f), new Vector2(420f, 60f));
            money = Label(MoneyName, root, hudFontSize, FontStyle.Bold, TextAnchor.UpperLeft, textColor);
            Place(money.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -88f), new Vector2(420f, 60f));
            wave = Label(WaveName, root, hudFontSize, FontStyle.Bold, TextAnchor.UpperRight, textColor);
            Place(wave.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -22f), new Vector2(420f, 60f));
        }

        private GameObject Panel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(parent, false);
            var image = panel.GetComponent<Image>();
            image.color = panelColor;
            image.raycastTarget = false;
            Place((RectTransform)panel.transform, anchorMin, anchorMax, pivot, position, size);
            return panel;
        }

        /// <summary>A text that looks like the HUD's, in slightly smaller letters: the price or the message.</summary>
        internal Text MakeText(string name, Transform parent, TextAnchor alignment) => Label(name, parent, messageFontSize, FontStyle.Bold, alignment, textColor);

        private Text Label(string name, Transform parent, int size, FontStyle style, TextAnchor alignment, Color color)
        {
            var o = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            o.transform.SetParent(parent, false);
            var text = o.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            // Every letter is drawn: none is cut off at the edge of its box.
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var outline = o.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        internal Button MakeButton(string name, string words, Transform parent)
        {
            var o = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            o.transform.SetParent(parent, false);
            var image = o.GetComponent<Image>();
            image.color = buttonColor;
            var button = o.GetComponent<Button>();
            button.targetGraphic = image;
            // No navigation, so a click doesn't leave the button selected: the UI's Submit (Enter, a gamepad's
            // south button) must never press Start or Play again. Specs/hud.md: no key does Play again.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var label = Label("Label", o.transform, hudFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, buttonTextColor);
            label.text = words;
            Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return button;
        }

        internal static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>
        /// Keeps the start panel inside the bottom quarter of the screen and inside its width, whatever the shape of
        /// the screen. Canvas units: the shorter side is 1000.
        /// </summary>
        private void FitStartPanel()
        {
            var screen = canvasRect.rect.size;
            var size = new Vector2(Mathf.Min(1300f, screen.x - 32f), Mathf.Min(220f, screen.y / 4f - 32f));
            var rect = (RectTransform)startPanel.transform;
            if (rect.sizeDelta != size) rect.sizeDelta = size;
        }
    }
}
