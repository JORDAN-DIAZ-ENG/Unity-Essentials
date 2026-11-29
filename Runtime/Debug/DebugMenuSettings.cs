using UnityEngine;
using UnityEngine.Serialization;

namespace Essential.Debugging
{
    /// <summary>
    /// How the debug menu opens and looks. Optional: without an asset at
    /// <see cref="ResourcePath"/>, the menu runs on the defaults below.
    /// </summary>
    [CreateAssetMenu(fileName = "DebugMenuSettings", menuName = "Essential/Debug Menu Settings")]
    public sealed class DebugMenuSettings : ScriptableObject
    {
        /// <summary>
        /// Where the runtime looks for the settings. Relative to any Resources
        /// folder, so the asset belongs at <c>Assets/Resources/Essential/DebugMenuSettings.asset</c>.
        /// </summary>
        public const string ResourcePath = "Essential/DebugMenuSettings";

        [Header("Opening")]
        [Tooltip("Keyboard key that opens and closes the menu.")]
        [SerializeField] KeyCode _toggleKey = KeyCode.BackQuote;

        [Tooltip("Clicking both sticks in together (L3 + R3) on a gamepad opens and closes the menu.")]
        [SerializeField] bool _gamepadToggle = true;

        [Tooltip("Open the menu as soon as play starts.")]
        [SerializeField] bool _openOnStart;

        [Tooltip("Free and show the cursor while the menu is open, then put it back. Needed in games that lock the mouse.")]
        [SerializeField] bool _freeCursorWhileOpen = true;

        [Tooltip("Switch the game's mouse off while the menu is open, so clicking and dragging in the menu doesn't also aim, look or shoot. Works on Input System mice; the legacy Input Manager can't be blocked, so check DebugMenu.IsOpen there.")]
        [SerializeField] bool _blockGameMouseWhileOpen = true;

        [Header("Look")]
        [Tooltip("Size multiplier for the whole menu. 0 scales automatically with screen height, so it reads the same at 1080p and 4K.")]
        [Range(0f, 4f)]
        [SerializeField] float _uiScale;

        [SerializeField] Color _accentColor = new Color(1f, 0.58f, 0.2f);

        [Tooltip("Pin the Stats / Frame panel the first time the game runs, so FPS is on screen from the start. Ignored once any pin layout has been saved.")]
        [FormerlySerializedAs("_showStatsOverlay")]
        [SerializeField] bool _pinFrameStatsOnFirstRun;

        public KeyCode ToggleKey => _toggleKey;
        public bool GamepadToggle => _gamepadToggle;
        public bool OpenOnStart => _openOnStart;
        public bool FreeCursorWhileOpen => _freeCursorWhileOpen;
        public bool BlockGameMouseWhileOpen => _blockGameMouseWhileOpen;
        public float UiScale => _uiScale;
        public Color AccentColor => _accentColor;
        public bool PinFrameStatsOnFirstRun => _pinFrameStatsOnFirstRun;
    }
}
