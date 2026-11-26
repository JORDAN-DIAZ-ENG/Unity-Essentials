using UnityEngine;

namespace Essential.Menus
{
    /// <summary>
    /// Opens a screen with no code: on the pause button (Escape or the pad's
    /// start button) for a pause menu, or as soon as the scene starts for a title
    /// screen. The pause button closes the screen again when it is on top.
    /// </summary>
    [AddComponentMenu("Essential/Menu/Menu Opener")]
    public sealed class MenuOpener : MonoBehaviour
    {
        [SerializeField] MenuScreen _screen;

        [Tooltip("Open with Escape or the pad's start button, and close again with the same button.")]
        [SerializeField] bool _openOnPauseButton = true;

        [Tooltip("Open as soon as the scene starts, for a title screen.")]
        [SerializeField] bool _openOnStart;

        MenuScreen _opened;

        void Start()
        {
            if (_openOnStart) Open();
        }

        void Update()
        {
            if (!_openOnPauseButton || !MenuInput.WasPausePressed()) return;

            // One press must not close one menu and open another in the same frame.
            if (MenuStack.LastChangedFrame == Time.frameCount) return;

            if (!MenuStack.IsOpen) Open();
            else if (_opened != null && MenuStack.Top == _opened) MenuStack.Pop();
        }

        /// <summary>Opens the screen. Safe to wire to a UnityEvent.</summary>
        public void Open()
        {
            if (_screen != null) _opened = MenuStack.Push(_screen);
        }
    }
}
