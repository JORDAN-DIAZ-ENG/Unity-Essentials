using TMPro;
using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// Ties a graphic to a role in the theme: a backdrop, a panel, an accent stripe,
    /// a title, body text. It repaints whenever the theme changes. Put it on every
    /// non-interactive graphic in a screen or popup; interactive items are styled by
    /// <see cref="MenuItem"/>.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.UI.Graphic))]
    [DisallowMultipleComponent]
    [ExecuteAlways]
    [AddComponentMenu("Essential/UI/UI Style")]
    public sealed class UIStyle : MonoBehaviour
    {
        [SerializeField] UIStyleRole _role = UIStyleRole.Panel;

        [Tooltip("Multiplied onto the theme color, to fade a stripe or tint a second panel without a new role.")]
        [SerializeField] Color _tint = Color.white;

        [Tooltip("Text only: a font size to use instead of the theme's title or body size. 0 uses the theme's.")]
        [Min(0f)]
        [SerializeField] float _sizeOverride;

        UnityEngine.UI.Graphic _graphic;

        public UIStyleRole Role
        {
            get => _role;
            set
            {
                _role = value;
                Apply();
            }
        }

        /// <summary>A font size to use instead of the theme's. 0 uses the theme's.</summary>
        public float SizeOverride
        {
            get => _sizeOverride;
            set
            {
                _sizeOverride = Mathf.Max(0f, value);
                Apply();
            }
        }

        void OnEnable()
        {
            _graphic = GetComponent<UnityEngine.UI.Graphic>();
            UITheme.Changed += Apply;
            Apply();
        }

        void OnDisable() => UITheme.Changed -= Apply;

#if UNITY_EDITOR
        void OnValidate()
        {
            if (isActiveAndEnabled) Apply();
        }
#endif

        void Apply()
        {
            if (_graphic == null) _graphic = GetComponent<UnityEngine.UI.Graphic>();

            // Outside play mode there is no active theme; the edit-time preview uses
            // the project's default theme asset, if there is one.
            var theme = Application.isPlaying ? UITheme.Current : UITheme.LoadEditTimePreview();
            if (theme == null) return;

            _graphic.color = theme.ColorFor(_role) * _tint;

            if (_graphic is TMP_Text text) ApplyType(text, theme);
            else if (_graphic is UnityEngine.UI.Image image) ApplySurface(image, theme);
        }

        void ApplyType(TMP_Text text, UITheme theme)
        {
            bool isTitle = _role == UIStyleRole.Title;
            float themeSize = isTitle ? theme.TitleSize : theme.BodySize;
            UITypography.Apply(text,
                               isTitle ? theme.TitleFont : theme.BodyFont,
                               _sizeOverride > 0f ? _sizeOverride : themeSize,
                               isTitle ? theme.TitleStyle : theme.BodyStyle);
        }

        void ApplySurface(UnityEngine.UI.Image image, UITheme theme)
        {
            // The backdrop is always a flat full-screen dim.
            if (_role == UIStyleRole.Backdrop || theme.SurfaceSprite == null) return;

            image.sprite = theme.SurfaceSprite;
            image.type = theme.SurfaceSprite.border.sqrMagnitude > 0f
                ? UnityEngine.UI.Image.Type.Sliced
                : UnityEngine.UI.Image.Type.Simple;
        }
    }
}
