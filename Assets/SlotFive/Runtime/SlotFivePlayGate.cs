using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>
    /// "PLAY" gate for the UI compare scenes (SlotFive_UI_Drive / SlotFive_UI_Local, made by
    /// Slot Five → Build UI Compare Scenes). The board and HUD are shown, but the match is held: SlotFiveGame is disabled
    /// (no keys, no pointer, no clock, so no foe turn) and a transparent blocker eats clicks on its buttons. A big PLAY
    /// button at the top centre of the 540x960 stage (mouse / touch, or Enter / Space) hides the gate and starts the
    /// match. Only these scenes carry this component; SlotFive.unity runs as before.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class SlotFivePlayGate : MonoBehaviour
    {
        public const string RootName = "PlayGate";

        public SlotFiveGame game;
        public string caption = "PLAY";
        [Tooltip("Button rect in stage px (top-left origin, y down) of the 540x960 stage.")]
        public Rect buttonRect = new Rect(160, 14, 220, 76);
        public Color buttonColor = new Color(1f, 0.77f, 0.24f, 1f);
        public Color captionColor = new Color(0.10f, 0.07f, 0f, 1f);
        [Range(16, 72)] public int fontSize = 44;
        [Tooltip("Darken the stage under the gate (0 = no tint).")]
        [Range(0f, 0.8f)] public float dim = 0.25f;

        /// <summary>True once PLAY was pressed (the match then runs).</summary>
        public bool Started { get; private set; }
        public Button PlayButton { get; private set; }

        private GameObject _root;
        private bool _pendingStart;

        private void Awake()
        {
            if (game == null) game = FindObjectOfType<SlotFiveGame>();
            if (game != null) game.enabled = false;     // Awake of SlotFiveGame still runs: UI built and bound, match set up
        }

        private void Start()
        {
            if (game == null || game.Stage == null) { Debug.LogError("[SlotFive] PlayGate: không thấy SlotFiveGame / Stage."); return; }
            _root = SlotFiveUi.Node(RootName, game.Stage).gameObject;
            SlotFiveUi.Fill((RectTransform)_root.transform);
            _root.transform.SetAsLastSibling();

            var blocker = _root.AddComponent<Image>();
            blocker.color = new Color(0, 0, 0, dim);
            blocker.raycastTarget = true;               // nothing behind the gate can be clicked

            PlayButton = SlotFiveUi.Button("sf-play", _root.transform, buttonRect, caption, fontSize, buttonColor, captionColor,
                out var label, out _);
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1, 1, 1, 0.35f);
            PlayButton.onClick.AddListener(Begin);
            game.Step(0f);                              // draw the initial board / HUD without advancing the clock
        }

        private void Update()
        {
            if (Started || game == null) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                Begin();
            else if (!_pendingStart)
                game.Step(0f);
        }

        /// <summary>Hides the gate and starts the match (button, keys, or tools / tests).</summary>
        public void Begin()
        {
            if (Started || _pendingStart) return;
            _pendingStart = true;
            if (_root != null) _root.SetActive(false);
        }

        private void LateUpdate()
        {
            // Enable after this frame's input, so the key / click that pressed PLAY is not also read as a game input.
            if (!_pendingStart) return;
            _pendingStart = false;
            Started = true;
            if (game != null) game.enabled = true;
        }
    }
}
