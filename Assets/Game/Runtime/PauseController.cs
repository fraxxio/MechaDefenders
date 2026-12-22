using RoboDefenders.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RoboDefenders.Game
{
    /// <summary>
    /// Pauses and resumes the running level when the player presses the pause key (P), stops game
    /// time while paused, and shows the PAUSED label. Holds a Core PauseSwitch; the rule is there.
    /// Spec: Specs/pause-key.md.
    /// </summary>
    public sealed class PauseController : MonoBehaviour
    {
        /// <summary>The name of the object that shows the word PAUSED, active only while paused.</summary>
        public const string LabelName = "PausedLabel";

        [SerializeField] private Color labelColor = Color.white;

        private readonly PauseSwitch pause = new PauseSwitch();
        private GameInput input;
        private int pressesSeen;
        private GameObject label;

        /// <summary>True while the level is paused.</summary>
        public bool IsPaused => pause.IsPaused;

        private void Awake()
        {
            label = CreateLabel();
            Apply();
        }

        private void Start()
        {
            input = FindAnyObjectByType<GameInput>();
            pressesSeen = input != null ? input.PausePresses : 0;
        }

        private void Update()
        {
            if (input == null) return;
            // Counting presses keeps one press one flip, whichever of GameInput and this runs first.
            while (pressesSeen < input.PausePresses)
            {
                pressesSeen++;
                pause.Press();
            }
            Apply();
        }

        private void OnDestroy()
        {
            // Leaving the level never leaves the game without time.
            Time.timeScale = 1f;
        }

        private void Apply()
        {
            Time.timeScale = pause.TimeScale;
            if (label.activeSelf != pause.IsPaused) label.SetActive(pause.IsPaused);
        }

        private GameObject CreateLabel()
        {
            var canvasObject = new GameObject("PauseCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var labelObject = new GameObject(LabelName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelObject.transform.SetParent(canvasObject.transform, false);
            var rect = (RectTransform)labelObject.transform;
            // A box in the middle, 90% of the screen wide and 30% high; the word fills it as far as it fits.
            rect.anchorMin = new Vector2(0.05f, 0.35f);
            rect.anchorMax = new Vector2(0.95f, 0.65f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var text = labelObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = "PAUSED";
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = labelColor;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = 400;

            var outline = labelObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(3f, -3f);

            labelObject.SetActive(false);
            return labelObject;
        }
    }
}
