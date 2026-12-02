using System;
using UnityEngine;

namespace Essential.Transitions
{
    /// <summary>
    /// Covers and uncovers the screen without changing scene: for cutscenes,
    /// respawns, or moving the player while nobody can see.
    /// <code>
    /// await Fade.Out();
    /// player.position = checkpoint;
    /// await Fade.In();
    ///
    /// Fade.Out(0.5f, Color.white);                          // without waiting
    /// Fade.Out(onDone: () => player.position = checkpoint); // with a callback
    /// </code>
    ///
    /// A new fade replaces a running one and turns round from wherever it got to,
    /// so calling <see cref="In(float?, Color?, TransitionShape?, Texture, Action)"/>
    /// straight after an unawaited <see cref="Out(float?, Color?, TransitionShape?, Texture, Action)"/>
    /// never leaves the screen black. During a scene change from <see cref="Transition"/>,
    /// fades are ignored. UI input stays blocked for as long as any of the screen is covered.
    /// </summary>
    public static class Fade
    {
        /// <summary>How covered the screen is: 0 clear, 1 fully covered.</summary>
        public static float Amount => TransitionDriver.Coverage;

        /// <summary>True while the screen is fully covered.</summary>
        public static bool IsCovered => TransitionDriver.Coverage >= 1f;

        /// <summary>Covers the screen in the given style and leaves it covered.</summary>
        /// <param name="style">The look. Null uses the default style from the settings.</param>
        /// <param name="onDone">Called once the screen is covered, or when another fade replaces this one.</param>
        public static Awaitable Out(TransitionStyle style, Action onDone = null)
        {
            Transition.ResolveLooks(style, out var cover, out _);
            return TransitionDriver.Fade(cover, 1f, onDone);
        }

        /// <summary>
        /// Covers the screen and leaves it covered. Leave the options empty to use the
        /// default style from the settings; set any of them to change just that.
        /// </summary>
        /// <param name="durationSeconds">Real-time seconds to cover the whole screen.</param>
        /// <param name="mask">A greyscale mask to wipe with. Setting one implies <see cref="TransitionShape.Texture"/>.</param>
        /// <param name="onDone">Called once the screen is covered, or when another fade replaces this one.</param>
        public static Awaitable Out(float? durationSeconds = null, Color? color = null,
                                    TransitionShape? shape = null, Texture mask = null, Action onDone = null)
        {
            Transition.ResolveLooks(null, out var cover, out _);
            return TransitionDriver.Fade(cover.With(durationSeconds, color, shape, mask), 1f, onDone);
        }

        /// <summary>Uncovers the screen in the given style.</summary>
        /// <param name="style">The look. Null uses the default style from the settings.</param>
        /// <param name="onDone">Called once the screen is clear, or when another fade replaces this one.</param>
        public static Awaitable In(TransitionStyle style, Action onDone = null)
        {
            Transition.ResolveLooks(style, out _, out var reveal);
            return TransitionDriver.Fade(reveal, 0f, onDone);
        }

        /// <summary>
        /// Uncovers the screen. Leave the options empty to use the default style from
        /// the settings; set any of them to change just that. With no colour given, it
        /// uncovers in the colour already on screen, so <c>Fade.Out(color: Color.white)</c>
        /// then <c>Fade.In()</c> fades back from white.
        /// </summary>
        /// <param name="durationSeconds">Real-time seconds to uncover the whole screen.</param>
        /// <param name="mask">A greyscale mask to wipe with. Setting one implies <see cref="TransitionShape.Texture"/>.</param>
        /// <param name="onDone">Called once the screen is clear, or when another fade replaces this one.</param>
        public static Awaitable In(float? durationSeconds = null, Color? color = null,
                                   TransitionShape? shape = null, Texture mask = null, Action onDone = null)
        {
            Transition.ResolveLooks(null, out _, out var reveal);
            if (color == null && TransitionDriver.Coverage > 0f) color = TransitionDriver.CoverColor;

            return TransitionDriver.Fade(reveal.With(durationSeconds, color, shape, mask), 0f, onDone);
        }
    }
}
