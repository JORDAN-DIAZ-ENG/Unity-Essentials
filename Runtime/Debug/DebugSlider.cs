using System;
using UnityEngine;

namespace Essential.Debugging
{
    internal sealed class DebugSlider : DebugItem
    {
        const float LabelWidth = 110f;
        const float ValueWidth = 48f;

        readonly Func<float> _get;
        readonly Action<float> _set;
        readonly float _min;
        readonly float _max;

        public DebugSlider(Func<float> get, Action<float> set, float min, float max)
        {
            _get = get;
            _set = set;
            _min = Mathf.Min(min, max);
            _max = Mathf.Max(min, max);
        }

        public override void Draw(DebugSkin skin)
        {
            if (!DebugMenu.TryRead(_get, Label, out float current))
            {
                GUILayout.Label(Label + ": error", skin.Error);
                return;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label(Label, skin.Label, GUILayout.Width(LabelWidth));
            float next = GUILayout.HorizontalSlider(current, _min, _max, skin.Slider, skin.SliderThumb);
            GUILayout.Label(current.ToString("0.00"), skin.Value, GUILayout.Width(ValueWidth));
            GUILayout.EndHorizontal();

            if (!Mathf.Approximately(next, current)) DebugMenu.Defer(() => _set(next));
        }
    }
}
