using System.Collections.Generic;
using UnityEngine;

namespace Essential.Debugging
{
    /// <summary>
    /// The menu's look: a dark translucent theme with one accent color, built in
    /// code so the package ships no textures or GUISkin assets. Created on the first
    /// OnGUI, because GUI styles can only be touched from inside OnGUI.
    /// </summary>
    internal sealed class DebugSkin
    {
        const int FontSize = 13;

        static readonly Color BarColor = new Color(0.07f, 0.08f, 0.1f, 0.94f);
        static readonly Color PanelColor = new Color(0.1f, 0.11f, 0.14f, 0.96f);
        static readonly Color ButtonColor = new Color(0.19f, 0.21f, 0.26f, 1f);
        static readonly Color ButtonHoverColor = new Color(0.26f, 0.29f, 0.36f, 1f);
        static readonly Color TrackColor = new Color(0.25f, 0.27f, 0.32f, 1f);
        static readonly Color TextColor = new Color(0.9f, 0.92f, 0.95f, 1f);
        static readonly Color MutedTextColor = new Color(0.6f, 0.64f, 0.7f, 1f);
        static readonly Color ErrorColor = new Color(1f, 0.42f, 0.42f, 1f);

        readonly List<Texture2D> _textures = new List<Texture2D>();

        public GUIStyle Bar { get; private set; }
        public GUIStyle BarButton { get; private set; }
        public GUIStyle BarButtonOpen { get; private set; }
        public GUIStyle BarInfo { get; private set; }
        public GUIStyle Dropdown { get; private set; }
        public GUIStyle Window { get; private set; }
        public GUIStyle GroupHeader { get; private set; }
        public GUIStyle Button { get; private set; }
        public GUIStyle PanelToggle { get; private set; }
        public GUIStyle Toggle { get; private set; }
        public GUIStyle Label { get; private set; }
        public GUIStyle Value { get; private set; }
        public GUIStyle Error { get; private set; }
        public GUIStyle Slider { get; private set; }
        public GUIStyle SliderThumb { get; private set; }
        public GUIStyle CloseButton { get; private set; }
        public GUIStyle PinButton { get; private set; }
        public GUIStyle PinButtonOn { get; private set; }
        public GUIStyle PinnedWindow { get; private set; }

        public static DebugSkin Create(Color accent)
        {
            var skin = new DebugSkin();
            skin.Build(accent);
            return skin;
        }

        public void Destroy()
        {
            foreach (var texture in _textures) Object.Destroy(texture);
            _textures.Clear();
        }

        void Build(Color accent)
        {
            var bar = Solid(BarColor);
            var panel = Solid(PanelColor);
            var button = Solid(ButtonColor);
            var buttonHover = Solid(ButtonHoverColor);
            var accentFill = Solid(accent);
            var track = Solid(TrackColor);
            var dimAccent = Solid(new Color(accent.r, accent.g, accent.b, 0.35f));

            Bar = new GUIStyle { normal = { background = bar } };

            BarButton = Text(TextColor, FontStyle.Bold);
            BarButton.alignment = TextAnchor.MiddleCenter;
            BarButton.padding = new RectOffset(12, 12, 4, 4);
            BarButton.hover.background = buttonHover;
            BarButton.hover.textColor = TextColor;
            BarButton.active.background = accentFill;
            BarButton.active.textColor = Color.black;

            BarButtonOpen = new GUIStyle(BarButton) { normal = { background = accentFill, textColor = Color.black } };
            BarButtonOpen.hover.background = accentFill;
            BarButtonOpen.hover.textColor = Color.black;

            BarInfo = Text(MutedTextColor, FontStyle.Normal);
            BarInfo.alignment = TextAnchor.MiddleRight;
            BarInfo.padding = new RectOffset(8, 8, 0, 0);

            Dropdown = new GUIStyle { normal = { background = panel }, padding = new RectOffset(10, 10, 8, 10) };

            Window = new GUIStyle
            {
                normal = { background = panel, textColor = accent },
                onNormal = { background = panel, textColor = accent },
                fontSize = FontSize,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperLeft,
                padding = new RectOffset(10, 10, 26, 10),
                contentOffset = new Vector2(0f, -20f)
            };

            GroupHeader = Text(accent, FontStyle.Bold);
            GroupHeader.margin = new RectOffset(0, 0, 8, 2);

            Button = Text(TextColor, FontStyle.Normal);
            Button.alignment = TextAnchor.MiddleCenter;
            Button.normal.background = button;
            Button.hover.background = buttonHover;
            Button.hover.textColor = TextColor;
            Button.active.background = accentFill;
            Button.active.textColor = Color.black;
            Button.padding = new RectOffset(8, 8, 5, 5);
            Button.margin = new RectOffset(2, 2, 2, 2);

            PanelToggle = new GUIStyle(Button) { alignment = TextAnchor.MiddleLeft };
            PanelToggle.onNormal.background = dimAccent;
            PanelToggle.onNormal.textColor = TextColor;
            PanelToggle.onHover.background = dimAccent;
            PanelToggle.onHover.textColor = TextColor;

            // Built on the default toggle so the checkbox graphic survives.
            Toggle = new GUIStyle(GUI.skin.toggle) { fontSize = FontSize };
            Toggle.normal.textColor = TextColor;
            Toggle.onNormal.textColor = accent;
            Toggle.hover.textColor = TextColor;
            Toggle.onHover.textColor = accent;

            Label = Text(TextColor, FontStyle.Normal);
            Value = Text(accent, FontStyle.Bold);
            Value.alignment = TextAnchor.MiddleRight;
            Error = Text(ErrorColor, FontStyle.Bold);

            Slider = new GUIStyle(GUI.skin.horizontalSlider) { normal = { background = track } };
            Slider.fixedHeight = 4f;
            Slider.margin = new RectOffset(4, 4, 10, 4);
            SliderThumb = new GUIStyle(GUI.skin.horizontalSliderThumb)
            {
                normal = { background = accentFill },
                hover = { background = accentFill },
                active = { background = accentFill },
                fixedWidth = 10f,
                fixedHeight = 14f
            };

            CloseButton = new GUIStyle(Button) { padding = new RectOffset(0, 0, 0, 0), fontSize = FontSize + 2 };

            PinButton = new GUIStyle(Button) { fontSize = FontSize - 2, padding = new RectOffset(8, 8, 2, 2), margin = new RectOffset(4, 0, 8, 2) };
            PinButton.normal.textColor = MutedTextColor;

            PinButtonOn = new GUIStyle(PinButton) { normal = { background = dimAccent, textColor = TextColor } };
            PinButtonOn.hover.background = dimAccent;

            // Lighter than a full window: pinned panels sit over the game while it plays.
            PinnedWindow = new GUIStyle(Window) { normal = { background = bar, textColor = accent }, onNormal = { background = bar, textColor = accent } };
            PinnedWindow.padding = new RectOffset(10, 10, 24, 8);
        }

        static GUIStyle Text(Color color, FontStyle fontStyle)
        {
            return new GUIStyle
            {
                fontSize = FontSize,
                fontStyle = fontStyle,
                normal = { textColor = color },
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(2, 2, 3, 3),
                wordWrap = false
            };
        }

        Texture2D Solid(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            _textures.Add(texture);
            return texture;
        }
    }
}
