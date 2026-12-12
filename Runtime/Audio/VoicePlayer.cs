using System.Collections.Generic;
using UnityEngine;

namespace Essential.Audio
{
    /// <summary>
    /// Plays voice lines one at a time from a queue, on one source of its own.
    ///
    /// The rules: a new line never interrupts the one playing, a line that is
    /// already playing or queued is not queued again, the line pauses while the
    /// game is paused (but not during hitstop or slow motion), and its pitch is
    /// never touched. Subtitle cues are read from the source's own playback
    /// position, so pausing and skipping keep them in step for free.
    /// </summary>
    internal sealed class VoicePlayer
    {
        struct Request
        {
            public AudioEntry Entry;
            public float VolumeScale;
            public bool IsPositional;
            public Transform Follow;
            public Vector3 LastPosition;
        }

        readonly AudioSource _source;
        readonly List<Request> _queue = new List<Request>();

        Request _current;
        bool _hasCurrent;
        bool _isPausedByGame;
        int _cueIndex = -1;
        int _startFrame;
        AudioListener _listener;

        internal VoicePlayer(AudioSource source)
        {
            _source = source;
            _source.pitch = 1f;
            _source.rolloffMode = AudioRolloffMode.Custom;

            // Distance never makes a voice line quieter. Positional lines only pan,
            // because a line with a subtitle on screen must always be heard.
            _source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, AnimationCurve.Constant(0f, 1f, 1f));
        }

        internal bool IsBusy => _hasCurrent;
        internal int QueuedCount => _queue.Count;
        internal AudioEntry CurrentLine => _hasCurrent ? _current.Entry : null;

        internal VoiceCue? CurrentCue
        {
            get
            {
                if (!_hasCurrent || _cueIndex < 0) return null;
                return _current.Entry.Cues[_cueIndex];
            }
        }

        internal float CurrentTimeSeconds => _hasCurrent ? _source.time : 0f;

        internal IEnumerable<AudioEntry> QueuedLines
        {
            get
            {
                foreach (var request in _queue) yield return request.Entry;
            }
        }

        /// <summary>Queues a line. False when the same line is already playing or queued.</summary>
        internal bool Enqueue(AudioEntry entry, Transform follow, float volumeScale)
        {
            if (IsPlayingOrQueued(entry)) return false;

            var request = new Request
            {
                Entry = entry,
                VolumeScale = volumeScale,
                IsPositional = follow != null,
                Follow = follow,
                LastPosition = follow != null ? follow.position : Vector3.zero
            };

            if (_hasCurrent)
            {
                _queue.Add(request);
                return true;
            }

            Start(request);
            return true;
        }

        /// <summary>Ends the current line now and starts the next one in the queue.</summary>
        internal void Skip()
        {
            if (!_hasCurrent) return;

            FinishCurrent();
            StartNextOrGoIdle();
        }

        /// <summary>Ends the current line and empties the queue.</summary>
        internal void StopAll()
        {
            var wasBusy = _hasCurrent || _queue.Count > 0;

            _queue.Clear();
            if (_hasCurrent) FinishCurrent();

            if (wasBusy) AudioManager.RaiseVoiceQueueEmptied();
        }

        internal void Tick()
        {
            if (!_hasCurrent) return;

            SyncPauseWithGame();
            if (_isPausedByGame) return;

            // A clip still loading reports not playing on its first frame, which must
            // not count as the line having finished.
            if (!_source.isPlaying && Time.frameCount > _startFrame)
            {
                FinishCurrent();
                StartNextOrGoIdle();
                return;
            }

            PlaceSource();
            UpdateCue();
        }

        internal void RefreshVolume()
        {
            if (_hasCurrent) _source.volume = VolumeFor(_current);
        }

        bool IsPlayingOrQueued(AudioEntry entry)
        {
            if (_hasCurrent && _current.Entry == entry) return true;

            for (int i = 0; i < _queue.Count; i++)
            {
                if (_queue[i].Entry == entry) return true;
            }

            return false;
        }

        void Start(Request request)
        {
            _current = request;
            _hasCurrent = true;
            _cueIndex = -1;
            _isPausedByGame = false;
            _startFrame = Time.frameCount;

            _source.clip = request.Entry.GetClip(0);
            _source.volume = VolumeFor(request);
            _source.loop = false;
            _source.time = 0f;
            PlaceSource();
            _source.Play();

            AudioManager.RaiseVoiceLineStarted(request.Entry);
            UpdateCue();
            SyncPauseWithGame();
        }

        void StartNextOrGoIdle()
        {
            if (_queue.Count == 0)
            {
                AudioManager.RaiseVoiceQueueEmptied();
                return;
            }

            var next = _queue[0];
            _queue.RemoveAt(0);
            Start(next);
        }

        void FinishCurrent()
        {
            var finished = _current.Entry;

            _source.Stop();
            _source.clip = null;
            _hasCurrent = false;
            _isPausedByGame = false;
            _current = default;

            if (_cueIndex >= 0)
            {
                _cueIndex = -1;
                AudioManager.RaiseVoiceCueChanged(null);
            }

            AudioManager.RaiseVoiceLineEnded(finished);
        }

        void SyncPauseWithGame()
        {
            var shouldPause = GameTime.IsPaused;
            if (shouldPause == _isPausedByGame) return;

            _isPausedByGame = shouldPause;
            if (shouldPause) _source.Pause();
            else _source.UnPause();
        }

        void UpdateCue()
        {
            var index = _current.Entry.CueIndexAt(_source.time);
            if (index == _cueIndex) return;

            _cueIndex = index;
            AudioManager.RaiseVoiceCueChanged(CurrentCue);
        }

        void PlaceSource()
        {
            if (!_current.IsPositional)
            {
                _source.transform.localPosition = Vector3.zero;
                _source.spatialBlend = 0f;
                return;
            }

            // A speaker destroyed mid-line finishes the line where it last stood.
            if (_current.Follow != null) _current.LastPosition = _current.Follow.position;

            _source.transform.position = _current.LastPosition;
            _source.spatialBlend = SpatialBlendAt(_current.LastPosition);
        }

        /// <summary>
        /// Fully 3D within the bank's near distance, plain 2D past its far distance,
        /// and a straight blend between, so a distant speaker is still clearly heard.
        /// </summary>
        float SpatialBlendAt(Vector3 position)
        {
            var listener = FindListener();
            if (listener == null) return 0f;

            var bank = AudioManager.Bank;
            var near = bank != null ? bank.VoiceNearDistance : 5f;
            var far = bank != null ? bank.VoiceFarDistance : 20f;

            var distance = Vector3.Distance(listener.transform.position, position);
            if (distance <= near) return 1f;
            if (distance >= far) return 0f;

            return 1f - (distance - near) / (far - near);
        }

        AudioListener FindListener()
        {
            if (_listener != null && _listener.isActiveAndEnabled) return _listener;

            // Searched only when the cached listener is gone, such as after a scene
            // change, not every frame. Unity has exactly one active listener.
            _listener = Object.FindAnyObjectByType<AudioListener>();
            return _listener;
        }

        static float VolumeFor(Request request)
        {
            return Mathf.Clamp01(AudioManager.MasterVolume * AudioManager.VoiceVolume
                                 * request.Entry.Volume * request.VolumeScale);
        }
    }
}
