using TMPro;
using UnityEditor;
using UnityEngine;

namespace Essential.Menus.Editor
{
    /// <summary>
    /// Builds menu hierarchies from the package's components: screen roots, panels,
    /// titles and the four kinds of row (button, slider, toggle, choice). Every
    /// graphic gets a role instead of a color, so whatever theme is active decides
    /// how the result looks.
    /// </summary>
    internal static class MenuTemplateFactory
    {
        const float RowHeight = 62f;
        const float RowSpacing = 10f;
        const int PanelPadding = 48;
        const float TitleHeight = 120f;
        const float AccentBarHeight = 6f;
        const float LabelInset = 32f;
        const float ControlStart = 0.52f;
        const float ControlEnd = 0.95f;
        const float SliderHitHeight = 44f;
        const float SliderLineHeight = 8f;
        const float SliderHandleWidth = 18f;
        const float ToggleBoxSize = 38f;
        const float ToggleCheckInset = 8f;
        const float MinFontSize = 14f;

        public struct Row
        {
            public GameObject GameObject;
            public RectTransform Visual;
            public UnityEngine.UI.Image Background;
            public TextMeshProUGUI Label;
        }

        // ------------------------------------------------------------------
        // Screens
        // ------------------------------------------------------------------

        public static MenuScreen CreateScreen(string name, Transform parent)
        {
            var root = CreateRect(name, parent);
            Stretch(root);
            root.gameObject.AddComponent<CanvasGroup>();
            return root.gameObject.AddComponent<MenuScreen>();
        }

        public static void CreateBackdrop(Transform screen)
        {
            var backdrop = CreateRect("Backdrop", screen);
            Stretch(backdrop);
            var image = backdrop.gameObject.AddComponent<UnityEngine.UI.Image>();
            Style(image, MenuStyleRole.Backdrop);
        }

        /// <summary>A centred panel that grows to fit its rows.</summary>
        public static RectTransform CreatePanel(Transform screen, float width)
        {
            var panel = CreateRect("Panel", screen);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(width, 0f);

            var image = panel.gameObject.AddComponent<UnityEngine.UI.Image>();
            Style(image, MenuStyleRole.Panel);
            panel.gameObject.AddComponent<MenuSkew>();

            var layout = panel.gameObject.AddComponent<MenuSlantedLayout>();
            layout.padding = new RectOffset(PanelPadding, PanelPadding, PanelPadding, PanelPadding);
            layout.spacing = RowSpacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = panel.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            return panel;
        }

        public static TextMeshProUGUI CreateTitle(Transform panel, string text)
        {
            var title = CreateText("Title", panel, text, MenuStyleRole.Title);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            AddLayout(title.gameObject, TitleHeight);
            return title;
        }

        public static void CreateAccentBar(Transform panel)
        {
            var bar = CreateRect("AccentBar", panel);
            var image = bar.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.raycastTarget = false;
            Style(image, MenuStyleRole.Accent);
            bar.gameObject.AddComponent<MenuSkew>();
            AddLayout(bar.gameObject, AccentBarHeight);
        }

        /// <summary>The springing highlight. Ignored by the panel's layout and drawn behind the rows.</summary>
        public static void CreateCursor(Transform panel)
        {
            var cursor = CreateRect("Cursor", panel);
            var image = cursor.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.raycastTarget = false;
            Style(image, MenuStyleRole.Accent);
            cursor.gameObject.AddComponent<MenuSkew>();
            cursor.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
            cursor.gameObject.AddComponent<MenuCursor>();
        }

        // ------------------------------------------------------------------
        // Rows
        // ------------------------------------------------------------------

        public static UnityEngine.UI.Button CreateButton(Transform parent, string label)
        {
            var row = CreateRow(parent, label, label, labelFillsRow: true);
            var button = row.GameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = row.Background;
            AddItem(row);
            return button;
        }

        public static UnityEngine.UI.Slider CreateSliderRow(Transform parent, string label, string settingKey)
        {
            var row = CreateRow(parent, label, label, labelFillsRow: false);

            // Only the track takes clicks: a click on the label would otherwise jump
            // the value to the slider's minimum. A tall invisible hit area keeps it
            // easy to grab.
            row.Background.raycastTarget = false;

            var hitArea = CreateRect("Track", row.Visual);
            AnchorControl(hitArea, SliderHitHeight);
            var hitImage = hitArea.gameObject.AddComponent<UnityEngine.UI.Image>();
            hitImage.color = Color.clear;

            var line = CreateRect("Line", hitArea);
            line.anchorMin = new Vector2(0f, 0.5f);
            line.anchorMax = new Vector2(1f, 0.5f);
            line.sizeDelta = new Vector2(0f, SliderLineHeight);
            Style(Graphic(line, false), MenuStyleRole.PanelAlt);

            var fillArea = CreateRect("FillArea", hitArea);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(0f, SliderLineHeight);
            var fill = CreateRect("Fill", fillArea);
            Stretch(fill);
            var fillImage = Graphic(fill, false);

            var handleArea = CreateRect("HandleArea", hitArea);
            Stretch(handleArea);
            var handle = CreateRect("Handle", handleArea);
            handle.sizeDelta = new Vector2(SliderHandleWidth, 0f);
            Style(Graphic(handle, false), MenuStyleRole.Body);
            handle.gameObject.AddComponent<MenuSkew>();

            var slider = row.GameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;

            AddItem(row, fillImage);
            AddBinding(row.GameObject, settingKey);
            return slider;
        }

        public static UnityEngine.UI.Toggle CreateToggleRow(Transform parent, string label, string settingKey)
        {
            var row = CreateRow(parent, label, label, labelFillsRow: false);

            var box = CreateRect("Box", row.Visual);
            box.anchorMin = box.anchorMax = new Vector2(ControlEnd, 0.5f);
            box.pivot = new Vector2(1f, 0.5f);
            box.sizeDelta = new Vector2(ToggleBoxSize, ToggleBoxSize);
            Style(Graphic(box, false), MenuStyleRole.PanelAlt);
            box.gameObject.AddComponent<MenuSkew>();

            var check = CreateRect("Check", box);
            Stretch(check, ToggleCheckInset);
            var checkImage = Graphic(check, false);

            var toggle = row.GameObject.AddComponent<UnityEngine.UI.Toggle>();
            toggle.targetGraphic = row.Background;
            toggle.graphic = checkImage;

            AddItem(row, checkImage);
            AddBinding(row.GameObject, settingKey);
            return toggle;
        }

        public static MenuChoice CreateChoiceRow(Transform parent, string label, string settingKey)
        {
            var row = CreateRow(parent, label, label, labelFillsRow: false);

            var value = CreateText("Value", row.Visual, "-", MenuStyleRole.Body);
            value.alignment = TextAlignmentOptions.MidlineRight;
            var valueRect = value.rectTransform;
            valueRect.anchorMin = new Vector2(ControlStart, 0f);
            valueRect.anchorMax = new Vector2(ControlEnd, 1f);
            valueRect.offsetMin = valueRect.offsetMax = Vector2.zero;

            var choice = row.GameObject.AddComponent<MenuChoice>();
            choice.targetGraphic = row.Background;
            SetReference(choice, "_valueLabel", value);

            AddItem(row);
            AddBinding(row.GameObject, settingKey);
            return choice;
        }

        public static Row CreateRow(Transform parent, string name, string label, bool labelFillsRow)
        {
            var rowRect = CreateRect(name, parent);
            AddLayout(rowRect.gameObject, RowHeight);

            var visual = CreateRect("Visual", rowRect);
            Stretch(visual);

            var backgroundRect = CreateRect("Background", visual);
            Stretch(backgroundRect);
            var background = backgroundRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            backgroundRect.gameObject.AddComponent<MenuSkew>();

            var text = CreateText("Label", visual, label, MenuStyleRole.Body);
            text.alignment = TextAlignmentOptions.MidlineLeft;

            // The item colors and sizes the label itself, as selection changes it.
            Object.DestroyImmediate(text.GetComponent<MenuStyle>());

            var labelRect = text.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = new Vector2(labelFillsRow ? 1f : ControlStart, 1f);
            labelRect.offsetMin = new Vector2(LabelInset, 0f);
            labelRect.offsetMax = new Vector2(-LabelInset, 0f);

            return new Row { GameObject = rowRect.gameObject, Visual = visual, Background = background, Label = text };
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)gameObject.transform;
            if (parent != null) rect.SetParent(parent, false);
            return rect;
        }

        public static TextMeshProUGUI CreateText(string name, Transform parent, string text, MenuStyleRole role)
        {
            var rect = CreateRect(name, parent);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            // Truncate rather than Ellipsis: the default font has no ellipsis glyph, and
            // auto-sizing means a label is rarely cut at all.
            label.overflowMode = TextOverflowModes.Truncate;

            // Big, bold themes shrink long strings to fit rather than cutting them off;
            // the theme sets the ceiling.
            label.enableAutoSizing = true;
            label.fontSizeMin = MinFontSize;
            Style(label, role);
            return label;
        }

        public static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        public static void AddLayout(GameObject gameObject, float height)
        {
            var layout = gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;
        }

        public static void SetReference(Object target, string field, Object value)
        {
            var properties = new SerializedObject(target);
            properties.FindProperty(field).objectReferenceValue = value;
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AnchorControl(RectTransform rect, float height)
        {
            rect.anchorMin = new Vector2(ControlStart, 0.5f);
            rect.anchorMax = new Vector2(ControlEnd, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(0f, height);
            rect.anchoredPosition = Vector2.zero;
        }

        static UnityEngine.UI.Image Graphic(RectTransform rect, bool isRaycastTarget)
        {
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.raycastTarget = isRaycastTarget;
            return image;
        }

        static void Style(UnityEngine.UI.Graphic graphic, MenuStyleRole role)
        {
            var style = graphic.gameObject.AddComponent<MenuStyle>();
            style.Role = role;
        }

        // Accent parts (a slider fill, a toggle check) are colored by the item rather
        // than by a MenuStyle, so they can flip color when the row is selected and its
        // background turns accent.
        static void AddItem(Row row, params UnityEngine.UI.Graphic[] accentParts)
        {
            var item = row.GameObject.AddComponent<MenuItem>();
            var properties = new SerializedObject(item);
            properties.FindProperty("_visual").objectReferenceValue = row.Visual;
            properties.FindProperty("_background").objectReferenceValue = row.Background;
            properties.FindProperty("_label").objectReferenceValue = row.Label;

            var parts = properties.FindProperty("_accentParts");
            parts.arraySize = accentParts.Length;
            for (int i = 0; i < accentParts.Length; i++) parts.GetArrayElementAtIndex(i).objectReferenceValue = accentParts[i];
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddBinding(GameObject row, string settingKey)
        {
            var binding = row.AddComponent<MenuBinding>();
            var properties = new SerializedObject(binding);
            properties.FindProperty("_key").stringValue = settingKey;
            properties.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
