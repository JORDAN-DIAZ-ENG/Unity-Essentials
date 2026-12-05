using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Essential.UI
{
    /// <summary>
    /// The menu API: a stack of screens, where the top one has focus and the back
    /// button pops it.
    ///
    /// <code>
    /// MenuStack.Push(_pauseScreenPrefab);   // prefabs are instantiated once and reused
    /// MenuStack.Back();                     // what the cancel button does
    /// Popup.Confirm("Quit to title?", QuitToTitle);
    /// UITheme.Current = _stylishTheme;      // restyles every menu and popup at once
    /// </code>
    ///
    /// The stack keeps focus on the top screen whatever the player does. A pad or
    /// keyboard press always finds something selected, a screen remembers where the
    /// cursor was when the player comes back to it, and screens underneath ignore input.
    /// </summary>
    public static class MenuStack
    {
        static readonly List<MenuScreen> _stack = new List<MenuScreen>();
        static readonly Dictionary<MenuScreen, MenuScreen> _instanceByPrefab = new Dictionary<MenuScreen, MenuScreen>();

        // The key menus pause GameTime under, so closing them never undoes another system's pause.
        static readonly object PauseRequester = new object();

        /// <summary>The screen with focus, or null when no menu is open.</summary>
        public static MenuScreen Top => _stack.Count > 0 ? _stack[_stack.Count - 1] : null;

        /// <summary>True while any screen is on the stack.</summary>
        public static bool IsOpen => _stack.Count > 0;

        /// <summary>How many screens are stacked.</summary>
        public static int Count => _stack.Count;

        /// <summary>
        /// The frame the stack last changed. Input that both closes and opens menus,
        /// such as Escape, checks it so one press does not do both.
        /// </summary>
        public static int LastChangedFrame { get; private set; } = -1;

        /// <summary>
        /// True while the stack moves the selection itself, so items can tell a
        /// player's move, which makes a sound, from a screen opening, which should not.
        /// </summary>
        internal static bool IsSelectingSilently { get; private set; }

        // ------------------------------------------------------------------
        // Stack
        // ------------------------------------------------------------------

        /// <summary>
        /// Opens a screen on top of the stack and gives it focus. Accepts a screen
        /// already in the scene, or a prefab, which is instantiated under the menu
        /// canvas the first time and reused after that. Returns the live screen.
        /// </summary>
        public static MenuScreen Push(MenuScreen screen)
        {
            if (screen == null) return null;

            var runtime = UIRuntime.Get();
            if (runtime == null) return null;

            var instance = ResolveInstance(screen, runtime);
            if (instance == Top) return instance;

            // A screen pushed again from deeper in the stack moves to the top
            // rather than appearing twice.
            _stack.Remove(instance);

            var covered = Top;
            if (covered != null)
            {
                if (instance.CoversPrevious) covered.Hide();
                else covered.SetInteractable(false);
            }

            _stack.Add(instance);
            if (instance.transform.parent == runtime.ScreenRoot) instance.transform.SetAsLastSibling();

            instance.Show();
            FocusTop();
            AfterChange();
            UISounds.Play(UISound.Open);
            return instance;
        }

        /// <summary>Closes the top screen and returns focus to the one beneath it.</summary>
        public static void Pop()
        {
            var top = Top;
            if (top == null) return;

            Close(top);
        }

        /// <summary>
        /// Closes one screen wherever it is in the stack. Closing the top screen is a
        /// <see cref="Pop"/>; closing one further down leaves focus where it is.
        /// </summary>
        public static void Close(MenuScreen screen)
        {
            int index = _stack.IndexOf(screen);
            if (index < 0) return;

            bool wasTop = index == _stack.Count - 1;
            _stack.RemoveAt(index);
            screen.Hide();

            if (wasTop) Reveal(Top);

            AfterChange();

            // Settings screens write through bindings as values change; closing is
            // the natural moment to make those writes durable.
            PlayerPrefs.Save();
        }

        /// <summary>Closes every screen.</summary>
        public static void Clear()
        {
            while (_stack.Count > 0) Pop();
        }

        /// <summary>
        /// What the cancel button does: asks the top screen, which pops itself,
        /// ignores the press, or hands it to its own back event, as configured.
        /// </summary>
        public static void Back()
        {
            var top = Top;
            if (top == null || !top.IsInteractive) return;

            top.HandleBack();
        }

        /// <summary>True if the screen, or the live copy of a screen prefab, is on the stack.</summary>
        public static bool Contains(MenuScreen screen)
        {
            if (screen == null) return false;
            if (_instanceByPrefab.TryGetValue(screen, out var instance)) screen = instance;
            return _stack.Contains(screen);
        }

        // ------------------------------------------------------------------
        // Internals
        // ------------------------------------------------------------------

        /// <summary>Selects the top screen's preferred item without the move sound.</summary>
        internal static void FocusTop()
        {
            var top = Top;
            var eventSystem = EventSystem.current;
            if (top == null || eventSystem == null) return;

            var target = top.PreferredSelection;
            if (target == null) return;

            IsSelectingSilently = true;
            try
            {
                eventSystem.SetSelectedGameObject(target.gameObject);
            }
            finally
            {
                IsSelectingSilently = false;
            }
        }

        /// <summary>Called by a screen being destroyed, so the stack never holds a dead screen.</summary>
        internal static void Forget(MenuScreen screen)
        {
            if (_stack.Remove(screen)) AfterChange();

            foreach (var pair in _instanceByPrefab)
            {
                if (pair.Value != screen) continue;

                _instanceByPrefab.Remove(pair.Key);
                break;
            }
        }

        static void Reveal(MenuScreen revealed)
        {
            if (revealed == null) return;

            if (revealed.IsHidden) revealed.Show();
            else revealed.SetInteractable(true);
            FocusTop();
        }

        static MenuScreen ResolveInstance(MenuScreen screen, UIRuntime runtime)
        {
            // A screen in a loaded scene, or one built in code, is used as is;
            // anything else is a prefab asset.
            if (screen.gameObject.scene.IsValid()) return screen;

            if (_instanceByPrefab.TryGetValue(screen, out var cached) && cached != null) return cached;

            var instance = Object.Instantiate(screen, runtime.ScreenRoot, false);
            instance.name = screen.name;
            _instanceByPrefab[screen] = instance;
            return instance;
        }

        static void AfterChange()
        {
            LastChangedFrame = Time.frameCount;
            GameTime.SetPaused(PauseRequester, AnyScreenPauses());
        }

        static bool AnyScreenPauses()
        {
            foreach (var screen in _stack)
            {
                if (screen.PausesGame) return true;
            }

            return false;
        }

        // Domain reload can be switched off in Enter Play Mode settings, in which case
        // statics survive between play sessions. Every static field above must be
        // restored to its declared initial value here.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _stack.Clear();
            _instanceByPrefab.Clear();
            LastChangedFrame = -1;
            IsSelectingSilently = false;
        }
    }
}
