namespace Essential.Transitions
{
    /// <summary>How the cover spreads across the screen.</summary>
    public enum TransitionShape
    {
        // Serialized by index on style assets: append, never reorder.

        /// <summary>The whole screen fades evenly.</summary>
        Fade,

        /// <summary>A circle closes in on the centre of the screen.</summary>
        Circle,

        /// <summary>Sweeps across from the left edge.</summary>
        Horizontal,

        /// <summary>Sweeps down from the top edge.</summary>
        Vertical,

        /// <summary>Sweeps in from the top-left corner.</summary>
        Diagonal,

        /// <summary>Covers in soft, random blotches.</summary>
        Dissolve,

        /// <summary>
        /// Follows a greyscale mask texture: dark pixels cover first, white ones last.
        /// Any shape can be drawn this way.
        /// </summary>
        Texture
    }
}
