using TMPro;
using UnityEngine;

namespace Essential.Menus
{
    /// <summary>
    /// Ties a graphic to a role in the theme: a backdrop, a panel, an accent stripe,
    /// a title, body text. It repaints whenever the theme changes. Put it on every
    /// non-interactive graphic in a screen; interactive items are styled by
    /// <see cref="MenuItem"/>.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.UI.Graphic))]
    [DisallowMultipleComponent]
    [ExecuteAlways]
    [AddComponentMenu("Essential/Menu/Menu Style")]
    public sealed class MenuStyle : MonoBehaviour
    {
        [SerializeField] MenuStyleRole _role = MenuStyleRole.Panel;

        [Tooltip("Multiplied onto the theme color, to fade a stripe or tint a second panel without a new role.")]
        [SerializeField] Color _tint = Color.white;

        UnityEngine.UI.Graphic _graphic;

        public MenuStyleRole Role
        {
            get => _role;
            set
            {
                _role = value;
                Apply();
            }
        }

        void OnEnable()
        {
            _graphic = GetComponent<UnityEngine.UI.Graphic>();
            MenuStack.ThemeChanged += Apply;
            Apply();
        }

        void OnDisable() => MenuStack.ThemeChanged -= Apply;

#if UNITY_EDITOR
        void OnValidate()
        {
            if (isActiveAndEnabled) Apply();
        }
#endif

        void Apply()
        {
            if (_graphic == null) _graphic = GetComponent<UnityEngine.UI.Graphic>();

            // Outside play mode there is no stack; the edit-time preview uses the
            // project's default theme asset, if there is one.
            var theme = Application.isPlaying ? MenuStack.Theme : Resources.Load<MenuTheme>(MenuTheme.ResourcePath);
            if (theme == null) return;

            _graphic.color = theme.ColorFor(_role) * _tint;

            if (_graphic is TMP_Text text) ApplyType(text, theme);
            else if (_graphic is UnityEngine.UI.Image image) ApplySurface(image, theme);
        }

        void ApplyType(TMP_Text text, MenuTheme theme)
        {
            bool isTitle = _role == MenuStyleRole.Title;
            MenuTypography.Apply(text,
                                 isTitle ? theme.TitleFont : theme.BodyFont,
                                 isTitle ? theme.TitleSize : theme.BodySize,
                                 isTitle ? theme.TitleStyle : theme.BodyStyle);
        }

        void ApplySurface(UnityEngine.UI.Image image, MenuTheme theme)
        {
            // The backdrop is always a flat full-screen dim.
            if (_role == MenuStyleRole.Backdrop || theme.SurfaceSprite == null) return;

            image.sprite = theme.SurfaceSprite;
            image.type = theme.SurfaceSprite.border.sqrMagnitude > 0f
                ? UnityEngine.UI.Image.Type.Sliced
                : UnityEngine.UI.Image.Type.Simple;
        }
    }
}
