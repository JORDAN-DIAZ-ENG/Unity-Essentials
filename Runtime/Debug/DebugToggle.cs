using System;
using UnityEngine;

namespace Essential.Debugging
{
    internal sealed class DebugToggle : DebugItem
    {
        readonly Func<bool> _get;
        readonly Action<bool> _set;

        public DebugToggle(Func<bool> get, Action<bool> set)
        {
            _get = get;
            _set = set;
        }

        public override void Draw(DebugSkin skin)
        {
            if (!DebugMenu.TryRead(_get, Label, out bool current))
            {
                GUILayout.Label(Label + ": error", skin.Error);
                return;
            }

            bool next = GUILayout.Toggle(current, " " + Label, skin.Toggle);
            if (next != current) DebugMenu.Defer(() => _set(next));
        }
    }
}
