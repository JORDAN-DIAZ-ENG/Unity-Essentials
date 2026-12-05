using TMPro;
using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// The big centre-screen announcement: "WAVE 3", "BOSS", "STAGE CLEAR". For your
    /// own look, build a prefab with this component on its root, point the labels at
    /// it, and set it on the theme. The subtitle hides itself when a banner has none.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    [DisallowMultipleComponent]
    [AddComponentMenu("Essential/UI/Banner View")]
    public sealed class BannerView : MonoBehaviour
    {
        [SerializeField] TMP_Text _title;

        [Tooltip("Optional second line. Hidden when a banner has no subtitle.")]
        [SerializeField] TMP_Text _subtitle;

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

        internal void Configure(TMP_Text title, TMP_Text subtitle)
        {
            _title = title;
            _subtitle = subtitle;
        }

        internal void SetText(string title, string subtitle)
        {
            if (_title != null) _title.text = title;
            if (_subtitle == null) return;

            bool hasSubtitle = !string.IsNullOrEmpty(subtitle);
            _subtitle.gameObject.SetActive(hasSubtitle);
            if (hasSubtitle) _subtitle.text = subtitle;
        }
    }
}
