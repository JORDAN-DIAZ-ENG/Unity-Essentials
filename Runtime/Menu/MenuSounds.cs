using System;
using UnityEngine;

namespace Essential.Menus
{
    /// <summary>
    /// Where menu sounds go. Menus ask for a <see cref="MenuSound"/>, the theme turns
    /// it into a sound key, and <see cref="Player"/> plays the key. With
    /// Essential.Audio installed, a bridge points the player at AudioManager
    /// automatically; any other audio system can assign its own.
    /// </summary>
    public static class MenuSounds
    {
        /// <summary>Plays a sound key from the theme. Null means menus are silent.</summary>
        public static Action<string> Player { get; set; }

        public static void Play(MenuSound sound)
        {
            var player = Player;
            if (player == null) return;

            string key = MenuStack.Theme.SoundFor(sound);
            if (!string.IsNullOrEmpty(key)) player(key);
        }

        // Domain reload can be switched off in Enter Play Mode settings; the bridge
        // re-assigns the player in a later initialization phase.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Player = null;
    }
}
