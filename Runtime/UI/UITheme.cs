using System;
using TMPro;
using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// Everything about how menus and popups look, move and sound, in one asset.
    /// Every themed component reads from the active theme, so swapping it restyles
    /// every menu, dialog, toast and banner at once. The same screens become a clean
    /// settings page or a skewed, staggered, Persona-style showpiece.
    ///
    /// Set the active theme with <see cref="Current"/>. Without one, the UI uses the
    /// asset at <see cref="ResourcePath"/>, or these defaults.
    /// </summary>
    [CreateAssetMenu(fileName = "UITheme", menuName = "Essential/UI Theme")]
    public sealed class UITheme : ScriptableObject
    {
        /// <summary>Where the default theme is loaded from, relative to any Resources folder.</summary>
        public const string ResourcePath = "Essential/UITheme";

        // Where Essential.Menu kept its default theme before it became Essential.UI.
        // Still read, so a project that upgrades keeps its look until the asset is renamed.
        const string LegacyResourcePath = "Essential/MenuTheme";

        static UITheme _current;
        static bool _isResolved;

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
        [Tooltip("Slant applied to every UISkew graphic, in degrees. 0 is square; -10 to -15 gives the Persona lean.")]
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

        [Header("Dialogs")]
        [Tooltip("The dialog Popup.Confirm opens. Leave empty for the built-in one, which this theme styles.")]
        [SerializeField] MenuConfirm _confirmPrefab;
        [Tooltip("Pause the game while a confirm dialog is open.")]
        [SerializeField] bool _confirmPausesGame = true;

        [Header("Toasts")]
        [Tooltip("The toast Popup.Toast shows. Leave empty for the built-in one.")]
        [SerializeField] ToastView _toastPrefab;
        [SerializeField] ScreenCorner _toastCorner = ScreenCorner.TopRight;
        [Tooltip("Real-time seconds a toast stays before fading.")]
        [Min(0.1f)]
        [SerializeField] float _toastSeconds = 2.5f;
        [Tooltip("Toasts on screen at once. Later ones wait their turn.")]
        [Range(1, 8)]
        [SerializeField] int _maxToasts = 3;

        [Header("Banners")]
        [Tooltip("The banner Popup.Banner shows. Leave empty for the built-in one.")]
        [SerializeField] BannerView _bannerPrefab;
        [Tooltip("Real-time seconds a banner holds before leaving.")]
        [Min(0.1f)]
        [SerializeField] float _bannerSeconds = 1.6f;
        [Tooltip("With Essential.Juice, give the camera a light shake as a banner lands.")]
        [SerializeField] bool _bannerShakes = true;

        [Header("Floating Text")]
        [Tooltip("The label Popup.Float spawns. Leave empty for the built-in one.")]
        [SerializeField] FloatTextView _floatTextPrefab;
        [Min(1f)]
        [SerializeField] float _floatSize = 44f;
        [Tooltip("How far floating text rises, in canvas units.")]
        [Min(0f)]
        [SerializeField] float _floatRiseDistance = 90f;
        [Tooltip("Game-time seconds floating text lives. Game time, so hitstop and pause freeze it with the action.")]
        [Min(0.1f)]
        [SerializeField] float _floatSeconds = 0.9f;
        [SerializeField] Color _floatDefault = new Color(0.95f, 0.96f, 0.98f, 1f);
        [SerializeField] Color _floatDamage = new Color(1f, 0.32f, 0.28f, 1f);
        [SerializeField] Color _floatHeal = new Color(0.35f, 0.95f, 0.45f, 1f);
        [SerializeField] Color _floatCritical = new Color(1f, 0.82f, 0.2f, 1f);
        [SerializeField] Color _floatPickup = new Color(0.4f, 0.8f, 1f, 1f);

        [Header("Tooltips")]
        [Tooltip("The tooltip box. Leave empty for the built-in one.")]
        [SerializeField] TooltipView _tooltipPrefab;
        [Tooltip("Real-time seconds the pointer or selection rests before a tooltip shows.")]
        [Range(0f, 2f)]
        [SerializeField] float _tooltipDelaySeconds = 0.35f;

        [Header("Sounds (Essential.Audio keys, or anything UISounds.Player understands)")]
        [SerializeField] string _moveSound = string.Empty;
        [SerializeField] string _confirmSound = string.Empty;
        [SerializeField] string _backSound = string.Empty;
        [SerializeField] string _openSound = string.Empty;
        [SerializeField] string _errorSound = string.Empty;
        [SerializeField] string _toastSound = string.Empty;
        [SerializeField] string _bannerSound = string.Empty;

        /// <summary>Raised when the active theme changes, so styled components can restyle.</summary>
        public static event Action Changed;

        /// <summary>
        /// The active theme. Resolved from Resources on first use, falling back to
        /// built-in defaults. Assigning it restyles every open menu and popup immediately.
        /// </summary>
        public static UITheme Current
        {
            get
            {
                if (!_isResolved) Resolve();
                return _current;
            }
            set
            {
                if (value == null) return;

                _current = value;
                _isResolved = true;
                NotifyChanged();
            }
        }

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

        public MenuConfirm ConfirmPrefab => _confirmPrefab;
        public bool ConfirmPausesGame => _confirmPausesGame;
        public ToastView ToastPrefab => _toastPrefab;
        public ScreenCorner ToastCorner => _toastCorner;
        public float ToastSeconds => _toastSeconds;
        public int MaxToasts => _maxToasts;
        public BannerView BannerPrefab => _bannerPrefab;
        public float BannerSeconds => _bannerSeconds;
        public bool BannerShakes => _bannerShakes;
        public FloatTextView FloatTextPrefab => _floatTextPrefab;
        public float FloatSize => _floatSize;
        public float FloatRiseDistance => _floatRiseDistance;
        public float FloatSeconds => _floatSeconds;
        public TooltipView TooltipPrefab => _tooltipPrefab;
        public float TooltipDelaySeconds => _tooltipDelaySeconds;

        public Color ColorFor(UIStyleRole role)
        {
            switch (role)
            {
                case UIStyleRole.Backdrop: return _backdrop;
                case UIStyleRole.Panel: return _panel;
                case UIStyleRole.PanelAlt: return _panelAlt;
                case UIStyleRole.Accent: return _accent;
                default: return _text;
            }
        }

        public Color ColorFor(FloatStyle style)
        {
            switch (style)
            {
                case FloatStyle.Damage: return _floatDamage;
                case FloatStyle.Heal: return _floatHeal;
                case FloatStyle.Critical: return _floatCritical;
                case FloatStyle.Pickup: return _floatPickup;
                default: return _floatDefault;
            }
        }

        public string SoundFor(UISound sound)
        {
            switch (sound)
            {
                case UISound.Move: return _moveSound;
                case UISound.Confirm: return _confirmSound;
                case UISound.Back: return _backSound;
                case UISound.Open: return _openSound;
                case UISound.Toast: return _toastSound;
                case UISound.Banner: return _bannerSound;
                default: return _errorSound;
            }
        }

        internal static void NotifyChanged() => Changed?.Invoke();

        static void Resolve()
        {
            _isResolved = true;
            _current = Resources.Load<UITheme>(ResourcePath);
            if (_current == null) _current = Resources.Load<UITheme>(LegacyResourcePath);
            if (_current != null) return;

            _current = CreateInstance<UITheme>();
            _current.name = "UITheme (Defaults)";
            _current.hideFlags = HideFlags.DontSave;
        }

        /// <summary>The theme to preview with outside play mode: the project's default asset, if there is one.</summary>
        internal static UITheme LoadEditTimePreview()
        {
            var theme = Resources.Load<UITheme>(ResourcePath);
            return theme != null ? theme : Resources.Load<UITheme>(LegacyResourcePath);
        }

        // Theme assets are edited live during play; this pushes the change to every
        // menu on screen instead of waiting for the next screen to open.
        void OnValidate()
        {
            if (Application.isPlaying && _isResolved && _current == this) NotifyChanged();
        }

        // Domain reload can be switched off in Enter Play Mode settings, in which case
        // statics survive between play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _current = null;
            _isResolved = false;
            Changed = null;
        }
    }
}
