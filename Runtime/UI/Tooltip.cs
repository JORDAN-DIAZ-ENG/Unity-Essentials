using UnityEngine;
using UnityEngine.EventSystems;

namespace Essential.UI
{
    /// <summary>
    /// Shows a line of help next to this UI element when the pointer rests on it or a
    /// pad or keyboard selects it. Add it to any button, slider or image that has a
    /// raycast target, and type the text in. Nothing else to set up.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Essential/UI/Tooltip")]
    public sealed class Tooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [TextArea(2, 5)]
        [SerializeField] string _text = string.Empty;

        Canvas _rootCanvas;

        /// <summary>The help text. Changing it while the tooltip shows updates it in place.</summary>
        public string Text
        {
            get => _text;
            set
            {
                _text = value;
                Popup.RefreshTooltip(this);
            }
        }

        internal RectTransform Rect => transform as RectTransform;

        /// <summary>The camera that draws this element, or null for an overlay canvas.</summary>
        internal Camera EventCamera
        {
            get
            {
                if (_rootCanvas == null)
                {
                    var canvas = GetComponentInParent<Canvas>();
                    if (canvas != null) _rootCanvas = canvas.rootCanvas;
                }

                if (_rootCanvas == null || _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
                return _rootCanvas.worldCamera;
            }
        }

        void OnDisable() => Popup.ReleaseTooltip(this);

        public void OnPointerEnter(PointerEventData eventData) => Popup.RequestTooltip(this);
        public void OnPointerExit(PointerEventData eventData) => Popup.ReleaseTooltip(this);
        public void OnSelect(BaseEventData eventData) => Popup.RequestTooltip(this);
        public void OnDeselect(BaseEventData eventData) => Popup.ReleaseTooltip(this);
    }
}
