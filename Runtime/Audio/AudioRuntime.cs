using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Essential.Audio
{
    /// <summary>
    /// The scene-side half of the audio system: owns the AudioSources, the voice
    /// pool, the loop sources and the music crossfade coroutines.
    ///
    /// It builds itself on first use, so a project never has to place a prefab or
    /// remember to add a manager to the first scene. Game code talks to
    /// <see cref="AudioManager"/> and should not need to touch this type.
    /// </summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class AudioRuntime : MonoBehaviour
    {
        const string GameObjectName = "[Essential.Audio]";

        static AudioRuntime _instance;
        static bool _quitting;

        /// <summary>
        /// One source the warp can bend: its low-pass filter, the pitch it would
        /// play at unwarped, when its current sound started, and whether that sound
        /// is exempt from the warp. Music and loops always warp.
        /// </summary>
        sealed class WarpTarget
        {
            public AudioSource Source;
            public AudioLowPassFilter Filter;
            public float BasePitch = 1f;
            public bool AlwaysWarps;
            public int StartFrame;
            public bool IsExempt;
            public float MuffleCutoffHz = AudioManager.NoFilterCutoffHz;
        }

        const float FullyMuffledCutoffHz = 600f;

        readonly List<WarpTarget> _warpTargets = new List<WarpTarget>();
        readonly Dictionary<AudioSource, WarpTarget> _warpTargetBySource = new Dictionary<AudioSource, WarpTarget>();

        AudioBank _bank;
        AudioSource[] _sfxVoices;
        int _nextVoice;

        // Loops never share the one-shot voices. Their sources come from their own
        // free list, which grows on demand, so neither kind can starve the other.
        const int LoopCountWorthWarning = 16;
        readonly List<LoopPlayback> _liveLoops = new List<LoopPlayback>();
        readonly Stack<AudioSource> _freeLoopSources = new Stack<AudioSource>();
        int _loopSourcesCreated;
        bool _warnedAboutLoopCount;

        // Two music sources so one can fade out while the other fades in.
        AudioSource _bgmA;
        AudioSource _bgmB;
        bool _usingA = true;

        BgmHandle _activeHandle;
        Coroutine _watchRoutine;
        Coroutine _fadeInRoutine;
        Coroutine _fadeOutRoutine;
        bool _bgmPaused;

        // The per-track volume the caller asked for, kept separate from the mixed
        // result so that changing master volume mid-track recomputes correctly.
        float _bgmScale = 1f;

        // Voice lines get a source of their own, outside the warp and the one-shot
        // pool, so a burst of effects can never steal a line mid-sentence.
        AudioSource _voiceSource;
        VoicePlayer _voice;

        // How far the music is ducked under voice right now: 1 is full volume.
        float _bgmDuck = 1f;

        float BgmTargetVolume => BgmVolumeFor(_bgmScale) * _bgmDuck;

        AudioSource ActiveBgm => _usingA ? _bgmA : _bgmB;

        internal AudioBank Bank
        {
            get => _bank;
            set
            {
                _bank = value;
                if (_bank != null) RebuildVoices();
            }
        }

        internal VoicePlayer Voice => _voice;

        internal bool IsBgmPlaying
        {
            get
            {
                var source = ActiveBgm;
                return source != null && (source.isPlaying || _bgmPaused);
            }
        }

        // ------------------------------------------------------------------
        // Lifetime
        // ------------------------------------------------------------------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Domain reload can be switched off in Enter Play Mode settings, in
            // which case statics survive between sessions and would point at a
            // destroyed object. Clear them at the start of every play session.
            _instance = null;
            _quitting = false;
        }

        /// <summary>
        /// The runtime if it already exists, without building one. Queries and stop
        /// calls use this so that merely asking whether music is playing does not
        /// spawn the audio object.
        /// </summary>
        internal static AudioRuntime Existing => _instance;

        /// <summary>
        /// Returns the live runtime, creating it if this is the first sound of the
        /// session. Returns null while the application is shutting down, so that an
        /// OnDestroy handler playing a sound cannot resurrect it.
        /// </summary>
        internal static AudioRuntime Get()
        {
            if (_instance != null) return _instance;
            if (_quitting || !Application.isPlaying) return null;

            var host = new GameObject(GameObjectName);
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<AudioRuntime>();
            return _instance;
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            if (_bank == null) _bank = AudioManager.Bank;

            BuildSources();
        }

        void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;

        void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

        // Dialogue from the last level talking over the new one is almost always a
        // bug, so a full scene change clears the queue. Additive loads, such as
        // streaming in a level chunk, leave the conversation going.
        void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single && _voice != null) _voice.StopAll();
        }

        void OnApplicationQuit() => _quitting = true;

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        void BuildSources()
        {
            _bgmA = CreateSource("BGM A");
            _bgmB = CreateSource("BGM B");
            _voiceSource = CreateSource("Voice Line", canWarp: false);
            _voice = new VoicePlayer(_voiceSource);
            RebuildVoices();
        }

        void RebuildVoices()
        {
            int wanted = _bank != null ? Mathf.Max(1, _bank.SfxVoiceCount) : 16;
            if (_sfxVoices != null && _sfxVoices.Length == wanted)
            {
                ApplyMixerGroups();
                return;
            }

            if (_sfxVoices != null)
            {
                foreach (var voice in _sfxVoices)
                {
                    if (voice == null) continue;

                    ForgetWarpTarget(voice);
                    Destroy(voice.gameObject);
                }
            }

            _sfxVoices = new AudioSource[wanted];
            for (int i = 0; i < wanted; i++)
            {
                _sfxVoices[i] = CreateSource("SFX Voice " + i);
            }

            _nextVoice = 0;
            ApplyMixerGroups();
        }

        void ApplyMixerGroups()
        {
            if (_bank == null) return;

            if (_bgmA != null) _bgmA.outputAudioMixerGroup = _bank.BgmMixerGroup;
            if (_bgmB != null) _bgmB.outputAudioMixerGroup = _bank.BgmMixerGroup;
            if (_voiceSource != null) _voiceSource.outputAudioMixerGroup = _bank.VoiceMixerGroup;

            if (_sfxVoices == null) return;
            foreach (var voice in _sfxVoices)
            {
                if (voice != null) voice.outputAudioMixerGroup = _bank.SfxMixerGroup;
            }
        }

        AudioSource CreateSource(string label, bool canWarp = true)
        {
            // Each source gets its own child object so positioned sounds can move
            // independently and so the hierarchy stays readable while debugging.
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);

            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;

            // Sources are moved by copying positions, not by physics, so Unity's
            // velocity estimate sees a camera orbiting a vehicle as the sound racing
            // past and bends its pitch. Doppler is therefore off unless a sound's
            // bank entry (or a loop) asks for it, and every play sets it afresh.
            source.dopplerLevel = 0f;

            if (!canWarp) return source;

            // A disabled filter costs nothing, so every source carries one ready
            // for the warp rather than adding and removing them mid-play.
            var filter = child.AddComponent<AudioLowPassFilter>();
            filter.enabled = false;

            var target = new WarpTarget { Source = source, Filter = filter };
            _warpTargets.Add(target);
            _warpTargetBySource.Add(source, target);
            return source;
        }

        // ------------------------------------------------------------------
        // Warp
        // ------------------------------------------------------------------

        /// <summary>Re-applies the current warp to every source. Called whenever the warp changes.</summary>
        internal void ApplyWarp()
        {
            for (int i = 0; i < _warpTargets.Count; i++) ApplyWarp(_warpTargets[i]);
        }

        /// <summary>
        /// Records a source's own pitch as it starts a sound, then bends it by the
        /// current warp, so the warp always scales from the pitch the bank picked.
        /// </summary>
        void BeginWarp(AudioSource source, bool alwaysWarps)
        {
            if (!_warpTargetBySource.TryGetValue(source, out var target)) return;

            target.BasePitch = source.pitch;
            target.AlwaysWarps = alwaysWarps;
            target.StartFrame = Time.frameCount;
            target.IsExempt = false;
            target.MuffleCutoffHz = AudioManager.NoFilterCutoffHz;
            ApplyWarp(target);
        }

        static void ApplyWarp(WarpTarget target)
        {
            if (target.Source == null) return;

            // Exemption sticks for the rest of the sound, so an impact stays crisp
            // even as the warp that spared it eases out.
            if (!target.AlwaysWarps && AudioManager.ShouldExemptNewSound && target.StartFrame >= AudioManager.ExemptSoundsFromFrame)
                target.IsExempt = true;

            float cutoff = target.IsExempt
                ? target.MuffleCutoffHz
                : Mathf.Min(AudioManager.WarpCutoffHz, target.MuffleCutoffHz);
            target.Source.pitch = target.IsExempt ? target.BasePitch : target.BasePitch * AudioManager.WarpPitchScale;
            target.Filter.enabled = cutoff < AudioManager.NoFilterCutoffHz;
            target.Filter.cutoffFrequency = cutoff;
        }

        void ForgetWarpTarget(AudioSource source)
        {
            if (!_warpTargetBySource.TryGetValue(source, out var target)) return;

            _warpTargetBySource.Remove(source);
            _warpTargets.Remove(target);
        }

        // ------------------------------------------------------------------
        // Sound effects
        // ------------------------------------------------------------------

        /// <summary>
        /// Grabs the next free voice, or steals the oldest one when every voice is
        /// busy. Round-robin stealing keeps the most recent sounds audible, which is
        /// what you want when a hundred pickups land on the same frame.
        /// </summary>
        AudioSource TakeVoice()
        {
            if (_sfxVoices == null || _sfxVoices.Length == 0) RebuildVoices();

            int count = _sfxVoices.Length;
            for (int offset = 0; offset < count; offset++)
            {
                int index = (_nextVoice + offset) % count;
                var candidate = _sfxVoices[index];
                if (candidate != null && !candidate.isPlaying)
                {
                    _nextVoice = (index + 1) % count;
                    return candidate;
                }
            }

            var stolen = _sfxVoices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % count;
            if (stolen != null) stolen.Stop();
            return stolen;
        }

        internal AudioSource PlaySfx(AudioEntry entry, float volumeScale, int clipIndex, Vector3? position, bool loop)
        {
            var clip = entry.GetClip(clipIndex);
            if (clip == null) return null;

            var voice = TakeVoice();
            if (voice == null) return null;

            voice.clip = clip;
            voice.volume = SfxVolumeFor(entry.Volume, volumeScale);
            voice.pitch = entry.PickPitch();
            voice.loop = loop;
            voice.dopplerLevel = entry.DopplerLevel;
            BeginWarp(voice, alwaysWarps: false);

            if (position.HasValue)
            {
                voice.transform.position = position.Value;
                voice.spatialBlend = 1f;
            }
            else
            {
                voice.transform.localPosition = Vector3.zero;
                voice.spatialBlend = 0f;
            }

            voice.Play();
            return voice;
        }

        // Volume comes from AudioManager rather than straight off the bank asset, so
        // that a slider changed during play is respected without editing the asset.
        static float SfxVolumeFor(float entryVolume, float volumeScale)
        {
            return Mathf.Clamp01(AudioManager.MasterVolume * AudioManager.SfxVolume
                                 * entryVolume * volumeScale);
        }

        static float BgmVolumeFor(float volumeScale)
        {
            return Mathf.Clamp01(AudioManager.MasterVolume * AudioManager.BgmVolume * volumeScale);
        }

        // ------------------------------------------------------------------
        // Loops
        // ------------------------------------------------------------------

        internal int LiveLoopCount => _liveLoops.Count;
        internal int FreeLoopSourceCount => _freeLoopSources.Count;

        internal LoopPlayback StartLoop(SfxLoop owner, AudioEntry entry, float fadeIn)
        {
            var clip = entry.GetClip(owner.ClipIndex);
            if (clip == null) return null;

            var source = TakeLoopSource();
            var playback = new LoopPlayback(this, owner, source, entry);
            _liveLoops.Add(playback);
            WarnOnceIfLoopsLeak();

            source.clip = clip;
            source.loop = true;
            RefreshLoopDoppler(playback);
            RefreshLoopHearingRange(playback);
            source.outputAudioMixerGroup = _bank != null ? _bank.SfxMixerGroup : null;
            PlaceLoop(playback);

            // Loops always warp, like music. A loop is a bed that runs across the
            // hitstop, so a "cut through" exemption would leave it stuck crisp for
            // as long as it plays.
            source.pitch = playback.EntryPitch;
            BeginWarp(source, alwaysWarps: true);
            RefreshLoopPitch(playback);
            RefreshLoopMuffle(playback);

            if (fadeIn > 0f)
            {
                playback.Fade = 0f;
                playback.FadePerSecond = 1f / fadeIn;
            }

            RefreshLoopVolume(playback);
            source.Play();
            return playback;
        }

        internal void StopLoop(LoopPlayback playback, float fadeOut)
        {
            playback.IsStopping = true;

            if (fadeOut <= 0f)
            {
                ReleaseLoop(playback);
                return;
            }

            playback.FadeTarget = 0f;
            playback.FadePerSecond = 1f / fadeOut;
        }

        internal void PlaceLoop(LoopPlayback playback)
        {
            var source = playback.Source;
            if (source == null) return;

            var owner = playback.Owner;
            if (owner.FollowTarget != null)
            {
                source.transform.position = owner.FollowTarget.position;
                source.spatialBlend = 1f;
            }
            else if (owner.Position.HasValue)
            {
                source.transform.position = owner.Position.Value;
                source.spatialBlend = 1f;
            }
            else
            {
                source.transform.localPosition = Vector3.zero;
                source.spatialBlend = 0f;
            }
        }

        internal void RefreshLoopPitch(LoopPlayback playback)
        {
            if (playback.Source == null) return;
            if (!_warpTargetBySource.TryGetValue(playback.Source, out var target)) return;

            target.BasePitch = playback.EntryPitch * playback.Owner.Pitch;
            ApplyWarp(target);
        }

        internal void RefreshLoopDoppler(LoopPlayback playback)
        {
            if (playback.Source == null) return;

            playback.Source.dopplerLevel = playback.Owner.DopplerLevel ?? playback.EntryDopplerLevel;
        }

        internal void RefreshLoopHearingRange(LoopPlayback playback)
        {
            var source = playback.Source;
            if (source == null) return;

            if (playback.Owner.HearingRange is Vector2 range)
            {
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = range.x;
                source.maxDistance = range.y;
            }
            else
            {
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = 1f;
                source.maxDistance = 500f;
            }
        }

        internal void RefreshLoopMuffle(LoopPlayback playback)
        {
            if (playback.Source == null) return;
            if (!_warpTargetBySource.TryGetValue(playback.Source, out var target)) return;

            float muffle = playback.Owner.Muffle;
            target.MuffleCutoffHz = muffle <= 0f
                ? AudioManager.NoFilterCutoffHz
                : AudioManager.NoFilterCutoffHz * Mathf.Pow(FullyMuffledCutoffHz / AudioManager.NoFilterCutoffHz, muffle);
            ApplyWarp(target);
        }

        internal void RefreshLoopVolume(LoopPlayback playback)
        {
            if (playback.Source == null) return;

            playback.Source.volume = SfxVolumeFor(playback.EntryVolume, playback.Owner.Volume * playback.Fade);
        }

        /// <summary>Re-applies the mixed volume to every loop after a global volume change.</summary>
        internal void RefreshLoopVolumes()
        {
            for (int i = 0; i < _liveLoops.Count; i++) RefreshLoopVolume(_liveLoops[i]);
        }

        // LateUpdate so loops and voice lines read their targets after the targets
        // have moved this frame.
        void LateUpdate()
        {
            for (int i = _liveLoops.Count - 1; i >= 0; i--) TickLoop(_liveLoops[i]);

            if (_voice != null) _voice.Tick();
            UpdateBgmDuck();
        }

        void TickLoop(LoopPlayback playback)
        {
            var owner = playback.Owner;
            if (playback.Source == null || owner.HasLostFollowTarget)
            {
                ReleaseLoop(playback);
                return;
            }

            if (owner.FollowTarget != null) playback.Source.transform.position = owner.FollowTarget.position;
            if (Mathf.Approximately(playback.Fade, playback.FadeTarget)) return;

            playback.Fade = Mathf.MoveTowards(playback.Fade, playback.FadeTarget, playback.FadePerSecond * Time.unscaledDeltaTime);
            RefreshLoopVolume(playback);

            if (playback.IsStopping && playback.Fade <= 0f) ReleaseLoop(playback);
        }

        AudioSource TakeLoopSource()
        {
            while (_freeLoopSources.Count > 0)
            {
                var pooled = _freeLoopSources.Pop();
                if (pooled != null) return pooled;
            }

            return CreateSource("SFX Loop " + _loopSourcesCreated++);
        }

        void ReleaseLoop(LoopPlayback playback)
        {
            _liveLoops.Remove(playback);
            playback.Owner.ForgetPlayback(playback);

            var source = playback.Source;
            playback.Source = null;
            if (source == null) return;

            source.Stop();
            source.clip = null;
            source.loop = false;
            source.transform.localPosition = Vector3.zero;
            _freeLoopSources.Push(source);
        }

        void WarnOnceIfLoopsLeak()
        {
            if (_warnedAboutLoopCount || _liveLoops.Count <= LoopCountWorthWarning) return;

            _warnedAboutLoopCount = true;
            Debug.LogWarning($"[Essential.Audio] {_liveLoops.Count} looping sounds are playing at once. " +
                             "A loop that is never stopped keeps its source forever, so check that every " +
                             "SfxLoop that is played is also stopped.");
        }

        // ------------------------------------------------------------------
        // Voice lines
        // ------------------------------------------------------------------

        internal void RefreshVoiceVolume()
        {
            if (_voice != null) _voice.RefreshVolume();
        }

        /// <summary>
        /// Eases the music down while a voice line is playing and back up after the
        /// last one, on real time so a paused game still recovers its music.
        /// </summary>
        void UpdateBgmDuck()
        {
            var isVoiceBusy = _voice != null && _voice.IsBusy;
            var target = isVoiceBusy && _bank != null ? _bank.DuckBgmTo : 1f;
            if (Mathf.Approximately(_bgmDuck, target)) return;

            var fadeSeconds = _bank != null ? _bank.DuckFadeSeconds : 0f;
            _bgmDuck = fadeSeconds > 0f
                ? Mathf.MoveTowards(_bgmDuck, target, Time.unscaledDeltaTime / fadeSeconds)
                : target;

            RefreshBgmVolume();
        }

        // ------------------------------------------------------------------
        // Music
        // ------------------------------------------------------------------

        internal BgmHandle PlayBgm(AudioEntry entry, bool loop, float volumeScale, int clipIndex, float fadeIn, float fadeOut)
        {
            var clip = entry.GetClip(clipIndex);
            if (clip == null) return null;

            // The outgoing track is cut short rather than finishing, so its handle
            // completes as "not natural". Chained callbacks fire either way.
            StopRoutines();
            var outgoing = ActiveBgm;
            if (_activeHandle != null) _activeHandle.Complete(false);

            if (fadeOut > 0f && outgoing != null && outgoing.isPlaying)
            {
                _fadeOutRoutine = StartCoroutine(FadeOutAndStop(outgoing, fadeOut));
            }
            else if (outgoing != null)
            {
                outgoing.Stop();
            }

            _usingA = !_usingA;
            var incoming = ActiveBgm;

            _bgmScale = volumeScale * entry.Volume;
            _bgmPaused = false;

            incoming.clip = clip;
            incoming.loop = loop;
            incoming.pitch = entry.PickPitch();

            // Music always warps: it is the bed the whole soundscape sits on, and a
            // track that ignored a slow-motion moment would break it.
            BeginWarp(incoming, alwaysWarps: true);
            incoming.volume = fadeIn > 0f ? 0f : BgmTargetVolume;
            incoming.Play();

            if (fadeIn > 0f)
            {
                _fadeInRoutine = StartCoroutine(FadeTo(incoming, BgmTargetVolume, fadeIn));
            }

            var handle = new BgmHandle(entry.Key);
            _activeHandle = handle;

            // A looping track never ends on its own, so there is nothing to watch.
            if (!loop) _watchRoutine = StartCoroutine(WatchForEnd(incoming, clip, handle));

            return handle;
        }

        internal void StopBgm(float fadeOut)
        {
            StopRoutines();

            var source = ActiveBgm;
            if (source != null)
            {
                if (fadeOut > 0f && source.isPlaying)
                {
                    _fadeOutRoutine = StartCoroutine(FadeOutAndStop(source, fadeOut));
                }
                else
                {
                    source.Stop();
                }
            }

            _bgmPaused = false;

            if (_activeHandle != null)
            {
                _activeHandle.Complete(false);
                _activeHandle = null;
            }
        }

        internal void PauseBgm()
        {
            var source = ActiveBgm;
            if (source == null || !source.isPlaying) return;

            source.Pause();
            _bgmPaused = true;
        }

        internal void ResumeBgm()
        {
            if (!_bgmPaused) return;

            _bgmPaused = false;
            var source = ActiveBgm;
            if (source != null) source.UnPause();
        }

        /// <summary>
        /// Re-applies the mixed music volume after a global volume change. Skipped
        /// while a fade-in is running, because the fade owns the volume until it
        /// lands on its target.
        /// </summary>
        internal void RefreshBgmVolume()
        {
            var source = ActiveBgm;
            if (_fadeInRoutine == null && source != null) source.volume = BgmTargetVolume;
        }

        void StopRoutines()
        {
            if (_watchRoutine != null) { StopCoroutine(_watchRoutine); _watchRoutine = null; }
            if (_fadeInRoutine != null) { StopCoroutine(_fadeInRoutine); _fadeInRoutine = null; }
        }

        IEnumerator WatchForEnd(AudioSource source, AudioClip clip, BgmHandle handle)
        {
            // Give Play() a frame to take effect before trusting isPlaying.
            yield return null;

            while (source != null && source.clip == clip && (source.isPlaying || _bgmPaused))
            {
                yield return null;
            }

            _watchRoutine = null;

            // Only complete if this track is still the current one. A replacement
            // will have completed the handle itself.
            if (_activeHandle == handle)
            {
                _activeHandle = null;
                handle.Complete(true);
            }
        }

        IEnumerator FadeTo(AudioSource source, float target, float duration)
        {
            float start = source.volume;
            float elapsed = 0f;

            while (elapsed < duration && source != null)
            {
                elapsed += Time.unscaledDeltaTime;
                source.volume = Mathf.Lerp(start, target, elapsed / duration);
                yield return null;
            }

            if (source != null) source.volume = target;
            _fadeInRoutine = null;

            // The target was captured when the fade began, so catch up on any duck
            // or volume change that happened during it.
            RefreshBgmVolume();
        }

        IEnumerator FadeOutAndStop(AudioSource source, float duration)
        {
            // Fading a source that is not the active one, so this deliberately does
            // not clear _fadeInRoutine ownership of the incoming track.
            float start = source.volume;
            float elapsed = 0f;

            while (elapsed < duration && source != null)
            {
                elapsed += Time.unscaledDeltaTime;
                source.volume = Mathf.Lerp(start, 0f, elapsed / duration);
                yield return null;
            }

            if (source != null)
            {
                source.volume = 0f;
                source.Stop();
            }

            _fadeOutRoutine = null;
        }
    }
}
