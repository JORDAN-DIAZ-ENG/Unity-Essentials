using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Essential.UI
{
    /// <summary>
    /// The subtitle box at the bottom of the screen. Its look comes from
    /// <see cref="SubtitleStyle"/>, not the menu theme. For your own box, build a
    /// prefab with this component on its root, point the label at it, and set it as
    /// the style's custom box. The speaker's name is written into the same label, in
    /// bold and in the speaker's colour, so the whole line wraps as one.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    [DisallowMultipleComponent]
    [AddComponentMenu("Essential/UI/Subtitle View")]
    public sealed class SubtitleView : MonoBehaviour
    {
        [SerializeField] TMP_Text _text;

        CanvasGroup _canvasGroup;

        // Set only on the built-in box, which the style dresses in full.
        Image _background;
        VerticalLayoutGroup _layout;

        internal RectTransform Rect => (RectTransform)transform;

        internal bool IsBuiltIn => _background != null;

        internal CanvasGroup CanvasGroup
        {
            get
            {
                if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
                return _canvasGroup;
            }
        }

        internal void Configure(TMP_Text text) => _text = text;

        internal void SetLine(string speaker, Color speakerColor, string line)
        {
            if (_text == null) return;

            _text.text = string.IsNullOrEmpty(speaker)
                ? line
                : $"<b><color=#{ColorUtility.ToHtmlStringRGBA(speakerColor)}>{speaker}</color></b>  {line}";
        }

        /// <summary>Applies the style: everything on the built-in box, only the font size on a custom one.</summary>
        internal void ApplyStyle(SubtitleStyle style, SubtitleSize size)
        {
            if (_text == null) return;

            _text.fontSize = style.SizeFor(size);
            if (!IsBuiltIn) return;

            if (style.Font != null) _text.font = style.Font;
            _text.fontStyle = style.FontStyle;
            _text.color = style.TextColor;
            _text.alignment = style.Alignment;

            _background.color = style.Background;
            _background.sprite = style.BackgroundSprite;
            _background.type = style.BackgroundSprite != null && style.BackgroundSprite.border.sqrMagnitude > 0f
                ? Image.Type.Sliced
                : Image.Type.Simple;

            var padding = style.Padding;
            _layout.padding = new RectOffset(Mathf.RoundToInt(padding.x), Mathf.RoundToInt(padding.x),
                                             Mathf.RoundToInt(padding.y), Mathf.RoundToInt(padding.y));

            var side = (1f - style.Width) * 0.5f;
            Rect.anchorMin = new Vector2(side, 0f);
            Rect.anchorMax = new Vector2(1f - side, 0f);
        }

        /// <summary>The built-in box: a background, a wrapping centred label, sized to its text.</summary>
        internal static SubtitleView CreateBuiltIn(Transform parent)
        {
            var root = UIFactory.CreateRect("Subtitle", parent);
            root.gameObject.SetActive(false);
            root.pivot = new Vector2(0.5f, 0f);
            root.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

            var background = root.gameObject.AddComponent<Image>();
            background.raycastTarget = false;

            var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = root.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // A plain label, not a themed one, so the menu theme never restyles it.
            var text = UIFactory.CreateLabel("Line", root, string.Empty);
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.richText = true;

            var view = root.gameObject.AddComponent<SubtitleView>();
            view.Configure(text);
            view._background = background;
            view._layout = layout;
            return view;
        }
    }
}
