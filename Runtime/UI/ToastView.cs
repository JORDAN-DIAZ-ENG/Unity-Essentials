using TMPro;
using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// One toast: a small panel with a line of text. The built-in toast is made of
    /// this; for your own look, build a prefab with this component on its root,
    /// point <see cref="_message"/> at its label, and set it on the theme.
    /// The toast stack positions, slides and fades the root, so lay the prefab out
    /// around a centred pivot.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    [DisallowMultipleComponent]
    [AddComponentMenu("Essential/UI/Toast View")]
    public sealed class ToastView : MonoBehaviour
    {
        [SerializeField] TMP_Text _message;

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

        internal void Configure(TMP_Text message) => _message = message;

        internal void SetMessage(string message)
        {
            if (_message != null) _message.text = message;
        }
    }
}
