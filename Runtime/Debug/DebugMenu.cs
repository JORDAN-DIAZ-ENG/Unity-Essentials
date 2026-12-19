using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Essential.Debugging
{
    /// <summary>
    /// The debug menu API: a bar across the top of the screen whose menus game code
    /// fills with its own tools, a static call away:
    ///
    /// <code>
    /// DebugMenu.Button("Player/Heal", () => _health.Refill(), owner: this);
    /// DebugMenu.Toggle("Player/God mode", () => _isInvincible, value => _isInvincible = value, this);
    /// DebugMenu.Slider("Player/Speed", () => _speed, value => _speed = value, 0f, 20f, this);
    /// DebugMenu.Watch("Player/Position", () => transform.position, this);
    /// DebugMenu.Panel("Enemies/List", DrawEnemyList, this);
    /// </code>
    ///
    /// The menu exists in the editor and in development builds only. In release
    /// builds every call here does nothing and nothing is ever spawned, so
    /// registrations can stay in shipping code. Define <c>ESSENTIAL_DEBUG_MENU</c> in
    /// Player Settings to force it into a release build.
    ///
    /// Items registered with an <c>owner</c> vanish when that object is destroyed,
    /// so per-object tools need no cleanup code.
    /// </summary>
    public static class DebugMenu
    {
        /// <summary>
        /// True in builds where the debug menu exists at all. Unity 7 compiles development
        /// builds like release ones, so there the build type is checked at runtime.
        /// </summary>
#if UNITY_EDITOR || DEVELOPMENT_BUILD || ESSENTIAL_DEBUG_MENU
        public static bool IsAvailable => true;
#elif UNITY_7000_0_OR_NEWER
        public static bool IsAvailable => Debug.isDebugBuild;
#else
        public static bool IsAvailable => false;
#endif

        // The package's own menus sort after the game's, so the game's tools sit at
        // the left of the bar where they are found first.
        const int BuiltInOrderOffset = 100000;

        static readonly List<DebugItem> _items = new List<DebugItem>();
        static readonly List<Action> _deferred = new List<Action>();
        static readonly HashSet<object> _reportedFailures = new HashSet<object>();

        static int _nextOrder;
        static int _nextBuiltInOrder = BuiltInOrderOffset;
        static bool _isStructureDirty;

        static DebugMenuSettings _settings;
        static bool _settingsResolved;

        /// <summary>
        /// The active settings. Resolved from Resources on first use, falling back to
        /// built-in defaults when no asset exists.
        /// </summary>
        public static DebugMenuSettings Settings
        {
            get
            {
                if (!_settingsResolved) ResolveSettings();
                return _settings;
            }
        }

        /// <summary>Whether the bar is showing. Setting it opens or closes the menu from code.</summary>
        public static bool IsOpen
        {
            get
            {
                var runtime = DebugMenuRuntime.Existing;
                return runtime != null && runtime.IsOpen;
            }
            set
            {
                var runtime = DebugMenuRuntime.Existing;
                if (runtime != null) runtime.IsOpen = value;
            }
        }

        /// <summary>
        /// True while the pointer is over the bar, a dropdown or a panel window. Check
        /// it before acting on a click, so clicking a debug button does not also fire
        /// the player's weapon.
        /// </summary>
        public static bool IsPointerOverMenu
        {
            get
            {
                var runtime = DebugMenuRuntime.Existing;
                return runtime != null && runtime.IsPointerOverMenu;
            }
        }

        // ------------------------------------------------------------------
        // Pinning
        // ------------------------------------------------------------------

        /// <summary>
        /// Keeps a group on screen as a small floating panel, visible while playing
        /// even with the bar closed: "Stats/Frame" pins the Frame group of the Stats
        /// menu, and "Player" pins the Player menu's ungrouped items. Players can pin
        /// and unpin from the dropdowns too; the choice is remembered between sessions.
        /// </summary>
        public static void Pin(string menuAndGroup) => DebugPins.Pin(menuAndGroup);

        /// <summary>Removes a pinned panel. Safe to call for a group that is not pinned.</summary>
        public static void Unpin(string menuAndGroup) => DebugPins.Unpin(menuAndGroup);

        /// <summary>True while the group has a pinned panel.</summary>
        public static bool IsPinned(string menuAndGroup) => DebugPins.IsPinned(menuAndGroup);

        // ------------------------------------------------------------------
        // Registration
        // ------------------------------------------------------------------

        /// <summary>A button that runs <paramref name="onPress"/>. Buttons in the same group share a row.</summary>
        public static DebugHandle Button(string path, Action onPress, Object owner = null)
        {
            return onPress == null ? default : Add(new DebugButton(onPress), path, owner, ref _nextOrder);
        }

        /// <summary>A checkbox bound to a bool through a getter and a setter.</summary>
        public static DebugHandle Toggle(string path, Func<bool> get, Action<bool> set, Object owner = null)
        {
            return get == null || set == null ? default : Add(new DebugToggle(get, set), path, owner, ref _nextOrder);
        }

        /// <summary>A slider bound to a float through a getter and a setter.</summary>
        public static DebugHandle Slider(string path, Func<float> get, Action<float> set, float min, float max, Object owner = null)
        {
            return get == null || set == null ? default : Add(new DebugSlider(get, set, min, max), path, owner, ref _nextOrder);
        }

        /// <summary>A read-only line showing a live value, refreshed every time the menu draws.</summary>
        public static DebugHandle Watch(string path, Func<object> value, Object owner = null)
        {
            return value == null ? default : Add(new DebugWatch(value), path, owner, ref _nextOrder);
        }

        /// <summary>
        /// A floating window drawn by <paramref name="drawContents"/> with plain
        /// GUILayout calls, for views a list of controls cannot express. Its menu
        /// entry opens and closes it, and it can be dragged by its title.
        /// </summary>
        public static DebugHandle Panel(string path, Action drawContents, Object owner = null)
        {
            return drawContents == null ? default : Add(new DebugPanel(drawContents), path, owner, ref _nextOrder);
        }

        // The package's own modules register through these, so their menus sort after
        // the game's no matter which registers first.
        internal static DebugHandle BuiltInButton(string path, Action onPress) => Add(new DebugButton(onPress), path, null, ref _nextBuiltInOrder);
        internal static DebugHandle BuiltInToggle(string path, Func<bool> get, Action<bool> set) => Add(new DebugToggle(get, set), path, null, ref _nextBuiltInOrder);
        internal static DebugHandle BuiltInSlider(string path, Func<float> get, Action<float> set, float min, float max) => Add(new DebugSlider(get, set, min, max), path, null, ref _nextBuiltInOrder);
        internal static DebugHandle BuiltInWatch(string path, Func<object> value) => Add(new DebugWatch(value), path, null, ref _nextBuiltInOrder);
        internal static DebugHandle BuiltInPanel(string path, Action drawContents) => Add(new DebugPanel(drawContents), path, null, ref _nextBuiltInOrder);

        static DebugHandle Add(DebugItem item, string path, Object owner, ref int order)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD || UNITY_7000_0_OR_NEWER || ESSENTIAL_DEBUG_MENU
            if (!IsAvailable) return default;

            item.Initialize(path, owner, order++);
            _items.Add(item);
            _isStructureDirty = true;
            return new DebugHandle(item);
#else
            return default;
#endif
        }

        // ------------------------------------------------------------------
        // Internals
        // ------------------------------------------------------------------

        internal static List<DebugItem> Items => _items;

        internal static void MarkStructureDirty() => _isStructureDirty = true;

        /// <summary>
        /// Drops dead items. Returns true when the menu layout needs rebuilding.
        /// Runs from Update, never from OnGUI: changing what is drawn between IMGUI's
        /// layout and input passes throws.
        /// </summary>
        internal static bool PruneAndConsumeDirty()
        {
            int removed = _items.RemoveAll(item => item.IsDead);
            bool isDirty = _isStructureDirty || removed > 0;
            _isStructureDirty = false;
            return isDirty;
        }

        /// <summary>Queues an action to run in the runtime's next Update, outside OnGUI.</summary>
        internal static void Defer(Action action)
        {
            if (action != null) _deferred.Add(action);
        }

        internal static void RunDeferred()
        {
            if (_deferred.Count == 0) return;

            // Copied first, so an action that defers another runs it next frame
            // instead of growing the list being walked.
            var actions = _deferred.ToArray();
            _deferred.Clear();

            foreach (var action in actions)
            {
                try
                {
                    action();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        /// <summary>
        /// Reads a value for display, turning a throwing getter into a visible error
        /// and a single console report rather than an exception every frame.
        /// </summary>
        internal static bool TryRead<T>(Func<T> getter, object source, out T value)
        {
            try
            {
                value = getter();
                return true;
            }
            catch (Exception exception)
            {
                ReportOnce(source, exception);
                value = default;
                return false;
            }
        }

        internal static void ReportOnce(object source, Exception exception)
        {
            if (!_reportedFailures.Add(source)) return;

            Debug.LogWarning($"[Essential.Debug] '{source}' threw while drawing; showing an error until it recovers.\n{exception}");
        }

        // Domain reload can be switched off in Enter Play Mode settings, in which case
        // statics survive between play sessions. Every static field above must be
        // restored to its declared initial value here. Built-in modules register in a
        // later initialization phase, so this never wipes them.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _items.Clear();
            _deferred.Clear();
            _reportedFailures.Clear();
            _nextOrder = 0;
            _nextBuiltInOrder = BuiltInOrderOffset;
            _isStructureDirty = false;
            _settings = null;
            _settingsResolved = false;
        }

        static void ResolveSettings()
        {
            _settingsResolved = true;
            _settings = Resources.Load<DebugMenuSettings>(DebugMenuSettings.ResourcePath);
            if (_settings != null) return;

            _settings = ScriptableObject.CreateInstance<DebugMenuSettings>();
            _settings.name = "DebugMenuSettings (Defaults)";
            _settings.hideFlags = HideFlags.DontSave;
        }
    }
}
