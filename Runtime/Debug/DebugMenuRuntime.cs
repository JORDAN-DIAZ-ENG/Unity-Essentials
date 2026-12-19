using System.Collections.Generic;
using UnityEngine;

namespace Essential.Debugging
{
    /// <summary>
    /// The scene-side half of the debug menu: listens for the toggle, runs deferred
    /// actions, and draws the bar, its dropdowns, panel windows and pinned groups
    /// with IMGUI. Pinned groups draw whether or not the bar is open, so live values
    /// stay on screen while playing.
    ///
    /// It builds itself when play starts in builds where the menu is available, so
    /// the toggle works even before any game code registers an item. Game code talks
    /// to <see cref="DebugMenu"/> and should not need to touch this type.
    /// </summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class DebugMenuRuntime : MonoBehaviour
    {
        const string GameObjectName = "[Essential.Debug]";

        // Draws over every other OnGUI in the game; lower depth is nearer the front.
        const int GuiDepth = -10000;

        const float ReferenceScreenHeight = 1080f;
        const float BarHeight = 30f;
        const float DropdownWidth = 340f;
        const float ScreenEdgeMargin = 8f;
        const float CloseButtonWidth = 34f;
        const float StatsInfoWidth = 260f;
        const int DropdownWindowId = 0x5EB0;
        const int FirstPanelWindowId = DropdownWindowId + 1;
        const float PanelCascadeStep = 26f;
        const int MaxCompactPerRow = 3;
        const float DropdownScrollSlack = 4f;
        const float PinnedTitleHeight = 24f;
        const float PinnedPadding = 10f;
        const float PinnedCloseSize = 20f;
        const float PinnedWidth = 300f;
        const string FrameStatsPinKey = "Stats/Frame";

        sealed class MenuSection
        {
            public string Name;
            public int Order;
            public float BarX;
            public readonly List<GroupSection> Groups = new List<GroupSection>();
        }

        sealed class PinnedPanel
        {
            public Vector2 Position;
            public Rect Rect;
            public float ContentHeight;
            public bool IsAutoPlaced;
            public bool IsDragging;
            public Vector2 DragOffset;
        }

        sealed class GroupSection
        {
            public string Name;
            public string PinKey;
            public string Title;
            public readonly List<DebugItem> Items = new List<DebugItem>();
        }

        static DebugMenuRuntime _instance;

        readonly List<MenuSection> _menus = new List<MenuSection>();
        readonly List<DebugPanel> _panels = new List<DebugPanel>();
        readonly Dictionary<string, GroupSection> _groupsByPinKey = new Dictionary<string, GroupSection>();
        readonly Dictionary<string, PinnedPanel> _pinnedPanels = new Dictionary<string, PinnedPanel>();
        readonly DebugStats _stats = new DebugStats();

        DebugSkin _skin;
        bool _isOpen;
        int _openMenuIndex = -1;
        Vector2 _dropdownScroll;
        float _dropdownContentHeight;
        Rect _barRect;
        Rect _dropdownRect;
        float _scale = 1f;
        int _panelsPlaced;

        CursorLockMode _cursorLockBeforeOpen;
        bool _cursorVisibleBeforeOpen;

        // Pointer in screen pixels, top-left origin, as IMGUI last saw it.
        Vector2? _guiPointer;

        internal static DebugMenuRuntime Existing => _instance;

        internal DebugStats Stats => _stats;

        internal bool IsOpen
        {
            get => _isOpen;
            set
            {
                if (value == _isOpen) return;

                _isOpen = value;
                if (!value) _openMenuIndex = -1;
                ApplyCursor(value);
                ApplyMouseBlock(value);
            }
        }

        internal bool IsPointerOverMenu
        {
            get
            {
                if (!_isOpen && DebugPins.Pinned.Count == 0) return false;

                // A switched-off mouse holds its last position, so IMGUI's is used instead.
                var pointer = DebugMenuInput.IsGameMouseBlocked ? _guiPointer : DebugMenuInput.PointerPosition();
                if (!pointer.HasValue) return false;

                var position = pointer.Value / _scale;
                return IsOverMenu(position);
            }
        }

        // ------------------------------------------------------------------
        // Lifetime
        // ------------------------------------------------------------------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD || UNITY_7000_0_OR_NEWER || ESSENTIAL_DEBUG_MENU
            if (!DebugMenu.IsAvailable || _instance != null) return;

            var host = new GameObject(GameObjectName);
            DontDestroyOnLoad(host);
            host.AddComponent<DebugMenuRuntime>();
#endif
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            var settings = DebugMenu.Settings;
            if (settings.PinFrameStatsOnFirstRun && !DebugPins.HasSavedLayout) DebugPins.Pin(FrameStatsPinKey);
            IsOpen = settings.OpenOnStart;
        }

        void OnDestroy()
        {
            DebugPins.SaveIfDirty();

            // Disabled devices outlive play mode in the editor, so the mouse is
            // always handed back, even when play stops with the menu open.
            DebugMenuInput.UnblockGameMouse();
            if (_skin != null) _skin.Destroy();
            if (_instance == this) _instance = null;
        }

        // ------------------------------------------------------------------
        // Ticking
        // ------------------------------------------------------------------

        void Update()
        {
            _stats.Tick(Time.unscaledDeltaTime);

            // Closes a single-frame step before this frame's deferred actions, so a
            // step pressed this frame gets its full frame of time next frame.
            DebugTime.Tick();

            if (DebugMenuInput.WasTogglePressed(DebugMenu.Settings)) IsOpen = !IsOpen;

            DebugMenu.RunDeferred();
            if (DebugMenu.PruneAndConsumeDirty()) RebuildSections();
            DebugPins.SaveIfDirty();
        }

        void RebuildSections()
        {
            _menus.Clear();
            _panels.Clear();
            _groupsByPinKey.Clear();

            foreach (var item in DebugMenu.Items)
            {
                var menu = FindOrAddMenu(item);
                var group = FindOrAddGroup(menu, item.Group);
                group.Items.Add(item);

                if (item is DebugPanel panel) _panels.Add(panel);
            }

            _menus.Sort((a, b) => a.Order.CompareTo(b.Order));
            if (_openMenuIndex >= _menus.Count) _openMenuIndex = -1;
        }

        MenuSection FindOrAddMenu(DebugItem item)
        {
            foreach (var menu in _menus)
            {
                if (menu.Name == item.Menu) return menu;
            }

            var added = new MenuSection { Name = item.Menu, Order = item.Order };
            _menus.Add(added);
            return added;
        }

        GroupSection FindOrAddGroup(MenuSection menu, string name)
        {
            foreach (var group in menu.Groups)
            {
                if (group.Name == name) return group;
            }

            var added = new GroupSection
            {
                Name = name,
                PinKey = DebugPins.KeyFor(menu.Name, name),
                Title = name.Length > 0 ? menu.Name + "  ·  " + name : menu.Name
            };
            menu.Groups.Add(added);
            _groupsByPinKey[added.PinKey] = added;
            return added;
        }

        void ApplyCursor(bool isOpening)
        {
            if (!DebugMenu.Settings.FreeCursorWhileOpen) return;

            if (isOpening)
            {
                _cursorLockBeforeOpen = Cursor.lockState;
                _cursorVisibleBeforeOpen = Cursor.visible;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = _cursorLockBeforeOpen;
                Cursor.visible = _cursorVisibleBeforeOpen;
            }
        }

        static void ApplyMouseBlock(bool isOpening)
        {
            if (!isOpening) DebugMenuInput.UnblockGameMouse();
            else if (DebugMenu.Settings.BlockGameMouseWhileOpen) DebugMenuInput.BlockGameMouse();
        }

        // ------------------------------------------------------------------
        // Drawing
        // ------------------------------------------------------------------

        void OnGUI()
        {
            // Read before the scale matrix is set, so it is in raw screen pixels.
            if (Event.current.isMouse || Event.current.type == EventType.Repaint) _guiPointer = Event.current.mousePosition;

            if (!_isOpen && DebugPins.Pinned.Count == 0) return;

            if (_skin == null) _skin = DebugSkin.Create(DebugMenu.Settings.AccentColor);

            _scale = ResolveScale();
            var previousMatrix = GUI.matrix;
            GUI.depth = GuiDepth;
            GUI.matrix = Matrix4x4.Scale(new Vector3(_scale, _scale, 1f));

            float width = Screen.width / _scale;
            float height = Screen.height / _scale;

            // Pinned groups first, so an open dropdown draws over them.
            DrawPinned(width, height);

            if (_isOpen)
            {
                CloseDropdownOnOutsideClick();
                DrawBar(width);
                DrawDropdown(width, height);
                DrawPanels();
            }

            GUI.matrix = previousMatrix;
        }

        float ResolveScale()
        {
            float configured = DebugMenu.Settings.UiScale;
            if (configured > 0f) return configured;

            return Mathf.Max(1f, Screen.height / ReferenceScreenHeight);
        }

        void CloseDropdownOnOutsideClick()
        {
            var current = Event.current;
            if (current.type != EventType.MouseDown || _openMenuIndex < 0) return;

            if (!IsOverMenu(current.mousePosition)) _openMenuIndex = -1;
        }

        bool IsOverMenu(Vector2 position)
        {
            foreach (var key in DebugPins.Pinned)
            {
                if (_groupsByPinKey.ContainsKey(key) && _pinnedPanels.TryGetValue(key, out var panel) && panel.Rect.Contains(position))
                    return true;
            }

            if (!_isOpen) return false;
            if (_barRect.Contains(position)) return true;
            if (_openMenuIndex >= 0 && _dropdownRect.Contains(position)) return true;

            foreach (var panel in _panels)
            {
                if (panel.IsWindowOpen && panel.WindowRect.Contains(position)) return true;
            }

            return false;
        }

        void DrawBar(float width)
        {
            _barRect = new Rect(0f, 0f, width, BarHeight);
            GUI.Box(_barRect, GUIContent.none, _skin.Bar);

            float x = ScreenEdgeMargin;
            for (int i = 0; i < _menus.Count; i++)
            {
                var menu = _menus[i];
                var style = i == _openMenuIndex ? _skin.BarButtonOpen : _skin.BarButton;
                var content = new GUIContent(menu.Name);
                float buttonWidth = style.CalcSize(content).x;

                menu.BarX = x;
                if (GUI.Button(new Rect(x, 0f, buttonWidth, BarHeight), content, style))
                {
                    _openMenuIndex = _openMenuIndex == i ? -1 : i;
                    _dropdownScroll = Vector2.zero;
                }

                x += buttonWidth + 2f;
            }

            var infoRect = new Rect(width - CloseButtonWidth - StatsInfoWidth, 0f, StatsInfoWidth, BarHeight);
            GUI.Label(infoRect, $"{_stats.FramesPerSecond:0} fps   {_stats.AverageMilliseconds:0.0} ms   x{GameTime.Scale:0.##}", _skin.BarInfo);

            if (GUI.Button(new Rect(width - CloseButtonWidth, 0f, CloseButtonWidth, BarHeight), "×", _skin.BarButton))
                IsOpen = false;
        }

        void DrawDropdown(float width, float height)
        {
            if (_openMenuIndex < 0 || _openMenuIndex >= _menus.Count) return;

            var menu = _menus[_openMenuIndex];
            float x = Mathf.Min(menu.BarX, width - DropdownWidth - ScreenEdgeMargin);
            var requested = new Rect(Mathf.Max(0f, x), BarHeight, DropdownWidth, 0f);
            float maxContentHeight = height - BarHeight - ScreenEdgeMargin * 4f;

            var drawn = GUILayout.Window(DropdownWindowId, requested,
                                         _ => DrawDropdownContents(menu, maxContentHeight),
                                         GUIContent.none, _skin.Dropdown, GUILayout.Width(DropdownWidth));
            GUI.BringWindowToFront(DropdownWindowId);

            // Only a repaint returns the laid-out size; the layout pass that runs just
            // before every click returns the zero-height request, which made clicks
            // inside the dropdown count as outside clicks and close it.
            if (Event.current.type == EventType.Repaint) _dropdownRect = drawn;
        }

        // A GUILayout scroll view does not grow to fit what is inside it, so the
        // content's height is measured on each repaint and the view sized to it next
        // frame, capped so long menus scroll instead of running off the screen.
        void DrawDropdownContents(MenuSection menu, float maxContentHeight)
        {
            float neededHeight = _dropdownContentHeight + DropdownScrollSlack;
            bool isOverflowing = neededHeight > maxContentHeight;
            var verticalBar = isOverflowing ? GUI.skin.verticalScrollbar : GUIStyle.none;

            _dropdownScroll = GUILayout.BeginScrollView(_dropdownScroll, false, false, GUIStyle.none, verticalBar,
                                                        GUILayout.Height(Mathf.Min(neededHeight, maxContentHeight)));
            GUILayout.BeginVertical();

            foreach (var group in menu.Groups)
            {
                DrawGroupHeader(menu, group);
                DrawItems(group.Items);
            }

            GUILayout.EndVertical();
            if (Event.current.type == EventType.Repaint) _dropdownContentHeight = GUILayoutUtility.GetLastRect().height;

            GUILayout.EndScrollView();
        }

        // Runs of compact items, such as buttons, share rows of up to
        // MaxCompactPerRow; everything else gets a line of its own.
        void DrawItems(List<DebugItem> items)
        {
            int inRow = 0;
            foreach (var item in items)
            {
                bool rowIsFull = inRow == MaxCompactPerRow;
                if (inRow > 0 && (!item.IsCompact || rowIsFull))
                {
                    GUILayout.EndHorizontal();
                    inRow = 0;
                }

                if (item.IsCompact)
                {
                    if (inRow == 0) GUILayout.BeginHorizontal();
                    inRow++;
                }

                item.Draw(_skin);
            }

            if (inRow > 0) GUILayout.EndHorizontal();
        }

        void DrawPanels()
        {
            for (int i = 0; i < _panels.Count; i++)
            {
                var panel = _panels[i];
                if (!panel.IsWindowOpen) continue;

                if (!panel.HasBeenPlaced)
                {
                    float offset = PanelCascadeStep * (_panelsPlaced++ % 8);
                    panel.PlaceAt(new Vector2(DropdownWidth + 40f + offset, BarHeight + 20f + offset));
                }

                panel.WindowRect = GUILayout.Window(FirstPanelWindowId + i, panel.WindowRect,
                                                    _ => panel.DrawWindow(_skin),
                                                    panel.Label, _skin.Window, GUILayout.MinWidth(panel.WindowRect.width));
            }
        }

        // Every group header carries a pin toggle. Ungrouped items get a header too,
        // named after their menu, so they can be pinned like any group.
        void DrawGroupHeader(MenuSection menu, GroupSection group)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(group.Name.Length > 0 ? group.Name : menu.Name, _skin.GroupHeader);
            GUILayout.FlexibleSpace();

            bool isPinned = DebugPins.IsPinned(group.PinKey);
            if (GUILayout.Button(isPinned ? "Pinned" : "Pin", isPinned ? _skin.PinButtonOn : _skin.PinButton))
            {
                // Deferred like every other change: the pinned list is walked while drawing.
                string key = group.PinKey;
                DebugMenu.Defer(() =>
                {
                    if (DebugPins.IsPinned(key)) DebugPins.Unpin(key);
                    else DebugPins.Pin(key);
                });
            }

            GUILayout.EndHorizontal();
        }

        // ------------------------------------------------------------------
        // Pinned groups
        // ------------------------------------------------------------------

        // Pinned panels are drawn as plain areas with hand-rolled dragging rather than
        // as IMGUI windows, because a GUILayout window ignores a new position once it
        // exists, so panels could never be re-stacked as their heights became known.
        void DrawPinned(float width, float height)
        {
            // Panels the player has not moved stack down the right edge, re-stacked
            // every frame so one growing or being unpinned pushes the rest into place.
            float stackX = width - PinnedWidth - ScreenEdgeMargin;
            float stackY = BarHeight + ScreenEdgeMargin;

            foreach (var key in DebugPins.Pinned)
            {
                // A pin whose group is not registered yet (or any more) waits for it,
                // rather than being dropped, so per-scene tools re-pin themselves.
                if (!_groupsByPinKey.TryGetValue(key, out var group)) continue;

                var panel = PanelFor(key);
                if (panel.IsAutoPlaced) panel.Position = new Vector2(stackX, stackY);

                float panelHeight = PinnedTitleHeight + panel.ContentHeight + PinnedPadding;
                var rect = new Rect(KeepOnScreen(panel.Position, width, height), new Vector2(PinnedWidth, panelHeight));
                panel.Rect = rect;

                HandlePinnedDrag(panel, new Rect(rect.x, rect.y, rect.width - PinnedCloseSize - PinnedPadding, PinnedTitleHeight));
                DrawPinnedPanel(group, panel, rect);

                if (panel.IsAutoPlaced) stackY = rect.yMax + ScreenEdgeMargin;
                DebugPins.SetPosition(key, panel.Position);
            }
        }

        PinnedPanel PanelFor(string key)
        {
            if (_pinnedPanels.TryGetValue(key, out var panel)) return panel;

            bool hasSaved = DebugPins.TryGetPosition(key, out var saved);
            panel = new PinnedPanel { Position = saved, IsAutoPlaced = !hasSaved };
            _pinnedPanels[key] = panel;
            return panel;
        }

        void DrawPinnedPanel(GroupSection group, PinnedPanel panel, Rect rect)
        {
            GUI.Box(rect, GUIContent.none, _skin.PinnedWindow);
            GUI.Label(new Rect(rect.x + PinnedPadding, rect.y, rect.width, PinnedTitleHeight), group.Title, _skin.GroupHeader);

            var closeRect = new Rect(rect.xMax - PinnedCloseSize - PinnedPadding * 0.5f, rect.y + 3f, PinnedCloseSize, PinnedCloseSize - 2f);
            if (GUI.Button(closeRect, "×", _skin.CloseButton))
            {
                string key = group.PinKey;
                DebugMenu.Defer(() => DebugPins.Unpin(key));
            }

            var contentRect = new Rect(rect.x + PinnedPadding, rect.y + PinnedTitleHeight,
                                       rect.width - PinnedPadding * 2f, Mathf.Max(1f, panel.ContentHeight));
            GUILayout.BeginArea(contentRect);
            GUILayout.BeginVertical();
            DrawItems(group.Items);
            GUILayout.EndVertical();

            // The height is only known once laid out, so it is measured here and the
            // panel sized to it from the next repaint on.
            if (Event.current.type == EventType.Repaint) panel.ContentHeight = GUILayoutUtility.GetLastRect().height;
            GUILayout.EndArea();
        }

        static void HandlePinnedDrag(PinnedPanel panel, Rect titleRect)
        {
            var current = Event.current;
            switch (current.type)
            {
                case EventType.MouseDown when current.button == 0 && titleRect.Contains(current.mousePosition):
                    panel.IsDragging = true;
                    panel.IsAutoPlaced = false;
                    panel.DragOffset = current.mousePosition - panel.Rect.position;
                    current.Use();
                    break;
                case EventType.MouseDrag when panel.IsDragging:
                    panel.Position = current.mousePosition - panel.DragOffset;
                    current.Use();
                    break;
                case EventType.MouseUp when panel.IsDragging:
                    panel.IsDragging = false;
                    current.Use();
                    break;
            }
        }

        // A panel dragged off screen, or saved on a bigger screen, is pulled back so
        // its title bar can always be grabbed.
        static Vector2 KeepOnScreen(Vector2 position, float width, float height)
        {
            const float GrabbableMargin = 40f;
            return new Vector2(Mathf.Clamp(position.x, GrabbableMargin - PinnedWidth, width - GrabbableMargin),
                               Mathf.Clamp(position.y, 0f, height - GrabbableMargin));
        }
    }
}
