using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// The things menu buttons usually do, as methods a button's onClick can call
    /// from the inspector: close this screen, open another, switch theme, quit after
    /// confirming. Most menus need no script of their own.
    /// </summary>
    [AddComponentMenu("Essential/UI/Menu Actions")]
    public sealed class MenuActions : MonoBehaviour
    {
        [Tooltip("Ask before quitting.")]
        [SerializeField] bool _confirmQuit = true;

        [Tooltip("The dialog Quit asks with. Leave empty for the theme's dialog.")]
        [SerializeField] MenuConfirm _confirmPrefab;

        [SerializeField] string _quitQuestion = "Quit the game?";

        /// <summary>Closes the top screen, with the back sound.</summary>
        public void Close()
        {
            UISounds.Play(UISound.Back);
            MenuStack.Pop();
        }

        /// <summary>Closes every screen, for a "Resume" or "Play" button.</summary>
        public void CloseAll() => MenuStack.Clear();

        /// <summary>Opens a screen or screen prefab on top.</summary>
        public void Open(MenuScreen screen) => MenuStack.Push(screen);

        /// <summary>Restyles every menu and popup with another theme.</summary>
        public void UseTheme(UITheme theme) => UITheme.Current = theme;

        /// <summary>Quits the game, asking first unless that is turned off. In the editor, leaves play mode.</summary>
        public void Quit()
        {
            if (!_confirmQuit)
            {
                QuitNow();
                return;
            }

            if (_confirmPrefab != null) Popup.Confirm(_confirmPrefab, _quitQuestion, QuitNow);
            else Popup.Confirm(_quitQuestion, QuitNow);
        }

        static void QuitNow()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
