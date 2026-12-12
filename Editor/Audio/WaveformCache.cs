using System.Collections.Generic;
using UnityEngine;

namespace Essential.Audio.Editor
{
    /// <summary>
    /// Draws a clip's waveform into a texture once and keeps it, so the cue editor
    /// can show where the pauses in a line are without re-reading the clip every repaint.
    /// </summary>
    internal static class WaveformCache
    {
        const int Width = 1024;
        const int Height = 64;

        static readonly Color Background = new Color(0.13f, 0.13f, 0.14f, 1f);
        static readonly Color Wave = new Color(1f, 0.62f, 0.25f, 1f);

        static readonly Dictionary<AudioClip, Texture2D> Textures = new Dictionary<AudioClip, Texture2D>();
        static readonly HashSet<AudioClip> Unreadable = new HashSet<AudioClip>();

        /// <summary>
        /// The clip's waveform, or null when its samples cannot be read (a streamed
        /// clip, for one). Callers draw a plain bar instead.
        /// </summary>
        internal static Texture2D For(AudioClip clip)
        {
            if (clip == null || Unreadable.Contains(clip)) return null;
            if (Textures.TryGetValue(clip, out var cached) && cached != null) return cached;

            var texture = Build(clip);
            if (texture == null)
            {
                Unreadable.Add(clip);
                return null;
            }

            Textures[clip] = texture;
            return texture;
        }

        static Texture2D Build(AudioClip clip)
        {
            var channels = Mathf.Max(1, clip.channels);
            var frames = clip.samples;
            if (frames <= 0) return null;

            var samples = new float[frames * channels];
            if (!clip.GetData(samples, 0)) return null;

            var peaks = new float[Width];
            for (int column = 0; column < Width; column++)
            {
                var start = (int)((long)column * frames / Width) * channels;
                var end = (int)((long)(column + 1) * frames / Width) * channels;

                var peak = 0f;
                for (int i = start; i < end; i++)
                {
                    var magnitude = Mathf.Abs(samples[i]);
                    if (magnitude > peak) peak = magnitude;
                }

                peaks[column] = Mathf.Clamp01(peak);
            }

            return Paint(peaks);
        }

        static Texture2D Paint(float[] peaks)
        {
            var pixels = new Color[Width * Height];
            var middle = Height * 0.5f;

            for (int x = 0; x < Width; x++)
            {
                var halfHeight = Mathf.Max(0.5f, peaks[x] * middle);
                for (int y = 0; y < Height; y++)
                {
                    pixels[y * Width + x] = Mathf.Abs(y + 0.5f - middle) <= halfHeight ? Wave : Background;
                }
            }

            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }
    }
}
