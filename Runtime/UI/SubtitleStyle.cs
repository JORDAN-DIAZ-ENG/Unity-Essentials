using TMPro;
using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// How subtitles look: font, sizes, colours and the box behind them. Kept apart
    /// from <see cref="UITheme"/>, so dialogue can look different from the menus.
    ///
    /// The runtime loads the asset at <see cref="ResourcePath"/>, or uses these
    /// defaults. Create one with Tools > Essential > UI > Create Subtitle Style.
    /// Edits made during play show on the line on screen straight away.
    /// </summary>
    [CreateAssetMenu(fileName = "SubtitleStyle", menuName = "Essential/Subtitle Style")]
    public sealed class SubtitleStyle : ScriptableObject
    {
        /// <summary>Where the style is loaded from, relative to any Resources folder.</summary>
        public const string ResourcePath = "Essential/SubtitleStyle";

        static SubtitleStyle _current;
        static bool _isResolved;

        [Header("Text")]
        [Tooltip("Leave empty to use TextMeshPro's default font.")]
        [SerializeField] TMP_FontAsset _font;
        [SerializeField] FontStyles _fontStyle = FontStyles.Normal;
        [SerializeField] Color _textColor = Color.white;
        [SerializeField] TextAlignmentOptions _alignment = TextAlignmentOptions.Center;
        [Tooltip("The speaker name's colour when the bank gives that speaker none.")]
        [SerializeField] Color _speakerColor = new Color(1f, 0.78f, 0.3f, 1f);

        [Header("Sizes (the player's Subtitle Size setting)")]
        [Min(1f)]
        [SerializeField] float _smallSize = 28f;
        [Min(1f)]
        [SerializeField] float _mediumSize = 36f;
        [Min(1f)]
        [SerializeField] float _largeSize = 46f;

        [Header("Box")]
        [SerializeField] Color _background = new Color(0f, 0f, 0f, 0.75f);
        [Tooltip("Optional. A sprite with borders is drawn sliced, for rounded corners or a frame.")]
        [SerializeField] Sprite _backgroundSprite;
        [Tooltip("Share of the screen width the box takes up.")]
        [Range(0.2f, 1f)]
        [SerializeField] float _width = 0.6f;
        [SerializeField] Vector2 _padding = new Vector2(32f, 16f);
        [Tooltip("Gap between the bottom of the screen (or its safe area) and the box, in canvas units.")]
        [Min(0f)]
        [SerializeField] float _bottomMargin = 64f;

        [Header("Custom box")]
        [Tooltip("Your own subtitle box: a prefab with a Subtitle View on its root. Leave empty for the built-in one. " +
                 "A custom box keeps its own look; only the font size above is applied to it.")]
        [SerializeField] SubtitleView _prefab;

        /// <summary>The active style. Resolved from Resources on first use, falling back to built-in defaults.</summary>
        public static SubtitleStyle Current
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
                RestyleLiveSubtitle();
            }
        }

        public TMP_FontAsset Font => _font;
        public FontStyles FontStyle => _fontStyle;
        public Color TextColor => _textColor;
        public TextAlignmentOptions Alignment => _alignment;
        public Color SpeakerColor => _speakerColor;
        public Color Background => _background;
        public Sprite BackgroundSprite => _backgroundSprite;
        public float Width => _width;
        public Vector2 Padding => _padding;
        public float BottomMargin => _bottomMargin;
        public SubtitleView Prefab => _prefab;

        public float SizeFor(SubtitleSize size)
        {
            switch (size)
            {
                case SubtitleSize.Small: return _smallSize;
                case SubtitleSize.Large: return _largeSize;
                default: return _mediumSize;
            }
        }

        static void Resolve()
        {
            _isResolved = true;
            _current = Resources.Load<SubtitleStyle>(ResourcePath);
            if (_current != null) return;

            _current = CreateInstance<SubtitleStyle>();
            _current.name = "SubtitleStyle (Defaults)";
            _current.hideFlags = HideFlags.DontSave;
        }

        static void RestyleLiveSubtitle()
        {
            var runtime = UIRuntime.Existing;
            if (runtime != null) runtime.Subtitles.Restyle();
        }

        // Edited live during play: push the change to the line on screen.
        void OnValidate()
        {
            if (Application.isPlaying && _isResolved && _current == this) RestyleLiveSubtitle();
        }

        // Domain reload can be switched off in Enter Play Mode settings, in which case
        // statics survive between play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _current = null;
            _isResolved = false;
        }
    }
}
