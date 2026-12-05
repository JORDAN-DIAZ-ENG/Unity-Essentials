using System;
using System.Collections.Generic;
using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// Every kind of popup, one call each. Nothing to place in the scene and no
    /// prefab needed: the built-in popups follow the active <see cref="UITheme"/>,
    /// and the theme can swap any of them for your own prefab.
    ///
    /// <code>
    /// Popup.Confirm("Quit to title?", QuitToTitle);           // modal yes/no, back counts as no
    /// Popup.Toast("Game saved");                              // corner notice, repeats merge into "×3"
    /// Popup.Banner("WAVE 3", "Survive 60 seconds");           // big centre announcement, queued
    /// Popup.Float("-25", enemy.position, FloatStyle.Damage);  // text that rises from a world point
    /// </code>
    ///
    /// For tooltips, add a <see cref="Tooltip"/> component to a UI element. For
    /// popups fired from the inspector, use <see cref="PopupTrigger"/>.
    /// </summary>
    public static class Popup
    {
        sealed class Dialog
        {
            public MenuConfirm Instance;
            public UnityEngine.Object Source;
        }

        static readonly List<Dialog> _dialogs = new List<Dialog>();
        static Camera _camera;
        static Camera _cachedMainCamera;

        /// <summary>
        /// The camera floating text is projected through. Defaults to
        /// <see cref="UnityEngine.Camera.main"/>; set it for split screen or a camera
        /// that is not tagged MainCamera.
        /// </summary>
        public static Camera Camera
        {
            get
            {
                if (_camera != null) return _camera;
                if (_cachedMainCamera == null) _cachedMainCamera = UnityEngine.Camera.main;
                return _cachedMainCamera;
            }
            set => _camera = value;
        }

        /// <summary>True while any confirm dialog is waiting for an answer.</summary>
        public static bool IsConfirmOpen
        {
            get
            {
                foreach (var dialog in _dialogs)
                {
                    if (IsWaiting(dialog.Instance)) return true;
                }

                return false;
            }
        }

        // ------------------------------------------------------------------
        // Dialogs
        // ------------------------------------------------------------------

        /// <summary>
        /// Asks a yes/no question in a modal dialog and calls back with the answer.
        /// Back counts as no. The dialog closes before either callback runs, so a
        /// callback can open a menu or another dialog. A second question asked while
        /// one is open stacks on top of it.
        /// </summary>
        public static void Confirm(string message, Action onYes, Action onNo = null, string yes = "Yes", string no = "No")
        {
            var theme = UITheme.Current;
            Ask(theme.ConfirmPrefab, theme.ConfirmPausesGame, message, yes, no, onYes, onNo);
        }

        /// <summary>
        /// <see cref="Confirm(string, Action, Action, string, string)"/> with a dialog of
        /// your own instead of the theme's. Pass a prefab or a dialog in the scene.
        /// Leaving <paramref name="yes"/> and <paramref name="no"/> null keeps the
        /// dialog's own button labels.
        /// </summary>
        public static void Confirm(MenuConfirm dialog, string message, Action onYes, Action onNo = null, string yes = null, string no = null)
        {
            if (dialog == null)
            {
                Confirm(message, onYes, onNo);
                return;
            }

            Ask(dialog, dialog.Screen.PausesGame, message, yes, no, onYes, onNo);
        }

        // ------------------------------------------------------------------
        // Toasts, banners, floating text
        // ------------------------------------------------------------------

        /// <summary>
        /// A short notice in a corner of the screen that goes away on its own. A
        /// message already showing is counted ("Saved ×3") instead of shown twice.
        /// </summary>
        public static void Toast(string message)
        {
            var runtime = UIRuntime.Get();
            if (runtime != null) runtime.Toasts.Show(message);
        }

        /// <summary>A big centre-screen announcement. Banners play one after another.</summary>
        public static void Banner(string title, string subtitle = null)
        {
            var runtime = UIRuntime.Get();
            if (runtime != null) runtime.Banners.Show(title, subtitle);
        }

        /// <summary>
        /// Text that pops out of a point in the world and rises away: damage numbers,
        /// "+50", "CRIT!". The style picks the theme's color, and Critical is bigger.
        /// </summary>
        public static void Float(string text, Vector3 worldPosition, FloatStyle style = FloatStyle.Default)
        {
            float scale = style == FloatStyle.Critical ? FloatTextMotion.CriticalScale : 1f;
            SpawnFloat(text, worldPosition, UITheme.Current.ColorFor(style), scale);
        }

        /// <summary>Floating text in a color of your choosing.</summary>
        public static void Float(string text, Vector3 worldPosition, Color color) =>
            SpawnFloat(text, worldPosition, color, 1f);

        /// <summary>
        /// Removes every toast, banner, floating text and tooltip, and closes any
        /// confirm dialog without answering it.
        /// </summary>
        public static void Clear()
        {
            DismissDialogs();

            var runtime = UIRuntime.Existing;
            if (runtime == null) return;

            runtime.Toasts.Clear();
            runtime.Banners.Clear();
            runtime.Floats.Clear();
            runtime.Tooltips.Clear();
        }

        // ------------------------------------------------------------------
        // Internals
        // ------------------------------------------------------------------

        internal static int ToastCount
        {
            get
            {
                var runtime = UIRuntime.Existing;
                return runtime != null ? runtime.Toasts.ShownCount + runtime.Toasts.WaitingCount : 0;
            }
        }

        internal static int FloatCount
        {
            get
            {
                var runtime = UIRuntime.Existing;
                return runtime != null ? runtime.Floats.ActiveCount : 0;
            }
        }

        internal static void RequestTooltip(Tooltip tooltip)
        {
            var runtime = UIRuntime.Get();
            if (runtime != null) runtime.Tooltips.Request(tooltip);
        }

        // Releasing must never build the runtime: it runs from OnDisable, including
        // while the game shuts down.
        internal static void ReleaseTooltip(Tooltip tooltip)
        {
            var runtime = UIRuntime.Existing;
            if (runtime != null) runtime.Tooltips.Release(tooltip);
        }

        internal static void RefreshTooltip(Tooltip tooltip)
        {
            var runtime = UIRuntime.Existing;
            if (runtime != null) runtime.Tooltips.Refresh(tooltip);
        }

        /// <summary>
        /// A new scene leaves world-pinned text and open questions meaningless, and the
        /// callbacks of those questions may point at destroyed objects.
        /// </summary>
        internal static void HandleSceneReplaced()
        {
            DismissDialogs();

            var runtime = UIRuntime.Existing;
            if (runtime == null) return;

            runtime.Floats.Clear();
            runtime.Tooltips.Clear();
        }

        static void SpawnFloat(string text, Vector3 worldPosition, Color color, float scale)
        {
            var runtime = UIRuntime.Get();
            if (runtime != null) runtime.Floats.Spawn(text, worldPosition, color, scale);
        }

        static void Ask(MenuConfirm source, bool pausesGame, string message, string yes, string no, Action onYes, Action onNo)
        {
            var runtime = UIRuntime.Get();
            if (runtime == null) return;

            var dialog = AcquireDialog(source, runtime);
            if (source == null) dialog.Screen.PausesGame = pausesGame;

            if (MenuStack.Push(dialog.Screen) == null) return;
            dialog.Ask(message, yes, no, onYes, onNo);
        }

        // Each open question needs its own dialog, so questions can stack. Answered
        // dialogs are reused.
        static MenuConfirm AcquireDialog(MenuConfirm source, UIRuntime runtime)
        {
            // A dialog already in a scene is used as is; there is only one of it.
            if (source != null && source.gameObject.scene.IsValid()) return source;

            for (int i = _dialogs.Count - 1; i >= 0; i--)
            {
                var dialog = _dialogs[i];
                if (dialog.Instance == null)
                {
                    _dialogs.RemoveAt(i);
                    continue;
                }

                if (dialog.Source == source && !IsWaiting(dialog.Instance))
                    return dialog.Instance;
            }

            var instance = source != null
                ? UnityEngine.Object.Instantiate(source, runtime.ScreenRoot, false)
                : PopupBuilder.BuildConfirm(runtime.ScreenRoot, UITheme.Current.ConfirmPausesGame);
            instance.name = source != null ? source.name : "ConfirmDialog";

            _dialogs.Add(new Dialog { Instance = instance, Source = source });
            return instance;
        }

        // A dialog closed by something other than an answer, such as a scene change
        // clearing the menu stack, still holds its question; it is free to reuse.
        static bool IsWaiting(MenuConfirm dialog) =>
            dialog != null && dialog.IsAsking && MenuStack.Contains(dialog.Screen);

        static void DismissDialogs()
        {
            foreach (var dialog in _dialogs)
            {
                if (dialog.Instance == null || !dialog.Instance.IsAsking) continue;

                dialog.Instance.Dismiss();
                MenuStack.Close(dialog.Instance.Screen);
            }
        }

        // Domain reload can be switched off in Enter Play Mode settings, in which case
        // statics survive between play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _dialogs.Clear();
            _camera = null;
            _cachedMainCamera = null;
        }
    }
}
