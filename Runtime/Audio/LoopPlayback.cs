using UnityEngine;

namespace Essential.Audio
{
    /// <summary>
    /// One play of an <see cref="SfxLoop"/>: the pooled source it borrowed and its
    /// fade. The runtime clears <see cref="Source"/> when it takes the source back,
    /// so a loop holding an old playback can never reach a source that has since
    /// been handed to another loop.
    /// </summary>
    internal sealed class LoopPlayback
    {
        public LoopPlayback(AudioRuntime runtime, SfxLoop owner, AudioSource source, AudioEntry entry)
        {
            Runtime = runtime;
            Owner = owner;
            Source = source;
            EntryPitch = entry.PickPitch();
            EntryVolume = entry.Volume;
            EntryDopplerLevel = entry.DopplerLevel;
        }

        public AudioRuntime Runtime { get; }
        public SfxLoop Owner { get; }
        public AudioSource Source { get; set; }
        public float EntryPitch { get; }
        public float EntryVolume { get; }
        public float EntryDopplerLevel { get; }
        public bool IsStopping { get; set; }

        /// <summary>0 to 1, multiplied into the volume while fading in or out.</summary>
        public float Fade { get; set; } = 1f;

        public float FadeTarget { get; set; } = 1f;
        public float FadePerSecond { get; set; }
    }
}
