using System;
using UnityEngine;

namespace Essential.Audio
{
    /// <summary>
    /// One subtitle inside a voice line. A cue shows from its start time until the
    /// next cue starts, and the last cue shows until the clip ends.
    /// </summary>
    [Serializable]
    public struct VoiceCue
    {
        [Tooltip("Seconds into the clip when this subtitle appears.")]
        [Min(0f)]
        [SerializeField] internal float _startSeconds;

        [Tooltip("Who is talking. Matches a name in the bank's speaker list, which sets its colour. Leave empty for no name.")]
        [SerializeField] internal string _speaker;

        [TextArea(1, 3)]
        [SerializeField] internal string _text;

        public VoiceCue(float startSeconds, string speaker, string text)
        {
            _startSeconds = startSeconds;
            _speaker = speaker;
            _text = text;
        }

        public float StartSeconds => _startSeconds;
        public string Speaker => _speaker;
        public string Text => _text;
        public bool HasSpeaker => !string.IsNullOrEmpty(_speaker);
    }
}
