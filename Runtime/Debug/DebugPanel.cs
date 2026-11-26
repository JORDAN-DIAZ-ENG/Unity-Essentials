using System;
using UnityEngine;

namespace Essential.Debugging
{
    /// <summary>
    /// A free-form floating window, for debug views that a list of buttons and
    /// sliders cannot express: an enemy list, an inventory editor, a graph. Its menu
    /// entry opens and closes the window; the window draws with plain IMGUI.
    /// </summary>
    internal sealed class DebugPanel : DebugItem
    {
        const float DefaultWidth = 320f;
        const float CloseButtonSize = 20f;
        const float TitleBarHeight = 22f;

        readonly Action _drawContents;

        public DebugPanel(Action drawContents) => _drawContents = drawContents;

        public bool IsWindowOpen { get; set; }
        public Rect WindowRect { get; set; }
        public bool HasBeenPlaced { get; private set; }

        public override void Draw(DebugSkin skin)
        {
            string arrow = IsWindowOpen ? "▾ " : "▸ ";
            IsWindowOpen = GUILayout.Toggle(IsWindowOpen, arrow + Label, skin.PanelToggle);
        }

        public void PlaceAt(Vector2 position)
        {
            WindowRect = new Rect(position.x, position.y, DefaultWidth, 0f);
            HasBeenPlaced = true;
        }

        public void DrawWindow(DebugSkin skin)
        {
            if (GUI.Button(new Rect(WindowRect.width - CloseButtonSize - 4f, 2f, CloseButtonSize, CloseButtonSize - 2f), "×", skin.CloseButton))
                IsWindowOpen = false;

            try
            {
                _drawContents();
            }
            catch (Exception exception)
            {
                GUILayout.Label("Panel threw " + exception.GetType().Name, skin.Error);
                DebugMenu.ReportOnce(this, exception);
            }

            GUI.DragWindow(new Rect(0f, 0f, 10000f, TitleBarHeight));
        }
    }
}
