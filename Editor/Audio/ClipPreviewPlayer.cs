using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Essential.Audio.Editor
{
    /// <summary>
    /// Plays one clip in the editor, outside play mode, with a playhead that can be
    /// moved while stopped or playing. A hidden AudioSource plays in edit mode, which
    /// avoids Unity's internal preview API.
    /// </summary>
    /// <remarks>
    /// Every hidden source is destroyed before a domain reload, on quit and on a
    /// play mode change, and any left over from an earlier domain are swept on
    /// load, so none outlives the window that made it.
    /// </remarks>
    internal sealed class ClipPreviewPlayer
    {
        internal const string HostName = "[Essential.Audio Preview]";

        static readonly HashSet<ClipPreviewPlayer> Live = new HashSet<ClipPreviewPlayer>();

        AudioSource _source;
        AudioClip _clip;
        float _cursorSeconds;
        bool _isPaused;

        internal AudioClip Clip => _clip;
        internal bool IsPlaying => _source != null && _source.isPlaying;

        /// <summary>Where the playhead is: the live position while playing or paused, otherwise where it was left.</summary>
        internal float TimeSeconds
        {
            get
            {
                if (_source != null && (_source.isPlaying || _isPaused)) return _source.time;
                return _cursorSeconds;
            }
        }

        internal float LengthSeconds => _clip != null ? _clip.length : 0f;

        /// <summary>Points the player at a clip, stopping whatever was playing if it changes.</summary>
        internal void SetClip(AudioClip clip)
        {
            if (clip == _clip) return;

            Stop();
            _clip = clip;
            _cursorSeconds = 0f;
        }

        internal void Play()
        {
            if (_clip == null) return;

            EnsureSource();
            if (_isPaused)
            {
                _isPaused = false;
                _source.UnPause();
                return;
            }

            _source.clip = _clip;
            _source.time = Mathf.Clamp(_cursorSeconds, 0f, Mathf.Max(0f, _clip.length - 0.01f));
            _source.Play();
        }

        internal void Pause()
        {
            if (!IsPlaying) return;

            _isPaused = true;
            _source.Pause();
        }

        internal void Stop()
        {
            _isPaused = false;
            _cursorSeconds = 0f;
            if (_source != null) _source.Stop();
        }

        /// <summary>Moves the playhead. While playing, playback carries on from there.</summary>
        internal void Seek(float seconds)
        {
            _cursorSeconds = Mathf.Clamp(seconds, 0f, LengthSeconds);
            if (_source != null && (_source.isPlaying || _isPaused)) _source.time = Mathf.Min(_cursorSeconds, Mathf.Max(0f, LengthSeconds - 0.01f));
        }

        internal void Dispose()
        {
            Stop();
            if (_source != null) Object.DestroyImmediate(_source.gameObject);
            _source = null;
            Live.Remove(this);
        }

        void EnsureSource()
        {
            if (_source != null) return;

            var host = new GameObject(HostName) { hideFlags = HideFlags.HideAndDontSave };
            _source = host.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            Live.Add(this);
        }

        // ------------------------------------------------------------------
        // Leaks
        // ------------------------------------------------------------------

        [InitializeOnLoadMethod]
        static void HookLifetime()
        {
            // Anything with our name at load time belongs to an earlier domain.
            DestroyOrphans();

            AssemblyReloadEvents.beforeAssemblyReload += DisposeAll;
            EditorApplication.quitting += DisposeAll;
            EditorApplication.playModeStateChanged += _ => DisposeAll();
        }

        internal static void DisposeAll()
        {
            foreach (var player in new List<ClipPreviewPlayer>(Live)) player.Dispose();
            Live.Clear();
            DestroyOrphans();
        }

        /// <summary>Destroys hidden preview hosts that no live player owns. Returns how many.</summary>
        internal static int DestroyOrphans()
        {
            var destroyed = 0;
            foreach (var source in Resources.FindObjectsOfTypeAll<AudioSource>())
            {
                if (source == null || source.gameObject.name != HostName) continue;
                if (IsOwned(source)) continue;

                Object.DestroyImmediate(source.gameObject);
                destroyed++;
            }

            return destroyed;
        }

        static bool IsOwned(AudioSource source)
        {
            foreach (var player in Live)
            {
                if (player._source == source) return true;
            }

            return false;
        }
    }
}
