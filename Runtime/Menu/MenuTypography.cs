using TMPro;

namespace Essential.Menus
{
    internal static class MenuTypography
    {
        /// <summary>
        /// Applies a theme's font, size and style to a label. On an auto-sizing label
        /// the theme size becomes the ceiling rather than a fixed size, so a long
        /// string in a big, bold theme shrinks to fit instead of being cut off.
        /// </summary>
        public static void Apply(TMP_Text text, TMP_FontAsset font, float size, FontStyles style)
        {
            if (font != null) text.font = font;
            text.fontStyle = style;

            if (text.enableAutoSizing) text.fontSizeMax = size;
            else text.fontSize = size;
        }
    }
}
