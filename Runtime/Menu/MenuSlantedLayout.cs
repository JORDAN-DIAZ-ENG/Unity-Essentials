using UnityEngine;

namespace Essential.Menus
{
    /// <summary>
    /// A vertical layout group whose column leans with the theme's skew, so rows
    /// follow the slanted edge of a <see cref="MenuSkew"/> panel instead of
    /// standing straight inside it. Each child shifts sideways in proportion to its
    /// height above or below the panel's centre, using the same shear the panel's
    /// mesh gets, so the edges line up exactly. With a skew of 0 it is an ordinary
    /// vertical layout group.
    /// </summary>
    [ExecuteAlways]
    [AddComponentMenu("Essential/Menu/Menu Slanted Layout")]
    public sealed class MenuSlantedLayout : UnityEngine.UI.VerticalLayoutGroup
    {
        protected override void OnEnable()
        {
            base.OnEnable();
            MenuStack.ThemeChanged += HandleThemeChanged;
        }

        protected override void OnDisable()
        {
            MenuStack.ThemeChanged -= HandleThemeChanged;
            base.OnDisable();
        }

        // Unity lays out the horizontal axis before the vertical one, so by the time
        // this runs every child has its final x and y; the lean is added on top and
        // recomputed from scratch on every rebuild.
        public override void SetLayoutVertical()
        {
            base.SetLayoutVertical();

            float degrees = ThemeDegrees();
            if (Mathf.Approximately(degrees, 0f)) return;

            float shear = Mathf.Tan(degrees * Mathf.Deg2Rad);
            float centreY = rectTransform.rect.center.y;

            foreach (var child in rectChildren)
            {
                float childCentreY = child.localPosition.y + child.rect.center.y;
                var position = child.anchoredPosition;
                position.x += (childCentreY - centreY) * shear;
                child.anchoredPosition = position;
            }
        }

        void HandleThemeChanged() => SetDirty();

        static float ThemeDegrees()
        {
            var theme = Application.isPlaying ? MenuStack.Theme : Resources.Load<MenuTheme>(MenuTheme.ResourcePath);
            return theme != null ? theme.SkewDegrees : 0f;
        }
    }
}
