using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Essential.Transitions
{
    /// <summary>
    /// Runs every fade and scene change, one at a time. Plain fades replace each
    /// other, so <c>Fade.In()</c> straight after an unawaited <c>Fade.Out()</c> turns
    /// it round instead of leaving the screen black. A scene change can't be
    /// interrupted: anything called while one runs is ignored and waits for it.
    /// </summary>
    internal static class TransitionDriver
    {
        readonly struct Waiter
        {
            public readonly AwaitableCompletionSource Source;
            public readonly Action OnDone;

            public Waiter(AwaitableCompletionSource source, Action onDone)
            {
                Source = source;
                OnDone = onDone;
            }
        }

        // An Awaitable can only be awaited once, so every caller gets its own
        // completion source, all finished together when the running operation ends.
        static readonly List<Waiter> _waiters = new List<Waiter>();

        // Bumped by every new operation. A running one checks it each frame and
        // stops when it no longer matches, because something has replaced it.
        static int _operation;
        static bool _isChangingScene;
        static float _coverage;
        static float _loadProgress;
        static Color _coverColor = Color.black;

#if UNITY_EDITOR
        static bool _hasWarnedOutsideBuild;
#endif

        /// <summary>Raised as a scene change starts covering, with the seconds the cover will take.</summary>
        internal static event Action<float> LeavingScene;

        /// <summary>Raised once a scene change has covered the screen, before the old scene unloads.</summary>
        internal static event Action SceneCovered;

        internal static event Action Covered;
        internal static event Action Revealed;

        internal static bool IsChangingScene => _isChangingScene;
        internal static float Coverage => _coverage;
        internal static float LoadProgress => _loadProgress;

        /// <summary>The colour the cover was last drawn in.</summary>
        internal static Color CoverColor => _coverColor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Every hook is cleared here, before the BeforeSceneLoad phase where
            // the bridges subscribe, so their subscriptions are always fresh.
            _waiters.Clear();
            _operation = 0;
            _isChangingScene = false;
            _coverage = 0f;
            _loadProgress = 0f;
            _coverColor = Color.black;
            LeavingScene = null;
            SceneCovered = null;
            Covered = null;
            Revealed = null;
#if UNITY_EDITOR
            _hasWarnedOutsideBuild = false;
#endif
        }

        internal static Awaitable Fade(TransitionLook look, float targetCoverage, Action onDone)
        {
            if (!Application.isPlaying) return Finished(onDone);
            if (_isChangingScene) return Enlist(onDone);

            // The fade being replaced never reaches its end, but its callers must
            // not be left waiting forever.
            CompleteWaiters();
            int operation = ++_operation;
            var awaitable = Enlist(onDone);

            _ = RunFadeAsync(look, targetCoverage, operation);
            return awaitable;
        }

        internal static Awaitable ChangeScene(SceneRef scene, TransitionLook cover, TransitionLook reveal, Action onDone)
        {
            if (!Application.isPlaying) return Finished(onDone);
            if (_isChangingScene) return Enlist(onDone);

            if (scene == null || scene.IsEmpty)
            {
                Debug.LogWarning("[Essential.Transition] Asked to load a scene, but none was given.");
                return Finished(onDone);
            }

            CompleteWaiters();
            int operation = ++_operation;
            var awaitable = Enlist(onDone);

            _ = RunSceneChangeAsync(scene, cover, reveal, operation);
            return awaitable;
        }

        /// <summary>Covers the screen at once, with no animation. Used to start the game covered.</summary>
        internal static void CoverInstantly(TransitionLook look)
        {
            var overlay = TransitionOverlay.Get();
            if (overlay == null) return;

            overlay.SetLook(look);
            _coverColor = look.Color;
            SetCoverage(overlay, 1f);
        }

        static async Awaitable RunFadeAsync(TransitionLook look, float targetCoverage, int operation)
        {
            try
            {
                if (!await AnimateAsync(look, targetCoverage, operation)) return;

                RaiseEdge(targetCoverage);
                CompleteWaiters();
            }
            catch (OperationCanceledException)
            {
                // The overlay was destroyed, which only happens as play mode ends.
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                CompleteWaiters();
            }
        }

        static async Awaitable RunSceneChangeAsync(SceneRef scene, TransitionLook cover, TransitionLook reveal, int operation)
        {
            _isChangingScene = true;
            _loadProgress = 0f;

            try
            {
                Raise(LeavingScene, cover.DurationSeconds * (1f - _coverage));
                if (!await AnimateAsync(cover, 1f, operation)) return;

                Raise(SceneCovered);
                Raise(Covered);

                // A level should never start paused or in slow motion because of
                // whatever was happening when the previous one ended.
                GameTime.Reset();

                await LoadAsync(scene);

                if (!await AnimateAsync(reveal, 0f, operation)) return;
                Raise(Revealed);
            }
            catch (OperationCanceledException)
            {
                // The overlay was destroyed, which only happens as play mode ends.
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);

                // A screen left black with input blocked would hide the error and
                // soft-lock the game, so the cover comes straight off.
                var overlay = TransitionOverlay.Existing;
                if (overlay != null) SetCoverage(overlay, 0f);
            }
            finally
            {
                _isChangingScene = false;
                var overlay = TransitionOverlay.Existing;
                if (overlay != null) overlay.SetBlocking(_coverage > 0f);
                CompleteWaiters();
            }
        }

        // A game's handler that throws must not stop the transition half way.
        static void Raise(Action handlers)
        {
            try
            {
                handlers?.Invoke();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        static void Raise(Action<float> handlers, float value)
        {
            try
            {
                handlers?.Invoke(value);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        static async Awaitable LoadAsync(SceneRef scene)
        {
            var overlay = TransitionOverlay.Existing;
            if (overlay == null) return;

            var token = overlay.destroyCancellationToken;
            float holdUntil = Time.realtimeSinceStartup + Transition.Settings.MinimumHoldSeconds;

            var load = StartLoad(scene);
            if (load == null)
            {
                Debug.LogError($"[Essential.Transition] Couldn't load scene '{scene}'. Add it to the build's scene list.");
            }
            else
            {
                while (!load.isDone)
                {
                    // Unity reports 0.9 once the scene is loaded and only waiting to activate.
                    _loadProgress = Mathf.Clamp01(load.progress / 0.9f);
                    await Awaitable.NextFrameAsync(token);
                }
            }

            _loadProgress = 1f;

            while (Time.realtimeSinceStartup < holdUntil) await Awaitable.NextFrameAsync(token);

            // One more frame lets the new scene's Start methods run and its first
            // frame render behind the cover, so the reveal shows a settled scene.
            await Awaitable.NextFrameAsync(token);
        }

        static AsyncOperation StartLoad(SceneRef scene)
        {
            int buildIndex = scene.BuildIndex;
            if (buildIndex >= 0) return SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Single);

#if UNITY_EDITOR
            // The editor can load any scene asset, which saves adding every scene to
            // the build list during a jam. The warning is the reminder for later.
            var path = scene.Path;
            if (!string.IsNullOrEmpty(path))
            {
                if (!_hasWarnedOutsideBuild)
                {
                    _hasWarnedOutsideBuild = true;
                    Debug.LogWarning($"[Essential.Transition] '{scene}' isn't in the build's scene list. It loads in the editor, but a build won't find it.");
                }

                return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    path, new LoadSceneParameters(LoadSceneMode.Single));
            }
#endif
            return Application.CanStreamedLevelBeLoaded(scene.NameOrPath)
                ? SceneManager.LoadSceneAsync(scene.NameOrPath, LoadSceneMode.Single)
                : null;
        }

        /// <summary>
        /// Moves the cover to <paramref name="targetCoverage"/> on real time. Returns
        /// false if another operation replaced this one before it got there.
        /// </summary>
        static async Awaitable<bool> AnimateAsync(TransitionLook look, float targetCoverage, int operation)
        {
            var overlay = TransitionOverlay.Get();
            if (overlay == null) return false;

            var token = overlay.destroyCancellationToken;
            overlay.SetLook(look);
            _coverColor = look.Color;

            // Starting part way, as when a fade turns round, takes the matching share of the time.
            float startCoverage = _coverage;
            float durationSeconds = look.DurationSeconds * Mathf.Abs(targetCoverage - startCoverage);
            float elapsedSeconds = 0f;

            while (elapsedSeconds < durationSeconds)
            {
                float eased = Ease.Evaluate(look.Ease, elapsedSeconds / durationSeconds);
                SetCoverage(overlay, Mathf.LerpUnclamped(startCoverage, targetCoverage, eased));

                await Awaitable.NextFrameAsync(token);
                if (operation != _operation) return false;

                elapsedSeconds += Time.unscaledDeltaTime;
            }

            SetCoverage(overlay, targetCoverage);
            return true;
        }

        static void SetCoverage(TransitionOverlay overlay, float coverage)
        {
            // Overshooting eases would otherwise push the cover past its ends.
            _coverage = Mathf.Clamp01(coverage);
            overlay.SetCoverage(_coverage);
            overlay.SetBlocking(_coverage > 0f || _isChangingScene);
        }

        static void RaiseEdge(float coverage)
        {
            if (coverage >= 1f) Raise(Covered);
            else if (coverage <= 0f) Raise(Revealed);
        }

        static Awaitable Enlist(Action onDone)
        {
            var source = new AwaitableCompletionSource();
            _waiters.Add(new Waiter(source, onDone));
            return source.Awaitable;
        }

        static Awaitable Finished(Action onDone)
        {
            onDone?.Invoke();

            var source = new AwaitableCompletionSource();
            source.SetResult();
            return source.Awaitable;
        }

        static void CompleteWaiters()
        {
            if (_waiters.Count == 0) return;

            // Callbacks may start the next transition, which adds waiters of its own,
            // so the finished ones are taken off the list before any of them run.
            var finished = _waiters.ToArray();
            _waiters.Clear();

            foreach (var waiter in finished)
            {
                waiter.Source.SetResult();

                try
                {
                    waiter.OnDone?.Invoke();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }
    }
}
