using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Essential.Transitions
{
    /// <summary>
    /// Scene changes behind a cover: the screen covers, the next scene loads, then the
    /// screen uncovers. Nothing to place in a scene and no setup needed.
    /// <code>
    /// Transition.To("Level2");                              // fade to black and back
    /// Transition.To(_nextLevel, _bossStyle);                // a TransitionStyle asset
    /// Transition.To(_nextLevel, color: Color.white, shape: TransitionShape.Circle);
    /// await Transition.Reload();                            // also Transition.Next()
    /// </code>
    ///
    /// Everything runs on real time, so it works while the game is paused or in
    /// hitstop. While a transition runs, UI clicks and navigation are blocked and
    /// any other transition or fade call is ignored; awaiting the ignored call still
    /// waits for the running one. Once the screen is covered, <see cref="GameTime"/>
    /// is reset, so the next scene never starts paused or in slow motion.
    ///
    /// For covering the screen without changing scene, see <see cref="Fade"/>.
    /// </summary>
    public static class Transition
    {
        static TransitionSettings _settings;
        static bool? _fadesMusic;
        static bool? _clearsMenus;
        static bool? _routesDebugScenes;

        /// <summary>
        /// Raised when the screen is fully covered, by a scene change or by
        /// <see cref="Fade.Out(float?, Color?, TransitionShape?, Texture, Action)"/>.
        /// During a scene change it comes before the old scene unloads: the moment to
        /// save, or to move things while nobody can see.
        /// </summary>
        public static event Action Covered
        {
            add => TransitionDriver.Covered += value;
            remove => TransitionDriver.Covered -= value;
        }

        /// <summary>Raised when the screen is fully uncovered again, by a scene change or by a fade.</summary>
        public static event Action Revealed
        {
            add => TransitionDriver.Revealed += value;
            remove => TransitionDriver.Revealed -= value;
        }

        /// <summary>True from the moment a scene change starts covering until it has uncovered.</summary>
        public static bool IsRunning => TransitionDriver.IsChangingScene;

        /// <summary>How far the current scene load has got, 0 to 1. Holds 1 once loading is done.</summary>
        public static float Progress => TransitionDriver.LoadProgress;

        /// <summary>
        /// The settings in use. Loaded from <see cref="TransitionSettings.ResourcePath"/>
        /// on first use, falling back to built-in defaults when no asset exists. Assign
        /// to swap them at runtime; null goes back to the asset.
        /// </summary>
        public static TransitionSettings Settings
        {
            get
            {
                if (_settings == null) ResolveSettings();
                return _settings;
            }
            set
            {
                _settings = value;
            }
        }

        /// <summary>
        /// With Essential.Audio, fades the music out along with the screen on every
        /// scene change. Starts from the settings asset; set it to override for the
        /// rest of the session.
        /// </summary>
        public static bool FadesMusic
        {
            get => _fadesMusic ?? Settings.FadesMusic;
            set => _fadesMusic = value;
        }

        /// <summary>With Essential.Menu, closes every menu once a scene change has covered the screen.</summary>
        public static bool ClearsMenus
        {
            get => _clearsMenus ?? Settings.ClearsMenus;
            set => _clearsMenus = value;
        }

        /// <summary>With Essential.Debug, sends the debug bar's scene loads through transitions.</summary>
        public static bool RoutesDebugScenes
        {
            get => _routesDebugScenes ?? Settings.RoutesDebugScenes;
            set => _routesDebugScenes = value;
        }

        /// <summary>Loads <paramref name="scene"/> behind a cover in the given style.</summary>
        /// <param name="style">The look. Null uses the default style from the settings.</param>
        /// <param name="onDone">Called once the new scene is fully revealed.</param>
        public static Awaitable To(SceneRef scene, TransitionStyle style, Action onDone = null)
        {
            ResolveLooks(style, out var cover, out var reveal);
            return TransitionDriver.ChangeScene(scene, cover, reveal, onDone);
        }

        /// <summary>
        /// Loads <paramref name="scene"/> behind a cover. Leave the options empty to use
        /// the default style from the settings; set any of them to change just that.
        /// </summary>
        /// <param name="durationSeconds">Real-time seconds for the cover, and again for the reveal.</param>
        /// <param name="mask">A greyscale mask to wipe with. Setting one implies <see cref="TransitionShape.Texture"/>.</param>
        /// <param name="onDone">Called once the new scene is fully revealed.</param>
        public static Awaitable To(SceneRef scene, float? durationSeconds = null, Color? color = null,
                                   TransitionShape? shape = null, Texture mask = null, Action onDone = null)
        {
            ResolveLooks(null, out var cover, out var reveal);
            cover = cover.With(durationSeconds, color, shape, mask);
            reveal = reveal.With(durationSeconds, color, shape, mask);
            return TransitionDriver.ChangeScene(scene, cover, reveal, onDone);
        }

        /// <summary>Reloads the active scene behind a cover, for restarting a level.</summary>
        public static Awaitable Reload(TransitionStyle style, Action onDone = null) => To(ActiveScene(), style, onDone);

        /// <inheritdoc cref="Reload(TransitionStyle, Action)"/>
        public static Awaitable Reload(float? durationSeconds = null, Color? color = null,
                                       TransitionShape? shape = null, Texture mask = null, Action onDone = null)
            => To(ActiveScene(), durationSeconds, color, shape, mask, onDone);

        /// <summary>
        /// Loads the scene after the active one in the build list, for finishing a
        /// level. After the last scene it wraps round to the first, usually the title.
        /// </summary>
        public static Awaitable Next(TransitionStyle style, Action onDone = null) => To(NextScene(), style, onDone);

        /// <inheritdoc cref="Next(TransitionStyle, Action)"/>
        public static Awaitable Next(float? durationSeconds = null, Color? color = null,
                                     TransitionShape? shape = null, Texture mask = null, Action onDone = null)
            => To(NextScene(), durationSeconds, color, shape, mask, onDone);

        internal static void ResolveLooks(TransitionStyle style, out TransitionLook cover, out TransitionLook reveal)
        {
            if (style == null) style = Settings.DefaultStyle;

            if (style == null)
            {
                cover = TransitionLook.Default;
                reveal = TransitionLook.Default;
                return;
            }

            cover = style.Cover;
            reveal = style.Reveal;
        }

        static SceneRef ActiveScene()
        {
            var active = SceneManager.GetActiveScene();

            // A scene opened straight from the editor need not be in the build list,
            // and then only its path can reload it.
            return active.buildIndex >= 0 ? active.buildIndex : (SceneRef)active.path;
        }

        static SceneRef NextScene()
        {
            int sceneCount = SceneManager.sceneCountInBuildSettings;
            int active = SceneManager.GetActiveScene().buildIndex;

            if (sceneCount == 0)
            {
                Debug.LogWarning("[Essential.Transition] Next() needs scenes in the build list, and it is empty.");
                return null;
            }

            return active < 0 ? 0 : (active + 1) % sceneCount;
        }

        static void ResolveSettings()
        {
            _settings = Resources.Load<TransitionSettings>(TransitionSettings.ResourcePath);
            if (_settings != null) return;

            // No asset is a supported setup, not an error: run on the defaults the
            // field initializers declare. DontSave keeps the editor from flagging it
            // as a leaked object when play mode ends.
            _settings = ScriptableObject.CreateInstance<TransitionSettings>();
            _settings.name = "TransitionSettings (Defaults)";
            _settings.hideFlags = HideFlags.DontSave;
        }

        // Domain reload can be switched off in Enter Play Mode settings, in which
        // case statics survive between play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _settings = null;
            _fadesMusic = null;
            _clearsMenus = null;
            _routesDebugScenes = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void CoverForBoot()
        {
            if (!Settings.IsRevealedOnBoot) return;

            ResolveLooks(null, out var cover, out _);
            TransitionDriver.CoverInstantly(cover);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void RevealForBoot()
        {
            if (TransitionDriver.Coverage <= 0f) return;

            ResolveLooks(null, out _, out var reveal);
            TransitionDriver.Fade(reveal, 0f, null);
        }
    }
}
