using System;
using UnityEngine;

namespace Essential.Audio
{
    /// <summary>
    /// A named speaker for voice line subtitles, and the colour their name shows in.
    /// Lives on the bank because that is where cues are authored.
    /// </summary>
    [Serializable]
    public struct SpeakerStyle
    {
        [SerializeField] internal string _name;
        // No alpha: a new list entry starts fully transparent, which would draw an
        // invisible name that still pushes the rest of the line sideways.
        [ColorUsage(false)]
        [SerializeField] internal Color _color;

        public SpeakerStyle(string name, Color color)
        {
            _name = name;
            _color = color;
        }

        public string Name => _name;
        /// <summary>The name's colour, always fully opaque.</summary>
        public Color Color => new Color(_color.r, _color.g, _color.b, 1f);
    }
}
