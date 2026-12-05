using TMPro;
using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// The box a <see cref="Tooltip"/> shows its text in. It sizes itself to the text,
    /// wrapping past <see cref="_maxWidth"/>. For your own look, build a prefab with
    /// this component on its root, point <see cref="_text"/> at its label, and set
    /// it on the theme.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    [DisallowMultipleComponent]
    [AddComponentMenu("Essential/UI/Tooltip View")]
    public sealed class TooltipView : MonoBehaviour
    {
        [SerializeField] TMP_Text _text;

        [Tooltip("Text wider than this wraps onto more lines, in canvas units.")]
        [Min(50f)]
        [SerializeField] float _maxWidth = 460f;

        [Tooltip("Space between the text and the edge of the box, in canvas units.")]
        [SerializeField] Vector2 _padding = new Vector2(22f, 14f);

        CanvasGroup _canvasGroup;

        internal RectTransform Rect => (RectTransform)transform;

        internal CanvasGroup CanvasGroup
        {
            get
            {
                if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
                return _canvasGroup;
            }
        }

        internal void Configure(TMP_Text text) => _text = text;

        internal void SetText(string text)
        {
            if (_text == null) return;

            _text.text = text;

            // Sized by hand rather than by a ContentSizeFitter: a fitter cannot both
            // wrap the text and shrink the box to a short line.
            var unwrapped = _text.GetPreferredValues(text);
            float textWidth = Mathf.Min(unwrapped.x, _maxWidth - _padding.x * 2f);
            var size = _text.GetPreferredValues(text, textWidth, 0f);
            size.x = textWidth;

            Rect.sizeDelta = size + _padding * 2f;
        }
    }
}
