using UnityEngine;

namespace Essential.Menus
{
    /// <summary>
    /// The things menu buttons usually do, as methods a button's onClick can call
    /// from the inspector: close this screen, open another, switch theme, quit after
    /// confirming. Most menus need no script of their own.
    /// </summary>
    [AddComponentMenu("Essential/Menu/Menu Actions")]
    public sealed class MenuActions : MonoBehaviour
    {
        [Tooltip("The dialog Quit asks with. Leave empty to quit without asking.")]
        [SerializeField] MenuConfirm _confirmPrefab;

        [SerializeField] string _quitQuestion = "Quit the game?";

        /// <summary>Closes the top screen, with the back sound.</summary>
        public void Close()
        {
            MenuSounds.Play(MenuSound.Back);
            MenuStack.Pop();
        }

        /// <summary>Closes every screen, for a "Resume" or "Play" button.</summary>
        public void CloseAll() => MenuStack.Clear();

        /// <summary>Opens a screen or screen prefab on top.</summary>
        public void Open(MenuScreen screen) => MenuStack.Push(screen);

        /// <summary>Restyles every menu with another theme.</summary>
        public void UseTheme(MenuTheme theme) => MenuStack.Theme = theme;

        /// <summary>Quits the game, asking first if a confirm dialog is assigned. In the editor, leaves play mode.</summary>
        public void Quit()
        {
            if (_confirmPrefab != null) MenuStack.Confirm(_confirmPrefab, _quitQuestion, QuitNow);
            else QuitNow();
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
