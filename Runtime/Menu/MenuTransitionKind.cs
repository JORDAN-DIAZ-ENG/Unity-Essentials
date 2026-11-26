namespace Essential.Menus
{
    /// <summary>How a screen and its items arrive and leave.</summary>
    public enum MenuTransitionKind
    {
        /// <summary>The screen fades; items stay put.</summary>
        Fade,
        /// <summary>The screen fades while its items slide in one after another from the theme's slide direction.</summary>
        Slide,
        /// <summary>The screen fades while growing from slightly smaller, like a popup.</summary>
        Scale
    }
}
