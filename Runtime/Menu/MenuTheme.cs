using TMPro;
using UnityEngine;

namespace Essential.Menus
{
    /// <summary>
    /// Everything about how menus look, move and sound, in one asset. Every themed
    /// component reads from the active theme, so swapping it restyles every menu
    /// at once. The same screens become a clean settings page or a skewed,
    /// staggered, Persona-style showpiece.
    ///
    /// Set the active theme with <see cref="MenuStack.Theme"/>. Without one, menus
    /// use the asset at <see cref="ResourcePath"/>, or these defaults.
    /// </summary>
    [CreateAssetMenu(fileName = "MenuTheme", menuName = "Essential/Menu Theme")]
    public sealed class MenuTheme : ScriptableObject
    {
        /// <summary>Where the default theme is loaded from, relative to any Resources folder.</summary>
        public const string ResourcePath = "Essential/MenuTheme";

        [Header("Colors")]
        [SerializeField] Color _backdrop = new Color(0f, 0f, 0f, 0.6f);
        [SerializeField] Color _panel = new Color(0.11f, 0.12f, 0.15f, 0.96f);
        [SerializeField] Color _panelAlt = new Color(0.17f, 0.19f, 0.23f, 1f);
        [Tooltip("Background of an item that is not selected. Transparent makes items look like plain text until the cursor lands on them.")]
        [SerializeField] Color _item = new Color(0.18f, 0.2f, 0.25f, 1f);
        [SerializeField] Color _accent = new Color(1f, 0.6f, 0.2f, 1f);
        [SerializeField] Color _text = new Color(0.93f, 0.94f, 0.96f, 1f);
        [Tooltip("Text on a selected item, which sits on the accent color.")]
        [SerializeField] Color _selectedText = new Color(0.08f, 0.08f, 0.1f, 1f);
        [SerializeField] Color _disabled = new Color(0.5f, 0.52f, 0.56f, 0.6f);

        [Header("Type")]
        [Tooltip("Leave empty to use TextMeshPro's default font.")]
        [SerializeField] TMP_FontAsset _titleFont;
        [SerializeField] TMP_FontAsset _bodyFont;
        [Min(1f)]
        [SerializeField] float _titleSize = 72f;
        [Min(1f)]
        [SerializeField] float _bodySize = 34f;
        [SerializeField] FontStyles _titleStyle = FontStyles.Bold;
        [SerializeField] FontStyles _bodyStyle = FontStyles.Normal;

        [Header("Shape")]
        [Tooltip("Sprite for panels and item backgrounds. Leave empty for flat rectangles. Nine-sliced sprites stretch cleanly.")]
        [SerializeField] Sprite _surfaceSprite;
        [Tooltip("Slant applied to every MenuSkew graphic, in degrees. 0 is square; -10 to -15 gives the Persona lean.")]
        [Range(-30f, 30f)]
        [SerializeField] float _skewDegrees;

        [Header("Screen Motion")]
        [SerializeField] MenuTransitionKind _transition = MenuTransitionKind.Fade;
        [Tooltip("Real-time seconds for a screen, or a single item, to arrive.")]
        [Range(0f, 2f)]
        [SerializeField] float _transitionSeconds = 0.22f;
        [Tooltip("Delay between one item starting its entrance and the next. 0 moves them together.")]
        [Range(0f, 0.3f)]
        [SerializeField] float _staggerSeconds = 0.03f;
        [SerializeField] EaseType _ease = EaseType.OutCubic;
        [Tooltip("Direction items slide in from with the Slide transition. (-1, 0) is from the left.")]
        [SerializeField] Vector2 _slideFrom = new Vector2(-1f, 0f);
        [Tooltip("How far items travel during a Slide transition, in canvas units.")]
        [Min(0f)]
        [SerializeField] float _slideDistance = 160f;

        [Header("Selection Motion")]
        [Tooltip("Scale of the selected item.")]
        [Range(0.5f, 2f)]
        [SerializeField] float _selectedScale = 1.04f;
        [Tooltip("How far the selected item shifts, in canvas units. A sideways nudge reads as 'stepping forward'.")]
        [SerializeField] Vector2 _selectedOffset = Vector2.zero;
        [Tooltip("Scale an item dips to when confirmed, before springing back.")]
        [Range(0.5f, 1.2f)]
        [SerializeField] float _pressScale = 0.92f;
        [Tooltip("How fast selection motion springs, in oscillations per second.")]
        [Min(0.1f)]
        [SerializeField] float _springFrequencyHz = 5f;
        [Tooltip("Low values bounce; values near 1 settle without overshoot.")]
        [Range(0.05f, 0.95f)]
        [SerializeField] float _springDampingRatio = 0.55f;
        [Tooltip("Pointing at an item with the mouse selects it, so mouse and pad share one highlight.")]
        [SerializeField] bool _hoverSelects = true;

        [Tooltip("Show MenuCursor highlights, which spring from item to item. Off hides every cursor.")]
        [SerializeField] bool _useCursor;

        [Header("Sounds (Essential.Audio keys, or anything MenuSounds.Player understands)")]
        [SerializeField] string _moveSound = string.Empty;
        [SerializeField] string _confirmSound = string.Empty;
        [SerializeField] string _backSound = string.Empty;
        [SerializeField] string _openSound = string.Empty;
        [SerializeField] string _errorSound = string.Empty;

        public TMP_FontAsset TitleFont => _titleFont;
        public TMP_FontAsset BodyFont => _bodyFont;
        public float TitleSize => _titleSize;
        public float BodySize => _bodySize;
        public FontStyles TitleStyle => _titleStyle;
        public FontStyles BodyStyle => _bodyStyle;
        public Color Text => _text;
        public Color SelectedText => _selectedText;
        public Color Disabled => _disabled;
        public Color Accent => _accent;
        public Color Panel => _panel;
        public Color Item => _item;
        public bool UseCursor => _useCursor;
        public Sprite SurfaceSprite => _surfaceSprite;
        public float SkewDegrees => _skewDegrees;
        public MenuTransitionKind Transition => _transition;
        public float TransitionSeconds => _transitionSeconds;
        public float StaggerSeconds => _staggerSeconds;
        public EaseType Ease => _ease;
        public Vector2 SlideFrom => _slideFrom;
        public float SlideDistance => _slideDistance;
        public float SelectedScale => _selectedScale;
        public Vector2 SelectedOffset => _selectedOffset;
        public float PressScale => _pressScale;
        public float SpringFrequencyHz => _springFrequencyHz;
        public float SpringDampingRatio => _springDampingRatio;
        public bool HoverSelects => _hoverSelects;

        public Color ColorFor(MenuStyleRole role)
        {
            switch (role)
            {
                case MenuStyleRole.Backdrop: return _backdrop;
                case MenuStyleRole.Panel: return _panel;
                case MenuStyleRole.PanelAlt: return _panelAlt;
                case MenuStyleRole.Accent: return _accent;
                default: return _text;
            }
        }

        public string SoundFor(MenuSound sound)
        {
            switch (sound)
            {
                case MenuSound.Move: return _moveSound;
                case MenuSound.Confirm: return _confirmSound;
                case MenuSound.Back: return _backSound;
                case MenuSound.Open: return _openSound;
                default: return _errorSound;
            }
        }

        // Theme assets are edited live during play; this pushes the change to every
        // menu on screen instead of waiting for the next screen to open.
        void OnValidate()
        {
            if (Application.isPlaying && MenuStack.Theme == this) MenuStack.NotifyThemeChanged();
        }
    }
}
