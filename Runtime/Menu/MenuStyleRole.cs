namespace Essential.Menus
{
    /// <summary>What a styled graphic is, so the theme knows which color, font or sprite it gets.</summary>
    public enum MenuStyleRole
    {
        /// <summary>The full-screen dim behind a menu.</summary>
        Backdrop,
        /// <summary>The main surface menus sit on.</summary>
        Panel,
        /// <summary>A secondary surface: headers, sidebars, stripes.</summary>
        PanelAlt,
        /// <summary>The theme's signature color, for bars, underlines and highlights.</summary>
        Accent,
        /// <summary>Screen titles.</summary>
        Title,
        /// <summary>Everything else that is text.</summary>
        Body
    }
}
