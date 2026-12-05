using TMPro;
using UnityEngine;

namespace Essential.UI
{
    /// <summary>
    /// One piece of floating text: a damage number, "+50", "CRIT!". For your own
    /// look, build a prefab with this component on its root, point
    /// <see cref="_label"/> at its text, and set it on the theme. The label's color
    /// comes from the theme's float colors unless the call passes its own.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Essential/UI/Float Text View")]
    public sealed class FloatTextView : MonoBehaviour
    {
        [SerializeField] TMP_Text _label;

        internal RectTransform Rect => (RectTransform)transform;
        internal TMP_Text Label => _label;

        internal void Configure(TMP_Text label) => _label = label;

        internal void Set(string text, Color color)
        {
            if (_label == null) return;

            _label.text = text;
            _label.color = color;
        }

        internal void SetAlpha(float alpha)
        {
            if (_label != null) _label.alpha = alpha;
        }
    }
}
