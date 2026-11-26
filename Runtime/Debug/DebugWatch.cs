using System;
using UnityEngine;

namespace Essential.Debugging
{
    internal sealed class DebugWatch : DebugItem
    {
        readonly Func<object> _value;

        public DebugWatch(Func<object> value) => _value = value;

        public override void Draw(DebugSkin skin)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Label, skin.Label);
            GUILayout.FlexibleSpace();

            if (DebugMenu.TryRead(_value, Label, out object value))
                GUILayout.Label(value != null ? value.ToString() : "null", skin.Value);
            else
                GUILayout.Label("error", skin.Error);

            GUILayout.EndHorizontal();
        }
    }
}
